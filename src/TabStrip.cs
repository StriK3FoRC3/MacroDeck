using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
namespace MacroDeck {
 // A title bar tab. Collapsed it shows its icon (a layout tab also the first letter of its name); selected (Accent)
 // it shows icon and full name with an outline that is open towards the page. TabStrip sets its bounds.
 public class TabButton:RoundButton {
  public const int TabHeight=36,IconSize=20,IconLeft=12,LabelLeft=38,IconOnlyWidth=44,MaximumWidth=240;
  const float Corner=6;
  // Share of the tab height after which the side edges of the selected outline have faded out.
  const float OutlineFade=.79f;
  const TextFormatFlags LabelFlags=TextFormatFlags.NoPadding|TextFormatFlags.NoPrefix|TextFormatFlags.SingleLine;
  // Layout tabs: the first letter of the name stays visible while collapsed.
  public bool ShowInitial;
  internal bool DrawnAccent;
  // Set while the tab is dragged: it gets the hover fill, so it stands out above the others.
  internal bool Lifted;
  // The present press became a drag, so its release is not a click.
  bool dragged;
  bool inRow=true,hover;
  Font labelFont;
  string measured,label="",initial="";
  // stubWidth: the initial followed by "...", the least a shortened name needs.
  int labelWidth,initialWidth,stubWidth;

  public TabButton(){
   Tab=true;
   Height=TabHeight;
   Font=Theme.Font(8);
   Cursor=Cursors.Hand;
   SetStyle(ControlStyles.ResizeRedraw,true);
  }

  // False takes the tab out of the row (Macros switched off). Visible cannot tell: it is false until the window shows.
  public bool InRow{
   get{return inRow;}
   set{inRow=value;Visible=value;}
  }
  public int CollapsedSize{
   get{
    Measure();
    return ShowInitial&&initial.Length>0?LabelLeft+initialWidth+12:IconOnlyWidth;
   }
  }
  public int ExpandedSize{
   get{
    int collapsed=CollapsedSize;
    return Math.Max(collapsed,Math.Min(MaximumWidth,LabelLeft+labelWidth+14));
   }
  }

  public static string FirstLetter(string name){
   if(name==null)return "";
   for(int i=0;i<name.Length;i++)
    if(char.IsLetterOrDigit(name,i))return name.Substring(i,char.IsSurrogatePair(name,i)?2:1).ToUpperInvariant();
   return "";
  }

  void Measure(){
   if(labelFont!=null&&measured==Text)return;
   if(labelFont==null)labelFont=new Font(Font.FontFamily,Font.Size*1.15f,Font.Style,Font.Unit);
   measured=Text;
   label=(Text??"").Trim().ToUpperInvariant();
   initial=FirstLetter(Text);
   labelWidth=TextWidth(label);
   initialWidth=TextWidth(initial);
   stubWidth=TextWidth(initial+"...");
  }
  // Without a device context MeasureText ignores NoPadding and reports some 8 px too much.
  int TextWidth(string text){
   if(text.Length==0)return 0;
   using(var screen=Graphics.FromHwnd(IntPtr.Zero))return TextRenderer.MeasureText(screen,text,labelFont,new Size(10000,100),LabelFlags).Width;
  }
  void DropFont(){
   if(labelFont!=null){labelFont.Dispose();labelFont=null;}
  }

  protected override void OnFontChanged(EventArgs e){DropFont();base.OnFontChanged(e);}
  protected override void OnMouseEnter(EventArgs e){hover=true;base.OnMouseEnter(e);}
  protected override void OnMouseLeave(EventArgs e){hover=false;base.OnMouseLeave(e);}
  protected override void Dispose(bool disposing){
   if(disposing)DropFont();
   base.Dispose(disposing);
  }

  protected override void OnMouseDown(MouseEventArgs e){
   base.OnMouseDown(e);
   var strip=Parent as TabStrip;
   if(strip!=null&&e.Button==MouseButtons.Left){dragged=false;strip.Press(this,e.X);}
  }
  protected override void OnMouseMove(MouseEventArgs e){
   base.OnMouseMove(e);
   var strip=Parent as TabStrip;
   if(strip!=null&&(e.Button&MouseButtons.Left)!=0&&strip.DragTo(this,e.X))dragged=true;
  }
  protected override void OnMouseUp(MouseEventArgs e){
   var strip=Parent as TabStrip;
   if(strip!=null&&e.Button==MouseButtons.Left)strip.Drop(this);
   base.OnMouseUp(e);
  }
  protected override void OnMouseCaptureChanged(EventArgs e){
   base.OnMouseCaptureChanged(e);
   var strip=Parent as TabStrip;
   if(strip!=null&&!Capture)strip.Cancel(this);
  }
  // Only the mouse is held back: PerformClick and the keyboard pass plain EventArgs.
  protected override void OnClick(EventArgs e){
   if(!(dragged&&e is MouseEventArgs))base.OnClick(e);
  }
  protected override void OnMouseClick(MouseEventArgs e){
   if(!dragged)base.OnMouseClick(e);
  }

#if TESTS
  internal static int Paints;
  // What the last paint wrote: the text, and whether it was shortened with "...".
  internal string DrawnText;
  internal bool DrawnEllipsis;
#endif

