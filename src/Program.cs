using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace MacroDeck {
    public static class Program {
        public static bool RestartRequested;
        [STAThread] public static void Main(string[] args) {
            if(args.Contains("--driver-cleanup")){DriverCleanup.Run();return;}
            if(args.Contains("--driver-install")){DriverCleanup.Install();return;}
#if !TESTS
            // Test arguments only work in test builds. Exit here so they never start the normal app.
            if(args.Intersect(new[] {"--media-test","--ui-test","--timing-test","--macro-test","--self-test","--device-test","--layout-preview","--input-test","--launch-probe","--preview","--switch-bench"}).Any()){Environment.ExitCode=2;return;}
#endif
            Native.SetProcessDPIAware(); Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
#if TESTS
            if(args.Contains("--media-test")) { try { using(var input=new RawKeyboard()) File.WriteAllText(Path.Combine(Store.Folder,"media-test-results.txt"),input.TestMediaDecoder()); } catch(Exception ex) {File.WriteAllText(Path.Combine(Store.Folder,"media-test-results.txt"),"FAIL: "+ex);Environment.ExitCode=1;} return; }
            if(args.Contains("--ui-test")) {UiTests.Run();return;}
            if(args.Contains("--switch-bench")) { SwitchBench.Run(); return; }
            if(args.Contains("--timing-test")) { PlaybackTests.Run(); return; }
            if(args.Contains("--macro-test")) { MacroEditorTests.Run(); return; }
            if(args.Contains("--self-test")) { SelfTest.Run(); return; }
            if(args.Contains("--device-test")) {
                try { using(RawKeyboard input=new RawKeyboard()) File.WriteAllText(Path.Combine(Store.Folder,"device-test-results.txt"),"PASS: Raw Input registration and device enumeration; "+input.ConnectedPaths().Count+" keyboard/media interfaces detected.\r\n"); }
                catch(Exception ex) { File.WriteAllText(Path.Combine(Store.Folder,"device-test-results.txt"),"FAIL: "+ex); Environment.ExitCode=1; } return;
            }
            if(args.Contains("--layout-preview")) {
                using(LayoutWizard wizard=new LayoutWizard(null,"Example custom pad")) {
                    wizard.Shown+=delegate {wizard.Start(); for(int i=0;i<9;i++) {var key=new PadKey {VirtualKey=124+i,ScanCode=100+i}; wizard.Recorder.Press("preview-pad",key); if(i==3 || i==7) wizard.Recorder.Press("preview-pad",key);} wizard.Render();
                        using(Bitmap bmp=new Bitmap(wizard.Width,wizard.Height)) {wizard.DrawToBitmap(bmp,new Rectangle(0,0,bmp.Width,bmp.Height)); bmp.Save(Path.Combine(Store.Folder,"layout-preview.png"));} wizard.Close();};
                    Application.Run(wizard);
                } return;
            }
            if(args.Contains("--input-test")) { using(InputTest form=new InputTest()) Application.Run(form); return; }
            if(args.Contains("--launch-probe")) { File.WriteAllText(Path.Combine(Store.Folder,"launch-probe.txt"),"Program launch succeeded"); return; }
#endif
            bool preview=args.Contains("--preview");
            string id; using(SHA256 sha=SHA256.Create()) id=BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(Application.ExecutablePath.ToUpperInvariant()))).Replace("-","");
            bool created; using(Mutex mutex=new Mutex(true,"Local\\MacroDeck-"+id,out created)) {
                if(!created && !preview) { DarkMessage.Show("MacroDeck is already running from this folder. Open it from the system tray.","MacroDeck"); return; }
                CrashDiagnostics diagnostics = null;
                try {
                    if (!preview) {
                        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
                        using (var process = System.Diagnostics.Process.GetCurrentProcess())
                            diagnostics = new CrashDiagnostics(Store.Folder, process.SessionId);
                    }
                    Settings settings;
                    try { settings=Store.Load(); }
                    catch(Exception ex) { if (diagnostics != null) diagnostics.RecordException("Configuration load failed", ex); DarkMessage.Show("Could not read MacroDeck.json. Your configuration has been left untouched. Restore MacroDeck.json.bak or repair the file, then restart.\n\n"+ex.Message,"MacroDeck",MessageBoxButtons.OK,MessageBoxIcon.Error); return; }
                    if(!preview && Store.Migrated) {
                        string backup=Store.FilePath+".pre-v3-backup"; if(!File.Exists(backup)) File.Copy(Store.FilePath,backup);
                        Store.Save(settings);
                    } else if(!preview && !File.Exists(Store.FilePath)) Store.Save(settings);
                    using(MainForm form=new MainForm(settings,preview)) Application.Run(form);
                } catch(Exception ex) {
                    if (diagnostics != null) diagnostics.RecordException("Fatal application error", ex);
                    DarkMessage.Show(ex.Message,"MacroDeck error",MessageBoxButtons.OK,MessageBoxIcon.Error);
                    Environment.ExitCode = 1;
                } finally {
                    if (diagnostics != null) diagnostics.Dispose();
                    if(created) mutex.ReleaseMutex();
                }
            }
            if(RestartRequested)System.Diagnostics.Process.Start(Application.ExecutablePath);
        }
    }
