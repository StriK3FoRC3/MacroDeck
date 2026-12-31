using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
namespace MacroDeck {
 public class ShortcutKey {
  public readonly ushort Code;public readonly string Name,Display,Group;
  public ShortcutKey(ushort code,string name,string display,string group){Code=code;Name=name;Display=display;Group=group;}
 }

 // Every selectable keyboard key, in picker order, plus the names the shortcut parser accepts.
 public static class ShortcutKeys {
  [DllImport("user32.dll")]static extern uint MapVirtualKey(uint code,uint mapType);
  public static readonly ushort[] Modifiers={0x11,0x10,0x12,0x5B};
  public static readonly string[] ModifierNames={"Ctrl","Shift","Alt","Win"};
  static readonly Dictionary<string,ushort> names=new Dictionary<string,ushort>(StringComparer.OrdinalIgnoreCase);
  static List<ShortcutKey> all;
  public static IList<ShortcutKey> All{get{Load();return all;}}
  public static bool IsModifier(ushort code){return Array.IndexOf(Modifiers,code)>=0;}
  public static ShortcutKey Find(ushort code){return All.FirstOrDefault(k=>k.Code==code);}
  public static bool TryName(string text,out ushort code){Load();return names.TryGetValue(text,out code);}

  static void Load(){
   if(all!=null)return;var list=new List<ShortcutKey>();
   for(int i='A';i<='Z';i++)Add(list,i,((char)i).ToString(),((char)i).ToString(),"Letters");
   for(int i=0;i<10;i++)Add(list,0x30+i,"D"+i,i.ToString(),"Numbers");
   for(int i=1;i<=24;i++)Add(list,0x6F+i,"F"+i,"F"+i,"Function");
   const string nav="Control and navigation";
   Add(list,0x1B,"Escape","Esc",nav);Add(list,0x09,"Tab","Tab",nav);Add(list,0x14,"CapsLock","Caps Lock",nav);Add(list,0x0D,"Enter","Enter",nav);Add(list,0x20,"Space","Space",nav);Add(list,0x08,"Back","Backspace",nav);
   Add(list,0x2D,"Insert","Insert",nav);Add(list,0x2E,"Delete","Delete",nav);Add(list,0x24,"Home","Home",nav);Add(list,0x23,"End","End",nav);Add(list,0x21,"PageUp","Page Up",nav);Add(list,0x22,"PageDown","Page Down",nav);
   Add(list,0x26,"Up","Up",nav);Add(list,0x28,"Down","Down",nav);Add(list,0x25,"Left","Left",nav);Add(list,0x27,"Right","Right",nav);
   Add(list,0x2C,"PrintScreen","Print Screen",nav);Add(list,0x91,"Scroll","Scroll Lock",nav);Add(list,0x13,"Pause","Pause",nav);Add(list,0x5D,"Apps","Menu key",nav);
   for(int i=0;i<10;i++)Add(list,0x60+i,"NumPad"+i,"Numpad "+i,"Numpad");
   Add(list,0x6A,"Multiply","Numpad *","Numpad");Add(list,0x6B,"Add","Numpad +","Numpad");Add(list,0x6D,"Subtract","Numpad -","Numpad");Add(list,0x6E,"Decimal","Numpad .","Numpad");Add(list,0x6F,"Divide","Numpad /","Numpad");Add(list,0x90,"NumLock","Num Lock","Numpad");
   int symbols=list.Count;
   var oem=new[]{new KeyValuePair<int,string>(0xBA,"Oem1"),new KeyValuePair<int,string>(0xBB,"Oemplus"),new KeyValuePair<int,string>(0xBC,"Oemcomma"),new KeyValuePair<int,string>(0xBD,"OemMinus"),new KeyValuePair<int,string>(0xBE,"OemPeriod"),new KeyValuePair<int,string>(0xBF,"Oem2"),new KeyValuePair<int,string>(0xC0,"Oem3"),new KeyValuePair<int,string>(0xDB,"Oem4"),new KeyValuePair<int,string>(0xDC,"Oem5"),new KeyValuePair<int,string>(0xDD,"Oem6"),new KeyValuePair<int,string>(0xDE,"Oem7"),new KeyValuePair<int,string>(0xDF,"Oem8"),new KeyValuePair<int,string>(0xE2,"Oem102")};
   const string mod="Modifier keys";
   Add(list,0xA0,"LShiftKey","Left Shift",mod);Add(list,0xA1,"RShiftKey","Right Shift",mod);Add(list,0xA2,"LControlKey","Left Ctrl",mod);Add(list,0xA3,"RControlKey","Right Ctrl",mod);Add(list,0xA4,"LMenu","Left Alt",mod);Add(list,0xA5,"RMenu","Right Alt / AltGr",mod);Add(list,0x5C,"RWin","Right Win",mod);
   const string media="Media and browser";
   Add(list,0xAD,"VolumeMute","Volume Mute",media);Add(list,0xAE,"VolumeDown","Volume Down",media);Add(list,0xAF,"VolumeUp","Volume Up",media);Add(list,0xB0,"MediaNextTrack","Next Track",media);Add(list,0xB1,"MediaPreviousTrack","Previous Track",media);Add(list,0xB2,"MediaStop","Media Stop",media);Add(list,0xB3,"MediaPlayPause","Play / Pause",media);
   Add(list,0xA6,"BrowserBack","Browser Back",media);Add(list,0xA7,"BrowserForward","Browser Forward",media);Add(list,0xA8,"BrowserRefresh","Browser Refresh",media);Add(list,0xA9,"BrowserStop","Browser Stop",media);Add(list,0xAA,"BrowserSearch","Browser Search",media);Add(list,0xAB,"BrowserFavorites","Browser Favorites",media);Add(list,0xAC,"BrowserHome","Browser Home",media);
   Add(list,0xB4,"LaunchMail","Launch Mail",media);Add(list,0xB5,"SelectMedia","Select Media",media);Add(list,0xB6,"LaunchApplication1","Launch App 1",media);Add(list,0xB7,"LaunchApplication2","Launch App 2",media);

   Alias(0x11,"Ctrl","Control","Strg");Alias(0x10,"Shift");Alias(0x12,"Alt","Menu");Alias(0x5B,"Win","Windows","LWin");
   Alias(0x1B,"Esc");Alias(0x0D,"Return","Enter");Alias(0x20,"Space","Spacebar");Alias(0x08,"Backspace");Alias(0x2E,"Del");Alias(0x2D,"Ins");Alias(0x21,"PgUp");Alias(0x22,"PgDn");Alias(0x2C,"PrtSc");Alias(0x14,"Caps","CapsLock");Alias(0x90,"NumLock");Alias(0x91,"ScrollLock");Alias(0xA5,"AltGr");
   foreach(var key in list){Alias(key.Code,key.Name);Alias(key.Code,key.Display);}
   // Symbol keys are named after the character they type on the current keyboard layout.
   foreach(var pair in oem)Alias((ushort)pair.Key,pair.Value);
   foreach(var pair in oem){
    string display=LayoutCharacter(pair.Key)??pair.Value;ushort other;
    if(names.TryGetValue(display,out other)&&other!=pair.Key)display+=" ("+pair.Value+")";
    Alias((ushort)pair.Key,display);list.Insert(symbols++,new ShortcutKey((ushort)pair.Key,pair.Value,display,"Symbols"));
   }
   all=list;
  }
  static void Add(List<ShortcutKey> list,int code,string name,string display,string group){list.Add(new ShortcutKey((ushort)code,name,display,group));}
  static void Alias(ushort code,params string[] values){foreach(var value in values)if(!names.ContainsKey(value))names.Add(value,code);}
  static string LayoutCharacter(int code){
   try{char c=(char)(MapVirtualKey((uint)code,2)&0x7FFF);return c==0||char.IsControl(c)||char.IsWhiteSpace(c)?null:c.ToString();}catch(Exception){return null;}
  }
 }