  protected override void OnPaint(PaintEventArgs e){
#if TESTS
   Paints++;
#endif
   Measure();
   var g=e.Graphics;
   Color bar=Parent==null?Theme.Bg:Parent.BackColor;
   g.Clear(bar);
   bool over=(hover||Lifted)&&!Accent;
   if(Accent||over){
    var state=g.Save();
    g.SmoothingMode=SmoothingMode.AntiAlias;
    g.PixelOffsetMode=PixelOffsetMode.Half;
    using(var shape=Shape(Height))using(var brush=new SolidBrush(Accent?Theme.Bg:Theme.Tile))g.FillPath(brush,shape);
    // The outline stops above the bottom row: the tab is open towards the page.
    // The top edge has the full accent colour; the side edges fade into the tab's own fill on the way down
    // and are gone after about four fifths of the height. The brush starts one pixel above the tab so that
    // its first row cannot wrap around to the end colour.
    if(Accent)using(var outline=Shape(Height-1))using(var fade=new LinearGradientBrush(new RectangleF(0,-1,Width,Height+2),Theme.Green,Theme.Bg,LinearGradientMode.Vertical)){
     float span=Height+2;
     var blend=new ColorBlend(4);
     blend.Colors=new[]{Theme.Green,Theme.Green,Theme.Bg,Theme.Bg};
     blend.Positions=new[]{0f,2.5f/span,(1+Height*OutlineFade)/span,1f};
     fade.InterpolationColors=blend;
     using(var pen=new Pen(fade,1f))g.DrawPath(pen,outline);
    }
    g.Restore(state);
   }
   int iconLeft=Math.Min(IconLeft,(Width-IconSize)/2),labelLeft=LabelLeft;
   bool icon=IconName!=null;
   // A layout tab squeezed by a full row moves icon and letter together; narrower still, the letter stands alone.
   bool squeezed=ShowInitial&&initial.Length>0&&Width<LabelLeft+initialWidth+2;
   if(squeezed){
    iconLeft=3;
    labelLeft=iconLeft+IconSize+1;
    if(Width<labelLeft+initialWidth+2){icon=false;labelLeft=Math.Max(0,(Width-initialWidth)/2);}
   }
   if(icon){
    var box=new Rectangle(iconLeft,(Height-IconSize)/2,IconSize,IconSize);
    UiIcons.Draw(g,IconName,box,Accent?Theme.Green:over?Theme.Text:Theme.Muted);
   }
   DrawLabel(g,Accent||over?Theme.Text:Theme.Muted,labelLeft,squeezed);
  }

  // The name is clipped by the current width, so it is uncovered as the tab grows.
  void DrawLabel(Graphics g,Color ink,int labelLeft,bool squeezed){
   var strip=Parent as TabStrip;
   bool resting=strip==null||!strip.Resizing;
   // A selected tab in a full row can be too narrow even for a letter and "..."; it is then written like a collapsed one.
   bool collapsed=squeezed||Width<=CollapsedSize||(resting&&Width-14-LabelLeft<Math.Min(stubWidth,labelWidth));
   string text=!collapsed?label:ShowInitial?initial:"";
   int right=collapsed?Width-2:Width-12;
   if(ShowInitial)right=Math.Max(right,labelLeft+initialWidth);
   var flags=LabelFlags|TextFormatFlags.Left|TextFormatFlags.VerticalCenter;
   // "..." for a name that does not fit the present width, but only once the tab has stopped moving.
   if(!collapsed&&resting&&LabelLeft+labelWidth+12>Width){
    flags|=TextFormatFlags.EndEllipsis;
    right=Width-14;
   }
#if TESTS
   DrawnText=right>labelLeft?text:"";
   DrawnEllipsis=(flags&TextFormatFlags.EndEllipsis)!=0;
#endif
   if(text.Length==0||right<=labelLeft)return;
   TextRenderer.DrawText(g,text,labelFont,new Rectangle(labelLeft,0,right-labelLeft,Height),ink,flags);
  }