#if TESTS
    public class InputTest : Form {
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        TextBox target=new TextBox { Multiline=true, Dock=DockStyle.Fill }; System.Windows.Forms.Timer timer=new System.Windows.Forms.Timer { Interval=300 };
        int phase; string report=Path.Combine(Store.Folder,"input-test-results.txt");
        public InputTest() {
            Text="MacroDeck input verification"; ClientSize=new Size(480,120); StartPosition=FormStartPosition.CenterScreen; Controls.Add(target);
            Shown+=delegate { Activate(); target.Focus(); timer.Start(); };
            timer.Tick+=delegate {
                try {
                    if(GetForegroundWindow()!=Handle || !target.Focused) throw new Exception("Test window lost focus; no further input sent.");
                    switch(phase++) {
                        case 0: Actions.Run(new Binding { Action="Paste Text",Value="MacroDeck ä 世界" }); break;
                        case 1: if(target.Text!="MacroDeck ä 世界") throw new Exception("Unicode text mismatch: "+target.Text); Actions.Run(new Binding { Action="Keyboard function",Value="Ctrl+A" }); break;
                        case 2: if(target.SelectedText!=target.Text) throw new Exception("Ctrl+A did not select the test text."); Actions.Run(new Binding { Action="Paste Text",Value="Replaced" }); break;
                        case 3: if(target.Text!="Replaced") throw new Exception("Replacement typing failed."); Actions.Run(new Binding { Action="Start Program",Value=Application.ExecutablePath,Arguments="--launch-probe" }); break;
                        case 4: if(!File.Exists(Path.Combine(Store.Folder,"launch-probe.txt"))) { phase=4; if(++waitCount<20) break; throw new Exception("Launch probe did not complete."); }
                            File.WriteAllText(report,"PASS: Unicode text output, Ctrl+A shortcut, replacement typing, and program launch with arguments.\r\nPhysical device input, unplug/reconnect, and media playback require manual verification.\r\n"); timer.Stop(); Close(); break;
                    }
                } catch(Exception ex) { File.WriteAllText(report,"FAIL: "+ex); Environment.ExitCode=1; timer.Stop(); Close(); }
            };
        }
        int waitCount;
        protected override void Dispose(bool disposing) { if(disposing) timer.Dispose(); base.Dispose(disposing); }
    }
    public static class SelfTest {
        static int passed;
        static void Assert(bool ok,string message) { if(!ok) throw new Exception(message); passed++; }
        static void Reject(Action action) { bool rejected=false; try { action(); } catch { rejected=true; } Assert(rejected,"Expected rejection"); }
        [DllImport("user32.dll")] static extern uint SendInput(uint count,Native.Input[] inputs,int size);
        static void CheckChatterGate() {
            ChatterGate gate=new ChatterGate();
            Assert(!gate.Block(1,false,0,0)&&!gate.Block(1,true,1,0)&&!gate.Block(1,false,2,0),"Filter off passes everything");
            Assert(!gate.Block(1,false,100,30)&&!gate.Block(1,true,150,30),"First press passes");
            Assert(gate.Block(1,false,160,30),"Fast re-press blocked");
            Assert(gate.Block(1,true,165,30),"Blocked press release blocked");
            Assert(!gate.Block(1,false,205,30)&&!gate.Block(1,true,220,30),"Later re-press passes");
            Assert(!gate.Block(2,false,300,30)&&!gate.Block(2,false,550,30)&&!gate.Block(2,false,583,30)&&!gate.Block(2,true,600,30),"Held key auto-repeat passes");
            Assert(!gate.Block(3,false,605,30)&&!gate.Block(3,true,610,30),"Keys are independent");
            Assert(gate.Block(3,false,630,30)&&gate.Block(3,true,635,30)&&gate.Block(3,false,660,30)&&gate.Block(3,true,662,30)&&gate.Block(3,false,690,30)&&gate.Block(3,true,691,30),"Bounce burst blocked and window restarts");
            Assert(!gate.Block(4,false,1000,30)&&!gate.Block(4,true,1010,30)&&gate.Block(4,false,1015,30)&&!gate.Block(4,false,1310,30)&&!gate.Block(4,true,1400,30),"Held key recovers after bounce");
            gate.Reset(); Assert(!gate.Block(4,false,1401,30),"Reset clears state");
            Assert(ChatterFilter.Exempt(0x10)&&ChatterFilter.Exempt(0xA2)&&ChatterFilter.Exempt(0x5B)&&ChatterFilter.Exempt(0xAF)&&!ChatterFilter.Exempt(0x41)&&!ChatterFilter.Exempt(0x20)&&!ChatterFilter.Exempt(0xE8),"Modifiers and volume keys are never filtered");
        }
        // Injects an unassigned virtual key (0xE8) to exercise the real hook.
        static void CheckChatterHook() {
            using(ChatterFilter filter=new ChatterFilter(true)) {
                filter.ThresholdMs=50; Assert(filter.Installed,"Filter hook installed");
                foreach(bool up in new[] {false,true,false,true}) {
                    Native.Input input=new Native.Input { Type=1,Data=new Native.InputUnion { Keyboard=new Native.KeyboardInput { Key=0xE8,Flags=up?2u:0u } } };
                    Assert(SendInput(1,new[] {input},Marshal.SizeOf(typeof(Native.Input)))==1,"Test key injected"); System.Threading.Thread.Sleep(5);
                }
                System.Threading.Thread.Sleep(100); Assert(filter.BlockedCount==1,"Hook blocked one bounce, counted "+filter.BlockedCount);
                filter.ThresholdMs=0; Assert(!filter.Installed,"Filter hook removed when off");
            }
        }
        static void CheckShortcut(string text,params ushort[] expected) { Assert(Actions.ParseShortcut(text).SequenceEqual(expected),"Shortcut "+text); }
        static void CheckShortcutNames() {
            CheckShortcut("F5",116); CheckShortcut("D1",49); CheckShortcut("Oemcomma",188); CheckShortcut("Return",13); CheckShortcut("1",49); CheckShortcut("8",56);
            CheckShortcut("Ctrl+1",17,49); CheckShortcut("Control+C",17,67); CheckShortcut("Strg+C",17,67); CheckShortcut("Esc",27); CheckShortcut("Win",91); CheckShortcut("Ctrl",17); CheckShortcut("Ctrl+Shift",17,16);
            CheckShortcut("Ctrl + Numpad +",17,107); CheckShortcut("AltGr",165);
            foreach(string bad in new[] {"13","-5","LButton","","Ctrl+","A, B"}) { string text=bad; Reject(()=>Actions.ParseShortcut(text)); }
            Assert(Actions.FormatShortcut(new ushort[] {91,18,16,17,83})=="Ctrl+Shift+Alt+Win+S","Shortcut canonical order");
            Assert(Actions.DisplayShortcut("Ctrl+D1")=="Ctrl + 1" && Actions.DisplayShortcut("nonsense")=="nonsense","Shortcut display text");
            foreach(ShortcutKey key in ShortcutKeys.All) {
                CheckShortcut(key.Name,key.Code); CheckShortcut(key.Display,key.Code); CheckShortcut("Ctrl+"+key.Display,17,key.Code);
                Assert(Actions.FormatShortcut(Actions.ParseShortcut(key.Name))==key.Name && Actions.FormatShortcut(Actions.ParseShortcut(key.Display))==key.Name,"Shortcut round trip "+key.Name);
                Assert((int)(Keys)Enum.Parse(typeof(Keys),key.Name)==key.Code,"Stored name is a Keys name: "+key.Name);
            }
            Assert(ShortcutKeys.All.Select(k=>k.Display.ToUpperInvariant()).Distinct().Count()==ShortcutKeys.All.Count,"Duplicate key display names");
        }
        public static void Run() {
            string original=Store.Folder, temp=Path.Combine(original,"test-"+Guid.NewGuid().ToString("N"));
            try {
                Assert(Marshal.SizeOf(typeof(Native.Input))==(IntPtr.Size==8 ? 40 : 28),"INPUT layout");
                ushort[] keys=Actions.ParseShortcut("Ctrl+Shift+S"); Assert(keys.SequenceEqual(new ushort[] {17,16,83}),"Shortcut parse");
                Assert(Actions.ParseShortcut("Win+E")[0]==91,"Windows modifier"); Reject(()=>Actions.ParseShortcut("Ctrl+Ctrl+A")); Reject(()=>Actions.ParseShortcut("A+B"));
                CheckShortcutNames();
                Reject(()=>Actions.Validate(new Binding { Action="Open website",Value="file:///C:/Windows" }));
                Reject(()=>Actions.Validate(new Binding { Action="Media key",Value="unknown" }));
                Reject(()=>Actions.Validate(new Binding { Action="Paste Text",Value="" }));
                Directory.CreateDirectory(temp); Store.Folder=temp; Settings config=Store.Load(); Assert(config.Profiles[0].Keys.Count==0,"First-run keys");
                LayoutRecorder recorder=new LayoutRecorder(); for(int i=0;i<12;i++) { PadKey k=new PadKey {VirtualKey=124+i,ScanCode=100+i}; recorder.Press("test-pad",k); if(i>0 && i%3==0) recorder.Press("test-pad",k); }
                PadLayout layout=recorder.Finish("Test pad"); config.Layouts.Add(layout); config.Profiles[0].LayoutId=layout.Id; config.Profiles[0].Keys=layout.Keys.Select(k=>new Binding()).ToList();
                config.Profiles[0].Keys[0]=new Binding { Action="Paste Text",Value="Hello\n世界 😀",Label="Unicode" }; Store.Save(config);
                Settings read=Store.Load(); Assert(read.Profiles[0].Keys[0].Value=="Hello\n世界 😀","Unicode round trip");
                config.Profiles.Add(new Profile {Name="Second",LayoutId=layout.Id,Keys=layout.Keys.Select(k=>new Binding()).ToList()}); config.ActiveProfile=1; Store.Save(config);
                Assert(Store.Load().ActiveProfile==1 && File.Exists(Store.FilePath+".bak"),"Atomic replacement and backup");
                Assert(Actions.Resolve("tools\\app.exe")==Path.Combine(temp,"tools\\app.exe"),"Relative path");
                config.Profiles[0].Keys.RemoveAt(0); Reject(()=>Store.Save(config)); Assert(Store.Load().Profiles[0].Keys.Count==12,"Rejected save preserves original");
                passed+=LayoutTests.Run(); passed+=BlockedTests.Run();
                byte[] installer=DriverCleanup.VerifiedInstaller(Path.Combine(original,"driver","install-interception.exe")); Assert(installer.Length>0,"Bundled driver installer accepted");
                string changed=Path.Combine(temp,"install-interception.exe"); installer[installer.Length-1]^=1; File.WriteAllBytes(changed,installer); Reject(()=>DriverCleanup.VerifiedInstaller(changed));
                CheckChatterGate(); CheckChatterHook();
                config=Store.Load(); config.ChatterFilterMs=999; Store.Save(config); Assert(Store.Load().ChatterFilterMs==200,"Filter delay clamped on load");
                File.WriteAllText(Path.Combine(original,"test-results.txt"),"PASS: "+passed+" checks. Persistence, validation, input ABI, device filtering, repeats, custom rows, Undo, migration and assignment preservation.\r\n");
            } catch(Exception ex) { File.WriteAllText(Path.Combine(original,"test-results.txt"),"FAIL: "+ex); Environment.ExitCode=1; }
            finally { Store.Folder=original; if(Directory.Exists(temp)) Directory.Delete(temp,true); }
        }
    }
#endif
}




