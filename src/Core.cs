using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace MacroDeck {
    public class Binding {
        public string IconData {get;set;}
        public bool MacroHoldKey {get;set;}
        [ScriptIgnore] public string RuntimeKey {get;set;}
        public string AudioDeviceName {get;set;}
        public bool NotifyOnAction {get;set;}
        public bool AudioCapture {get;set;}
        public string Label { get; set; }
        public string Action { get; set; }
        public string Value { get; set; }
        public string Arguments { get; set; }
        public string WorkingDirectory { get; set; }
        public Binding() { Label = ""; Action = "Default"; Value = ""; Arguments = ""; WorkingDirectory = ""; }
        public Binding Copy() { return (Binding)MemberwiseClone(); }
    }
    public class Profile {
        public string Name { get; set; }
        public string LayoutId { get; set; }
        public List<Binding> Keys { get; set; }
        public Profile() { Name = "Default"; LayoutId=""; Keys = new List<Binding>(); }
    }
    public class Settings {
        public List<MacroDefinition> Macros {get;set;}
        public MacroRecordingOptions MacroRecording {get;set;}
        public int Version { get; set; }
        public int ActiveProfile { get; set; }
        public int Columns { get; set; }
        public bool DriverEnabled { get; set; }
        public bool CloseToTray { get; set; }
        public int WindowWidth{get;set;}public int WindowHeight{get;set;}public bool WindowMaximized{get;set;}
        public string AccentColor{get;set;}public int UiScale{get;set;}public bool HoverInfo{get;set;}public int HoverSize{get;set;}public int HoverSizeVersion{get;set;}public bool AutoBackups{get;set;}public int BackupCount{get;set;}public bool ConnectionNotifications{get;set;}public bool ErrorNotifications{get;set;}
        public bool MacrosEnabled {get;set;}
        /* The Macros tab comes after this many device tabs. */
        public int MacroTabIndex{get;set;}
        /* Layout ids in the order of the device tabs; ids not listed come last. Layouts keeps its own order, which decides who gets a shared pad. */
        public List<string> TabOrder{get;set;}
        public bool StartWithWindows {get;set;}
        public bool StartMinimized { get; set; }
        public int ChatterFilterMs {get;set;}
        public List<Profile> Profiles { get; set; }
        public List<PadLayout> Layouts { get; set; }
        public Settings() { WindowWidth=891;WindowHeight=517;AccentColor="#8000FF";UiScale=100;HoverInfo=true;HoverSize=100;HoverSizeVersion=1;AutoBackups=true;BackupCount=5;ErrorNotifications=true;Macros=new List<MacroDefinition>();MacroRecording=new MacroRecordingOptions(); Version = 3; Columns = 3; CloseToTray = true; Profiles = new List<Profile> { new Profile() }; Layouts=new List<PadLayout>(); TabOrder=new List<string>(); }
    }
    public static class Store {
        public static string Folder = AppDomain.CurrentDomain.BaseDirectory;
        public static string FilePath { get { return Path.Combine(Folder, "MacroDeck.json"); } }
        public static JavaScriptSerializer Json = new JavaScriptSerializer { MaxJsonLength = 16777216 };
        public static bool Migrated;
        public static Settings Load() {
            Migrated=false;
            if (!File.Exists(FilePath)) return new Settings();
            Settings value = Json.Deserialize<Settings>(File.ReadAllText(FilePath, Encoding.UTF8));
            if(value==null) throw new InvalidDataException("Empty configuration.");
            NormalizeHoverSize(value,File.ReadAllText(FilePath,Encoding.UTF8));
            value.ChatterFilterMs=Math.Max(0,Math.Min(200,value.ChatterFilterMs));
            foreach(var profile in value.Profiles??new List<Profile>())if(profile!=null)foreach(var binding in profile.Keys??new List<Binding>())if(binding!=null)binding.Action=Actions.Normalize(binding.Action);
            Migrated=value.Version==1 || value.Version==2; Layouts.Migrate(value); Validate(value); value.MacroTabIndex=Math.Max(0,Math.Min(value.Layouts.Count,value.MacroTabIndex)); return value;
        }
        public static void NormalizeHoverSize(Settings settings,string json){if(json.IndexOf("\"HoverSizeVersion\"",StringComparison.Ordinal)<0){if(json.IndexOf("\"HoverSize\"",StringComparison.Ordinal)>=0)settings.HoverSize=Math.Max(50,Math.Min(200,(int)Math.Round(settings.HoverSize/0.8/5)*5));settings.HoverSizeVersion=1;}}
        public static void Validate(Settings value) {
            if (value == null || value.Version != 3 || value.Profiles == null || value.Profiles.Count == 0 || value.Layouts==null) throw new InvalidDataException("This configuration is empty or uses an unsupported version.");
            if (value.ActiveProfile < 0 || value.ActiveProfile >= value.Profiles.Count) throw new InvalidDataException("The active profile is invalid.");
            if(value.UiScale<80||value.UiScale>150||value.HoverSize<50||value.HoverSize>200||value.BackupCount<1||value.BackupCount>20)throw new InvalidDataException("Invalid appearance or backup settings.");
            int accent;if(value.AccentColor==null||value.AccentColor.Length!=7||value.AccentColor[0]!='#'||!int.TryParse(value.AccentColor.Substring(1),System.Globalization.NumberStyles.HexNumber,System.Globalization.CultureInfo.InvariantCulture,out accent))throw new InvalidDataException("Invalid accent color.");
            if(value.Macros==null)value.Macros=new List<MacroDefinition>();
            if(value.MacroRecording==null)value.MacroRecording=new MacroRecordingOptions();value.MacroRecording.Validate();
            if(value.Macros.Any(m=>m==null||string.IsNullOrWhiteSpace(m.Name)||m.Name.Length>40||m.Steps==null||m.Steps.Count>2000||m.Steps.Any(k=>!MacroSupport.ValidStep(k)))||value.Macros.Select(m=>m.Name).Distinct().Count()!=value.Macros.Count)throw new InvalidDataException("Invalid macro definition.");
            MacroSupport.ValidateReferences(value.Macros);
            if (value.Columns != 3 && value.Columns != 4) value.Columns = 3;
            foreach(PadLayout layout in value.Layouts) { if(layout==null) throw new InvalidDataException("Missing layout."); layout.Validate(); }
            if(value.Layouts.Select(l=>l.Id).Distinct().Count()!=value.Layouts.Count) throw new InvalidDataException("Duplicate layout identifiers.");
            foreach (Profile p in value.Profiles) {
                if (p == null || string.IsNullOrWhiteSpace(p.Name) || p.Keys == null || p.Keys.Any(k => k == null)) throw new InvalidDataException("Invalid profile.");
                PadLayout layout=value.Layouts.FirstOrDefault(l=>l.Id==p.LayoutId);
                if(layout==null ? (value.Layouts.Count!=0 || p.Keys.Count!=0 || !string.IsNullOrEmpty(p.LayoutId)) : p.Keys.Count!=layout.Keys.Count) throw new InvalidDataException("Profile keys do not match the recorded layout.");
                foreach (Binding b in p.Keys){Actions.Validate(b);if(b.IconData!=null&&b.IconData.Length>65536)throw new InvalidDataException("Key icon is too large.");}
            }
        }
        public static void Save(Settings value) {
            Validate(value);
            string serialized=Json.Serialize(value);if(File.Exists(FilePath)&&File.ReadAllText(FilePath,Encoding.UTF8)==serialized)return;
            if(value.AutoBackups&&File.Exists(FilePath)){string directory=Path.Combine(Folder,"Backups");Directory.CreateDirectory(directory);File.Copy(FilePath,Path.Combine(directory,"MacroDeck-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fffffff")+"-"+Guid.NewGuid().ToString("N")+".json"));foreach(var old in new DirectoryInfo(directory).GetFiles("MacroDeck-*.json").OrderByDescending(f=>f.Name).Skip(value.BackupCount))old.Delete();}
            string temp = FilePath + ".tmp";
            try {
                using (FileStream stream = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None)) {
                    byte[] bytes = Encoding.UTF8.GetBytes(serialized); stream.Write(bytes, 0, bytes.Length); stream.Flush(true);
                }
                if (File.Exists(FilePath)) File.Replace(temp, FilePath, FilePath + ".bak");
                else File.Move(temp, FilePath);
            } finally { if (File.Exists(temp)) File.Delete(temp); }
        }
    }
    /* Paste Text borrows the clipboard: keep a copy of what was there and put it back once the target has had time to read ours. UI (STA) thread only. */
    static class PasteClipboard {
        const long Limit=40L*1024*1024;
        static DataObject original;static string pasted;static Timer timer;
        public static void SetText(string text){
            var keep=timer!=null&&timer.Enabled&&Holds(pasted)?original:Snapshot();
            Clipboard.SetText(text);
            original=keep;pasted=text;
            if(timer==null){timer=new Timer{Interval=400};timer.Tick+=delegate{Restore();};}
            timer.Stop();if(original!=null)timer.Start();
        }
        static bool Holds(string text){try{return Clipboard.ContainsText()&&Clipboard.GetText()==text;}catch(Exception){return false;}}
        /* Only these plain formats are kept, and only as raw bytes: DataObject.GetData can deserialize .NET objects that another program or a web page put on the clipboard. */
        static readonly string[] Contents={DataFormats.UnicodeText,DataFormats.Rtf,DataFormats.Html,DataFormats.CommaSeparatedValue,DataFormats.FileDrop,DataFormats.Dib,"PNG","image/png"};
        static readonly string[] Details={DataFormats.Locale,"Preferred DropEffect"};
        /* Password managers set these to stay out of the clipboard history and cloud sync. */
        static readonly string[] Privacy={"ExcludeClipboardContentFromMonitorProcessing","CanIncludeInClipboardHistory","CanUploadToCloudClipboard","Clipboard Viewer Ignore"};
        [DllImport("user32.dll")] static extern bool OpenClipboard(IntPtr owner);
        [DllImport("user32.dll")] static extern bool CloseClipboard();
        [DllImport("user32.dll")] static extern uint EnumClipboardFormats(uint previous);
        [DllImport("user32.dll")] static extern bool IsClipboardFormatAvailable(uint format);
        [DllImport("user32.dll")] static extern IntPtr GetClipboardData(uint format);
        [DllImport("kernel32.dll")] static extern IntPtr GlobalLock(IntPtr handle);
        [DllImport("kernel32.dll")] static extern bool GlobalUnlock(IntPtr handle);
        [DllImport("kernel32.dll")] static extern UIntPtr GlobalSize(IntPtr handle);
        static bool Add(DataObject copy,string name,ref long size){
            uint id=(ushort)DataFormats.GetFormat(name).Id;if(!IsClipboardFormatAvailable(id))return false;
            IntPtr handle=GetClipboardData(id);long length=handle==IntPtr.Zero?0:(long)GlobalSize(handle).ToUInt64();
            if(length==0)return false;
            size+=length;if(size>Limit)return false;
            IntPtr source=GlobalLock(handle);if(source==IntPtr.Zero)return false;
            var bytes=new byte[(int)length];try{Marshal.Copy(source,bytes,0,bytes.Length);}finally{GlobalUnlock(handle);}
            copy.SetData(name,false,new MemoryStream(bytes));return true;
        }
        /* A copy with no formats means the clipboard was empty; null means it could not be copied, so nothing is restored. */
        static DataObject Snapshot(){
            bool open=false;
            try{
                for(int i=0;i<10&&!(open=OpenClipboard(IntPtr.Zero));i++)System.Threading.Thread.Sleep(10);
                if(!open)return null;
                /* OLE adds two formats of its own even to an emptied clipboard. */
                var copy=new DataObject();uint format=0;bool empty=true;while(empty&&(format=EnumClipboardFormats(format))!=0)empty=format==(ushort)DataFormats.GetFormat("DataObject").Id||format==(ushort)DataFormats.GetFormat("Ole Private Data").Id;
                if(empty)return copy;
                long size=0;bool any=false;foreach(var name in Contents)any|=Add(copy,name,ref size);
                foreach(var name in Details)Add(copy,name,ref size);
                foreach(var name in Privacy)if(IsClipboardFormatAvailable((ushort)DataFormats.GetFormat(name).Id)&&!Add(copy,name,ref size))copy.SetData(name,false,new MemoryStream(new byte[4]));
                return any&&size<=Limit?copy:null;
            }catch(Exception){return null;}finally{if(open)CloseClipboard();}
        }
        static void Restore(){
            timer.Stop();var data=original;original=null;
            if(data==null||!Holds(pasted))return;
            try{if(data.GetFormats(false).Length==0)Clipboard.Clear();else Clipboard.SetDataObject(data,true);}catch(Exception){}
        }
    }

    public static class Actions {
        public static readonly string[] Types = { "Default", "Keyboard function", "Mouse function", "Macro", "Start Program", "Media key", "Audio device", "Paste Text", "Disable" };
        public static List<MacroDefinition> Macros=new List<MacroDefinition>();
        public static string Normalize(string action){switch(action){case "Pass through":return "Default";case "Keyboard shortcut":return "Keyboard function";case "Launch program":return "Start Program";case "Media control":return "Media key";case "Type text":return "Paste Text";default:return action;}}
        public static readonly Dictionary<string, ushort> Media = new Dictionary<string, ushort> {
            { "Play / pause", 0xB3 }, { "Next track", 0xB0 }, { "Previous track", 0xB1 }, { "Stop playback", 0xB2 },
            { "Volume up", 0xAF }, { "Volume down", 0xAE }, { "Mute / unmute", 0xAD }
        };
        public static ushort[] ParseShortcut(string text) {
            if (string.IsNullOrWhiteSpace(text)) throw new ArgumentException("Choose a shortcut key.");
            if (text.Length > 200) throw new ArgumentException("The shortcut is too long.");
            List<ushort> keys = new List<ushort>(); string rest = text.Trim();
            while (rest != null) {
                // Some key names contain '+' ("Numpad +", "+"), so try the whole remainder before splitting it.
                ushort key;
                if (ShortcutKeys.TryName(rest, out key)) rest = null;
                else {
                    string p = rest; int plus = rest.IndexOf('+');
                    if (plus >= 0) { p = rest.Substring(0, plus).Trim(); rest = rest.Substring(plus + 1).Trim(); }
                    else rest = null;
                    key = ShortcutKeyCode(p);
                }
                if (keys.Contains(key)) throw new ArgumentException("A shortcut cannot contain the same key twice.");
                keys.Add(key);
            }
            if (keys.Count > 5 || keys.Take(keys.Count - 1).Any(k => !ShortcutKeys.IsModifier(k))) throw new ArgumentException("Use modifiers followed by one key, for example Ctrl+Shift+S.");
            return keys.ToArray();
        }
        static ushort ShortcutKeyCode(string p) {
            ushort key;
            if (p.Length == 1 && p[0] >= '0' && p[0] <= '9') return (ushort)p[0];
            if (ShortcutKeys.TryName(p, out key)) return key;
            string name = Enum.GetNames(typeof(Keys)).FirstOrDefault(n => n.Equals(p, StringComparison.OrdinalIgnoreCase));
            if (name == null) throw new ArgumentException("Unknown shortcut key: " + p);
            int code = (int)(Keys)Enum.Parse(typeof(Keys), name);
            if (code < 7 || code > 254) throw new ArgumentException("Choose a regular keyboard key for the shortcut.");
            return (ushort)code;
        }
        // Stored form: modifiers in a fixed order, then the key's stored name.
        public static string FormatShortcut(ushort[] keys) { return JoinShortcut(keys, "+", false); }
        public static string DisplayShortcut(string value) {
            try { return JoinShortcut(ParseShortcut(value), " + ", true); } catch (ArgumentException) { return value; }
        }
        static string JoinShortcut(ushort[] keys, string separator, bool display) {
            List<string> parts = new List<string>();
            for (int i = 0; i < ShortcutKeys.Modifiers.Length; i++) if (keys.Contains(ShortcutKeys.Modifiers[i])) parts.Add(ShortcutKeys.ModifierNames[i]);
            foreach (ushort code in keys) {
                if (ShortcutKeys.IsModifier(code)) continue;
                ShortcutKey key = ShortcutKeys.Find(code);
                parts.Add(key == null ? ((Keys)code).ToString() : display ? key.Display : key.Name);
            }
            return string.Join(separator, parts.ToArray());
        }
        public static void Validate(Binding b) {
            if (!Types.Contains(b.Action)&&b.Action!="Open website"&&b.Action!="Open folder") throw new ArgumentException("Unknown action type.");
            if ((b.Label ?? "").Length > 40) throw new ArgumentException("Use a button label of 40 characters or fewer.");
            if (b.Action == "Media key" && !Media.ContainsKey(b.Value ?? "")) throw new ArgumentException("Choose a media control.");
            if (b.Action == "Keyboard function") ParseShortcut(b.Value);
            if(b.Action=="Audio device"&&string.IsNullOrWhiteSpace(b.Value))throw new ArgumentException("Choose an audio device.");
            if(b.Action=="Mouse function"&&!MacroSupport.MouseNames.Contains(b.Value))throw new ArgumentException("Choose a mouse function.");
            if(b.Action=="Macro"&&b.MacroHoldKey)HoldKeys.Parse(b.Value);
            if(b.Action=="Macro"&&string.IsNullOrWhiteSpace(b.Value))throw new ArgumentException("Choose a macro.");
            if (b.Action == "Open website") {
                Uri u; if (!Uri.TryCreate(b.Value, UriKind.Absolute, out u) || (u.Scheme != "http" && u.Scheme != "https")) throw new ArgumentException("Enter a full http:// or https:// website address.");
            }
            if ((b.Action == "Start Program" || b.Action == "Open folder") && string.IsNullOrWhiteSpace(b.Value)) throw new ArgumentException("Choose a path first.");
            if (b.Action == "Start Program" || b.Action == "Open folder") Resolve(b.Value);
            if (b.Action == "Start Program" && !string.IsNullOrWhiteSpace(b.WorkingDirectory)) Resolve(b.WorkingDirectory);
            if (b.Action == "Paste Text" && (string.IsNullOrEmpty(b.Value) || b.Value.Length > 4000)) throw new ArgumentException("Enter between 1 and 4,000 characters.");
        }
        public static string Resolve(string path) {
            path = Environment.ExpandEnvironmentVariables((path ?? "").Trim().Trim('"'));
            return Path.GetFullPath(Path.IsPathRooted(path) ? path : Path.Combine(Store.Folder, path));
        }
        public static string Summary(Binding b) {
            if (!string.IsNullOrWhiteSpace(b.Label)) return b.Label;
            switch (b.Action) {
                case "Default": return "Unassigned";
                case "Macro": return b.MacroHoldKey?"Hold key: "+b.Value:"Macro";
                case "Audio device": return b.AudioDeviceName??"Audio device";
                case "Media key": return b.Value;
                case "Keyboard function": return DisplayShortcut(b.Value);
                case "Start Program": try{return Path.GetFileNameWithoutExtension(Resolve(b.Value));}catch(ArgumentException){return "Start Program";}
                case "Open website": Uri u; return Uri.TryCreate(b.Value, UriKind.Absolute, out u) ? u.Host : "Website";
                case "Open folder": return "Open folder";
                case "Paste Text": return "Paste Text";
                default: return b.Action;
            }
        }
        public static string NotificationText(Binding b) {
            switch(b.Action){
                case "Audio device": return (b.AudioCapture?"Microphone changed to ":"Playback device changed to ")+(b.AudioDeviceName??"selected device");
                case "Start Program": return "Started "+Path.GetFileName(Resolve(b.Value));
                case "Keyboard function": return "Sent shortcut: "+DisplayShortcut(b.Value);
                case "Mouse function": return "Mouse action: "+b.Value;
                case "Media key": return "Media control: "+b.Value;
                case "Macro": return b.MacroHoldKey?(HoldKeys.IsHeld(b)?"Holding key: ":"Released key: ")+b.Value:"Started macro: "+b.Value;
                case "Paste Text": return "Pasted your assigned text.";
                case "Disable": return "Key blocked.";
                case "Open website": return "Opened website: "+Summary(b);
                case "Open folder": return "Opened folder: "+Path.GetFileName(Resolve(b.Value));
                default: return "";
            }
        }
        public static void Run(Binding b, Action onExecuted = null) {
            Validate(b);
            switch (b.Action) {
                case "Media key": Native.SendKeys(new ushort[] { Media[b.Value] }); break;
                case "Keyboard function": Native.SendKeys(ParseShortcut(b.Value)); break;
                case "Paste Text": PasteClipboard.SetText(b.Value);Native.SendKeys(new ushort[]{17,86});break;
                case "Mouse function": MacroSupport.Mouse(b.Value);break;
                case "Audio device": AudioDevices.Switch(b.Value,b.AudioDeviceName,b.AudioCapture);break;
                case "Macro": if(b.MacroHoldKey){HoldKeys.Toggle(b);if(MacroSupport.Enabled&&onExecuted!=null)onExecuted();return;}MacroSupport.Play(Macros.FirstOrDefault(m=>m.Name==b.Value),onExecuted);return;
                case "Start Program":
                    string path = Resolve(b.Value);
                    if (!File.Exists(path)) throw new FileNotFoundException("Program not found: " + path);
                    Process.Start(new ProcessStartInfo(path, b.Arguments ?? "") { UseShellExecute = true, WorkingDirectory = string.IsNullOrWhiteSpace(b.WorkingDirectory) ? Path.GetDirectoryName(path) : Resolve(b.WorkingDirectory) }); break;
                case "Open folder":
                    string folder = Resolve(b.Value); if (!Directory.Exists(folder)) throw new DirectoryNotFoundException("Folder not found: " + folder);
                    Process.Start(new ProcessStartInfo(folder) { UseShellExecute = true }); break;
                case "Open website":
                    Uri site; if (!Uri.TryCreate(b.Value, UriKind.Absolute, out site) || (site.Scheme != "http" && site.Scheme != "https")) throw new ArgumentException("Enter a full http:// or https:// website address.");
                    Process.Start(new ProcessStartInfo(site.AbsoluteUri) { UseShellExecute = true }); break;
            }
            if(b.Action!="Default"&&onExecuted!=null)onExecuted();
        }
    }
    public static class Native {
        public const uint OutputTag=0x4D444543;
        [StructLayout(LayoutKind.Sequential)] public struct KeyboardInput { public ushort Key, Scan; public uint Flags, Time; public UIntPtr Extra; }
        [StructLayout(LayoutKind.Sequential)] public struct MouseInput { public int X, Y; public uint Data, Flags, Time; public UIntPtr Extra; }
        [StructLayout(LayoutKind.Explicit)] public struct InputUnion { [FieldOffset(0)] public KeyboardInput Keyboard; [FieldOffset(0)] public MouseInput Mouse; }
        [StructLayout(LayoutKind.Sequential)] public struct Input { public uint Type; public InputUnion Data; }
        [DllImport("user32.dll", SetLastError = true)] static extern uint SendInput(uint count, Input[] inputs, int size);
        [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
        [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
        static bool Extended(ushort key) { return (key >= 0x21 && key <= 0x2E) || key == 0x5B || key == 0x5C || key == 0x5D || key == 0x90 || key == 0xA3 || key == 0xA5 || key == 0x6F || (key >= 0xA6 && key <= 0xB7); }
        public static void KeyEvent(ushort key,bool up){Send(new List<Input>{Key(key,up)});}
        static Input Key(ushort key, bool up) { return new Input { Type = 1, Data = new InputUnion { Keyboard = new KeyboardInput { Key = key, Extra=new UIntPtr(OutputTag), Flags = (up ? 2u : 0u) | (Extended(key) ? 1u : 0u) } } }; }
        static void Send(List<Input> input) {
            uint sent = SendInput((uint)input.Count, input.ToArray(), Marshal.SizeOf(typeof(Input)));
            if (sent != input.Count) {
                Input[] releases = input.Where(i => (i.Data.Keyboard.Flags & 2) != 0).ToArray();
                if (releases.Length > 0) SendInput((uint)releases.Length, releases, Marshal.SizeOf(typeof(Input)));
                throw new InvalidOperationException("Windows blocked the key input. The target app may be running as administrator.");
            }
        }
        public static void SendKeys(ushort[] keys) {
            List<Input> input = new List<Input>(); List<ushort> pressed = new List<ushort>();
            foreach (ushort k in keys) { if ((GetAsyncKeyState(k) & 0x8000) == 0) { input.Add(Key(k, false)); pressed.Add(k); } }
            pressed.Reverse(); foreach (ushort k in pressed) input.Add(Key(k, true));
            if (input.Count > 0) Send(input);
        }
    }
}




