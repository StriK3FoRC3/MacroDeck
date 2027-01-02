using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
namespace MacroDeck {
 public static class Theme {
  public static Color Bg=Color.FromArgb(32,32,34),Panel=Color.FromArgb(23,23,25),Tile=Color.FromArgb(43,43,46),Line=Color.FromArgb(49,51,64),Text=Color.FromArgb(237,235,246),Muted=Color.FromArgb(153,147,169),Green=Color.FromArgb(128,0,255),Danger=Color.FromArgb(220,65,84);
  public static float UiScale=1,HoverScale=1;public static bool HoverEnabled=true;
  public static Font Font(float n,FontStyle s=FontStyle.Regular){return new Font("Segoe UI",n*UiScale,s);}
  public static GraphicsPath Round(RectangleF r,float radius){var p=new GraphicsPath();if(r.Width<=0||r.Height<=0)return p;float d=Math.Min(radius*2,Math.Min(r.Width,r.Height));if(d<=0){p.AddRectangle(r);return p;}p.AddArc(r.X,r.Y,d,d,180,90);p.AddArc(r.Right-d,r.Y,d,d,270,90);p.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);p.AddArc(r.X,r.Bottom-d,d,d,90,90);p.CloseFigure();return p;}
  // Filled nested paths keep the entire two-pixel border inside its bounds.
  public static void RoundedBox(Graphics g,RectangleF bounds,float radius,Color fill,Color border,float thickness=2f){
   var state=g.Save();try{g.SmoothingMode=SmoothingMode.AntiAlias;
    using(var outer=Round(bounds,radius))using(var brush=new SolidBrush(border))g.FillPath(brush,outer);
    bounds.Inflate(-thickness,-thickness);if(bounds.Width>0&&bounds.Height>0)using(var inner=Round(bounds,Math.Max(0,radius-thickness)))using(var brush=new SolidBrush(fill))g.FillPath(brush,inner);
   }finally{g.Restore(state);}
  }
  public static void DrawOutline(Graphics g,Pen pen,GraphicsPath path){var previous=g.SmoothingMode;g.SmoothingMode=SmoothingMode.AntiAlias;using(var outline=(Pen)pen.Clone()){outline.Width=2f;g.DrawPath(outline,path);}g.SmoothingMode=previous;}  public static Label Label(string text,int x,int y,int w,int h,float size,Color color){return new Label{Text=text,Location=new Point(x,y),Size=new Size(w,h),Font=Font(size),ForeColor=color,BackColor=Color.Transparent};}
  public static Button Button(string text,int x,int y,int w,bool accent){return new RoundButton{Text=text,Location=new Point(x,y),Size=new Size(w,38),Accent=accent,Font=Font(9,FontStyle.Bold),Cursor=Cursors.Hand};}
  public static Button DeleteButton(string text,int x,int y,int w){return new RoundButton{Text=text,Location=new Point(x,y),Size=new Size(w,38),Danger=true,Font=Font(9),Cursor=Cursors.Hand};}
  public static TextBox TextBox(int x,int y,int w){return new TextBox{Location=new Point(x,y),Size=new Size(w,29),Font=Font(11),BackColor=Tile,ForeColor=Text,BorderStyle=BorderStyle.FixedSingle};}
  // ItemHeight sizes the closed field only; DarkCombo gives every drop-down list the same look.
  public static ComboBox Combo(int x,int y,int w){return new DarkCombo{Location=new Point(x,y),Size=new Size(w,30),Font=Font(10),BackColor=Tile,ForeColor=Text,FlatStyle=FlatStyle.Flat,DropDownStyle=ComboBoxStyle.DropDownList,DrawMode=DrawMode.OwnerDrawFixed,ItemHeight=26,IntegralHeight=false,MaxDropDownItems=DarkCombo.VisibleRows};}
  public static Color Blend(Color top,Color bottom,float amount){return Color.FromArgb((int)(bottom.R+(top.R-bottom.R)*amount),(int)(bottom.G+(top.G-bottom.G)*amount),(int)(bottom.B+(top.B-bottom.B)*amount));}
  // Native scrollbars stay light unless their window uses the dark Explorer theme. Older Windows ignores the name.
  [DllImport("uxtheme.dll",CharSet=CharSet.Unicode)]static extern int SetWindowTheme(IntPtr window,string application,string classes);
  public static void DarkScrollBars(Control c){c.HandleCreated+=delegate{DarkScrollBars(c.Handle);};if(c.IsHandleCreated)DarkScrollBars(c.Handle);}
  internal static void DarkScrollBars(IntPtr window){SetWindowTheme(window,"DarkMode_Explorer",null);}
 }
 public class DarkCombo:ComboBox {
 public const int VisibleRows=10;
 // One frame colour for the closed box and for its open list.
 internal static readonly Color Border=Color.FromArgb(75,75,75);
 Font rowFont;float rowFontScale;
 public DarkCombo(){SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer,true);}
 // Popup rows have one font and height, also under a compact closed field.
 Font RowFont{get{if(rowFont==null||rowFontScale!=Theme.UiScale){if(rowFont!=null)rowFont.Dispose();rowFontScale=Theme.UiScale;rowFont=Theme.Font(10);}return rowFont;}}
 int RowHeight{get{return Math.Max(26,RowFont.Height);}}

 [StructLayout(LayoutKind.Sequential)]struct Bounds4{public int Left,Top,Right,Bottom;}
 [StructLayout(LayoutKind.Sequential)]struct ComboInfo{public int Size;public Bounds4 Item,Button;public int ButtonState;public IntPtr Combo,Edit,List;}
 [DllImport("user32.dll")]static extern bool GetComboBoxInfo(IntPtr combo,ref ComboInfo info);
 // The native popup window (ComboLBox).
 internal IntPtr ListHandle{get{var info=new ComboInfo{Size=Marshal.SizeOf(typeof(ComboInfo))};return GetComboBoxInfo(Handle,ref info)?info.List:IntPtr.Zero;}}

 protected override void OnHandleCreated(EventArgs e){
  base.OnHandleCreated(e);
  var rows=Message.Create(Handle,0x153,IntPtr.Zero,new IntPtr(RowHeight));WndProc(ref rows);
  IntPtr list=ListHandle;
  if(list!=IntPtr.Zero){Theme.DarkScrollBars(list);if(frame!=null)frame.ReleaseHandle();frame=new ListFrame();frame.AssignHandle(list);}
 }
 protected override void OnHandleDestroyed(EventArgs e){if(frame!=null){frame.ReleaseHandle();frame=null;}base.OnHandleDestroyed(e);}

 // The dark Explorer theme, needed for the dark scrollbar, also draws the frame of the open list: light grey, and
 // Windows' own blue while the mouse is over the list. ListFrame paints that one-pixel frame again in Border.
 ListFrame frame;
 sealed class ListFrame:NativeWindow {
  [DllImport("user32.dll")]static extern IntPtr GetWindowDC(IntPtr window);
  [DllImport("user32.dll")]static extern int ReleaseDC(IntPtr window,IntPtr dc);
  [DllImport("user32.dll")]static extern bool GetWindowRect(IntPtr window,out Bounds4 bounds);
  protected override void WndProc(ref Message m){
   base.WndProc(ref m);
   if(m.Msg==0x85)Draw(); // WM_NCPAINT: the theme has just drawn its frame.
  }
  void Draw(){
   IntPtr window=Handle;Bounds4 bounds;
   if(window==IntPtr.Zero||!GetWindowRect(window,out bounds))return;
   IntPtr dc=GetWindowDC(window);if(dc==IntPtr.Zero)return;
   try{using(var g=Graphics.FromHdc(dc))using(var pen=new Pen(Border))g.DrawRectangle(pen,0,0,bounds.Right-bounds.Left-1,bounds.Bottom-bounds.Top-1);}
   finally{ReleaseDC(window,dc);}
  }
 }
 protected override void OnDropDown(EventArgs e){
  base.OnDropDown(e); // Handlers may refill the list first.
  int height=Math.Max(1,Math.Min(VisibleRows,Items.Count))*RowHeight+2;
  DropDownHeight=height==106?107:height; // 106 means "not set" to WinForms, which then sizes by ItemHeight.
 }
 protected override void Dispose(bool disposing){if(disposing&&rowFont!=null){rowFont.Dispose();rowFont=null;}base.Dispose(disposing);}
 // The native combo can draw its selection field outside WM_PAINT. Keep that
 // field under the same painter as the border; owner-draw only the popup rows.
 protected override void OnDrawItem(DrawItemEventArgs e){
  if((e.State&DrawItemState.ComboBoxEdit)!=0){Invalidate();return;}
  using(var b=new SolidBrush((e.State&DrawItemState.Selected)!=0?Theme.Blend(Theme.Green,Theme.Tile,.22f):Theme.Tile))e.Graphics.FillRectangle(b,e.Bounds);
  string text=e.Index>=0?Items[e.Index].ToString():Text;
  TextRenderer.DrawText(e.Graphics,text,RowFont,new Rectangle(e.Bounds.X+10,e.Bounds.Y,e.Bounds.Width-14,e.Bounds.Height),Theme.Text,TextFormatFlags.Left|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis);
  base.OnDrawItem(e);
 }
 // CB_SETITEMHEIGHT for the rows: WinForms sends it with ItemHeight, again after later changes.
 protected override void WndProc(ref Message m){int message=m.Msg;if(message==0x153&&m.WParam==IntPtr.Zero)m.LParam=new IntPtr(RowHeight);base.WndProc(ref m);if(message==0x14E||message==0x7||message==0x8||message==0x200||message==0x2A3||message==0x201||message==0x202||message==0x14F)Invalidate();}

 protected override void OnPaint(PaintEventArgs e){var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;g.Clear(Theme.Bg);Theme.RoundedBox(g,new RectangleF(0,0,Width-1,Height-1),3,Theme.Bg,Border);TextRenderer.DrawText(g,Text,Font,new Rectangle(10,0,Width-34,Height),Theme.Text,TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis);using(var b=new SolidBrush(Theme.Muted))g.FillPolygon(b,new[]{new Point(Width-20,Height/2-2),new Point(Width-10,Height/2-2),new Point(Width-15,Height/2+3)});}
 } public class RoundButton:Button {
  public bool Accent,Danger,SolidDanger,Tab,Quiet,Pill,Rail;public string IconName;public float RailFade=1;bool hover,down;
  public RoundButton(){SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer,true);FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;ForeColor=Theme.Text;BackColor=Theme.Tile;}
  protected override void OnMouseEnter(EventArgs e){hover=true;Invalidate();base.OnMouseEnter(e);}protected override void OnMouseLeave(EventArgs e){hover=false;down=false;Invalidate();base.OnMouseLeave(e);}
  protected override void OnMouseDown(MouseEventArgs e){down=true;Invalidate();base.OnMouseDown(e);}protected override void OnMouseUp(MouseEventArgs e){down=false;Invalidate();base.OnMouseUp(e);}
  protected override void OnPaint(PaintEventArgs e){using(var buttonFont=new Font(Font.FontFamily,Font.Size*1.15f,Font.Style,Font.Unit)){var g=e.Graphics;if(Quiet||Pill||Rail){g.Clear(Parent==null?Theme.Bg:Parent.BackColor);g.SmoothingMode=SmoothingMode.AntiAlias;
 Color chromeFill=Pill?(Accent?Theme.Green:Theme.Panel):hover?(Danger?Theme.Danger:Theme.Tile):(Parent==null?Theme.Bg:Parent.BackColor);
 using(var path=Theme.Round(new RectangleF(1,1,Width-3,Height-2),Pill?16:2)){using(var brush=new SolidBrush(chromeFill))g.FillPath(brush,path);if(Pill)using(var pen=new Pen(Accent?Theme.Green:Theme.Line))Theme.DrawOutline(g,pen,path);}
 Color ink=Enabled?Theme.Text:Theme.Muted;if(Rail)ink=Color.FromArgb((int)(Theme.Bg.R+(ink.R-Theme.Bg.R)*RailFade),(int)(Theme.Bg.G+(ink.G-Theme.Bg.G)*RailFade),(int)(Theme.Bg.B+(ink.B-Theme.Bg.B)*RailFade));bool iconOnly=Quiet&&IconName!=null;
 if(IconName!=null)UiIcons.Draw(g,IconName,new Rectangle(Rail?10:iconOnly?(Width-20)/2:12,(Height-20)/2,20,20),Enabled?(Accent?Theme.Green:hover?Theme.Text:Theme.Muted):Theme.Line);
 if(!iconOnly)TextRenderer.DrawText(g,Text,buttonFont,new Rectangle(IconName==null?4:40,0,Width-(IconName==null?8:44),Height),Pill&&Accent?Color.Black:ink,TextFormatFlags.VerticalCenter|(Rail?TextFormatFlags.Left:TextFormatFlags.HorizontalCenter)|TextFormatFlags.EndEllipsis);return;}g.Clear(Parent==null?Theme.Bg:Parent.BackColor);g.SmoothingMode=SmoothingMode.AntiAlias;Color fill=!Enabled?Theme.Panel:Danger&&(hover||SolidDanger)?Theme.Danger:Accent?(hover?Color.FromArgb(163,111,248):Theme.Green):hover?Color.FromArgb(48,47,62):Theme.Tile;if(down)fill=ControlPaint.Dark(fill,.12f);using(var p=Theme.Round(new RectangleF(1,1,Width-3,Height-3),4)){using(var b=new SolidBrush(fill))g.FillPath(b,p);using(var pen=new Pen(Focused?Theme.Green:Theme.Line))Theme.DrawOutline(g,pen,p);}TextRenderer.DrawText(g,Text,buttonFont,ClientRectangle,Enabled?Theme.Text:Theme.Muted,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis);}
 } }
 public class KeyTile:Button {
  public bool Unmappable;public int Index;public string KeyName;public Binding Binding;string renderedIcon;Bitmap keyIcon;
  public event Action<int> EditRequested;
  // The fitted caption font is kept until the caption, the tile size or the UI scale changes.
  Font captionFont;string fittedCaption;Size fittedSize;float fittedScale;
#if TESTS
  internal static int Instances,Paints;
#endif
  public KeyTile(int index){Index=index;Cursor=Cursors.Hand;FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;SetStyle(ControlStyles.StandardClick|ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.AllPaintingInWmPaint,true);
#if TESTS
   Instances++;
#endif
  }
  protected override void OnMouseEnter(EventArgs e){Invalidate();base.OnMouseEnter(e);}protected override void OnMouseLeave(EventArgs e){Invalidate();base.OnMouseLeave(e);}
  protected override void OnClick(EventArgs e){base.OnClick(e);if(!Unmappable&&EditRequested!=null)EditRequested(Index);}
  protected override void OnPaint(PaintEventArgs e){
#if TESTS
   Paints++;
#endif
   PerfProbe.Begin("key paint");
   PaintKey(e);
   PerfProbe.End();
  }
  void PaintKey(PaintEventArgs e){
   bool mapped=!Unmappable&&Binding!=null&&Binding.Action!="Default";var g=e.Graphics;g.Clear(Color.FromArgb(17,17,17));g.SmoothingMode=SmoothingMode.AntiAlias;

   Theme.RoundedBox(g,new RectangleF(0,0,Width-1,Height-1),4,mapped?Theme.Green:Color.FromArgb(17,17,17),mapped?Theme.Green:Color.FromArgb(Unmappable?65:170,Unmappable?65:170,Unmappable?65:170),1f);
   string iconData=Binding==null?null:Binding.IconData;if(renderedIcon!=iconData){if(keyIcon!=null)keyIcon.Dispose();keyIcon=KeyIcons.Decode(iconData);renderedIcon=iconData;}if(keyIcon!=null){int size=Math.Max(1,(int)(Math.Min(Width,Height)*.72f));g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.DrawImage(keyIcon,new Rectangle((Width-size)/2,(Height-size)/2,size,size));return;}
      string caption=KeyName=="Play / pause"?"Play\nPause":KeyName=="Previous track"?"Prev":KeyName=="Next track"?"Next":KeyName=="Num Lock"?"Num\nLock":KeyName;
   // Reserve a second legend line so single legends share the same baseline.
   if(!string.IsNullOrEmpty(caption)&&!caption.Contains("\n"))
    caption+="\n\u00a0";
   var bounds=new Rectangle(3,3,Math.Max(1,Width-6),Math.Max(1,Height-6));
   var flags=TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPadding|TextFormatFlags.NoPrefix;
   TextRenderer.DrawText(g,caption,CaptionFont(g,caption,bounds),bounds,Unmappable?Theme.Muted:Theme.Text,flags);
  }
  Font CaptionFont(Graphics g,string caption,Rectangle bounds){
   if(captionFont!=null&&fittedCaption==caption&&fittedSize==Size&&fittedScale==Theme.UiScale)return captionFont;
   float points=Math.Min(11.5f,Math.Min(Width,Height)*.19f)*Theme.UiScale;
   Font font=null;for(;;){if(font!=null)font.Dispose();font=new Font("Segoe UI",Math.Max(1,points),FontStyle.Regular);var measured=TextRenderer.MeasureText(g,caption??"",font,new Size(10000,10000),TextFormatFlags.NoPadding|TextFormatFlags.NoPrefix);if((measured.Width<=bounds.Width&&measured.Height<=bounds.Height)||points<=1)break;points-=.25f;}
   if(captionFont!=null)captionFont.Dispose();captionFont=font;fittedCaption=caption;fittedSize=Size;fittedScale=Theme.UiScale;return font;
  }
  protected override void Dispose(bool disposing){if(disposing){if(keyIcon!=null){keyIcon.Dispose();keyIcon=null;}if(captionFont!=null){captionFont.Dispose();captionFont=null;}}base.Dispose(disposing);}

 }
 public class PadSurface:Panel {
  public PadSurface(){DoubleBuffered=true;BackColor=Theme.Bg;}
  protected override void OnPaint(PaintEventArgs e){Theme.RoundedBox(e.Graphics,new RectangleF(0,0,Width-1,Height-1),5,Color.FromArgb(17,17,17),Color.FromArgb(100,100,100),1f);}

 } public class PadView:Panel {
  PadSurface body=new PadSurface();List<KeyTile> tiles=new List<KeyTile>();List<KeyPlacement> geometry=new List<KeyPlacement>();float columns,rows;Bitmap dots;readonly KeyHoverCard card=new KeyHoverCard();
  public event Action<int> EditRequested;
  // True for the id of a layout that no longer exists, so its page is freed instead of pushing out one that does.
  public Predicate<string> Gone;
  // Layouts that are not shown keep their surface and keys, off the pad: not painted, and showing one again creates and
  // moves no key. SpareLimit caps the keys held that way.
  sealed class Page{public string Id;public PadSurface Body;public List<KeyTile> Tiles;}
  const int SpareLimit=256;
  readonly List<Page> spare=new List<Page>();string pageId;
#if TESTS
  internal int SpareKeys{get{return spare.Sum(page=>page.Tiles.Count);}}
#endif
  protected override void OnSizeChanged(EventArgs e){if(dots!=null){dots.Dispose();dots=null;}base.OnSizeChanged(e);Invalidate();}
  protected override void OnPaint(PaintEventArgs e){base.OnPaint(e);if(Width<1||Height<1)return;if(dots==null){dots=new Bitmap(Width,Height);using(var g=Graphics.FromImage(dots)){g.Clear(BackColor);using(var brush=new SolidBrush(Color.Empty))for(int y=16;y<Height;y+=22)for(int x=16;x<Width;x+=22){double dx=(x-Width/2.0)/Math.Max(1,Width/2.0),dy=(y-Height/2.0)/Math.Max(1,Height/2.0);brush.Color=Color.FromArgb((int)(95*Math.Max(0,1-dx*dx-dy*dy)),190,190,190);g.FillEllipse(brush,x,y,2,2);}}}e.Graphics.DrawImageUnscaled(dots,0,0);}
 public PadView(){DoubleBuffered=true;AutoScroll=false;BackColor=Theme.Bg;Controls.Add(body);SizeChanged+=delegate{Arrange();};}
  // Composited: the pad and all its keys reach the screen in one buffered paint.
  protected override CreateParams CreateParams{get{var p=base.CreateParams;p.ExStyle|=0x02000000;return p;}}
  [System.Runtime.InteropServices.DllImport("user32.dll")]static extern IntPtr SendMessage(IntPtr h,int m,IntPtr w,IntPtr l);
  [System.Runtime.InteropServices.DllImport("user32.dll")]static extern bool RedrawWindow(IntPtr h,IntPtr rectangle,IntPtr region,int flags);
  bool frozen;float dpi;
  public void SetLayout(PadLayout l,List<Binding> b){
   PerfProbe.Begin("hide card");card.Hide();PerfProbe.End();
   // No painting while keys change, so old and new layout never mix. WM_SETREDRAW TRUE would show a hidden window, so only a visible pad is frozen.
   bool freeze=!frozen&&IsHandleCreated&&Visible;
   // A key that leaves with its page must not keep the keyboard focus.
   if((l==null||l.Id!=pageId)&&body.ContainsFocus)Focus();
   PerfProbe.Begin("freeze");
   if(freeze){frozen=true;SendMessage(Handle,0x000B,IntPtr.Zero,IntPtr.Zero);}
   PerfProbe.End();
   try{
    PerfProbe.Begin("geometry");
    geometry=l==null?new List<KeyPlacement>():l.Geometry();columns=geometry.Count==0?0:geometry.Max(p=>p.Column+p.Width);rows=geometry.Count==0?0:geometry.Max(p=>p.Row+p.Height);
    PerfProbe.End();
    PerfProbe.Begin("swap page");
    ShowPage(geometry.Count==0?"":l.Id);
    PerfProbe.End();
    PerfProbe.Begin("tile create / dispose");
    while(tiles.Count>geometry.Count){tiles[tiles.Count-1].Dispose();tiles.RemoveAt(tiles.Count-1);}
    while(tiles.Count<geometry.Count)AddTile();
    PerfProbe.End();
    PerfProbe.Begin("tile properties");
    foreach(var p in geometry){var tile=tiles[p.Index];tile.Index=p.Index;tile.KeyName=p.Key.Name;tile.Unmappable=p.Key.Unmappable;tile.Binding=b!=null&&p.Index<b.Count?b[p.Index]:null;tile.AccessibleName=p.Key.Name;tile.Invalidate();}
    PerfProbe.End();
    PerfProbe.Begin("Arrange");
    Arrange();
    PerfProbe.End();
   }finally{
    // RDW_INVALIDATE | RDW_ERASE | RDW_ALLCHILDREN | RDW_FRAME
    PerfProbe.Begin("thaw");
    if(freeze){SendMessage(Handle,0x000B,new IntPtr(1),IntPtr.Zero);RedrawWindow(Handle,IntPtr.Zero,IntPtr.Zero,0x0001|0x0004|0x0080|0x0400);frozen=false;}
    PerfProbe.End();
   }
  }
  // Puts the surface of the wanted layout on the pad and takes the other one off it with all its keys. Only the surface
  // window moves (under 1 ms), while every single key window that is created or moved costs about 0.3 ms.
  void ShowPage(string id){
   if(id==pageId)return;
   // The first layout takes the surface the pad was built with.
   if(pageId==null){pageId=id;return;}
   var next=spare.Find(page=>page.Id==id);
   if(next!=null)spare.Remove(next);else next=new Page{Id=id,Body=new PadSurface(),Tiles=new List<KeyTile>()};
   Controls.Add(next.Body);
   Controls.Remove(body);
   spare.Add(new Page{Id=pageId,Body=body,Tiles=tiles});
   pageId=id;body=next.Body;tiles=next.Tiles;
   for(int i=spare.Count-1;i>=0;i--)if(Gone!=null&&spare[i].Id.Length>0&&Gone(spare[i].Id)){spare[i].Body.Dispose();spare.RemoveAt(i);}
   // The longest unseen pages go first.
   while(spare.Sum(page=>page.Tiles.Count)>SpareLimit){spare[0].Body.Dispose();spare.RemoveAt(0);}
  }
  // Tiles are reused by later layouts on the same surface, so the handlers read the tile's state when they fire.
  void AddTile(){var tile=new KeyTile(tiles.Count);tile.EditRequested+=i=>{if(EditRequested!=null)EditRequested(i);};tile.MouseEnter+=delegate{if(Theme.HoverEnabled||tile.Unmappable)card.Display(tile,HoverText(tile));};tile.MouseLeave+=delegate{card.Hide();};tile.MouseDown+=delegate{card.Hide();};tiles.Add(tile);body.Controls.Add(tile);}
  void Arrange(){if(geometry.Count==0){body.Visible=false;Invalidate();return;}body.Visible=true;float cols=columns;if(dpi==0)using(var g=CreateGraphics())dpi=g.DpiX/96;
   int gap=Math.Max(1,(int)(6*dpi)),inset=Math.Max(1,(int)(24*dpi));int unit=(int)Math.Max(gap+12,Math.Min((ClientSize.Width-2*inset+gap)/cols,(ClientSize.Height-2*inset+gap)/rows));
   var size=new Size((int)(cols*unit-gap+2*inset),(int)(rows*unit-gap+2*inset));if(body.Size!=size)body.Size=size;var location=new Point(Math.Max(0,(ClientSize.Width-body.Width)/2),Math.Max(0,(ClientSize.Height-body.Height)/2));if(body.Location!=location)body.Location=location;
   foreach(var p in geometry){var bounds=new Rectangle(inset+(int)(p.Column*unit),inset+(int)(p.Row*unit),Math.Max(1,(int)(p.Width*unit)-gap),Math.Max(1,(int)(p.Height*unit)-gap));if(tiles[p.Index].Bounds!=bounds)tiles[p.Index].Bounds=bounds;}body.Invalidate();
  }
  static string HoverText(KeyTile tile){if(tile.Unmappable)return tile.KeyName+"\nThis key can’t be mapped.";var b=tile.Binding;string detail="Unassigned";if(b!=null&&b.Action!="Default"){string value=b.Action=="Audio device"?(b.AudioDeviceName??"Audio device"):b.Value??"";if(b.Action=="Keyboard function")value=Actions.DisplayShortcut(value);if(b.Action=="Start Program")value=System.IO.Path.GetFileName(value.Replace((char)47,(char)92));else{value=value.Replace("\r","").Replace("\n"," ");if(value.Length>180)value=value.Substring(0,177)+"…";}detail=b.Action+(value.Length==0?"":"\n"+value);}return tile.KeyName+((b!=null&&!string.IsNullOrWhiteSpace(b.Label))?"\n"+b.Label:"")+"\n"+detail+"\nClick to edit";}
 public void RefreshBindings(List<Binding> b){for(int i=0;i<tiles.Count;i++){tiles[i].Binding=b!=null&&i<b.Count?b[i]:null;tiles[i].Invalidate();}}
  protected override void Dispose(bool disposing){if(disposing){card.Dispose();if(dots!=null){dots.Dispose();dots=null;}foreach(var page in spare)page.Body.Dispose();spare.Clear();}base.Dispose(disposing);}
 }
}


