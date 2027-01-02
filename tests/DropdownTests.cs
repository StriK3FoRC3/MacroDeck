using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
namespace MacroDeck {
 // Drop-down lists and native scrollbars must be dark and look alike. Called from UiTests.Run.
 public static class DropdownTests {
  [StructLayout(LayoutKind.Sequential)]struct Rect{public int Left,Top,Right,Bottom;}
  [DllImport("user32.dll")]static extern bool GetWindowRect(IntPtr window,out Rect rect);
  [DllImport("user32.dll")]static extern bool GetClientRect(IntPtr window,out Rect rect);
  [DllImport("user32.dll")]static extern bool PrintWindow(IntPtr window,IntPtr dc,int flags);
  [DllImport("user32.dll")]static extern IntPtr SendMessage(IntPtr window,int message,IntPtr w,IntPtr l);
  static void Check(bool ok,string message){if(!ok)throw new Exception(message);}
  static int Ask(IntPtr window,int message){return (int)SendMessage(window,message,IntPtr.Zero,IntPtr.Zero);}

  // PW_RENDERFULLCONTENT; the screen is the fallback when that gives a blank picture.
  static Bitmap Capture(IntPtr window){
   Rect r;GetWindowRect(window,out r);var shot=new Bitmap(r.Right-r.Left,r.Bottom-r.Top,PixelFormat.Format32bppArgb);
   using(var g=Graphics.FromImage(shot)){var dc=g.GetHdc();try{PrintWindow(window,dc,2);}finally{g.ReleaseHdc(dc);}}
   if(Blank(shot))using(var g=Graphics.FromImage(shot))g.CopyFromScreen(r.Left,r.Top,0,0,shot.Size);
   Check(!Blank(shot),"Window capture is blank");return shot;
  }
  // What the desktop shows around a window, with a margin, for looking at. Nothing is saved without a screen to copy.
  static void SaveScreen(IntPtr window,string name){
   Rect r;GetWindowRect(window,out r);
   using(var shot=new Bitmap(r.Right-r.Left+16,r.Bottom-r.Top+16,PixelFormat.Format32bppArgb)){
    try{using(var g=Graphics.FromImage(shot))g.CopyFromScreen(r.Left-8,r.Top-8,0,0,shot.Size);}catch(Exception){return;}
    if(!Blank(shot))shot.Save(Path.Combine(Store.Folder,name));
   }
  }
  // The one-pixel frame of an open list has the colour of the closed box. The dark theme alone would make it
  // light grey, and Windows blue while the mouse is over the list.
  static void CheckFrame(IntPtr list,int row,string name){
   CheckFrameColour(list,name+": frame");
   Rect r;GetWindowRect(list,out r);var old=Cursor.Position;
   try{
    Cursor.Position=new Point((r.Left+r.Right)/2,(r.Top+r.Bottom)/2);SwitchBench.Pump(350);
    // The row under the mouse becomes the current one: that shows the list has really seen the mouse.
    Check(Ask(list,0x188)==Ask(list,0x18E)+((r.Bottom-r.Top)/2-1)/row,name+": the mouse did not reach the list (locked or hidden desktop?)");
    CheckFrameColour(list,name+": frame under the mouse");
    SaveScreen(list,name.Replace(".png","-hover.png"));
   }finally{Cursor.Position=old;SwitchBench.Pump(150);}
   CheckFrameColour(list,name+": frame after the mouse has left");
  }
  static void CheckFrameColour(IntPtr list,string what){
   using(var shot=Capture(list)){
    int w=shot.Width,h=shot.Height,frame=DarkCombo.Border.ToArgb();
    for(int x=0;x<w;x++)foreach(int y in new[]{0,h-1})Check(shot.GetPixel(x,y).ToArgb()==frame,what+" is "+shot.GetPixel(x,y)+" at "+x+","+y);
    for(int y=0;y<h;y++)foreach(int x in new[]{0,w-1})Check(shot.GetPixel(x,y).ToArgb()==frame,what+" is "+shot.GetPixel(x,y)+" at "+x+","+y);
   }
  }
  static bool Blank(Bitmap shot){int first=shot.GetPixel(0,0).ToArgb();for(int y=0;y<shot.Height;y+=2)for(int x=0;x<shot.Width;x+=2)if(shot.GetPixel(x,y).ToArgb()!=first)return false;return true;}
  static double Brightness(Bitmap shot,Rectangle area){
   double sum=0;for(int y=area.Top;y<area.Bottom;y++)for(int x=area.Left;x<area.Right;x++){var c=shot.GetPixel(x,y);sum+=(c.R+c.G+c.B)/3.0;}
   return sum/(area.Width*area.Height);
  }

