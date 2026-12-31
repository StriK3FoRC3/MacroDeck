using System;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
namespace MacroDeck {
 public partial class RawKeyboard {
  [DllImport("hid.dll")]static extern int HidP_GetCaps(IntPtr prep,IntPtr caps);
  [DllImport("hid.dll")]static extern int HidP_InitializeReportForID(int type,byte id,IntPtr prep,[Out]byte[] report,uint length);
  [DllImport("hid.dll")]static extern int HidP_SetUsages(int type,ushort page,ushort link,ushort[] usages,ref uint count,IntPtr prep,[In,Out]byte[] report,uint length);
  public string TestMediaDecoder(){
   var available=ConnectedPaths();var sb=new StringBuilder();int tested=0;
   foreach(var pair in paths.ToArray()){
    if(!available.Contains(pair.Value)||!IsConsumer(pair.Key))continue;uint size=0;GetRawInputDeviceInfo(pair.Key,0x20000005,IntPtr.Zero,ref size);if(size==0)continue;
    IntPtr prep=Marshal.AllocHGlobal((int)size),caps=Marshal.AllocHGlobal(64);
    try{if(GetRawInputDeviceInfo(pair.Key,0x20000005,prep,ref size)==uint.MaxValue||HidP_GetCaps(prep,caps)<0)continue;int length=(ushort)Marshal.ReadInt16(caps,4);if(length<1||length>4096)continue;
     for(byte id=0;id<32;id++)foreach(ushort usage in new ushort[]{0xCD,0xB5,0xB6,0xB7,0xE2,0xE9,0xEA}){
      var off=new byte[length];if(HidP_InitializeReportForID(0,id,prep,off,(uint)length)<0)continue;var on=(byte[])off.Clone();uint n=1;if(HidP_SetUsages(0,12,0,new[]{usage},ref n,prep,on,(uint)length)<0)continue;
      int fired=0;Action<string,PadKey> handler=(path,key)=>{if(path==pair.Value&&key.ConsumerUsage==usage)fired++;};Pressed+=handler;
      try{ReadConsumer(pair.Key,pair.Value,off);ReadConsumer(pair.Key,pair.Value,on);ReadConsumer(pair.Key,pair.Value,on);ReadConsumer(pair.Key,pair.Value,off);ReadConsumer(pair.Key,pair.Value,on);ReadConsumer(pair.Key,pair.Value,off);}finally{Pressed-=handler;}
      if(fired!=2)throw new Exception("Media decoder press/release regression: "+ConsumerKeys.Name(usage)+" fired "+fired+" times.");tested++;
     }
     bool grouped=available.Any(p=>p!=pair.Value&&DeviceIdentity.Same(p,pair.Value));sb.AppendLine(Describe(pair.Value)+": media interface found; sibling grouping="+grouped);
    }finally{Marshal.FreeHGlobal(prep);Marshal.FreeHGlobal(caps);}
   }
   return "PASS: "+tested+" media report cases using connected devices' real HID descriptors (synthetic reports only).\r\n"+sb.ToString();
  }
 }
}
