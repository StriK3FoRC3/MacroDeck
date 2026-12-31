using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
namespace MacroDeck {
 public static class UiIcons {
  public static void Draw(Graphics target,string icon,Rectangle box,Color color){var state=target.Save();target.TranslateTransform(box.X,box.Y);target.ScaleTransform(box.Width/24f,box.Height/24f);target.SmoothingMode=SmoothingMode.AntiAlias;var g=target;using(var p=new Pen(color,2f)){using(var b=new SolidBrush(color)){
   switch(icon){
    case "select":g.DrawRectangle(p,3,3,18,18);break;
    case "undo":g.DrawArc(p,5,7,15,14,240,235);g.DrawLines(p,new[]{new Point(10,3),new Point(4,9),new Point(12,9)});break;
    case "redo":g.DrawArc(p,4,7,15,14,65,235);g.DrawLines(p,new[]{new Point(14,3),new Point(20,9),new Point(12,9)});break;
    case "clock":g.DrawEllipse(p,2,2,20,20);g.DrawLine(p,12,5,12,12);g.DrawLine(p,12,12,17,12);break;
    case "image":g.DrawRectangle(p,3,3,18,18);g.DrawEllipse(p,6,6,4,4);g.DrawLines(p,new[]{new Point(4,19),new Point(11,12),new Point(15,16),new Point(18,11),new Point(21,15)});break;
    case "mouse":g.DrawEllipse(p,5,2,14,20);g.DrawLine(p,12,3,12,10);g.DrawLine(p,5,10,19,10);break;case "macro":g.DrawLines(p,new[]{new Point(3,5),new Point(17,5),new Point(17,12),new Point(7,12),new Point(7,19),new Point(21,19)});break;case "disable":g.DrawEllipse(p,3,3,18,18);g.DrawLine(p,5,5,19,19);break;case "keyboard":g.DrawRectangle(p,2,5,20,14);for(int y=8;y<=12;y+=4)for(int x=5;x<=19;x+=4)g.FillRectangle(b,x,y,2,2);g.DrawLine(p,6,16,18,16);break;
    case "settings":var teeth=new PointF[48];for(int i=0;i<48;i++){double a=i*Math.PI/24;float r=(i%6==0||i%6==5)?8:10;teeth[i]=new PointF(12+(float)Math.Cos(a)*r,12+(float)Math.Sin(a)*r);}g.DrawPolygon(p,teeth);g.DrawEllipse(p,8,8,8,8);break;case "more":for(int x=4;x<=20;x+=8)g.FillEllipse(b,x-1.5f,10.5f,3,3);break;
    case "copy":g.DrawRectangle(p,8,3,13,13);g.DrawRectangle(p,3,8,13,13);break;
    case "grip":for(int y=4;y<=20;y+=8){g.FillEllipse(b,7,y-1,2,2);g.FillEllipse(b,15,y-1,2,2);}break;
    case "trash":g.DrawLine(p,4,6,20,6);g.DrawRectangle(p,9,3,6,3);g.DrawRectangle(p,6,7,12,14);g.DrawLine(p,10,10,10,18);g.DrawLine(p,14,10,14,18);break;
    case "grid":for(int y=4;y<=18;y+=7)for(int x=4;x<=18;x+=7)g.FillEllipse(b,x-1,y-1,3,3);break;
    case "close":g.DrawLine(p,5,5,19,19);g.DrawLine(p,5,19,19,5);break;
    case "minimize":g.DrawLine(p,5,12,19,12);break;
    case "maximize":g.DrawRectangle(p,5,5,14,14);break;
    case "launch":g.DrawRectangle(p,3,8,13,13);g.DrawLine(p,10,14,21,3);g.DrawLines(p,new[]{new Point(13,3),new Point(21,3),new Point(21,11)});break;
    case "audio":g.DrawPolygon(p,new[]{new Point(3,9),new Point(8,9),new Point(13,4),new Point(13,20),new Point(8,15),new Point(3,15)});g.DrawArc(p,10,4,12,16,-65,130);break;
    case "media":g.DrawPolygon(p,new[]{new Point(7,4),new Point(19,12),new Point(7,20)});break;
    case "text":g.DrawLine(p,4,5,20,5);g.DrawLine(p,12,5,12,20);g.DrawLine(p,8,20,16,20);break;
    case "reset":g.DrawArc(p,4,4,16,16,210,285);g.DrawLines(p,new[]{new Point(3,3),new Point(3,10),new Point(10,10)});break;
    default:g.DrawEllipse(p,3,3,18,18);break;
   }
  }}target.Restore(state);}
 }
 public class MenuColors:ProfessionalColorTable {
  public override Color ToolStripDropDownBackground{get{return Theme.Panel;}}
  public override Color ImageMarginGradientBegin{get{return Theme.Panel;}}
  public override Color ImageMarginGradientMiddle{get{return Theme.Panel;}}
  public override Color ImageMarginGradientEnd{get{return Theme.Panel;}}
  public override Color MenuItemSelected{get{return Theme.Tile;}}
  public override Color MenuItemBorder{get{return Theme.Green;}}
  public override Color MenuBorder{get{return Theme.Line;}}
 }
}


