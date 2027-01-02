using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
namespace MacroDeck {
 public class MacroRecordingOptions {
  public int StartDelay {get;set;}
  public int Shortcut {get;set;}
  public string DelayMode {get;set;}
  public int FixedDelay {get;set;}
  public int RandomMinimum {get;set;}
  public int RandomMaximum {get;set;}
  public MacroRecordingOptions(){DelayMode="Recorded";FixedDelay=100;RandomMinimum=200;RandomMaximum=500;}
  public MacroRecordingOptions Copy(){return (MacroRecordingOptions)MemberwiseClone();}
  public void Validate(){if(StartDelay<0||StartDelay>60000||!new[]{"Recorded","Fixed","Random","None"}.Contains(DelayMode)||FixedDelay<0||FixedDelay>60000||RandomMinimum<0||RandomMaximum>60000||RandomMaximum<RandomMinimum||!ValidShortcut(Shortcut))throw new ArgumentException("Invalid macro recording settings.");}
  public int DelayFor(long elapsed,Random random){if(DelayMode=="None")return 0;if(DelayMode=="Fixed")return FixedDelay;if(DelayMode=="Random")return random.Next(RandomMinimum,RandomMaximum+1);return (int)Math.Min(60000,Math.Max(0,elapsed));}
  public static int NormalizeKey(int key){return key==160||key==161?16:key==162||key==163?17:key==164||key==165?18:key;}
  public static bool IsModifier(int key){key=NormalizeKey(key);return key==16||key==17||key==18||key==91||key==92;}
  public static bool ValidShortcut(int shortcut){if(shortcut==0)return true;int key=shortcut&(int)Keys.KeyCode;int modifiers=shortcut&(int)Keys.Modifiers;return (shortcut&~((int)Keys.Control|(int)Keys.Alt|(int)Keys.Shift|255))==0&&key>=8&&key<=254&&!IsModifier(key)&&((key>=(int)Keys.F1&&key<=(int)Keys.F24)||(modifiers&((int)Keys.Control|(int)Keys.Alt))!=0);}
  public static string ShortcutText(int shortcut){if(shortcut==0)return "";var keys=(Keys)shortcut;return ((keys&Keys.Control)!=0?"Ctrl + ":"")+((keys&Keys.Alt)!=0?"Alt + ":"")+((keys&Keys.Shift)!=0?"Shift + ":"")+(keys&Keys.KeyCode).ToString();}
 }
 public class RecordingChoice:RadioButton {
  public RecordingChoice(){SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer,true);Font=Theme.Font(9);Cursor=Cursors.Hand;}
  protected override void OnPaint(PaintEventArgs e){var g=e.Graphics;g.Clear(BackColor);g.SmoothingMode=SmoothingMode.AntiAlias;using(var pen=new Pen(Focused?Theme.Green:Theme.Muted,1))g.DrawEllipse(pen,1,Height/2-9,18,18);if(Checked)using(var brush=new SolidBrush(Theme.Green))g.FillEllipse(brush,5,Height/2-5,10,10);TextRenderer.DrawText(g,Text,Font,new Rectangle(30,0,Math.Max(1,Width-30),Height),Enabled?Theme.Text:Theme.Muted,TextFormatFlags.Left|TextFormatFlags.VerticalCenter);}
 }
 public class RecordingDelayInput:TextBox {
  decimal number;bool updating;public event EventHandler ValueChanged;
  public decimal Value {get{return number;}set{if(value<0||value>60)throw new ArgumentOutOfRangeException("value");bool changed=number!=value;number=value;updating=true;Text=value.ToString("0.###");ForeColor=Theme.Text;updating=false;if(changed&&ValueChanged!=null)ValueChanged(this,EventArgs.Empty);}}
  protected override void OnTextChanged(EventArgs e){base.OnTextChanged(e);if(updating)return;decimal parsed;var style=System.Globalization.NumberStyles.AllowDecimalPoint|System.Globalization.NumberStyles.AllowLeadingSign|System.Globalization.NumberStyles.AllowLeadingWhite|System.Globalization.NumberStyles.AllowTrailingWhite;bool valid=decimal.TryParse(Text,style,System.Globalization.CultureInfo.CurrentCulture,out parsed)||decimal.TryParse(Text,style,System.Globalization.CultureInfo.InvariantCulture,out parsed);if(!valid||parsed<0||parsed>60){ForeColor=Theme.Danger;return;}ForeColor=Theme.Text;}
  public void Commit(){decimal parsed;var style=System.Globalization.NumberStyles.AllowDecimalPoint|System.Globalization.NumberStyles.AllowLeadingSign|System.Globalization.NumberStyles.AllowLeadingWhite|System.Globalization.NumberStyles.AllowTrailingWhite;if((decimal.TryParse(Text,style,System.Globalization.CultureInfo.CurrentCulture,out parsed)||decimal.TryParse(Text,style,System.Globalization.CultureInfo.InvariantCulture,out parsed))&&parsed>=0&&parsed<=60)Value=decimal.Round(parsed,3);else Value=number;}
  protected override void OnLeave(EventArgs e){Commit();base.OnLeave(e);}
  protected override void OnKeyDown(KeyEventArgs e){if(e.KeyCode==Keys.Enter){Commit();e.SuppressKeyPress=true;}if(e.KeyCode==Keys.Up||e.KeyCode==Keys.Down){Value=Math.Max(0,Math.Min(60,number+(e.KeyCode==Keys.Up?.01M:-.01M)));e.SuppressKeyPress=true;}base.OnKeyDown(e);}
 }
 public class RecordingOptionsView:UserControl {
  readonly Action<MacroRecordingOptions> changed;MacroRecordingOptions value;bool loading;
  Panel content;ComboBox start;TextBox shortcut;RecordingChoice recorded,fixedMode,randomMode,none;RecordingDelayInput fixedDelay,minimum,maximum;
  public RecordingOptionsView(MacroRecordingOptions options,Action<MacroRecordingOptions> onChanged){changed=onChanged;Size=new Size(270,398);BackColor=Theme.Tile;AutoScroll=true;Theme.DarkScrollBars(this);
   content=new Panel{Location=Point.Empty,Size=new Size(268,396),BackColor=Theme.Tile};Controls.Add(content);
   content.Controls.Add(Theme.Label("START DELAY",18,14,150,30,9,Theme.Text));start=Theme.Combo(174,14,76);start.Font=Theme.Font(9);start.AccessibleName="Recording start delay";foreach(int seconds in new[]{0,1,2,3,5,10,30,60})start.Items.Add(seconds+"s");content.Controls.Add(start);
   Line(58);content.Controls.Add(Theme.Label("SHORTCUT KEY",18,68,232,24,9,Theme.Text));shortcut=Theme.TextBox(18,98,232);shortcut.Font=Theme.Font(10);shortcut.ReadOnly=true;shortcut.AccessibleName="Recording shortcut";content.Controls.Add(shortcut);content.Controls.Add(Theme.Label("Start/stop on this page.\nF1-F24 or Ctrl/Alt + key. Backspace clears.",18,128,232,32,8,Theme.Muted));
   Line(170);content.Controls.Add(Theme.Label("DELAY SETTINGS",18,180,232,24,9,Theme.Text));recorded=Choice("Record delay",208,"Recorded");fixedMode=Choice("",244,"Fixed");fixedMode.AccessibleName="Fixed delay";fixedMode.Width=22;fixedDelay=Number(46,246,78,"Fixed recording delay");content.Controls.Add(Theme.Label("sec delay",132,244,116,26,9,Theme.Text));randomMode=Choice("Randomized delay",282,"Random");minimum=Number(46,318,74,"Minimum randomized delay");maximum=Number(144,318,74,"Maximum randomized delay");content.Controls.Add(Theme.Label("-",126,316,16,26,9,Theme.Muted));content.Controls.Add(Theme.Label("secs",224,316,38,26,9,Theme.Text));none=Choice("No delay",356,"None");
   start.SelectedIndexChanged+=delegate{Publish();};shortcut.KeyDown+=delegate(object sender,KeyEventArgs e){e.SuppressKeyPress=true;e.Handled=true;if(e.KeyCode==Keys.Back||e.KeyCode==Keys.Delete){value.Shortcut=0;shortcut.Text="";Publish();return;}if(MacroRecordingOptions.ValidShortcut((int)e.KeyData)){value.Shortcut=(int)e.KeyData;shortcut.Text=MacroRecordingOptions.ShortcutText(value.Shortcut);Publish();}};
   fixedDelay.ValueChanged+=delegate{Publish();};minimum.ValueChanged+=delegate{if(loading)return;loading=true;if(maximum.Value<minimum.Value)maximum.Value=minimum.Value;loading=false;Publish();};maximum.ValueChanged+=delegate{if(loading)return;loading=true;if(minimum.Value>maximum.Value)minimum.Value=maximum.Value;loading=false;Publish();};LoadOptions(options);
  }
  void Line(int y){content.Controls.Add(new Panel{Bounds=new Rectangle(18,y,232,1),BackColor=Color.FromArgb(80,80,80)});}
  RecordingChoice Choice(string label,int y,string mode){var radio=new RecordingChoice{Text=label,Bounds=new Rectangle(18,y,232,28),BackColor=Theme.Tile,Tag=mode,AccessibleName=label};content.Controls.Add(radio);radio.CheckedChanged+=delegate{if(radio.Checked)Publish();};return radio;}
  RecordingDelayInput Number(int x,int y,int w,string accessible){var number=new RecordingDelayInput{Bounds=new Rectangle(x,y,w,25),MaxLength=8,BackColor=Theme.Panel,ForeColor=Theme.Text,Font=Theme.Font(9),BorderStyle=BorderStyle.FixedSingle,AccessibleName=accessible};content.Controls.Add(number);number.BringToFront();return number;}
  internal void LoadOptions(MacroRecordingOptions options){loading=true;value=options.Copy();string delay=(value.StartDelay/1000.0).ToString("0.###")+"s";if(!start.Items.Contains(delay))start.Items.Add(delay);start.SelectedItem=delay;shortcut.Text=MacroRecordingOptions.ShortcutText(value.Shortcut);recorded.Checked=value.DelayMode=="Recorded";fixedMode.Checked=value.DelayMode=="Fixed";randomMode.Checked=value.DelayMode=="Random";none.Checked=value.DelayMode=="None";fixedDelay.Value=value.FixedDelay/1000M;minimum.Value=value.RandomMinimum/1000M;maximum.Value=value.RandomMaximum/1000M;EnableInputs();loading=false;}
  internal void CommitInputs(){fixedDelay.Commit();minimum.Commit();maximum.Commit();}
  void EnableInputs(){fixedDelay.Enabled=fixedMode.Checked;minimum.Enabled=maximum.Enabled=randomMode.Checked;}
  void Publish(){if(loading)return;value.StartDelay=(int)(double.Parse(start.SelectedItem.ToString().TrimEnd('s'))*1000);value.DelayMode=recorded.Checked?"Recorded":fixedMode.Checked?"Fixed":randomMode.Checked?"Random":"None";value.FixedDelay=(int)(fixedDelay.Value*1000);value.RandomMinimum=(int)(minimum.Value*1000);value.RandomMaximum=(int)(maximum.Value*1000);EnableInputs();changed(value.Copy());}
 }
}