 // Press-to-select field. It takes every key WinForms would otherwise use for dialog navigation.
 public class ShortcutBox:TextBox {
  public event Action<ushort[]> Captured;
  ushort pending,held;bool used,win,done;
  public ShortcutBox(){ReadOnly=true;ShortcutsEnabled=false;TabStop=false;BackColor=Theme.Tile;ForeColor=Theme.Text;BorderStyle=BorderStyle.FixedSingle;Cursor=Cursors.Hand;}
  protected override bool IsInputKey(Keys keyData){return true;}
  protected override bool ProcessCmdKey(ref Message m,Keys keyData){
   if(m.Msg!=0x100&&m.Msg!=0x104)return base.ProcessCmdKey(ref m,keyData);
   Press(keyData&Keys.KeyCode,keyData&Keys.Modifiers);return true;
  }
  protected override void OnKeyDown(KeyEventArgs e){Press(e.KeyCode,e.Modifiers);e.Handled=true;e.SuppressKeyPress=true;}
  protected override void OnKeyUp(KeyEventArgs e){
   Release(e.KeyCode,e.Modifiers);e.Handled=true;e.SuppressKeyPress=true;
   // Once a shortcut is taken, give the focus away, so a following Enter, Esc or Tab does not replace it. Click the box to record again.
   if(done&&(Bit(e.KeyCode)==0||!used)){done=false;var form=FindForm();if(form!=null)form.SelectNextControl(this,true,true,true,true);}
  }
  protected override void OnEnter(EventArgs e){Reset();base.OnEnter(e);}
  protected override void OnLeave(EventArgs e){Reset();base.OnLeave(e);}
  protected override void OnLostFocus(EventArgs e){Reset();base.OnLostFocus(e);}
  void Reset(){pending=held=0;used=win=done=false;}
  static int Bit(Keys code){
   switch(code){
    case Keys.ControlKey:case Keys.LControlKey:case Keys.RControlKey:return 1;
    case Keys.ShiftKey:case Keys.LShiftKey:case Keys.RShiftKey:return 2;
    case Keys.Menu:case Keys.LMenu:case Keys.RMenu:return 4;
    case Keys.LWin:case Keys.RWin:return 8;
    default:return 0;
   }
  }
  static int Bits(Keys modifiers){return((modifiers&Keys.Control)!=0?1:0)|((modifiers&Keys.Shift)!=0?2:0)|((modifiers&Keys.Alt)!=0?4:0);}
  internal void Press(Keys code,Keys modifiers){
   int bit=Bit(code);
   if(bit!=0){if(bit==8)win=true;if(!used)pending|=(ushort)(bit|Bits(modifiers)|(win?8:0));return;}
   if(code==Keys.ProcessKey||code==Keys.Packet||(int)code<7||(int)code>254||(ShortcutKeys.Find((ushort)code)==null&&!Enum.IsDefined(typeof(Keys),code)))return;
   held=(ushort)(Bits(modifiers)|(win?8:0));used=held!=0;pending=0;Commit(held,(ushort)code);done=true;
  }
  internal void Release(Keys code,Keys modifiers){
   // Windows only reports Print Screen when it is released.
   if(code==Keys.PrintScreen){Press(code,modifiers);return;}
   int bit=Bit(code);if(bit==0)return;
   if(bit==8)win=false;
   if(pending!=0&&!used){ushort result=pending;pending=0;Commit(result,0);done=true;}
   if(Bits(modifiers)==0&&!win){used=false;pending=0;}
  }
  void Commit(int bits,ushort key){
   var keys=new List<ushort>();for(int i=0;i<4;i++)if((bits&(1<<i))!=0)keys.Add(ShortcutKeys.Modifiers[i]);
   if(key!=0)keys.Add(key);
   if(Captured!=null)Captured(keys.ToArray());
  }
 }