  public static void Run(){
   using(var form=new Form{Text="Drop-down test",BackColor=Theme.Bg,ForeColor=Theme.Text,ClientSize=new Size(620,480),StartPosition=FormStartPosition.Manual,Location=new Point(40,40),TopMost=true}){
    var normal=Theme.Combo(20,20,260);var compact=Theme.Combo(320,20,230);compact.Font=Theme.Font(9);compact.ItemHeight=20;
    foreach(var combo in new[]{normal,compact}){for(int i=1;i<=30;i++)combo.Items.Add(i==5?"A long entry that does not fit into the drop-down list at all":"Entry "+i);combo.SelectedIndex=2;form.Controls.Add(combo);}
    form.Show();form.Activate();SwitchBench.Pump(200);
    Check(compact.Height>=26&&compact.Height<=27,"Compact closed field changed height: "+compact.Height);
    int height=CheckList(normal,10,"dropdown-preview.png");
    int compactHeight=CheckList(compact,10,"dropdown-preview-compact.png");
    Check(height==compactHeight&&height>=26,"Row heights differ: "+height+" and "+compactHeight);
    // Short lists have no empty space; four rows is the case that collides with WinForms' default height.
    foreach(int count in new[]{1,4,9}){compact.Items.Clear();for(int i=1;i<=count;i++)compact.Items.Add("Entry "+i);compact.SelectedIndex=0;CheckList(compact,count,null);}
    form.Close();
   }
   CheckScrollBars();
  }

  static int CheckList(ComboBox combo,int rows,string preview){
   combo.DroppedDown=true;SwitchBench.Pump(350);
   try{
    var list=((DarkCombo)combo).ListHandle;Check(list!=IntPtr.Zero,"No list window");
    int row=Ask(list,0x1A1);Rect client,window;GetClientRect(list,out client);GetWindowRect(list,out window);
    // Some extra pixels are allowed only for the four-row case (see DarkCombo.OnDropDown).
    Check(client.Bottom/row==rows&&client.Bottom%row<=1,"Visible rows: "+client.Bottom+" px of "+row+" px rows, expected "+rows);
    Check(window.Right-window.Left>=combo.Width,"List narrower than its box");
    if(preview==null)return row;
    using(var shot=Capture(list)){
     shot.Save(Path.Combine(Store.Folder,preview));
     int bar=SystemInformation.VerticalScrollBarWidth;
     double scroll=Brightness(shot,new Rectangle(shot.Width-1-bar,1,bar,shot.Height-2)),area=Brightness(shot,new Rectangle(1,1,shot.Width-2-bar,shot.Height-2));
     Check(scroll<90,preview+": light scrollbar, brightness "+scroll);
     Check(area<90,preview+": light rows, brightness "+area);
     int selected=Ask(list,0x188)-Ask(list,0x18E);var tint=shot.GetPixel(shot.Width-bar-4,1+selected*row+2);
     Check(tint.ToArgb()==Theme.Blend(Theme.Green,Theme.Tile,.22f).ToArgb(),preview+": selected row colour "+tint);
    }
    CheckFrame(list,row,preview);
    return row;
   }finally{combo.DroppedDown=false;Application.DoEvents();}
  }

  static void CheckScrollBars(){
   using(var form=new Form{Text="Scrollbar test",BackColor=Theme.Bg,ForeColor=Theme.Text,ClientSize=new Size(620,300),StartPosition=FormStartPosition.Manual,Location=new Point(40,40),TopMost=true}){
    var box=Theme.TextBox(20,20,254);Theme.DarkScrollBars(box);box.Multiline=true;box.Height=118;box.ScrollBars=ScrollBars.Vertical;box.Text=string.Join("\r\n",Enumerable.Range(1,40).Select(i=>"Line "+i).ToArray());
    var options=new RecordingOptionsView(new MacroRecordingOptions(),o=>{}){Location=new Point(320,20),Height=200};
    form.Controls.Add(box);form.Controls.Add(options);form.Show();form.Activate();SwitchBench.Pump(300);
    CheckBar(box,1,"textbox-scroll-preview.png");
    Check(options.VerticalScroll.Visible,"Recording options do not scroll");
    CheckBar(options,0,"recording-options-preview.png");
    form.Close();
   }
  }
  static void CheckBar(Control control,int border,string preview){
   using(var shot=Capture(control.Handle)){
    shot.Save(Path.Combine(Store.Folder,preview));
    int bar=SystemInformation.VerticalScrollBarWidth;
    // Stop above the corner where a horizontal scrollbar may sit.
    double scroll=Brightness(shot,new Rectangle(shot.Width-border-bar,border,bar,shot.Height-2*border-bar));
    Check(scroll<90,preview+": light scrollbar, brightness "+scroll);
   }
  }
 }
}
