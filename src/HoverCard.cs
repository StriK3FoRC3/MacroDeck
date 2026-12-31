using System;
using System.Drawing;
using System.Windows.Forms;
namespace MacroDeck {
 public sealed class KeyHoverCard:Form {
  [System.Runtime.InteropServices.DllImport("dwmapi.dll")]static extern int DwmSetWindowAttribute(IntPtr handle,int attribute,ref int value,int size); string[] lines=new string[0];
  public KeyHoverCard(){FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;BackColor=Color.Black;DoubleBuffered=true;Font=Theme.Font(10);}
  protected override bool ShowWithoutActivation{get{return true;}}
  protected override CreateParams CreateParams{get{var p=base.CreateParams;p.ExStyle|=0x08000080;return p;}}
  public void Display(Control key,string text){lines=text.Split('\n');int width=200,height=20;using(var g=CreateGraphics()){
   for(int i=0;i<lines.Length;i++)using(var font=Theme.Font((i==0?11:10)*Theme.HoverScale,i==0?FontStyle.Bold:FontStyle.Regular)){var s=TextRenderer.MeasureText(g,lines[i],font,new Size(300,2000),TextFormatFlags.WordBreak|TextFormatFlags.NoPadding);width=Math.Max(width,Math.Min(324,s.Width+24));}
   // Measure height at the final paint width, not at a different wrap width.
   for(int i=0;i<lines.Length;i++)using(var font=Theme.Font((i==0?11:10)*Theme.HoverScale,i==0?FontStyle.Bold:FontStyle.Regular))height+=TextRenderer.MeasureText(g,lines[i],font,new Size(width-24,2000),TextFormatFlags.WordBreak|TextFormatFlags.NoPadding).Height+6;
  }var area=Screen.FromControl(key).WorkingArea;Size=new Size(Math.Min(width,area.Width),Math.Min(height,area.Height));var r=key.RectangleToScreen(key.ClientRectangle);Location=new Point(Math.Max(area.Left,Math.Min(area.Right-Width,r.Left+(r.Width-Width)/2)),Math.Max(area.Top,r.Top-Height-6));if(!Visible)Show(key.FindForm());Invalidate();RoundWindow.Apply(this);try{int border=unchecked((int)0xFFFFFFFE);DwmSetWindowAttribute(Handle,34,ref border,4);}catch{}}
  protected override void OnPaint(PaintEventArgs e){base.OnPaint(e);e.Graphics.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;using(var pen=new Pen(Theme.Green,2f))using(var p=Theme.Round(new RectangleF(1,1,Width-3,Height-3),7))Theme.DrawOutline(e.Graphics,pen,p);int y=10;for(int i=0;i<lines.Length;i++)using(var font=Theme.Font((i==0?11:10)*Theme.HoverScale,i==0?FontStyle.Bold:FontStyle.Regular)){int h=TextRenderer.MeasureText(e.Graphics,lines[i],font,new Size(Width-24,2000),TextFormatFlags.WordBreak|TextFormatFlags.NoPadding).Height;TextRenderer.DrawText(e.Graphics,lines[i],font,new Rectangle(12,y,Width-24,h),i==0?Theme.Text:Theme.Muted,TextFormatFlags.HorizontalCenter|TextFormatFlags.WordBreak|TextFormatFlags.NoPadding);y+=h+6;}}
 }
}