  // Left, top and right edge with rounded top corners, on pixel centres so a 1 px pen stays sharp.
  GraphicsPath Shape(float bottom){
   float right=Width-.5f,top=.5f,round=Corner*2;
   var path=new GraphicsPath();
   path.AddLine(.5f,bottom,.5f,top+Corner);
   path.AddArc(.5f,top,round,round,180,90);
   path.AddArc(right-round,top,round,round,270,90);
   path.AddLine(right,top+Corner,right,bottom);
   return path;
  }
 }

 // The row of title bar tabs: the first tab (Settings), the movable tabs in their order, then the add button.
 // The selected tab (Accent) is expanded. Set the Accent flags, then call LayoutTabs.
 // The movable tabs can be dragged into a new order; the commit callback stores it.
 public class TabStrip:SmoothPanel,IMessageFilter {
  public const int Duration=250,SlideDuration=150,MinimumTabWidth=30,DragDistance=4;
  readonly TabButton first;
  readonly Control add;
  readonly List<TabButton> movable=new List<TabButton>();
  readonly Timer timer=new Timer{Interval=15};
  readonly Stopwatch clock=new Stopwatch();
  readonly ToolTip tip=new ToolTip{OwnerDraw=true,InitialDelay=400,ReshowDelay=100,UseAnimation=false,UseFading=false};
  readonly Font tipFont=Theme.Font(8.5f);
  TabButton selected;
  // The running animation: a change of widths, or with sliding a change of places.
  List<TabButton> moving;
  int[] from,to;
  bool sliding;
  // The tab a slide leaves alone, because it follows the mouse.
  TabButton held;
  // The movable tab the left button is down on, and while it is dragged the row as a drop would leave it.
  TabButton pressed;
  List<TabButton> preview;
  int pressX,grab;
  // The dragged tab is on top of the child order until it has landed.
  bool raised;
  // Stores a new order of the movable tabs; false keeps the old one.
  readonly Func<IList<TabButton>,bool> commit;

  public TabStrip(TabButton first,Control add,Func<IList<TabButton>,bool> commit){
   this.first=first;
   this.add=add;
   this.commit=commit;
   Controls.Add(add);
   Controls.Add(first);
   timer.Tick+=delegate{Step();};
   tip.Popup+=delegate(object sender,PopupEventArgs e){
    var size=TextRenderer.MeasureText(tip.GetToolTip(e.AssociatedControl),tipFont,new Size(10000,100),TextFormatFlags.NoPrefix|TextFormatFlags.SingleLine);
    e.ToolTipSize=new Size(size.Width+12,size.Height+8);
   };
   tip.Draw+=delegate(object sender,DrawToolTipEventArgs e){PaintTip(e.Graphics,e.Bounds,e.ToolTipText,tipFont);};
  }

  // The tabs between the first one and the add button, in display order.
  public IList<TabButton> Movable{get{return movable.AsReadOnly();}}
  public TabButton Selected{get{return selected;}}
  public bool Animating{get{return timer.Enabled;}}
  public bool Dragging{get{return preview!=null;}}
  internal bool Resizing{get{return timer.Enabled&&!sliding;}}

  // The tabs that are on screen, left to right.
  public List<TabButton> Row(){
   var row=new List<TabButton>{first};
   row.AddRange(movable.Where(t=>t.InRow));
   return row;
  }

  // Replaces the movable tabs and their order. Call LayoutTabs afterwards; dispose tabs that are gone before.
  public void SetMovable(IEnumerable<TabButton> tabs){
   var order=tabs.ToList();
   Abort();
   Reorder(order);
   foreach(var tab in movable)if(tab.Parent!=this)Controls.Add(tab);
   Stack();
  }
  void Reorder(List<TabButton> order){
   movable.Clear();
   movable.AddRange(order);
  }
  // Child order: add button (on top, so it stays usable in an overfull row), first tab, movable tabs.
  void Stack(){
   raised=false;
   Controls.SetChildIndex(add,0);
   Controls.SetChildIndex(first,1);
   int index=2;
   foreach(var tab in movable)Controls.SetChildIndex(tab,index++);
   // The keyboard follows the order on screen. The add button must not be the first stop: it would get the startup focus.
   int stop=0;
   first.TabIndex=stop++;
   foreach(var tab in movable)tab.TabIndex=stop++;
   add.TabIndex=stop;
  }

