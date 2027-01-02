using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
namespace MacroDeck {
 // Switching device pages and key painting. Called from UiTests.Run.
 public static class DrawTests {
  [DllImport("user32.dll")]static extern int GetWindowLong(IntPtr handle,int index);
  static void Check(bool ok,string message){if(!ok)throw new Exception(message);}
  static bool Shown(Control control){return (GetWindowLong(control.Handle,-16)&0x10000000)!=0;}

  public static void Run(){CheckSwitching();CheckKeyLimit();CheckRemovedPage();CheckCaptionFont();}

  static List<KeyTile> Tiles(Control form){return SwitchBench.Descendants(form).OfType<KeyTile>().ToList();}
  static void CheckPage(Control form,PadLayout layout){
   var body=SwitchBench.Descendants(form).OfType<PadSurface>().Single();var tiles=Tiles(form);
   Check(tiles.Count==layout.Keys.Count,"Wrong key count for "+layout.Name+": "+tiles.Count);
   Check(tiles.Select(t=>t.KeyName).OrderBy(n=>n).SequenceEqual(layout.Keys.Select(k=>k.Name).OrderBy(n=>n)),"Keys of another layout on "+layout.Name);
   Check(tiles.All(t=>t.Parent==body&&t.AccessibleName==t.KeyName&&body.ClientRectangle.Contains(t.Bounds)),"Key outside the pad surface on "+layout.Name);
  }
  // The pad as the form paints it.
  static int[] PadPicture(Form form){
   var pad=SwitchBench.Descendants(form).OfType<PadView>().Single();var origin=form.PointToClient(pad.PointToScreen(Point.Empty));
   using(var shot=new Bitmap(form.Width,form.Height)){
    form.DrawToBitmap(shot,new Rectangle(0,0,shot.Width,shot.Height));
    var pixels=new List<int>();for(int y=0;y<pad.Height;y++)for(int x=0;x<pad.Width;x++)pixels.Add(shot.GetPixel(origin.X+x,origin.Y+y).ToArgb());return pixels.ToArray();
   }
  }

