using System;
using System.Drawing;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;
namespace MacroDeck {
 internal static class ActionNotification {
  [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)] internal struct Data {
   public uint Size;public IntPtr Window;public uint Id,Flags,Callback;public IntPtr Icon;
   [MarshalAs(UnmanagedType.ByValTStr,SizeConst=128)]public string Tip;
   public uint State,StateMask;
   [MarshalAs(UnmanagedType.ByValTStr,SizeConst=256)]public string Info;
   public uint Timeout;
   [MarshalAs(UnmanagedType.ByValTStr,SizeConst=64)]public string Title;
   public uint InfoFlags;public Guid Guid;public IntPtr BalloonIcon;
  }
  [DllImport("shell32.dll",CharSet=CharSet.Unicode)]static extern bool Shell_NotifyIcon(uint message,ref Data data);
  [DllImport("user32.dll")]static extern bool DestroyIcon(IntPtr icon);
  [DllImport("shell32.dll")]static extern int SHQueryUserNotificationState(out int state);
  // 5 = accepts notifications, 2/3 = full-screen app or game, 4 = presentation mode, 6 = quiet time, 1 = locked. 0 = unknown.
  internal static int State(){try{int s;return SHQueryUserNotificationState(out s)==0?s:0;}catch(Exception){return 0;}}
  // Framework 4 NotifyIcon exposes no custom balloon icon API. Reuse its existing
  // shell registration; never create a second tray icon or change the tray image.
  internal static bool TryIdentity(NotifyIcon tray,out IntPtr window,out uint id){
   window=IntPtr.Zero;id=0;var flags=BindingFlags.Instance|BindingFlags.NonPublic;
   var windowField=typeof(NotifyIcon).GetField("window",flags);var idField=typeof(NotifyIcon).GetField("id",flags);
   if(windowField==null||idField==null)return false;
   var native=windowField.GetValue(tray) as NativeWindow;if(native==null||native.Handle==IntPtr.Zero)return false;
   window=native.Handle;id=Convert.ToUInt32(idField.GetValue(tray));return true;
  }
  internal static Bitmap ImageFor(string encoded,Icon fallback){
   using(var custom=KeyIcons.Decode(encoded))using(var app=custom==null?(fallback??SystemIcons.Application).ToBitmap():null){
    var source=custom??app;var size=SystemInformation.IconSize;var result=new Bitmap(size.Width,size.Height);
    using(var g=Graphics.FromImage(result)){g.Clear(Color.Transparent);g.InterpolationMode=System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;float scale=Math.Min((float)size.Width/source.Width,(float)size.Height/source.Height);float w=source.Width*scale,h=source.Height*scale;g.DrawImage(source,(size.Width-w)/2,(size.Height-h)/2,w,h);}return result;
   }
  }
  static IntPtr lastIcon;
  static Data Blank(IntPtr window,uint id){return new Data{Size=(uint)Marshal.SizeOf(typeof(Data)),Window=window,Id=id,Flags=0x10,Info="",Title=""};}
  public static void Show(NotifyIcon tray,string text,string encoded,Icon fallback){
   try{
    IntPtr window;uint id;
    if(TryIdentity(tray,out window,out id)){
     // Windows shows one balloon per tray icon at a time and queues the rest, so a toast sent while an
     // earlier one is still up would appear late or not at all. Remove the earlier one first.
     var clear=Blank(window,id);Shell_NotifyIcon(1,ref clear);
     IntPtr handle;using(var image=ImageFor(encoded,fallback))handle=image.GetHicon();
     // Keep the icon alive until the next toast: the shell may still read it after this call returns.
     IntPtr previous=lastIcon;lastIcon=handle;if(previous!=IntPtr.Zero)DestroyIcon(previous);
     var data=new Data{Size=(uint)Marshal.SizeOf(typeof(Data)),Window=window,Id=id,Flags=0x10,Info=text,Title="MacroDeck",Timeout=3000,InfoFlags=0x24,BalloonIcon=handle};
     if(Shell_NotifyIcon(1,ref data))return;
    }
   }catch(Exception){/* Custom-icon path failed: use the plain balloon below. */}
   // Also the graceful fallback if a future Framework changes NotifyIcon's private registration fields.
   tray.ShowBalloonTip(3000,"MacroDeck",text,ToolTipIcon.None);
  }
 }
}