  // Places every tab for the current Accent flags. With animate, a change of the selected tab slides there in
  // Duration ms, starting from the present widths; anything else snaps.
  public void LayoutTabs(bool animate){
#if TESTS
   LayoutRuns++;
#endif
   Abort();
   var row=Row();
   var next=row.FirstOrDefault(t=>t.Accent);
   var target=Widths(row.Select(t=>t.CollapsedSize).ToArray(),row.Select(t=>t.ExpandedSize).ToArray(),row.IndexOf(next),Width-add.Width);
   bool changed=next!=selected;
   selected=next;
   foreach(var tab in row){
    if(tab.DrawnAccent!=tab.Accent){tab.DrawnAccent=tab.Accent;tab.Invalidate();}
    if(tip.GetToolTip(tab)!=tab.Text)tip.SetToolTip(tab,tab.Text);
   }
   if(animate&&changed&&IsHandleCreated&&Visible){
    sliding=false;
    moving=row;
    to=target;
    from=row.Select(t=>t.Width).ToArray();
    clock.Reset();
    clock.Start();
    timer.Start();
    return;
   }
   // A refresh that changes nothing leaves a running animation alone.
   if(timer.Enabled&&!changed&&row.SequenceEqual(moving)&&target.SequenceEqual(to))return;
   Rest(row,target);
  }

  void Step(){
   if(sliding){SlideStep();return;}
   double t=clock.Elapsed.TotalMilliseconds/Duration;
   if(t>=1){Rest(moving,to);return;}
   double eased=1-Math.Pow(1-t,3);
   Place(moving,from.Select((start,i)=>start+(to[i]-start)*eased).ToArray());
  }

  void Rest(List<TabButton> row,int[] widths){
   bool stopped=timer.Enabled;
   timer.Stop();
   sliding=false;
   Place(row,widths.Select(w=>(double)w).ToArray());
   if(raised)Stack();
   // The "..." of a long name appears only now.
   if(stopped&&selected!=null)selected.Invalidate();
  }

  // Edges are rounded from the running total, so tabs that keep their width never jitter.
  void Place(List<TabButton> row,double[] widths){
   double edge=0;
   int left=0;
   SuspendLayout();
   for(int i=0;i<row.Count;i++){
    edge+=widths[i];
    int right=(int)Math.Floor(edge+.5);
    row[i].SetBounds(left,0,right-left,TabButton.TabHeight);
    left=right;
   }
   add.Location=new Point(Math.Max(0,Math.Min(left,Width-add.Width)),0);
   ResumeLayout(false);
  }

  // Moves every tab but "stays" to its place in the given order. Widths do not change.
  void Slide(List<TabButton> row,TabButton stays){
   moving=row;
   to=row.Select(t=>t.Width).ToArray();
   from=row.Select(t=>t.Left).ToArray();
   held=stays;
   sliding=true;
   clock.Reset();
   clock.Start();
   timer.Start();
  }
  void SlideStep(){
   double t=Math.Min(1,clock.Elapsed.TotalMilliseconds/SlideDuration),eased=1-Math.Pow(1-t,3);
   int place=0;
   for(int i=0;i<moving.Count;i++){
    if(moving[i]!=held)moving[i].Left=(int)Math.Floor(from[i]+(place-from[i])*eased+.5);
    place+=to[i];
   }
   if(t<1)return;
   timer.Stop();
   sliding=false;
   if(raised&&held==null)Stack();
   // The "..." of a long name may have been painted over while tabs moved.
   if(selected!=null)selected.Invalidate();
  }

