using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
namespace MacroDeck {
 public static class KeyIcons {
  public static Bitmap Decode(string encoded){if(string.IsNullOrEmpty(encoded))return null;try{using(var stream=new MemoryStream(Convert.FromBase64String(encoded)))using(var source=Image.FromStream(stream)){if(source.Width>256||source.Height>256)return null;return new Bitmap(source);}}catch{return null;}}
  static Image Open(string path){if(string.Equals(Path.GetExtension(path),".ico",StringComparison.OrdinalIgnoreCase)){using(var icon=new Icon(path))return icon.ToBitmap();}return Image.FromFile(path);}
  public static string Import(string path){if(new FileInfo(path).Length>10*1024*1024)throw new InvalidDataException("Choose an image smaller than 10 MB.");using(var source=Open(path)){if(source.Width>4096||source.Height>4096)throw new InvalidDataException("Choose an image no larger than 4096 × 4096.");using(var thumbnail=new Bitmap(96,96,PixelFormat.Format32bppArgb))using(var g=Graphics.FromImage(thumbnail))using(var output=new MemoryStream()){g.Clear(Color.Transparent);g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.PixelOffsetMode=PixelOffsetMode.HighQuality;float scale=Math.Min(96f/source.Width,96f/source.Height);float w=source.Width*scale,h=source.Height*scale;g.DrawImage(source,(96-w)/2,(96-h)/2,w,h);thumbnail.Save(output,ImageFormat.Png);return Convert.ToBase64String(output.ToArray());}}}
 }
}
