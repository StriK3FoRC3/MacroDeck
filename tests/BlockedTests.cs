using System;
using System.Collections.Generic;
using System.Linq;
namespace MacroDeck {
 public static class BlockedTests {
  static int count;static void Check(bool ok,string message){if(!ok)throw new Exception(message);count++;}
  static string Device(string interfaceName,string instance){return @"\\?\HID#VID_FEED&PID_6060&"+interfaceName+"#"+instance+"#{4d1e55b2-f16f-11cf-88cb-001111000030}";}
  public static int Run(){
   count=0;Func<string,string> group=path=>path.Contains("VID_FEED")?"CONTAINER:PAD":"CONTAINER:OTHER";
   var pad=new PadLayout{Name="Pad",DevicePath=Device("MI_02&Col02","a"),DeviceGroup="CONTAINER:PAD"};
   var direct=new PadLayout{Name="Direct",DevicePath=Device("MI_00","old")};
   var draft=new PadLayout{Name="Draft",IsDraft=true,DevicePath=Device("MI_00","a"),DeviceGroup="CONTAINER:PAD"};
   var empty=new PadLayout{Name="Empty",DeviceGroup="CONTAINER:PAD"};
   var all=new[]{pad,direct,draft,empty};
   Func<bool,string,List<PadLayout>> find=(keyboard,name)=>BlockedPads.Find(new[]{new RejectedDevice{Path=Device(name,"b"),Keyboard=keyboard}},all,group);
   Check(find(true,"MI_00").SequenceEqual(new[]{pad,direct}),"Match by group and hardware key, drafts and unset devices skipped");
   Check(find(true,"MI_01").SequenceEqual(new[]{pad}),"Match by group only");
   Check(find(false,"MI_00").SequenceEqual(new[]{direct}),"Match by hardware key only");
   Check(find(false,"MI_01").Count==0,"Mouse interface of the same group does not count");
   Check(BlockedPads.Find(new RejectedDevice[0],all,group).Count==0,"Nothing rejected");

   var state=new BlockedState();
   Check(state.Update(new[]{"a"}).Count==0&&!state.IsBlocked("a")&&state.Pending,"One check is not enough");
   Check(state.Update(new[]{"a"}).SequenceEqual(new[]{"a"})&&state.IsBlocked("a")&&!state.Pending,"Confirmed by the second check");
   Check(state.Update(new[]{"a"}).Count==0&&state.IsBlocked("a"),"Reported once per incident");
   Check(state.Update(new string[0]).Count==0&&!state.IsBlocked("a")&&!state.Pending,"Cleared");
   Check(state.Update(new[]{"a"}).Count==0&&state.Update(new[]{"a"}).Count==1,"Alerts again after clearing");
   state=new BlockedState();state.Update(new[]{"a"});state.Update(new string[0]);
   Check(state.Update(new[]{"a"}).Count==0,"Checks must be in a row");

   var one=BlockedPads.Message(new[]{pad});
   Check(one=="Pad is blocked by the Interception driver. It only accepts 10 keyboard connections per Windows start, and every replug uses up more. Only a Windows restart resets this (not Shut down).","Message for one pad: "+one);
   var longName=new PadLayout{Name=new string('x',300)};
   Check(BlockedPads.Names(new[]{longName}).Length==40,"Name cut to 40");
   var single=BlockedPads.Message(new[]{longName});
   Check(single.Length<=255&&single.EndsWith("(not Shut down)."),"Long name fits uncut: "+single.Length);
   var many=BlockedPads.Message(Enumerable.Repeat(longName,12).ToList());
   Check(many.Length<=255&&many.Contains(" are blocked by the Interception driver.")&&many.EndsWith("(not Shut down)."),"Many long names fit: "+many.Length);
   Check(BlockedPads.Status(new[]{pad})=="Pad is blocked: the Interception driver's 10 keyboard connections are used up. Restart Windows.","Status line for one pad");
   Check(BlockedPads.Status(new[]{pad,direct}).StartsWith("Pad, Direct are blocked: "),"Status line for several pads");
   var why=BlockedPads.Explanation("Pad",12);
   Check(why.StartsWith("Pad is not broken. The Interception driver is blocking it.")&&why.Contains("\n\nConnections counted since Windows started: 12\n\nFix: restart Windows."),"Explanation with count");
   var unknown=BlockedPads.Explanation("Pad",null);
   Check(!unknown.Contains("Connections counted")&&unknown.Contains("ignores every new one.\n\nFix: restart Windows."),"Count line left out");

   Check(BlockedPads.Rejected()!=null,"Live device check could list the devices");
   return count;
  }
 }
}