  internal void Press(TabButton tab,int x){
   if(preview!=null||!movable.Contains(tab))return;
   pressed=tab;
   grab=x;
   pressX=tab.Left+x;
  }
  // x is the mouse position on the tab. True once the press has become a drag.
  internal bool DragTo(TabButton tab,int x){
   if(tab!=pressed)return false;
   int mouse=tab.Left+x;
   if(preview==null){
    if(Math.Abs(mouse-pressX)<=DragDistance)return false;
    StartDrag();
   }
   Follow(mouse-grab);
   return true;
  }
  void StartDrag(){
   if(timer.Enabled)Rest(moving,to);
   preview=Row();
   Controls.SetChildIndex(pressed,0);
   raised=true;
   pressed.Lifted=true;
   pressed.Invalidate();
   tip.Active=false;
   Application.AddMessageFilter(this);
  }
  // The dragged tab follows the mouse between the first tab and the end of the last place. A neighbour makes way when
  // the centre of the dragged tab crosses its centre. A tab wider than that neighbour only has to travel the
  // neighbour's width, or it could never get past narrow tabs at the end of the row.
  void Follow(int left){
   var tab=pressed;
   int width=tab.Width;
   left=Math.Max(first.Width,Math.Min(left,preview.Sum(t=>t.Width)-width));
   tab.Left=left;
   int at=preview.IndexOf(tab),place=preview.Take(at).Sum(t=>t.Width);
   bool moved=false;
   while(at+1<preview.Count){
    int other=preview[at+1].Width;
    if(left<place+Math.Min(other,(width+other+1)/2))break;
    preview[at]=preview[at+1];
    preview[++at]=tab;
    place+=other;
    moved=true;
   }
   while(at>1){
    int other=preview[at-1].Width;
    if(left>place-Math.Min(other,(width+other+1)/2))break;
    preview[at]=preview[at-1];
    preview[--at]=tab;
    place-=other;
    moved=true;
   }
   if(moved)Slide(preview.ToList(),tab);
  }
  internal void Drop(TabButton tab){
   if(tab!=pressed)return;
   if(preview==null){pressed=null;return;}
   var before=movable.ToList();
   // Tabs that are not in the row (Macros switched off) keep their position in the order.
   int next=1;
   var after=before.Select(t=>t.InRow?preview[next++]:t).ToList();
   EndDrag();
   bool changed=!after.SequenceEqual(before);
   if(changed)Reorder(after);
   Slide(Row(),null);
   // Stored after the slide has started: a failed save shows a message, and the tabs should not hang meanwhile.
   if(changed&&!commit(Movable)){
    Reorder(before);
    Slide(Row(),null);
   }
  }
  // Escape or a lost mouse capture: back to the old order.
  internal void Cancel(TabButton tab){
   if(tab!=pressed)return;
   if(preview==null){pressed=null;return;}
   EndDrag();
   Slide(Row(),null);
  }
  // The tabs are about to be laid out anew: a running drag is dropped without a slide.
  void Abort(){
   if(preview==null)return;
   EndDrag();
   timer.Stop();
   sliding=false;
  }
  void EndDrag(){
   Application.RemoveMessageFilter(this);
   pressed.Lifted=false;
   pressed.Invalidate();
   pressed=null;
   preview=null;
   tip.Active=true;
  }
  bool IMessageFilter.PreFilterMessage(ref Message m){
   // WM_KEYDOWN
   if(preview==null||m.Msg!=0x100||m.WParam.ToInt64()!=(long)Keys.Escape)return false;
   Cancel(pressed);
   return true;
  }

  // Widths of a tab row that has to fit into "available" pixels. The selected tab (-1: none) is expanded; in a narrow
  // row it gives up its extra width first, then the other tabs shrink evenly (widest first) down to MinimumTabWidth.
  public static int[] Widths(int[] collapsed,int[] expanded,int selected,int available){
   var widths=(int[])collapsed.Clone();
   if(selected>=0)widths[selected]=Math.Max(collapsed[selected],Math.Min(expanded[selected],available-(collapsed.Sum()-collapsed[selected])));
   if(widths.Sum()<=available)return widths;
   int kept=selected>=0?widths[selected]:0;
   int cap=collapsed.Max();
   while(cap>MinimumTabWidth&&kept+collapsed.Where((w,i)=>i!=selected).Sum(w=>Math.Min(w,cap))>available)cap--;
   for(int i=0;i<widths.Length;i++)if(i!=selected)widths[i]=Math.Min(collapsed[i],cap);
   // Last resort: the selected tab shrinks like the others.
   if(selected>=0&&widths.Sum()>available)widths[selected]=Math.Min(widths[selected],cap);
   return widths;
  }

  internal static void PaintTip(Graphics g,Rectangle bounds,string text,Font font){
   using(var brush=new SolidBrush(Theme.Panel))g.FillRectangle(brush,bounds);
   using(var pen=new Pen(Theme.Line))g.DrawRectangle(pen,bounds.X,bounds.Y,bounds.Width-1,bounds.Height-1);
   TextRenderer.DrawText(g,text,font,bounds,Theme.Text,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPrefix|TextFormatFlags.SingleLine);
  }

#if TESTS
  internal ToolTip Tip{get{return tip;}}
  internal int LayoutRuns;
#endif

  protected override void OnSizeChanged(EventArgs e){
   base.OnSizeChanged(e);
   if(add!=null)LayoutTabs(false);
  }
  protected override void OnControlRemoved(ControlEventArgs e){
   var tab=e.Control as TabButton;
   if(tab!=null){
    if(tab==pressed||(preview!=null&&preview.Contains(tab))){
     Abort();
     pressed=null;
    }
    movable.Remove(tab);
    tip.SetToolTip(tab,null);
   }
   base.OnControlRemoved(e);
  }
  protected override void Dispose(bool disposing){
   if(disposing){Application.RemoveMessageFilter(this);timer.Dispose();}
   base.Dispose(disposing);
   if(disposing){tip.Dispose();tipFont.Dispose();}
  }
 }
}
