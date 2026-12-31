using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Web.Script.Serialization;
using System.Windows.Forms;
namespace MacroDeck {
 public class PadKey {
  bool unmappable;public bool Unmappable {get{return unmappable||string.Equals((ImportedLabel??"").Trim(),"Fn",StringComparison.OrdinalIgnoreCase);}set{unmappable=value;}} public string ImportedLabel {get;set;} public string UnlinkedId {get;set;}
  public int VirtualKey {get;set;} public int ScanCode {get;set;} public int Flags {get;set;}
  public int ConsumerUsage {get;set;} public int Width {get;set;} public bool Spacer {get;set;}
  public PadKey(){Width=1;} public PadKey Copy(){return (PadKey)MemberwiseClone();}
  [ScriptIgnore] public string Id {get{return !string.IsNullOrEmpty(UnlinkedId)?"unlinked:"+UnlinkedId:ConsumerUsage>0?"c:"+ConsumerUsage:ScanCode==0?"v:"+VirtualKey:"s:"+ScanCode+":"+Flags;}}
  [System.Runtime.InteropServices.DllImport("user32.dll")]static extern IntPtr GetKeyboardLayout(uint thread);
  [System.Runtime.InteropServices.DllImport("user32.dll",CharSet=System.Runtime.InteropServices.CharSet.Unicode)]static extern int ToUnicodeEx(uint key,uint scan,byte[] state,System.Text.StringBuilder text,int count,uint flags,IntPtr layout);
  static string Legend(int key,int scan,bool shift,IntPtr layout){var state=new byte[256];if(shift)state[16]=128;var text=new System.Text.StringBuilder(16);int count=ToUnicodeEx((uint)key,(uint)scan,state,text,16,4,layout);return count==0?null:text.ToString().Substring(0,Math.Min(Math.Abs(count),text.Length)).TrimEnd(' ');}
  string PrintedLegends(){var layout=GetKeyboardLayout(0);string normal=Legend(VirtualKey,ScanCode,false,layout),shifted=Legend(VirtualKey,ScanCode,true,layout);return string.IsNullOrEmpty(normal)?null:string.IsNullOrEmpty(shifted)||normal==shifted?normal:shifted+"\n"+normal;}
  [ScriptIgnore] public string Name {get{
   if(!string.IsNullOrEmpty(ImportedLabel)){
    // Recover the primary legends discarded by earlier KLE imports.
    if(!ImportedLabel.Contains("\n")&&ImportedLabel.Length==1){string upper="~!@#$%^&*()_+{}|:\"<>?",lower="`1234567890-=[]\\;'.,/";int index=upper.IndexOf(ImportedLabel);if(index>=0)return ImportedLabel+"\n"+lower[index];}
    return ImportedLabel;
   }
   if(ConsumerUsage>0)return ConsumerKeys.Name(ConsumerUsage);
   if((Flags&2)==0)switch(ScanCode){case 71:return "7\nHome";case 72:return "8\n↑";case 73:return "9\nPgUp";case 75:return "4\n←";case 76:return "5";case 77:return "6\n→";case 79:return "1\nEnd";case 80:return "2\n↓";case 81:return "3\nPgDn";case 82:return "0\nIns";case 83:return ".\nDel";}
   if(VirtualKey>=96&&VirtualKey<=105)return new[]{"0\nIns","1\nEnd","2\n↓","3\nPgDn","4\n←","5","6\n→","7\nHome","8\n↑","9\nPgUp"}[VirtualKey-96];
   switch(VirtualKey){case 107:return "+";case 109:return "−";case 106:return "×";case 111:return "/";case 110:return ".\nDel";case 13:return "Enter";case 144:return "Num Lock";}
   if(VirtualKey>=48&&VirtualKey<=57||VirtualKey>=186&&VirtualKey<=192||VirtualKey>=219&&VirtualKey<=223||VirtualKey==226){string legends=PrintedLegends();if(!string.IsNullOrEmpty(legends))return legends;}
   return ((Keys)VirtualKey).ToString();
  }}
  public bool Matches(PadKey o){return o!=null&&!Unmappable&&!o.Unmappable&&string.IsNullOrEmpty(UnlinkedId)&&string.IsNullOrEmpty(o.UnlinkedId)&&!Spacer&&!o.Spacer&&(ConsumerUsage>0||o.ConsumerUsage>0?ConsumerUsage==o.ConsumerUsage:ScanCode==0||o.ScanCode==0?VirtualKey==o.VirtualKey:Id==o.Id);}
 }
 public class KeyPlacement{public PadKey Key;public float Row,Column,Width,Height=1;public int Index;}
 public class PadLayout {
  public string SelectedProfileName{get;set;}
  public bool IsDraft{get;set;}
  public string Id{get;set;}public string Name{get;set;}public string DevicePath{get;set;}public string DeviceGroup{get;set;}
  public List<LayoutBox> CustomBoxes{get;set;}public List<List<PadKey>> Rows{get;set;}
  public PadLayout(){Id=Guid.NewGuid().ToString("N");Name="My macro pad";DevicePath="";DeviceGroup="";Rows=new List<List<PadKey>>();}
  [ScriptIgnore]public List<PadKey> Keys{get{return Rows.SelectMany(r=>r).Where(k=>!k.Spacer).GroupBy(k=>k.Id).Select(g=>g.First()).ToList();}}
  public List<KeyPlacement> Geometry(){
   if(CustomBoxes!=null){var keys=Keys;if(CustomBoxes.Count!=keys.Count)throw new InvalidDataException("Imported layout geometry does not match its keys.");var placements=new List<KeyPlacement>();for(int i=0;i<keys.Count;i++){var b=CustomBoxes[i];if(b==null||float.IsNaN(b.X+b.Y+b.W+b.H)||b.X<0||b.Y<0||b.W<=0||b.H<=0||b.X+b.W>64||b.Y+b.H>32)throw new InvalidDataException("Invalid imported key geometry.");placements.Add(new KeyPlacement{Index=i,Key=keys[i],Column=b.X,Row=b.Y,Width=b.W,Height=b.H});}return placements;}
   var result=new List<KeyPlacement>();var seen=new Dictionary<string,KeyPlacement>();
   for(int y=0;y<Rows.Count;y++){int x=0;var ids=new HashSet<string>();foreach(var k in Rows[y]){
    if(k.Spacer){x+=k.Width;continue;}if(!ids.Add(k.Id))throw new InvalidDataException("A key cannot appear twice within one row.");KeyPlacement p;
    if(seen.TryGetValue(k.Id,out p)){if(p.Column!=x||p.Width!=k.Width||p.Row+p.Height!=y)throw new InvalidDataException("Tall keys must align in consecutive rows. Use Skip space to align them.");p.Height++;}
    else{p=new KeyPlacement{Key=k,Row=y,Column=x,Width=k.Width,Index=result.Count};seen.Add(k.Id,p);result.Add(p);}x+=k.Width;
   }if(x>64)throw new InvalidDataException("Maximum row width is 64 units.");}return result;
  }
  public void Validate(){
   if(IsDraft){if(string.IsNullOrWhiteSpace(Id)||string.IsNullOrWhiteSpace(Name)||Name.Length>40||Rows==null||Rows.Count!=0||CustomBoxes!=null)throw new InvalidDataException("Invalid empty device page.");return;}
   if(string.IsNullOrWhiteSpace(Id)||string.IsNullOrWhiteSpace(Name)||Name.Length>40||Rows==null||Rows.Count==0||Rows.Count>32||Rows.Any(r=>r==null||r.Count==0||r.Count>64))throw new InvalidDataException("A layout needs a name and 1–32 nonempty rows.");
   if(Rows.SelectMany(r=>r).Any(k=>k==null||k.Width<1||k.Width>2||(!k.Spacer&&string.IsNullOrEmpty(k.UnlinkedId)&&(k.ConsumerUsage>0?k.ConsumerUsage>65535:k.VirtualKey<1||k.VirtualKey>254||k.ScanCode<0||k.ScanCode>65535||(k.Flags&~6)!=0))))throw new InvalidDataException("Invalid key data.");
   if(Keys.Count==0||Keys.Count>256)throw new InvalidDataException("A layout needs 1–256 distinct keys.");Geometry();
  }
 }
 public class LayoutRecorder {
  public List<List<PadKey>> Rows=new List<List<PadKey>>();public string DevicePath="",Message="Press the first key on your macro pad.";
  class Snapshot{public List<List<PadKey>> Rows;public string Device;public bool Next;}
  readonly Stack<Snapshot> history=new Stack<Snapshot>();string lastId;int taps;List<List<PadKey>> beforeSplit;bool nextRow;
  static List<List<PadKey>> Copy(List<List<PadKey>> rows){return rows.Select(r=>r.Select(k=>k.Copy()).ToList()).ToList();}
  bool WithinLimits(List<List<PadKey>> candidate){try{if(candidate.Count>32||candidate.Any(r=>r.Count>64)||candidate.SelectMany(r=>r).Where(k=>!k.Spacer).Select(k=>k.Id).Distinct().Count()>256)throw new InvalidDataException("Layout limit reached.");new PadLayout{Rows=candidate}.Geometry();return true;}catch(InvalidDataException ex){Message=ex.Message;return false;}}
  void Save(){history.Push(new Snapshot{Rows=Copy(Rows),Device=DevicePath,Next=nextRow});}
  public bool Press(string device,PadKey source){
   if(string.IsNullOrEmpty(device)||source==null)return false;
   if(DevicePath.Length>0&&!DeviceIdentity.Same(DevicePath,device)){Message="Ignored another device. Continue on your selected pad.";return false;}
   if(lastId==source.Id&&!nextRow&&Rows.Count>0){
    if(taps==1){var candidate=Copy(Rows);var row=candidate.Last();if(row.Count>1){var k=row.Last();row.RemoveAt(row.Count-1);candidate.Add(new List<PadKey>{k});}if(!WithinLimits(candidate))return false;Save();beforeSplit=Copy(Rows);Rows=candidate;taps=2;Message="New row started. Press once more for a wide key in its ORIGINAL row.";return true;}
    if(taps==2){var candidate=Copy(beforeSplit);candidate.Last().Last().Width=2;if(!WithinLimits(candidate))return false;Save();Rows=candidate;taps=3;Message=source.Name+" is two keys wide in its original row.";return true;}
    Message="Already wide. Press the next key or click New row.";return false;
   }
   var before=Copy(Rows);bool pending=nextRow;Save();if(DevicePath.Length==0)DevicePath=device;
   if(Rows.Count==0||nextRow){Rows.Add(new List<PadKey>());nextRow=false;}
   var existing=Rows.SelectMany(r=>r).FirstOrDefault(k=>!k.Spacer&&k.Id==source.Id);var rowNow=Rows.Last();
   if(rowNow.Any(k=>!k.Spacer&&k.Id==source.Id)){Rows=before;nextRow=pending;history.Pop();lastId=null;Message="Already in this row. Click New row before repeating a tall key.";return false;}
   rowNow.Add(existing==null?source.Copy():existing.Copy());
   try{new PadLayout{Rows=Rows}.Geometry();if(Rows.Count>32||Rows.SelectMany(r=>r).Where(k=>!k.Spacer).Select(k=>k.Id).Distinct().Count()>256)throw new InvalidDataException("Layout limit reached.");}
   catch(Exception ex){Rows=before;nextRow=pending;history.Pop();Message=ex.Message;return false;}
   if(existing!=null){lastId=null;taps=0;Message=source.Name+" now spans both rows.";}
   else{lastId=source.Id;taps=1;beforeSplit=null;Message="Added "+source.Name+". Twice = new row; three times = wide in this row.";}return true;
  }
  public void AddFn(){var candidate=Copy(Rows);if(candidate.Count==0||nextRow)candidate.Add(new List<PadKey>());candidate.Last().Add(new PadKey{ImportedLabel="Fn",UnlinkedId=Guid.NewGuid().ToString("N"),Unmappable=true});if(!WithinLimits(candidate))return;Save();Rows=candidate;nextRow=false;lastId=null;taps=0;Message="Added Fn. This key can't be mapped.";}
  public void NewRow(){if(Rows.Count==0||nextRow)return;Save();nextRow=true;lastId=null;taps=0;Message="Next key starts a new row. Three presses will make it wide here.";}
  public void Skip(){var candidate=Copy(Rows);if(candidate.Count==0||nextRow)candidate.Add(new List<PadKey>());candidate.Last().Add(new PadKey{Spacer=true});if(!WithinLimits(candidate))return;Save();Rows=candidate;nextRow=false;lastId=null;taps=0;Message="Skipped one position in this row.";}
  public void Undo(){if(history.Count==0)return;var s=history.Pop();Rows=s.Rows;DevicePath=s.Device;nextRow=s.Next;lastId=null;taps=0;beforeSplit=null;Message="Last step undone.";}
  public void Reset(){Rows.Clear();history.Clear();DevicePath="";lastId=null;taps=0;nextRow=false;beforeSplit=null;Message="Press the first key on your macro pad.";}
  public PadLayout Finish(string name){var l=new PadLayout{Name=(name??"").Trim(),DevicePath=DevicePath,DeviceGroup=DeviceIdentity.Group(DevicePath),Rows=Copy(Rows)};l.Validate();if(DevicePath.Length==0)throw new InvalidDataException("Record a device first.");return l;}
 }
 public class RawPressGate {
  readonly Dictionary<string,HashSet<string>> held=new Dictionary<string,HashSet<string>>(StringComparer.OrdinalIgnoreCase);
  public bool Process(string d,PadKey k,bool down){HashSet<string> keys;if(!held.TryGetValue(d,out keys)){keys=new HashSet<string>();held[d]=keys;}if(!down){keys.Remove(k.Id);return false;}return keys.Add(k.Id);}
  public void Remove(string d){held.Remove(d);}
 }
 public static class Layouts {
  public static PadLayout Current(Settings s){return s.Layouts.FirstOrDefault(l=>l.Id==s.Profiles[s.ActiveProfile].LayoutId);}
  public static void Migrate(Settings s){
   if(s.Version==1){if(s.Profiles==null||s.Profiles.Count==0||s.Profiles.Any(p=>p==null||p.Keys==null||p.Keys.Count!=12))throw new InvalidDataException("Invalid legacy profiles.");int columns=s.Columns==4?4:3;var l=new PadLayout{Name="Original F13–F24"};for(int r=0;r<12/columns;r++)l.Rows.Add(Enumerable.Range(r*columns,columns).Select(i=>new PadKey{VirtualKey=124+i}).ToList());s.Layouts=new List<PadLayout>{l};foreach(var p in s.Profiles){p.LayoutId=l.Id;foreach(var b in p.Keys)if(b!=null&&b.Action=="Disable key")b.Action="Default";}s.Version=2;}
   if(s.Version==2){foreach(var l in s.Layouts){l.DeviceGroup=DeviceIdentity.Group(l.DevicePath);foreach(var k in l.Rows.SelectMany(r=>r))k.Width=1;}s.Version=3;}
  }
  public static List<Binding> Remap(PadLayout b,PadLayout a,List<Binding> bindings){var old=b.Keys;return a.Keys.Select(k=>{int i=old.FindIndex(o=>o.Matches(k));return i<0?new Binding():bindings[i].Copy();}).ToList();}
  public static int Find(PadLayout l,string d,PadKey k){if(l==null||string.IsNullOrEmpty(l.DevicePath)||!(string.Equals(l.DevicePath,d,StringComparison.OrdinalIgnoreCase)||(!string.IsNullOrEmpty(l.DeviceGroup)&&l.DeviceGroup==DeviceIdentity.Group(d))))return -1;return l.Keys.FindIndex(x=>x.Matches(k));}
 }
 public static class ConsumerKeys {
  public static string Name(int u){switch(u){case 0xCD:return "Play / pause";case 0xB5:return "Next track";case 0xB6:return "Previous track";case 0xB7:return "Stop";case 0xE2:return "Mute";case 0xE9:return "Volume +";case 0xEA:return "Volume −";case 0xB0:return "Play";case 0xB1:return "Pause";default:return "Media "+u.ToString("X");}}
 }
}