 public class ModifierToggle:CheckBox {
  public ModifierToggle(){SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer,true);AutoSize=false;Cursor=Cursors.Hand;}
  protected override void OnPaint(PaintEventArgs e){
   var g=e.Graphics;g.Clear(Parent==null?Theme.Bg:Parent.BackColor);
   Theme.RoundedBox(g,new RectangleF(1,1,Width-3,Height-3),4,Checked?Theme.Green:Theme.Tile,Checked||Focused?Theme.Text:Theme.Line,1f);
   TextRenderer.DrawText(g,Text,Font,ClientRectangle,Theme.Text,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);
  }
 }

 // Shortcut field, modifier toggles, key list and Clear. Value is the stored shortcut text.
 public class ShortcutPicker:Panel {
  const string Placeholder="Click here, then press a key";
  readonly ShortcutBox box=new ShortcutBox();readonly ModifierToggle[] toggles=new ModifierToggle[4];readonly ComboBox list;
  string current="";ushort unlisted;bool syncing;
  public event EventHandler ValueChanged;
  public ShortcutPicker(int width){
   Size=new Size(width,108);
   box.SetBounds(0,0,width,29);box.AccessibleName="Shortcut";Controls.Add(box);box.Captured+=keys=>Change(Actions.FormatShortcut(keys));
   for(int i=0;i<4;i++){
    var toggle=new ModifierToggle{Text=ShortcutKeys.ModifierNames[i],AccessibleName=ShortcutKeys.ModifierNames[i]+" modifier",Font=Theme.Font(9),Bounds=new Rectangle(i*(width+4)/4,36,(width+4)/4-4,28)};
    toggle.CheckedChanged+=delegate{if(!syncing)Rebuild();};toggles[i]=toggle;Controls.Add(toggle);
   }
   list=Theme.Combo(0,72,width-76);list.AccessibleName="Shortcut key";list.MaxDropDownItems=10;list.IntegralHeight=false;list.DropDownHeight=264;
   list.Items.Add("(none)");list.Items.AddRange(ShortcutKeys.All.Select(k=>(object)k.Display).ToArray());Controls.Add(list);
   list.SelectedIndexChanged+=delegate{if(!syncing){unlisted=0;Rebuild();}};
   var clear=Theme.Button("Clear",width-70,72,70,false);clear.Height=28;clear.AccessibleName="Clear shortcut";Controls.Add(clear);clear.Click+=delegate{Change("");};
   Show("");
  }
  public string Value{get{return current;}set{if((value??"")!=current)Show(value??"");}}
  void Rebuild(){
   var keys=new List<ushort>();for(int i=0;i<4;i++)if(toggles[i].Checked)keys.Add(ShortcutKeys.Modifiers[i]);
   ushort key=list.SelectedIndex>0?ShortcutKeys.All[list.SelectedIndex-1].Code:unlisted;if(key!=0)keys.Add(key);
   Change(keys.Count==0?"":Actions.FormatShortcut(keys.ToArray()));
  }
  void Change(string next){if(next==current)return;Show(next);if(ValueChanged!=null)ValueChanged(this,EventArgs.Empty);}
  void Show(string value){
   current=value;ushort[] keys=new ushort[0];if(value.Length>0)try{keys=Actions.ParseShortcut(value);}catch(ArgumentException){}
   syncing=true;
   for(int i=0;i<4;i++){toggles[i].Checked=keys.Contains(ShortcutKeys.Modifiers[i]);toggles[i].Invalidate();}
   ushort key=keys.FirstOrDefault(k=>!ShortcutKeys.IsModifier(k));var entry=ShortcutKeys.Find(key);
   unlisted=entry==null?key:(ushort)0;list.SelectedIndex=entry==null?0:ShortcutKeys.All.IndexOf(entry)+1;list.Invalidate();
   syncing=false;
   string text=value.Length==0?Placeholder:Actions.DisplayShortcut(value);
   // Shrink long text so it stays readable inside the field at larger UI scales.
   float size=11;var font=Theme.Font(size);while(size>7&&TextRenderer.MeasureText(text,font).Width>box.Width-4){font.Dispose();font=Theme.Font(--size);}
   box.Font=font;box.ForeColor=value.Length==0?Theme.Muted:Theme.Text;box.Text=text;
  }
 }
}
