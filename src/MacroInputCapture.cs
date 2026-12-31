using System;
using System.ComponentModel;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
namespace MacroDeck {
 // Installed only during an explicitly started recording, removed on stop/disposal.
 internal sealed class MacroInputCapture:IDisposable {
  delegate IntPtr Hook(int code,IntPtr message,IntPtr data);
  [StructLayout(LayoutKind.Sequential)]struct MouseData {public int X,Y;public uint Data,Flags,Time;public UIntPtr Extra;}
  [StructLayout(LayoutKind.Sequential)]struct KeyData {public uint Key,Scan,Flags,Time;public UIntPtr Extra;}
  [DllImport("user32.dll",SetLastError=true)]static extern IntPtr SetWindowsHookExW(int id,Hook proc,IntPtr module,uint thread);
  [DllImport("user32.dll")]static extern bool UnhookWindowsHookEx(IntPtr hook);
  [DllImport("user32.dll")]static extern IntPtr CallNextHookEx(IntPtr hook,int code,IntPtr message,IntPtr data);
  [DllImport("kernel32.dll",CharSet=CharSet.Unicode)]static extern IntPtr GetModuleHandle(string name);
  [DllImport("user32.dll")]static extern short GetAsyncKeyState(int key);
  readonly MacroPage owner;readonly Form form;readonly Hook mouseProc,keyProc;IntPtr mouseHook,keyHook;bool disposed;
  internal MacroInputCapture(MacroPage page){owner=page;form=page.FindForm();mouseProc=Mouse;keyProc=Keyboard;try{mouseHook=SetWindowsHookExW(14,mouseProc,GetModuleHandle(null),0);if(mouseHook==IntPtr.Zero)throw new Win32Exception(Marshal.GetLastWin32Error());keyHook=SetWindowsHookExW(13,keyProc,GetModuleHandle(null),0);if(keyHook==IntPtr.Zero)throw new Win32Exception(Marshal.GetLastWin32Error());}catch{Dispose();throw;}}
  void Post(Action action){if(disposed||owner.IsDisposed||!owner.IsHandleCreated)return;try{owner.BeginInvoke((Action)delegate{if(!disposed&&owner.IsRecording)action();});}catch(InvalidOperationException){}}
  IntPtr Mouse(int code,IntPtr message,IntPtr data){if(code>=0&&!disposed&&message.ToInt32()!=0x200){/* Moves are never recorded. */var input=(MouseData)Marshal.PtrToStructure(data,typeof(MouseData));if((input.Flags&1)==0&&(form==null||!form.Visible||!form.RectangleToScreen(form.ClientRectangle).Contains(input.X,input.Y))){int msg=message.ToInt32();string button=msg==0x201||msg==0x202?"Left click":msg==0x204||msg==0x205?"Right click":msg==0x207||msg==0x208?"Middle click":msg==0x20B||msg==0x20C?((input.Data>>16)==1?"Mouse 4":"Mouse 5"):null;bool up=msg==0x202||msg==0x205||msg==0x208||msg==0x20C;if(button!=null)Post(()=>owner.CaptureMouse(button,up));else if(msg==0x20A){int delta=(short)(input.Data>>16);Post(()=>owner.CaptureWheel(delta));}}}return CallNextHookEx(IntPtr.Zero,code,message,data);}
  IntPtr Keyboard(int code,IntPtr message,IntPtr data){if(code>=0&&!disposed&&Form.ActiveForm!=form){var input=(KeyData)Marshal.PtrToStructure(data,typeof(KeyData));if((input.Flags&16)==0){int key=(int)input.Key;bool up=(input.Flags&128)!=0;Keys mods=Keys.None;foreach(int vk in new[]{16,17,18}){bool down=(GetAsyncKeyState(vk)&0x8000)!=0;if(MacroRecordingOptions.NormalizeKey(key)==vk)down=!up;if(down)mods|=vk==16?Keys.Shift:vk==17?Keys.Control:Keys.Alt;}Post(()=>owner.HandleRecordingKey(key,up,mods));}}return CallNextHookEx(IntPtr.Zero,code,message,data);}
  public void Dispose(){if(disposed)return;disposed=true;if(mouseHook!=IntPtr.Zero){UnhookWindowsHookEx(mouseHook);mouseHook=IntPtr.Zero;}if(keyHook!=IntPtr.Zero){UnhookWindowsHookEx(keyHook);keyHook=IntPtr.Zero;}}
 }
 public class MacroRecordButton:Button {
  public bool Dropdown;bool hover,pressed;
  public MacroRecordButton(){FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;Cursor=Cursors.Hand;Font=Theme.Font(9,FontStyle.Bold);SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer,true);}
  protected override void OnMouseEnter(EventArgs e){hover=true;Invalidate();base.OnMouseEnter(e);}protected override void OnMouseLeave(EventArgs e){hover=pressed=false;Invalidate();base.OnMouseLeave(e);}protected override void OnMouseDown(MouseEventArgs e){pressed=true;Invalidate();base.OnMouseDown(e);}protected override void OnMouseUp(MouseEventArgs e){pressed=false;Invalidate();base.OnMouseUp(e);}
  protected override void OnPaint(PaintEventArgs e){var g=e.Graphics;g.Clear(Parent==null?Theme.Panel:Parent.BackColor);Color fill=!Enabled?Theme.Panel:pressed?Color.FromArgb(45,25,65):hover?Color.FromArgb(68,43,92):Color.FromArgb(47,39,57);g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;using(var path=Theme.Round(new RectangleF(Dropdown?-86:0,1,113,Height-3),4)){using(var b=new SolidBrush(fill))g.FillPath(b,path);using(var pen=new Pen(Focused?Theme.Green:Color.FromArgb(86,65,108)))g.DrawPath(pen,path);}if(Dropdown){using(var pen=new Pen(Theme.Muted))g.DrawLine(pen,0,5,0,Height-6);using(var b=new SolidBrush(Enabled?Theme.Text:Theme.Muted))g.FillPolygon(b,new[]{new Point(Width/2-4,Height/2-2),new Point(Width/2+4,Height/2-2),new Point(Width/2,Height/2+2)});}else{bool active=Text=="Stop";using(var b=new SolidBrush(active?Theme.Green:Color.FromArgb(235,80,100))){if(active)g.FillRectangle(b,10,Height/2-4,8,8);else g.FillEllipse(b,10,Height/2-4,8,8);}TextRenderer.DrawText(g,Text,Font,new Rectangle(23,0,Width-25,Height),Enabled?Theme.Text:Theme.Muted,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);}}
 }
}
