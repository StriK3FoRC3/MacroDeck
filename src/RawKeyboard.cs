using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Windows.Forms;
namespace MacroDeck {
 public static class DeviceIdentity {
  [StructLayout(LayoutKind.Sequential)]struct PropertyKey{public Guid Format;public uint Id;}
  [DllImport("cfgmgr32.dll",CharSet=CharSet.Unicode)]static extern uint CM_Locate_DevNodeW(out uint node,string id,uint flags);
  [DllImport("cfgmgr32.dll",CharSet=CharSet.Unicode)]static extern uint CM_Get_DevNode_PropertyW(uint node,ref PropertyKey key,out uint type,byte[] data,ref uint size,uint flags);
  static readonly Dictionary<string,string> cache=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
  public static string Group(string path){
   if(string.IsNullOrEmpty(path))return "";string found;if(cache.TryGetValue(path,out found))return found;
   found=path.ToUpperInvariant();
   if(path.StartsWith("\\\\?\\",StringComparison.Ordinal))try{
    string[] parts=path.Substring(4).Split('#');if(parts.Length>=3){uint node;if(CM_Locate_DevNodeW(out node,parts[0]+"\\"+parts[1]+"\\"+parts[2],1)==0){
     var key=new PropertyKey{Format=new Guid("8c7ed206-3f8a-4827-b3ab-ae9e1faefc6c"),Id=2};uint type,size=16;byte[] bytes=new byte[16];
     if(CM_Get_DevNode_PropertyW(node,ref key,out type,bytes,ref size,0)==0&&type==13&&size==16){Guid id=new Guid(bytes);if(id!=Guid.Empty&&id!=new Guid("00000000-0000-0000-ffff-ffffffffffff"))found="CONTAINER:"+id.ToString("D").ToUpperInvariant();}
    }}
   }catch{ }
   cache[path]=found;return found;
  }
  public static bool Same(string a,string b){return !string.IsNullOrEmpty(a)&&!string.IsNullOrEmpty(b)&&(string.Equals(a,b,StringComparison.OrdinalIgnoreCase)||Group(a)==Group(b));}
  public static void Forget(){cache.Clear();}
 }
 public partial class RawKeyboard:NativeWindow,IDisposable {
  [StructLayout(LayoutKind.Sequential)]public struct Header{public uint Type,Size;public IntPtr Device,WParam;}
  [StructLayout(LayoutKind.Sequential)]public struct Keyboard{public ushort Scan,Flags,Reserved,VKey;public uint Message,Extra;}
  [StructLayout(LayoutKind.Sequential)]struct Registration{public ushort Page,Usage;public uint Flags;public IntPtr Target;}
  [StructLayout(LayoutKind.Sequential)]struct DeviceEntry{public IntPtr Device;public uint Type;}
  [DllImport("user32.dll",SetLastError=true)]static extern bool RegisterRawInputDevices(Registration[] d,uint count,uint size);
  [DllImport("user32.dll",SetLastError=true)]static extern uint GetRawInputData(IntPtr raw,uint command,IntPtr data,ref uint size,uint header);
  [DllImport("user32.dll",CharSet=CharSet.Unicode,SetLastError=true)]static extern uint GetRawInputDeviceInfo(IntPtr device,uint command,IntPtr data,ref uint size);
  [DllImport("user32.dll",SetLastError=true)]static extern uint GetRawInputDeviceList(IntPtr list,ref uint count,uint size);
  [DllImport("hid.dll")]static extern int HidP_GetUsages(int reportType,ushort page,ushort collection,[Out]ushort[] usages,ref uint count,IntPtr preparsed,byte[] report,uint length);
  [DllImport("hid.dll")]static extern uint HidP_MaxUsageListLength(int reportType,ushort page,IntPtr preparsed);
  readonly Dictionary<IntPtr,string> paths=new Dictionary<IntPtr,string>();readonly Dictionary<IntPtr,IntPtr> preparsed=new Dictionary<IntPtr,IntPtr>();
  readonly Dictionary<string,HashSet<ushort>> consumerHeld=new Dictionary<string,HashSet<ushort>>();readonly RawPressGate gate=new RawPressGate();
  bool disposed;
  public event Action<string,PadKey> Pressed;public event Action DevicesChanged;public event Action<string> Failed;
  public RawKeyboard(){CreateHandle(new CreateParams{Caption="MacroDeck input",Parent=new IntPtr(-3)});if(!RegisterRawInputDevices(Registrations(false),2,(uint)Marshal.SizeOf(typeof(Registration)))){int err=Marshal.GetLastWin32Error();DestroyHandle();throw new Win32Exception(err,"Could not register keyboard and media input.");}}
  Registration[] Registrations(bool remove){return new[]{new Registration{Page=1,Usage=6,Flags=remove?1u:0x2100,Target=remove?IntPtr.Zero:Handle},new Registration{Page=12,Usage=1,Flags=remove?1u:0x2100,Target=remove?IntPtr.Zero:Handle}};}
  string PathOf(IntPtr dev){if(dev==IntPtr.Zero)return "";string path;if(paths.TryGetValue(dev,out path))return path;uint n=0;if(GetRawInputDeviceInfo(dev,0x20000007,IntPtr.Zero,ref n)==uint.MaxValue||n==0||n>32768)return "";IntPtr p=Marshal.AllocHGlobal((int)(n+1)*2);try{if(GetRawInputDeviceInfo(dev,0x20000007,p,ref n)==uint.MaxValue)return "";path=Marshal.PtrToStringUni(p,(int)n).TrimEnd('\0');if(path.Length>0)paths[dev]=path;return path;}finally{Marshal.FreeHGlobal(p);}}
  bool IsConsumer(IntPtr dev){uint n=32;IntPtr p=Marshal.AllocHGlobal(32);try{Marshal.WriteInt32(p,32);return GetRawInputDeviceInfo(dev,0x2000000B,p,ref n)!=uint.MaxValue&&Marshal.ReadInt16(p,20)==12&&Marshal.ReadInt16(p,22)==1;}finally{Marshal.FreeHGlobal(p);}}
  public HashSet<string> ConnectedPaths(){
   for(int attempt=0;attempt<3;attempt++){uint count=0,size=(uint)Marshal.SizeOf(typeof(DeviceEntry));if(GetRawInputDeviceList(IntPtr.Zero,ref count,size)==uint.MaxValue)continue;IntPtr buffer=Marshal.AllocHGlobal(checked((int)(Math.Max(count,1)*size)));try{uint actual=GetRawInputDeviceList(buffer,ref count,size);if(actual==uint.MaxValue)continue;var result=new HashSet<string>(StringComparer.OrdinalIgnoreCase);for(int i=0;i<actual;i++){var entry=(DeviceEntry)Marshal.PtrToStructure(IntPtr.Add(buffer,i*(int)size),typeof(DeviceEntry));if(entry.Type==1||(entry.Type==2&&IsConsumer(entry.Device))){string path=PathOf(entry.Device);if(path.Length>0)result.Add(path);}}return result;}finally{Marshal.FreeHGlobal(buffer);}}throw new Win32Exception("Could not enumerate input devices.");
  }
  public static string Describe(string path){Match m=Regex.Match(path??"","VID_([0-9A-F]{4}).*?PID_([0-9A-F]{4})",RegexOptions.IgnoreCase);return m.Success?"USB "+m.Groups[1].Value.ToUpperInvariant()+" : "+m.Groups[2].Value.ToUpperInvariant():"Selected device";}
  protected override void WndProc(ref Message m){try{if(!disposed&&m.Msg==0xFF)Read(m.LParam);else if(!disposed&&m.Msg==0xFE){string old;if(paths.TryGetValue(m.LParam,out old))gate.Remove(old);paths.Remove(m.LParam);IntPtr p;if(preparsed.TryGetValue(m.LParam,out p)){Marshal.FreeHGlobal(p);preparsed.Remove(m.LParam);}consumerHeld.Clear();DeviceIdentity.Forget();if(DevicesChanged!=null)DevicesChanged();}}catch(Exception e){if(!disposed&&Failed!=null)Failed(e.Message);}base.WndProc(ref m);}
  void Read(IntPtr packet){
   uint size=0,hs=(uint)Marshal.SizeOf(typeof(Header));if(GetRawInputData(packet,0x10000003,IntPtr.Zero,ref size,hs)==uint.MaxValue||size<hs+8||size>65536)return;IntPtr p=Marshal.AllocHGlobal((int)size);
   try{uint copied=GetRawInputData(packet,0x10000003,p,ref size,hs);if(copied==uint.MaxValue||copied<hs+8)return;var h=(Header)Marshal.PtrToStructure(p,typeof(Header));if(h.Device==IntPtr.Zero)return;string path=PathOf(h.Device);if(path.Length==0)return;
    if(h.Type==1&&copied>=hs+16){var k=(Keyboard)Marshal.PtrToStructure(IntPtr.Add(p,(int)hs),typeof(Keyboard));if(k.VKey==0||k.VKey>=255||k.Scan==255||k.Extra==Native.OutputTag)return;var key=new PadKey{VirtualKey=k.VKey,ScanCode=k.Scan,Flags=k.Flags&6};bool down=(k.Flags&1)==0,first=gate.Process(path,key,down),handedOver=DriverInput.Handover.Swallow(path,key,down,DriverInput.Milliseconds());if(first&&!handedOver)Emit(path,key);}
    else if(h.Type==2){uint length=(uint)Marshal.ReadInt32(p,(int)hs),count=(uint)Marshal.ReadInt32(p,(int)hs+4);if(length==0||length>4096||count>1024||(ulong)length*count>copied-hs-8)return;for(int i=0;i<count;i++){byte[] report=new byte[length];Marshal.Copy(IntPtr.Add(p,(int)hs+8+i*(int)length),report,0,(int)length);ReadConsumer(h.Device,path,report);}}
   }finally{Marshal.FreeHGlobal(p);}
  }
  void Emit(string path,PadKey key){if(!disposed&&Pressed!=null)Pressed(path,key);}
  void ReadConsumer(IntPtr dev,string path,byte[] report){
   IntPtr prep;if(!preparsed.TryGetValue(dev,out prep)){uint size=0;if(GetRawInputDeviceInfo(dev,0x20000005,IntPtr.Zero,ref size)==uint.MaxValue||size==0||size>1048576)return;prep=Marshal.AllocHGlobal((int)size);if(GetRawInputDeviceInfo(dev,0x20000005,prep,ref size)==uint.MaxValue){Marshal.FreeHGlobal(prep);return;}preparsed[dev]=prep;}
   uint capacity=HidP_MaxUsageListLength(0,12,prep);if(capacity==0||capacity>4096)return;ushort[] usages=new ushort[capacity];uint count=capacity;
   if(HidP_GetUsages(0,12,0,usages,ref count,prep,report,(uint)report.Length)<0)return;
   string id=path+"|"+report[0];HashSet<ushort> previous;if(!consumerHeld.TryGetValue(id,out previous))previous=new HashSet<ushort>();var current=new HashSet<ushort>(usages.Take((int)count).Where(u=>u!=0));consumerHeld[id]=current;
   foreach(ushort usage in current.Except(previous))Emit(path,new PadKey{ConsumerUsage=usage});
  }
  public void Dispose(){if(disposed)return;disposed=true;Pressed=null;DevicesChanged=null;Failed=null;if(Handle!=IntPtr.Zero){RegisterRawInputDevices(Registrations(true),2,(uint)Marshal.SizeOf(typeof(Registration)));DestroyHandle();}foreach(var p in preparsed.Values)Marshal.FreeHGlobal(p);preparsed.Clear();paths.Clear();consumerHeld.Clear();}
 }
}

