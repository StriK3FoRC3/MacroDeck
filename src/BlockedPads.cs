using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;
namespace MacroDeck {
 internal sealed class RejectedDevice{public string Path;public bool Keyboard;}
 // The Interception driver rejects every keyboard connected after the tenth since boot: it stays visible but sends nothing until Windows restarts.
 internal static class BlockedPads {
  [DllImport("cfgmgr32.dll",CharSet=CharSet.Unicode)]static extern uint CM_Get_Device_Interface_List_SizeW(out uint length,ref Guid type,string device,uint flags);
  [DllImport("cfgmgr32.dll",CharSet=CharSet.Unicode)]static extern uint CM_Get_Device_Interface_ListW(ref Guid type,string device,[Out]char[] buffer,uint length,uint flags);
  [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]static extern SafeFileHandle CreateFileW(string name,uint access,uint share,IntPtr security,uint disposition,uint flags,IntPtr template);
  const int NameLimit=40,MessageLimit=255;
  // Any thread. Opens with no access rights, so nothing is read from or sent to a device. Null when the devices could not be listed, so a failed look never counts as "all clear".
  internal static List<RejectedDevice> Rejected(){
   var rejected=new List<RejectedDevice>();
   try{if(!DriverInput.Installed)return rejected;
    string[] interfaces=HidInterfaces();if(interfaces==null)return null;foreach(string listed in interfaces){
     bool keyboard=listed.EndsWith(@"\KBD",StringComparison.OrdinalIgnoreCase);string path=keyboard?listed.Substring(0,listed.Length-4):listed;
     // 31 (ERROR_GEN_FAILURE) is what a rejected device answers; healthy devices open.
     using(var handle=CreateFileW(path,0,3,IntPtr.Zero,3,0,IntPtr.Zero))if(handle.IsInvalid&&Marshal.GetLastWin32Error()==31)rejected.Add(new RejectedDevice{Path=path,Keyboard=keyboard});
    }
   }catch(Exception){return null;}
   return rejected;
  }
  static string[] HidInterfaces(){
   var hid=new Guid("4d1e55b2-f16f-11cf-88cb-001111000030");
   // The list can grow between the two calls (26 = buffer too small).
   for(int attempt=0;attempt<4;attempt++){
    uint length;if(CM_Get_Device_Interface_List_SizeW(out length,ref hid,null,0)!=0||length==0)break;
    var buffer=new char[length];uint result=CM_Get_Device_Interface_ListW(ref hid,null,buffer,length,0);
    if(result==0)return new string(buffer).Split(new[]{'\0'},StringSplitOptions.RemoveEmptyEntries);
    if(result!=26)break;
   }
   return null;
  }
  // UI thread only when group is DeviceIdentity.Group, whose cache is not thread safe.
  internal static List<PadLayout> Find(IEnumerable<RejectedDevice> rejected,IEnumerable<PadLayout> layouts,Func<string,string> group){
   var devices=rejected.ToList();
   return layouts.Where(l=>!l.IsDraft&&!string.IsNullOrEmpty(l.DevicePath)&&devices.Any(d=>{
    string hardware=DriverInput.HardwareKey(d.Path);if(hardware.Length>0&&hardware==DriverInput.HardwareKey(l.DevicePath))return true;
    // The layout may be registered on the pad's media interface, so any rejected keyboard of the same device counts.
    return d.Keyboard&&!string.IsNullOrEmpty(l.DeviceGroup)&&l.DeviceGroup==group(d.Path);
   })).ToList();
  }
  internal static string Names(IEnumerable<PadLayout> layouts){return string.Join(", ",layouts.Select(l=>Cut(l.Name??"",NameLimit)));}
  // Tray text. Windows may cut the end, so the reason comes first.
  internal static string Message(IList<PadLayout> layouts){
   string rest=(layouts.Count==1?" is":" are")+" blocked by the Interception driver. It only accepts 10 keyboard connections per Windows start, and every replug uses up more. Only a Windows restart resets this (not Shut down).";
   return Cut(Names(layouts),MessageLimit-rest.Length)+rest;
  }
  // The error strip is a single line.
  internal static string Status(IList<PadLayout> layouts){return Names(layouts)+(layouts.Count==1?" is":" are")+" blocked: the Interception driver's 10 keyboard connections are used up. Restart Windows.";}
  internal static string Explanation(string name,int? connections){
   return Cut(name??"",NameLimit)+" is not broken. The Interception driver is blocking it.\n\n"+
    "MacroDeck's driver mode uses this driver. It only accepts the first 10 keyboard connections after Windows starts.\n\n"+
    "Windows counts every connection and never frees the old ones. One pad, keyboard or mouse often counts as 2, and every replug counts again. When all 10 are used, the driver ignores every new one.\n\n"+
    (connections.HasValue?"Connections counted since Windows started: "+connections.Value+"\n\n":"")+
    "Fix: restart Windows. Use Restart, not Shut down, because Shut down can keep the old count. Plugging it in again won't help.";
  }
  // One value per keyboard connection. Readable without admin rights; null when it cannot be read.
  internal static int? ConnectionCount(){try{using(var key=Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"HARDWARE\DEVICEMAP\KeyboardClass"))return key==null?(int?)null:key.ValueCount;}catch(Exception){return null;}}
  static string Cut(string text,int length){return text.Length<=length?text:text.Substring(0,length-1)+"…";}
 }
 // Confirms a blocked pad over two checks, to skip the moment while Windows is still setting it up, and reports it once until it clears.
 internal sealed class BlockedState {
  HashSet<string> seen=new HashSet<string>();readonly HashSet<string> blocked=new HashSet<string>();
  internal bool Pending{get{return seen.Any(id=>!blocked.Contains(id));}}
  internal bool IsBlocked(string id){return blocked.Contains(id);}
  // Takes the layout ids found by one check and returns the newly confirmed ones.
  internal List<string> Update(IEnumerable<string> ids){
   var found=new HashSet<string>(ids);blocked.IntersectWith(found);
   var confirmed=found.Where(id=>seen.Contains(id)&&blocked.Add(id)).ToList();
   seen=found;return confirmed;
  }
 }
}