  static void CheckSwitching(){
   string previous=Store.Folder,temp=Path.Combine(previous,"draw-test-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(temp);
   try{
    Store.Folder=temp;var settings=SwitchBench.TwoLayouts();var a=settings.Layouts[0];var b=settings.Layouts[1];int[] switched;
    int created=KeyTile.Instances;
    using(var form=new MainForm(settings,false)){
     form.Show();SwitchBench.Pump(300);var tabs=SwitchBench.DeviceTabs(form);var pad=SwitchBench.Descendants(form).OfType<PadView>().Single();CheckPage(form,a);
     var first=Tiles(form);var firstSurface=SwitchBench.Descendants(form).OfType<PadSurface>().Single();
     first[0].Focus();
     // The new page goes onto the pad while the pad is frozen, and the pad is composited: old and new keys never mix.
     Check((GetWindowLong(pad.Handle,-20)&0x02000000)!=0,"Pad is not composited");
     int added=0;bool frozen=true;ControlEventHandler watch=delegate{added++;frozen&=!Shown(pad);};pad.ControlAdded+=watch;
     tabs[1].PerformClick();pad.ControlAdded-=watch;
     Check(added==1&&frozen,"Pad was not frozen while the page was swapped, pages added: "+added);
     SwitchBench.Pump(200);CheckPage(form,b);var larger=Tiles(form);
     // The keys of the page that is not shown wait off the surface, windows and all.
     var surface=SwitchBench.Descendants(form).OfType<PadSurface>().Single();
     Check(first.All(t=>!t.IsDisposed&&t.IsHandleCreated&&t.Parent!=surface&&!larger.Contains(t)),"Keys of the first page were not set aside");
     Check(!first[0].Focused,"A key that was set aside kept the focus");
     tabs[0].PerformClick();SwitchBench.Pump(200);CheckPage(form,a);Check(Tiles(form).SequenceEqual(first),"Keys were not reused on the way back");
     Check(larger.All(t=>!t.IsDisposed&&t.Parent!=firstSurface),"Keys of the second page were not set aside");
     Check(KeyTile.Instances-created==a.Keys.Count+b.Keys.Count,"Switching created extra keys: "+(KeyTile.Instances-created));
     // A -> B -> A -> B again: no new key, and no key window is created or destroyed.
     var both=first.Concat(larger).ToList();var handles=both.Select(t=>t.Handle).ToArray();int destroyed=0;EventHandler count=delegate{destroyed++;};foreach(var tile in both)tile.HandleDestroyed+=count;
     tabs[1].PerformClick();SwitchBench.Pump(200);CheckPage(form,b);Check(Tiles(form).SequenceEqual(larger),"Keys of the second page did not come back");
     tabs[0].PerformClick();SwitchBench.Pump(200);CheckPage(form,a);Check(Tiles(form).SequenceEqual(first),"Keys of the first page did not come back");
     Check(KeyTile.Instances-created==a.Keys.Count+b.Keys.Count,"A later switch created keys");
     Check(destroyed==0&&both.Select(t=>t.Handle).SequenceEqual(handles),"A later switch created or destroyed key windows");
     foreach(var tile in both)tile.HandleDestroyed-=count;
     int paints=KeyTile.Paints;tabs[1].PerformClick();SwitchBench.Pump(300);CheckPage(form,b);Check(Shown(pad),"Pad stayed frozen after a switch");
     Check(KeyTile.Paints>paints,"Keys were not repainted after a switch");
     // Idle: once the tab animation has ended, neither keys nor tabs are painted again.
     SwitchBench.Pump(300);paints=KeyTile.Paints;int tabPaints=TabButton.Paints;SwitchBench.Pump(1100);
     Check(KeyTile.Paints==paints,"Pad repaints while idle: "+(KeyTile.Paints-paints));
     Check(TabButton.Paints==tabPaints,"Tabs repaint while idle: "+(TabButton.Paints-tabPaints));
     switched=PadPicture(form);
     // A draft page hides the pad; painting must not be switched back on for a hidden window.
     SwitchBench.Descendants(form).OfType<Button>().Single(c=>c.AccessibleName=="Add device page").PerformClick();SwitchBench.Pump(100);
     Check(!pad.Visible&&!Shown(pad)&&Tiles(form).Count==0,"Pad still there on an empty device page");
     SwitchBench.DeviceTabs(form)[1].PerformClick();SwitchBench.Pump(200);Check(pad.Visible&&Shown(pad),"Pad did not come back");CheckPage(form,b);
     Check(PadPicture(form).SequenceEqual(switched),"Pad differs after an empty device page");
     form.Close();
    }
    settings=SwitchBench.TwoLayouts();settings.ActiveProfile=1;
    using(var form=new MainForm(settings,false)){form.Show();SwitchBench.Pump(300);Check(PadPicture(form).SequenceEqual(switched),"Switched pad differs from a freshly built one");form.Close();}
   }finally{Store.Folder=previous;Directory.Delete(temp,true);}
  }

  // Keys set aside for other layouts are capped, and disposed with the pad.
  static void CheckKeyLimit(){
   var layouts=Enumerable.Range(0,5).Select(i=>SwitchBench.TwoLayouts().Layouts[1]).ToList();var all=new List<KeyTile>();
   using(var form=new Form{ClientSize=new Size(900,500),ShowInTaskbar=false}){
    var pad=new PadView{Dock=DockStyle.Fill};form.Controls.Add(pad);form.Show();
    foreach(var layout in layouts){pad.SetLayout(layout,null);CheckPage(form,layout);all.AddRange(Tiles(form));}
    Check(pad.SpareKeys==3*SwitchBench.BigKeys,"Keys set aside over the limit: "+pad.SpareKeys);
    Check(all.Take(SwitchBench.BigKeys).All(t=>t.IsDisposed)&&all.Skip(SwitchBench.BigKeys).All(t=>!t.IsDisposed),"The wrong keys were dropped");
    // A layout that was recorded again keeps its id and its surface; the surplus keys go.
    var shorter=new PadLayout{Id=layouts[4].Id,Name="Shorter",Rows=layouts[4].Rows.Take(3).ToList()};var surface=SwitchBench.Descendants(form).OfType<PadSurface>().Single();
    pad.SetLayout(shorter,null);CheckPage(form,shorter);Check(SwitchBench.Descendants(form).OfType<PadSurface>().Single()==surface,"A changed layout got a new surface");
    pad.SetLayout(null,null);Check(Tiles(form).Count==0&&pad.SpareKeys<=256,"Empty pad still holds keys");
    form.Close();
   }
   Check(all.All(t=>t.IsDisposed),"Keys set aside outlived the pad");
  }

  // The page of a removed layout is freed before the cap counts it, so no page that still exists is dropped for it.
  static void CheckRemovedPage(){
   var layouts=Enumerable.Range(0,5).Select(i=>SwitchBench.TwoLayouts().Layouts[1]).ToList();var pages=new List<List<KeyTile>>();
   using(var form=new Form{ClientSize=new Size(900,500),ShowInTaskbar=false}){
    var pad=new PadView{Dock=DockStyle.Fill};form.Controls.Add(pad);form.Show();
    foreach(var layout in layouts.Take(4)){pad.SetLayout(layout,null);pages.Add(Tiles(form));}
    pad.Gone=id=>id==layouts[3].Id;
    pad.SetLayout(layouts[4],null);CheckPage(form,layouts[4]);
    Check(pages[3].All(t=>t.IsDisposed),"The page of a removed layout was kept");
    Check(pages.Take(3).All(p=>p.All(t=>!t.IsDisposed))&&pad.SpareKeys==3*SwitchBench.BigKeys,"A page that still exists was dropped: "+pad.SpareKeys);
    form.Close();
   }
  }

  // The caption painting as it was before the font was cached, used as the reference.
  sealed class UncachedTile:Button {
   public string KeyName;
   public UncachedTile(){FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;SetStyle(ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.AllPaintingInWmPaint,true);}
   protected override void OnPaint(PaintEventArgs e){
    var g=e.Graphics;g.Clear(Color.FromArgb(17,17,17));g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
    Theme.RoundedBox(g,new RectangleF(0,0,Width-1,Height-1),4,Color.FromArgb(17,17,17),Color.FromArgb(170,170,170),1f);
    string caption=KeyName;if(!caption.Contains("\n"))caption+="\n\u00a0";
    var bounds=new Rectangle(3,3,Math.Max(1,Width-6),Math.Max(1,Height-6));
    float points=Math.Min(11.5f,Math.Min(Width,Height)*.19f)*Theme.UiScale;
    var flags=TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPadding|TextFormatFlags.NoPrefix;
    Font font=null;try{for(;;){if(font!=null)font.Dispose();font=new Font("Segoe UI",Math.Max(1,points),FontStyle.Regular);var measured=TextRenderer.MeasureText(g,caption,font,new Size(10000,10000),TextFormatFlags.NoPadding|TextFormatFlags.NoPrefix);if((measured.Width<=bounds.Width&&measured.Height<=bounds.Height)||points<=1)break;points-=.25f;}TextRenderer.DrawText(g,caption,font,bounds,Theme.Text,flags);}finally{if(font!=null)font.Dispose();}
   }
  }
  static int[] Pixels(Control control){
   using(var bitmap=new Bitmap(control.Width,control.Height)){
    control.DrawToBitmap(bitmap,new Rectangle(0,0,bitmap.Width,bitmap.Height));
    var pixels=new List<int>();for(int y=0;y<bitmap.Height;y++)for(int x=0;x<bitmap.Width;x++)pixels.Add(bitmap.GetPixel(x,y).ToArgb());return pixels.ToArray();
   }
  }
  // One tile goes through every change, so a stale cached font would show.
  static void CheckCaptionFont(){
   float scale=Theme.UiScale;
   try{
    using(var tile=new KeyTile(0))using(var reference=new UncachedTile()){
     foreach(float uiScale in new[]{1f,1.5f})foreach(string caption in new[]{"A","Volume Down long caption","7\nHome"})foreach(var size in new[]{new Size(40,40),new Size(64,64),new Size(134,62)}){
      Theme.UiScale=uiScale;tile.KeyName=reference.KeyName=caption;tile.Size=reference.Size=size;
      var once=Pixels(tile);var twice=Pixels(tile);
      Check(once.SequenceEqual(twice),"Repainted key differs: "+caption+" "+size);
      Check(once.SequenceEqual(Pixels(reference)),"Cached caption font differs from the fitted one: "+caption+" "+size+" scale "+uiScale);
     }
    }
   }finally{Theme.UiScale=scale;}
  }
 }
}
