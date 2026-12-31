using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
namespace MacroDeck {
 public sealed class SettingsStack:Panel {
  public readonly FlowLayoutPanel Items=new FlowLayoutPanel{FlowDirection=FlowDirection.TopDown,WrapContents=false,AutoScroll=false,BackColor=Theme.Bg,Padding=Padding.Empty};
  readonly Panel track=new Panel{Width=10,BackColor=Theme.Panel,Cursor=Cursors.Hand};int offset,total,dragY,dragOffset;bool arranging,dragging;
  public SettingsStack(){DoubleBuffered=true;Controls.Add(Items);Controls.Add(track);Items.ControlAdded+=delegate{Arrange();};Items.Layout+=delegate{Arrange();};SizeChanged+=delegate{Arrange();};Items.MouseWheel+=Wheel;MouseWheel+=Wheel;track.MouseWheel+=Wheel;track.Paint+=delegate(object s,PaintEventArgs e){if(total<=Height)return;int h=Math.Max(24,Height*Height/total);int y=(int)((long)offset*(Height-h)/Math.Max(1,total-Height));using(var brush=new SolidBrush(Color.FromArgb(95,90,106)))e.Graphics.FillRectangle(brush,2,y,6,h);};track.MouseDown+=delegate(object s,MouseEventArgs e){if(e.Button!=MouseButtons.Left)return;int h=Math.Max(24,Height*Height/Math.Max(1,total));int top=offset*(Height-h)/Math.Max(1,total-Height);if(e.Y<top||e.Y>top+h){offset=(int)((long)e.Y*Math.Max(0,total-Height)/Math.Max(1,Height));Arrange();}dragY=e.Y;dragOffset=offset;dragging=true;track.Capture=true;};track.MouseMove+=delegate(object s,MouseEventArgs e){if(!dragging)return;int h=Math.Max(24,Height*Height/Math.Max(1,total));offset=dragOffset+(int)((long)(e.Y-dragY)*Math.Max(0,total-Height)/Math.Max(1,Height-h));Arrange();};track.MouseUp+=delegate{dragging=false;track.Capture=false;};}
  void Wheel(object sender,MouseEventArgs e){offset-=e.Delta/3;Arrange();var handled=e as HandledMouseEventArgs;if(handled!=null)handled.Handled=true;}
  void Arrange(){if(arranging)return;arranging=true;try{total=Items.Controls.Cast<Control>().Sum(c=>c.Height+c.Margin.Vertical);bool scroll=total>ClientSize.Height;track.Visible=scroll;track.SetBounds(Math.Max(0,Width-10),0,10,Height);int width=Math.Max(1,Width-(scroll?18:0));Items.SuspendLayout();foreach(Control control in Items.Controls)control.Width=width-control.Margin.Horizontal;offset=Math.Max(0,Math.Min(offset,Math.Max(0,total-Height)));Items.SetBounds(0,-offset,width,Math.Max(total,Height));Items.ResumeLayout();track.Invalidate();}finally{arranging=false;}}
 }
}
