using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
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
  public static ComboBox Combo(int x,int y,int w){var c=new DarkCombo{Location=new Point(x,y),Size=new Size(w,30),Font=Font(10),BackColor=Tile,ForeColor=Text,FlatStyle=FlatStyle.Flat,DropDownStyle=ComboBoxStyle.DropDownList,DrawMode=DrawMode.OwnerDrawFixed,ItemHeight=26};c.DrawItem+=delegate(object sender,DrawItemEventArgs e){using(var b=new SolidBrush((e.State&DrawItemState.Selected)!=0?Color.FromArgb(61,44,83):Tile))e.Graphics.FillRectangle(b,e.Bounds);string t=e.Index>=0?c.Items[e.Index].ToString():c.Text;TextRenderer.DrawText(e.Graphics,t,c.Font,e.Bounds,Text,TextFormatFlags.Left|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis);};return c;}
 }
 public class DarkCombo:ComboBox {
 public DarkCombo(){SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer,true);}
 // The native combo can draw its selection field outside WM_PAINT. Keep that
 // field under the same painter as the border; owner-draw only the popup rows.
 protected override void OnDrawItem(DrawItemEventArgs e){if((e.State&DrawItemState.ComboBoxEdit)!=0){Invalidate();return;}base.OnDrawItem(e);}
 protected override void WndProc(ref Message m){int message=m.Msg;base.WndProc(ref m);if(message==0x14E||message==0x7||message==0x8||message==0x200||message==0x2A3||message==0x201||message==0x202||message==0x14F)Invalidate();}

 protected override void OnPaint(PaintEventArgs e){var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;g.Clear(Theme.Bg);Theme.RoundedBox(g,new RectangleF(0,0,Width-1,Height-1),3,Theme.Bg,Color.FromArgb(75,75,75));TextRenderer.DrawText(g,Text,Font,new Rectangle(10,0,Width-34,Height),Theme.Text,TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis);using(var b=new SolidBrush(Theme.Muted))g.FillPolygon(b,new[]{new Point(Width-20,Height/2-2),new Point(Width-10,Height/2-2),new Point(Width-15,Height/2+3)});}
 } public class RoundButton:Button {
  static GraphicsPath TabPath(int w,int h){var p=new GraphicsPath();p.StartFigure();p.AddLine(1,h,1,7);p.AddArc(1,1,12,12,180,90);p.AddLine(7,1,w-7,1);p.AddArc(w-13,1,12,12,270,90);p.AddLine(w-1,7,w-1,h);return p;} public bool Accent,Danger,SolidDanger,Tab,Quiet,Pill,Rail;public string IconName;public float RailFade=1;bool hover,down;
  public RoundButton(){SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer,true);FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;ForeColor=Theme.Text;BackColor=Theme.Tile;}
  protected override void OnMouseEnter(EventArgs e){hover=true;Invalidate();base.OnMouseEnter(e);}protected override void OnMouseLeave(EventArgs e){hover=false;down=false;Invalidate();base.OnMouseLeave(e);}
  protected override void OnMouseDown(MouseEventArgs e){down=true;Invalidate();base.OnMouseDown(e);}protected override void OnMouseUp(MouseEventArgs e){down=false;Invalidate();base.OnMouseUp(e);}
  protected override void OnPaint(PaintEventArgs e){using(var buttonFont=new Font(Font.FontFamily,Font.Size*1.15f,Font.Style,Font.Unit)){var g=e.Graphics;if(Tab||Quiet||Pill||Rail){g.Clear(Parent==null?Theme.Bg:Parent.BackColor);g.SmoothingMode=SmoothingMode.AntiAlias;
 Color chromeFill=Tab?(Accent?Theme.Bg:hover?Theme.Tile:(Parent==null?Theme.Bg:Parent.BackColor)):Pill?(Accent?Theme.Green:Theme.Panel):hover?(Danger?Theme.Danger:Theme.Tile):(Parent==null?Theme.Bg:Parent.BackColor);
 using(var path=Tab?TabPath(Width,Height):Theme.Round(new RectangleF(1,1,Width-3,Height-2),Pill?16:2)){using(var brush=new SolidBrush(chromeFill))g.FillPath(brush,path);if(Pill)using(var pen=new Pen(Accent?Theme.Green:Theme.Line))Theme.DrawOutline(g,pen,path);}
 Color ink=Enabled?Theme.Text:Theme.Muted;if(Rail)ink=Color.FromArgb((int)(Theme.Bg.R+(ink.R-Theme.Bg.R)*RailFade),(int)(Theme.Bg.G+(ink.G-Theme.Bg.G)*RailFade),(int)(Theme.Bg.B+(ink.B-Theme.Bg.B)*RailFade));bool iconOnly=Quiet&&IconName!=null;
 if(IconName!=null)UiIcons.Draw(g,IconName,new Rectangle(Rail?10:iconOnly?(Width-20)/2:12,(Height-20)/2,20,20),Enabled?(Accent?Theme.Green:hover?Theme.Text:Theme.Muted):Theme.Line);
 if(!iconOnly)TextRenderer.DrawText(g,Tab?Text.ToUpperInvariant():Text,buttonFont,new Rectangle(IconName==null?4:40,0,Width-(IconName==null?8:44),Height),Pill&&Accent?Color.Black:ink,TextFormatFlags.VerticalCenter|(Rail?TextFormatFlags.Left:TextFormatFlags.HorizontalCenter)|TextFormatFlags.EndEllipsis);return;}g.Clear(Parent==null?Theme.Bg:Parent.BackColor);g.SmoothingMode=SmoothingMode.AntiAlias;Color fill=!Enabled?Theme.Panel:Danger&&(hover||SolidDanger)?Theme.Danger:Accent?(hover?Color.FromArgb(163,111,248):Theme.Green):hover?Color.FromArgb(48,47,62):Theme.Tile;if(down)fill=ControlPaint.Dark(fill,.12f);using(var p=Theme.Round(new RectangleF(1,1,Width-3,Height-3),4)){using(var b=new SolidBrush(fill))g.FillPath(b,p);using(var pen=new Pen(Focused?Theme.Green:Theme.Line))Theme.DrawOutline(g,pen,p);}TextRenderer.DrawText(g,Text,buttonFont,ClientRectangle,Enabled?Theme.Text:Theme.Muted,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis);}
 } }
 public class KeyTile:Button {
  public bool Unmappable;public int Index;public string KeyName;public Binding Binding;string renderedIcon;Bitmap keyIcon;
  public event Action<int> EditRequested;
  public KeyTile(int index){Index=index;Cursor=Cursors.Hand;FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;SetStyle(ControlStyles.StandardClick|ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.AllPaintingInWmPaint,true);}
  protected override void OnMouseEnter(EventArgs e){Invalidate();base.OnMouseEnter(e);}protected override void OnMouseLeave(EventArgs e){Invalidate();base.OnMouseLeave(e);}
  protected override void OnClick(EventArgs e){base.OnClick(e);if(!Unmappable&&EditRequested!=null)EditRequested(Index);}
  protected override void OnPaint(PaintEventArgs e){
   bool mapped=!Unmappable&&Binding!=null&&Binding.Action!="Default";var g=e.Graphics;g.Clear(Color.FromArgb(17,17,17));g.SmoothingMode=SmoothingMode.AntiAlias;

   Theme.RoundedBox(g,new RectangleF(0,0,Width-1,Height-1),4,mapped?Theme.Green:Color.FromArgb(17,17,17),mapped?Theme.Green:Color.FromArgb(Unmappable?65:170,Unmappable?65:170,Unmappable?65:170),1f);
   string iconData=Binding==null?null:Binding.IconData;if(renderedIcon!=iconData){if(keyIcon!=null)keyIcon.Dispose();keyIcon=KeyIcons.Decode(iconData);renderedIcon=iconData;}if(keyIcon!=null){int size=Math.Max(1,(int)(Math.Min(Width,Height)*.72f));g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.DrawImage(keyIcon,new Rectangle((Width-size)/2,(Height-size)/2,size,size));return;}
      string caption=KeyName=="Play / pause"?"Play\nPause":KeyName=="Previous track"?"Prev":KeyName=="Next track"?"Next":KeyName=="Num Lock"?"Num\nLock":KeyName;
   // Reserve a second legend line so single legends share the same baseline.
   if(!string.IsNullOrEmpty(caption)&&!caption.Contains("\n"))
    caption+="\n\u00a0";
   var bounds=new Rectangle(3,3,Math.Max(1,Width-6),Math.Max(1,Height-6));
   float points=Math.Min(11.5f,Math.Min(Width,Height)*.19f)*Theme.UiScale;
   var flags=TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPadding|TextFormatFlags.NoPrefix;
   Font font=null;try{for(;;){if(font!=null)font.Dispose();font=new Font("Segoe UI",Math.Max(1,points),FontStyle.Regular);var measured=TextRenderer.MeasureText(g,caption??"",font,new Size(10000,10000),TextFormatFlags.NoPadding|TextFormatFlags.NoPrefix);if((measured.Width<=bounds.Width&&measured.Height<=bounds.Height)||points<=1)break;points-=.25f;}TextRenderer.DrawText(g,caption,font,bounds,Unmappable?Theme.Muted:Theme.Text,flags);}finally{if(font!=null)font.Dispose();}


  }
  protected override void Dispose(bool disposing){if(disposing&&keyIcon!=null){keyIcon.Dispose();keyIcon=null;}base.Dispose(disposing);}

 }
 public class PadSurface:Panel {
  public PadSurface(){DoubleBuffered=true;BackColor=Theme.Bg;}
  protected override void OnPaint(PaintEventArgs e){Theme.RoundedBox(e.Graphics,new RectangleF(0,0,Width-1,Height-1),5,Color.FromArgb(17,17,17),Color.FromArgb(100,100,100),1f);}

 } public class PadView:Panel {
  readonly PadSurface body=new PadSurface();readonly List<KeyTile> tiles=new List<KeyTile>();List<KeyPlacement> geometry=new List<KeyPlacement>();float columns,rows;Bitmap dots;readonly KeyHoverCard card=new KeyHoverCard();
  public event Action<int> EditRequested;
  protected override void OnSizeChanged(EventArgs e){if(dots!=null){dots.Dispose();dots=null;}base.OnSizeChanged(e);Invalidate();}
  protected override void OnPaint(PaintEventArgs e){base.OnPaint(e);if(Width<1||Height<1)return;if(dots==null){dots=new Bitmap(Width,Height);using(var g=Graphics.FromImage(dots)){g.Clear(BackColor);using(var brush=new SolidBrush(Color.Empty))for(int y=16;y<Height;y+=22)for(int x=16;x<Width;x+=22){double dx=(x-Width/2.0)/Math.Max(1,Width/2.0),dy=(y-Height/2.0)/Math.Max(1,Height/2.0);brush.Color=Color.FromArgb((int)(95*Math.Max(0,1-dx*dx-dy*dy)),190,190,190);g.FillEllipse(brush,x,y,2,2);}}}e.Graphics.DrawImageUnscaled(dots,0,0);}
 public PadView(){DoubleBuffered=true;AutoScroll=false;BackColor=Theme.Bg;Controls.Add(body);SizeChanged+=delegate{Arrange();};}
  public void SetLayout(PadLayout l,List<Binding> b){card.Hide();geometry=l==null?new List<KeyPlacement>():l.Geometry();columns=geometry.Count==0?0:geometry.Max(p=>p.Column+p.Width);rows=geometry.Count==0?0:geometry.Max(p=>p.Row+p.Height);while(body.Controls.Count>0)body.Controls[0].Dispose();tiles.Clear();if(l!=null){foreach(var p in geometry){var tile=new KeyTile(p.Index){KeyName=p.Key.Name,Unmappable=p.Key.Unmappable,Binding=b!=null&&p.Index<b.Count?b[p.Index]:null,AccessibleName=p.Key.Name};tile.EditRequested+=i=>{if(EditRequested!=null)EditRequested(i);};tile.MouseEnter+=delegate{if(Theme.HoverEnabled||tile.Unmappable)card.Display(tile,HoverText(tile));};tile.MouseLeave+=delegate{card.Hide();};tile.MouseDown+=delegate{card.Hide();};tiles.Add(tile);body.Controls.Add(tile);}}Arrange();}
  void Arrange(){if(geometry.Count==0){body.Visible=false;Invalidate();return;}body.Visible=true;float cols=columns;float dpi;using(var g=CreateGraphics())dpi=g.DpiX/96;
   int gap=Math.Max(1,(int)(6*dpi)),inset=Math.Max(1,(int)(24*dpi));int unit=(int)Math.Max(gap+12,Math.Min((ClientSize.Width-2*inset+gap)/cols,(ClientSize.Height-2*inset+gap)/rows));
   body.Size=new Size((int)(cols*unit-gap+2*inset),(int)(rows*unit-gap+2*inset));body.Location=new Point(Math.Max(0,(ClientSize.Width-body.Width)/2),Math.Max(0,(ClientSize.Height-body.Height)/2));
   foreach(var p in geometry)tiles[p.Index].Bounds=new Rectangle(inset+(int)(p.Column*unit),inset+(int)(p.Row*unit),Math.Max(1,(int)(p.Width*unit)-gap),Math.Max(1,(int)(p.Height*unit)-gap));body.Invalidate();
  }
  static string HoverText(KeyTile tile){if(tile.Unmappable)return tile.KeyName+"\nThis key can’t be mapped.";var b=tile.Binding;string detail="Unassigned";if(b!=null&&b.Action!="Default"){string value=b.Action=="Audio device"?(b.AudioDeviceName??"Audio device"):b.Value??"";if(b.Action=="Keyboard function")value=Actions.DisplayShortcut(value);if(b.Action=="Start Program")value=System.IO.Path.GetFileName(value.Replace((char)47,(char)92));else{value=value.Replace("\r","").Replace("\n"," ");if(value.Length>180)value=value.Substring(0,177)+"…";}detail=b.Action+(value.Length==0?"":"\n"+value);}return tile.KeyName+((b!=null&&!string.IsNullOrWhiteSpace(b.Label))?"\n"+b.Label:"")+"\n"+detail+"\nClick to edit";}
 public void RefreshBindings(List<Binding> b){for(int i=0;i<tiles.Count;i++){tiles[i].Binding=b!=null&&i<b.Count?b[i]:null;tiles[i].Invalidate();}}
  protected override void Dispose(bool disposing){if(disposing){card.Dispose();if(dots!=null){dots.Dispose();dots=null;}}base.Dispose(disposing);}
 }
}


