using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
namespace MacroDeck {
 public sealed class AudioDevice {
  public string Id {get;set;} public string Name {get;set;} public bool Available {get;set;}
  public override string ToString(){return Name+(Available?"":" (unavailable)");}
 }
 public static class AudioDevices {
  static void Release(object value){if(value!=null&&Marshal.IsComObject(value))Marshal.ReleaseComObject(value);}
  static Enumerator Create(){return (Enumerator)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")));}
  public static List<AudioDevice> List(bool microphone){
   Enumerator enumerator=null;Collection collection=null;var result=new List<AudioDevice>();
   try {enumerator=Create();Marshal.ThrowExceptionForHR(enumerator.EnumAudioEndpoints(microphone?1:0,1,out collection));uint count;Marshal.ThrowExceptionForHR(collection.GetCount(out count));
    for(uint i=0;i<count;i++){Device device=null;PropertyStore properties=null;Variant value=new Variant();try{
     Marshal.ThrowExceptionForHR(collection.Item(i,out device));string id;Marshal.ThrowExceptionForHR(device.GetId(out id));Marshal.ThrowExceptionForHR(device.OpenPropertyStore(0,out properties));var key=new PropertyKey{Format=new Guid("A45C254E-DF1C-4EFD-8020-67D146A850E0"),Id=14};Marshal.ThrowExceptionForHR(properties.GetValue(ref key,out value));
     string name=value.Type==31?Marshal.PtrToStringUni(value.Pointer):null;result.Add(new AudioDevice{Id=id,Name=string.IsNullOrWhiteSpace(name)?"Audio device":name,Available=true});
    }finally{PropVariantClear(ref value);Release(properties);Release(device);}}
   }finally{Release(collection);Release(enumerator);}return result.OrderBy(d=>d.Name,StringComparer.CurrentCultureIgnoreCase).ToList();
  }
  // Windows inserts "3- " style numbers when it re-registers an interface under a new ID.
  static string BaseName(string name){return Regex.Replace(name??"",@"\([0-9]+- ","(").Trim();}
  // Saved ID first; otherwise the only device with the same name. Ambiguous names never match.
  public static AudioDevice Find(IEnumerable<AudioDevice> devices,string id,string name){
   var all=devices.ToList();var exact=all.FirstOrDefault(d=>d.Id==id);if(exact!=null)return exact;
   string wanted=BaseName(name);if(wanted.Length==0||wanted=="Audio device")return null;
   var matches=all.Where(d=>string.Equals(BaseName(d.Name),wanted,StringComparison.OrdinalIgnoreCase)).Take(2).ToList();return matches.Count==1?matches[0]:null;
  }
  public static void Switch(string id,string name,bool microphone){
   var device=Find(List(microphone),id,name);if(device==null)throw new InvalidOperationException("The assigned "+(microphone?"microphone":"playback device")+" is disconnected or disabled.");
   object instance=null;try{instance=Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("870AF99C-171D-4F9E-AF0D-E63DF40C2BC9")));var policy=(Policy)instance;for(int role=0;role<3;role++)Marshal.ThrowExceptionForHR(policy.SetDefaultEndpoint(device.Id,role));}
   catch(COMException ex){throw new InvalidOperationException("Windows could not change the default audio device. "+ex.Message,ex);}finally{Release(instance);}
  }
  [StructLayout(LayoutKind.Sequential)] struct PropertyKey {public Guid Format;public uint Id;}
  // PROPVARIANT is 24 bytes on x64 (16 on x86); this buffer accommodates both.
  [StructLayout(LayoutKind.Explicit,Size=24)] struct Variant {[FieldOffset(0)] public ushort Type;[FieldOffset(8)]public IntPtr Pointer;}
  [DllImport("ole32.dll")] static extern int PropVariantClear(ref Variant value);
  [ComImport,Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface Enumerator {
   [PreserveSig]int EnumAudioEndpoints(int flow,uint state,out Collection devices);
  }
  [ComImport,Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface Collection {
   [PreserveSig]int GetCount(out uint count);[PreserveSig]int Item(uint index,out Device device);
  }
  [ComImport,Guid("D666063F-1587-4E43-81F1-B948E807363F"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface Device {
   [PreserveSig]int Activate(ref Guid iid,uint context,IntPtr parameters,out IntPtr result);
   [PreserveSig]int OpenPropertyStore(uint access,out PropertyStore store);
   [PreserveSig]int GetId([MarshalAs(UnmanagedType.LPWStr)]out string id);
  }
  [ComImport,Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface PropertyStore {
   [PreserveSig]int GetCount(out uint count);[PreserveSig]int GetAt(uint index,out PropertyKey key);[PreserveSig]int GetValue(ref PropertyKey key,out Variant value);
  }
  // Undocumented Windows policy interface. The ten unused slots preserve its native vtable.
  [ComImport,Guid("F8679F50-850A-41CF-9C72-430F290290C8"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface Policy {
   void GetMixFormat();void GetDeviceFormat();void ResetDeviceFormat();void SetDeviceFormat();void GetProcessingPeriod();void SetProcessingPeriod();void GetShareMode();void SetShareMode();void GetPropertyValue();void SetPropertyValue();
   [PreserveSig]int SetDefaultEndpoint([MarshalAs(UnmanagedType.LPWStr)]string id,int role);
  }
 }
}
