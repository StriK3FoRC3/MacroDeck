using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
namespace MacroDeck {
 public class LayoutBox {public float X{get;set;}public float Y{get;set;}public float W{get;set;}public float H{get;set;}public string Label{get;set;}}
 public static class KleImport {
  [System.Runtime.InteropServices.DllImport("user32.dll")]static extern uint MapVirtualKey(uint code,uint type);
  public static PadLayout CreateUnconnected(string json){
   var boxes=Parse(json);var keys=new List<PadKey>();var seen=new HashSet<string>();
   var aliases=new Dictionary<string,Keys>(StringComparer.OrdinalIgnoreCase){
    {"Esc",System.Windows.Forms.Keys.Escape},{"Del",System.Windows.Forms.Keys.Delete},{"Ins",System.Windows.Forms.Keys.Insert},{"PgUp",System.Windows.Forms.Keys.PageUp},{"PgDn",System.Windows.Forms.Keys.PageDown},{"Caps Lock",System.Windows.Forms.Keys.CapsLock},{"Num Lock",System.Windows.Forms.Keys.NumLock},{"Win",System.Windows.Forms.Keys.LWin},{"↑",System.Windows.Forms.Keys.Up},{"↓",System.Windows.Forms.Keys.Down},{"←",System.Windows.Forms.Keys.Left},{"→",System.Windows.Forms.Keys.Right},{"Mute",System.Windows.Forms.Keys.VolumeMute},
    {"~",System.Windows.Forms.Keys.Oemtilde},{"_",System.Windows.Forms.Keys.OemMinus},{"+",System.Windows.Forms.Keys.Oemplus},{"{",System.Windows.Forms.Keys.OemOpenBrackets},{"}",System.Windows.Forms.Keys.OemCloseBrackets},{"|",System.Windows.Forms.Keys.OemPipe},{":",System.Windows.Forms.Keys.OemSemicolon},{"\"",System.Windows.Forms.Keys.OemQuotes},{"<",System.Windows.Forms.Keys.Oemcomma},{">",System.Windows.Forms.Keys.OemPeriod},{"?",System.Windows.Forms.Keys.OemQuestion}};
   int shift=0,ctrl=0,alt=0;
   foreach(var box in boxes){string label=box.Label.Split('\n').FirstOrDefault(t=>!string.IsNullOrWhiteSpace(t))??"Key";label=label.Trim();Keys vk;bool known=aliases.TryGetValue(label,out vk);if(!known){if(label.Length==1&&char.IsDigit(label[0])){vk=(Keys)(int)label[0];known=true;}else known=Enum.TryParse<Keys>(label,true,out vk);}
    string symbols="!@#$%^&*()";if(label.Length==1&&symbols.Contains(label)){vk=(Keys)(48+(symbols.IndexOf(label)+1)%10);known=true;}
    if(label.Equals("Shift",StringComparison.OrdinalIgnoreCase)){vk=shift++==0?System.Windows.Forms.Keys.LShiftKey:System.Windows.Forms.Keys.RShiftKey;known=true;}
    if(label.Equals("Ctrl",StringComparison.OrdinalIgnoreCase)){vk=ctrl++==0?System.Windows.Forms.Keys.LControlKey:System.Windows.Forms.Keys.RControlKey;known=true;}
    if(label.Equals("Alt",StringComparison.OrdinalIgnoreCase)){vk=alt++==0?System.Windows.Forms.Keys.LMenu:System.Windows.Forms.Keys.RMenu;known=true;}
    var key=new PadKey{ImportedLabel=box.Label,Unmappable=label.Equals("Fn",StringComparison.OrdinalIgnoreCase)};if(known&&(int)vk>0&&(int)vk<255){key.VirtualKey=(int)vk;uint scan=MapVirtualKey((uint)vk,4);key.ScanCode=(int)(scan&255);key.Flags=(scan&0xff00)==0xe000?2:0;}
    if(key.VirtualKey==0||!seen.Add(key.Id))key.UnlinkedId=Guid.NewGuid().ToString("N");keys.Add(key);
   }
   string name="Imported layout";var root=Store.Json.DeserializeObject(json) as object[];if(root!=null&&root.Length>0){var meta=root[0] as Dictionary<string,object>;object n;if(meta!=null&&meta.TryGetValue("name",out n)&&n is string&&!string.IsNullOrWhiteSpace((string)n))name=((string)n).Trim();}
   var layout=new PadLayout{Name=name.Length>40?name.Substring(0,40):name,CustomBoxes=boxes};for(int i=0;i<keys.Count;i+=16)layout.Rows.Add(keys.Skip(i).Take(16).ToList());layout.Validate();return layout;
  }
  static float Number(Dictionary<string,object> p,string key,float fallback){object o;return p.TryGetValue(key,out o)?Convert.ToSingle(o,System.Globalization.CultureInfo.InvariantCulture):fallback;}
  public static List<LayoutBox> Parse(string json){var root=Store.Json.DeserializeObject(json) as object[];if(root==null)throw new Exception("Choose a JSON file downloaded from Keyboard Layout Editor.");var boxes=new List<LayoutBox>();float y=0;foreach(var rowObject in root){var row=rowObject as object[];if(row==null)continue;float x=0,w=1,h=1;foreach(var item in row){var p=item as Dictionary<string,object>;if(p!=null){if(Number(p,"r",0)!=0||p.ContainsKey("x2")||p.ContainsKey("y2")||p.ContainsKey("w2")||p.ContainsKey("h2"))throw new Exception("This importer supports rectangular, unrotated keys. Remove rotated or secondary key shapes before importing.");x+=Number(p,"x",0);y+=Number(p,"y",0);w=Number(p,"w",w);h=Number(p,"h",h);if(p.ContainsKey("rx")||p.ContainsKey("ry"))throw new Exception("Rotation groups are not supported.");continue;}if(!(item is string))throw new Exception("Invalid KLE key entry.");if(w<=0||h<=0||w>64||h>32||x<0||y<0||x+w>64||y+h>32)throw new Exception("Layout positions must fit within 64 × 32 key units.");boxes.Add(new LayoutBox{X=x,Y=y,W=w,H=h,Label=string.Join("\n",((string)item).Split('\n').Where(t=>!string.IsNullOrWhiteSpace(t)))});x+=w;w=h=1;}y++;}if(boxes.Count==0||boxes.Count>256)throw new Exception("A layout needs 1–256 keys.");return boxes;}
 }
}
