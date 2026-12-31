using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Linq;
using System.Text.RegularExpressions;
namespace MacroDeck {
 public sealed class DriverInput:IDisposable {
  [StructLayout(LayoutKind.Sequential)]struct Stroke{public ushort Code,State;public uint Info;}
  [UnmanagedFunctionPointer(CallingConvention.Cdecl)]delegate int Predicate(int device);
  [DllImport("interception.dll",CallingConvention=CallingConvention.Cdecl)]static extern IntPtr interception_create_context();
  [DllImport("interception.dll",CallingConvention=CallingConvention.Cdecl)]static extern void interception_destroy_context(IntPtr c);
  [DllImport("interception.dll",CallingConvention=CallingConvention.Cdecl)]static extern void interception_set_filter(IntPtr c,Predicate predicate,ushort filter);
  [DllImport("interception.dll",CallingConvention=CallingConvention.Cdecl)]static extern int interception_wait_with_timeout(IntPtr c,uint ms);
  [DllImport("interception.dll",CallingConvention=CallingConvention.Cdecl)]static extern int interception_receive(IntPtr c,int d,out Stroke stroke,uint count);
  [DllImport("interception.dll",CallingConvention=CallingConvention.Cdecl)]static extern int interception_send(IntPtr c,int d,ref Stroke stroke,uint count);
  [DllImport("interception.dll",CallingConvention=CallingConvention.Cdecl)]static extern uint interception_get_hardware_id(IntPtr c,int d,byte[] buffer,uint size);
  volatile bool stopping;IntPtr context;Thread worker;Predicate filter;StrokeFilter strokes;public volatile Dictionary<string,Dictionary<string,Binding>> Routes=new Dictionary<string,Dictionary<string,Binding>>(StringComparer.OrdinalIgnoreCase);public event Action<Binding> Triggered;public bool Ready{get{return !stopping&&worker!=null&&worker.IsAlive;}}
  public static string HardwareKey(string id){if(string.IsNullOrEmpty(id))return "";id=id.Split('\0')[0].ToUpperInvariant();if(id.StartsWith(@"\\?\"))id=id.Substring(4);id=id.Replace('#','\\');var parts=id.Split('\\');if(parts.Length<2||!parts[1].Contains("VID_")||!parts[1].Contains("PID_"))return "";return parts[0]+"\\"+Regex.Replace(parts[1],@"&REV_[0-9A-F]{4}","");}
  // Loop-thread only. Entries expire after about a second so unplug, replug and device swaps are noticed.
  readonly Dictionary<int,KeyValuePair<long,string>> hardwareIds=new Dictionary<int,KeyValuePair<long,string>>();
  string Hardware(int device){KeyValuePair<long,string> entry;long now=System.Diagnostics.Stopwatch.GetTimestamp();if(!hardwareIds.TryGetValue(device,out entry)||now-entry.Key>System.Diagnostics.Stopwatch.Frequency)hardwareIds[device]=entry=new KeyValuePair<long,string>(now,QueryHardware(device));return entry.Value;}
  string QueryHardware(int device){var bytes=new byte[2048];uint count=interception_get_hardware_id(context,device,bytes,(uint)bytes.Length);return count==0?"":HardwareKey(Encoding.Unicode.GetString(bytes,0,Math.Min(bytes.Length,(int)count)&~1));}
  public static bool Installed{get{try{using(var key=Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\Class\{4d36e96b-e325-11ce-bfc1-08002be10318}")){var filters=key==null?null:key.GetValue("UpperFilters") as string[];return filters!=null&&filters.Any(f=>string.Equals(f,"keyboard",StringComparison.OrdinalIgnoreCase));}}catch{return false;}}}
  // The driver only loads when Windows boots, so "installed but not reachable" means a restart is still due.
  static string Missing(){return Installed?"Driver installed — restart Windows to finish":"Driver not installed";}
  public static string Availability(){IntPtr c=IntPtr.Zero;try{c=interception_create_context();if(c==IntPtr.Zero)return Missing();for(int i=1;i<=10;i++){if(interception_get_hardware_id(c,i,new byte[1024],1024)>0)return "Driver installed and available";}return Missing();}catch(DllNotFoundException){return "Driver library missing";}catch(Exception ex){return "Driver unavailable: "+ex.Message;}finally{if(c!=IntPtr.Zero)interception_destroy_context(c);}}
  public DriverInput(){context=interception_create_context();if(context==IntPtr.Zero)throw new Exception("Install the optional driver and try again. If it remains unavailable, restart Windows.");bool found=false;for(int i=1;i<=10;i++){var bytes=new byte[1024];if(interception_get_hardware_id(context,i,bytes,1024)>0)found=true;}if(!found){interception_destroy_context(context);context=IntPtr.Zero;throw new Exception("No driver keyboards found. Install the driver and try again; restart Windows if it remains unavailable.");}filter=d=>d>=1&&d<=10?1:0;strokes=new StrokeFilter(Milliseconds,Hardware,DownInWindows,Handover);interception_set_filter(context,filter,0xffff);worker=new Thread(Loop){IsBackground=true,Name="MacroDeck device filter"};worker.Start();}
  void Loop(){try{while(!stopping){int d=interception_wait_with_timeout(context,50);if(d==0)continue;Stroke s;if(interception_receive(context,d,out s,1)!=1)continue;if(s.Info==Native.OutputTag){interception_send(context,d,ref s,1);continue;}
    Binding run;bool block=strokes.Swallow(d,s.Code,s.State&6,(s.State&1)!=0,Routes,out run);
    if(run!=null){var trigger=Triggered;if(trigger!=null)try{trigger(run);}catch(Exception){/* One failed hand-off must not stop the device filter. */}}
    if(!block)interception_send(context,d,ref s,1);
   }}catch(Exception){/* Remove the filter to restore normal delivery. */}finally{stopping=true;
    // Publish before the filter goes: right after, the next repeat of a taken key reaches Raw Input.
    try{Handover.Add(strokes.Captured(),Milliseconds());}catch(Exception){}
    interception_set_filter(context,filter,0);interception_destroy_context(context);context=IntPtr.Zero;}}
  public void DevicesChanged(){strokes.DevicesChanged();}
  internal static readonly HandoverKeys Handover=new HandoverKeys();
  internal static long Milliseconds(){return System.Diagnostics.Stopwatch.GetTimestamp()/(System.Diagnostics.Stopwatch.Frequency/1000);}
  [DllImport("user32.dll")]static extern short GetAsyncKeyState(int key);
  [DllImport("user32.dll")]static extern uint MapVirtualKey(uint code,uint mapType);
  static readonly int[] numberPad={0x67,0x68,0x69,0x6D,0x64,0x65,0x66,0x6B,0x61,0x62,0x63,0x60,0x6E};
  // Windows only knows keys that reached it, so a key it reports as down was not taken by us when it was pressed.
  static bool DownInWindows(int code,int flags){int prefix=(flags&2)!=0?0xE000:(flags&4)!=0?0xE100:0,key=(int)MapVirtualKey((uint)(prefix|code),3);if(key!=0&&(GetAsyncKeyState(key)&0x8000)!=0)return true;
   // With Num Lock on the number pad types digits, which the scan code map does not return.
   return flags==0&&code>=0x47&&code<=0x53&&(GetAsyncKeyState(numberPad[code-0x47])&0x8000)!=0;}
  public void Dispose(){stopping=true;if(worker!=null)worker.Join(1000);}
 }
 // Decides for each driver stroke whether it is swallowed or passed on. No driver calls, so it can be tested.
 internal sealed class StrokeFilter{
  // A held key repeats at least once a second until another key is pressed, and then never resumes.
  internal const int SilenceMs=1500;
  sealed class Press{public bool Captured,Suspect;public long Seen;public string Key;}
  readonly Dictionary<string,Press> pressed=new Dictionary<string,Press>();readonly Func<long> clock;readonly Func<int,string> hardware;readonly Func<int,int,bool> downInWindows;readonly HandoverKeys handedOver;readonly long started;int deviceChanges,markedChanges;
  internal StrokeFilter(Func<long> milliseconds,Func<int,string> hardwareKey,Func<int,int,bool> keyDownInWindows,HandoverKeys takenBefore){clock=milliseconds;hardware=hardwareKey;downInWindows=keyDownInWindows;handedOver=takenBefore;started=milliseconds();}
  // Any thread. An unplugged keyboard never sends its key-ups, so every key held now may be stale.
  internal void DevicesChanged(){Interlocked.Increment(ref deviceChanges);}
  void MarkSuspects(){int changes=Interlocked.CompareExchange(ref deviceChanges,0,0);if(changes==markedChanges)return;markedChanges=changes;foreach(var press in pressed.Values)press.Suspect=true;}
  bool Stale(Press press,long now){return press.Suspect&&now-press.Seen>SilenceMs;}
  // Loop thread only. True swallows the stroke; run is set once for each captured press.
  internal bool Swallow(int device,int code,int flags,bool up,Dictionary<string,Dictionary<string,Binding>> routes,out Binding run){
   run=null;MarkSuspects();string id=code+":"+flags,heldId=device+":"+id;long now=clock();Press press;bool known=pressed.TryGetValue(heldId,out press);
   if(up){pressed.Remove(heldId);return known&&press.Captured;}
   // A press that reached Windows stays there until released: capturing a repeat would run it twice and swallow its key-up.
   if(known){bool stale=Stale(press,now);press.Seen=now;if(!stale)return press.Captured;}
   // A stale entry that was taken never reached Windows, so only a stale passed one can still be down there.
   bool askWindows=known?!press.Captured:now-started<=SilenceMs;
   pressed[heldId]=press=new Press{Seen=now};
   string name=hardware(device);Dictionary<string,Binding> map;Binding binding;
   // Still held from a driver that just stopped: its action has run, and Windows never saw it go down.
   if(name.Length>0&&handedOver.Take(name+"|"+id,now)){press.Captured=true;press.Key=name+"|"+id;}
   else if(name.Length>0&&routes.TryGetValue(name,out map)&&map.TryGetValue(id,out binding)){
    // Hardware IDs lack instance identity: never guess between identical devices.
    bool unique=true;for(int other=1;other<=10;other++)if(other!=device&&hardware(other)==name){unique=false;break;}
    // Already down in Windows: the press began before the driver could take it, so it stays passed on. Only asked just
    // after start or for a stale passed entry: later, "down" may mean another key, another keyboard or the app's own output.
    if(unique&&!(askWindows&&downInWindows(code,flags))){press.Captured=true;press.Key=name+"|"+id;run=binding;}
   }
   return press.Captured;
  }
  // Loop thread only. Keys still taken, for the hand-over when the filter is removed.
  internal List<string> Captured(){MarkSuspects();long now=clock();return pressed.Values.Where(p=>p.Captured&&!Stale(p,now)).Select(p=>p.Key).ToList();}
 }
 // Keys the driver still held when it stopped. Their next repeat reaches Raw Input and must not run the action again.
 internal sealed class HandoverKeys{
  readonly Dictionary<string,long> keys=new Dictionary<string,long>(StringComparer.OrdinalIgnoreCase);
  internal void Add(IEnumerable<string> held,long now){lock(keys)foreach(string key in held)keys[key]=now+StrokeFilter.SilenceMs;}
  // One shot: the first press or release settles it. Raw Input's own repeat gate covers the rest of the hold.
  internal bool Swallow(string path,PadKey key,bool down,long now){lock(keys)return keys.Count>0&&Take(DriverInput.HardwareKey(path)+"|"+key.ScanCode+":"+key.Flags,now)&&down;}
  internal bool Take(string id,long now){lock(keys){long until;if(!keys.TryGetValue(id,out until))return false;keys.Remove(id);return now<=until;}}
 }
}
