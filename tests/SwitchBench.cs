using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
namespace MacroDeck {
 // --switch-bench: times switching between a small and a large device page and samples the screen for mixed frames.
 public static class SwitchBench {
  public const int BigKeys=84;
  // The sample layout plus a 6 x 14 one, each with its own profile and a few assignments.
  public static Settings TwoLayouts(){
   var s=LayoutTests.Sample();s.MacrosEnabled=true;s.CloseToTray=false;s.StartMinimized=false;
   var big=new PadLayout{Name="Large pad",DevicePath="sample-pad-large"};int n=0;
   for(int row=0;row<6;row++){var keys=new List<PadKey>();for(int column=0;column<14;column++){n++;keys.Add(new PadKey{VirtualKey=n,ScanCode=200+n,ImportedLabel="K"+n});}big.Rows.Add(keys);}
   s.Layouts.Add(big);s.Profiles[0].Name="Default";
   s.Profiles.Add(new Profile{Name="Default",LayoutId=big.Id,Keys=big.Keys.Select(k=>new Binding()).ToList()});
   foreach(var profile in s.Profiles)for(int i=0;i<profile.Keys.Count;i+=5)profile.Keys[i]=new Binding{Action="Paste Text",Value="Text "+i};
   Store.Validate(s);return s;
  }
  public static IEnumerable<Control> Descendants(Control root){foreach(Control c in root.Controls){yield return c;foreach(var nested in Descendants(c))yield return nested;}}
  public static RoundButton[] DeviceTabs(Control form){return Descendants(form).OfType<RoundButton>().Where(b=>b.Tab&&b.IconName=="keyboard").ToArray();}
  public static void Pump(int milliseconds){var watch=Stopwatch.StartNew();do{Application.DoEvents();Thread.Sleep(5);}while(watch.ElapsedMilliseconds<milliseconds);}

  static string Stats(List<double> values){var sorted=values.OrderBy(v=>v).ToList();int n=sorted.Count;double median=n%2==1?sorted[n/2]:(sorted[n/2-1]+sorted[n/2])/2;return string.Format(System.Globalization.CultureInfo.InvariantCulture,"median {0:0.0} ms, average {1:0.0} ms, max {2:0.0} ms",median,sorted.Average(),sorted[n-1]);}

  public static void Run(){
   string original=Store.Folder,temp=Path.Combine(original,"bench-"+Guid.NewGuid().ToString("N")),report=Path.Combine(original,"switch-bench-results.txt");
   try{
    Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
    Directory.CreateDirectory(temp);Store.Folder=temp;
    var settings=TwoLayouts();Store.Save(settings);var result=new StringBuilder();
    using(var form=new MainForm(settings,false)){
     form.Show();Pump(300);var tabs=DeviceTabs(form);if(tabs.Length!=2)throw new Exception("Expected two device tabs, found "+tabs.Length);
     // Two unmeasured switches so that JIT compilation is not counted.
     tabs[1].PerformClick();Application.DoEvents();tabs[0].PerformClick();Application.DoEvents();Pump(100);
     var click=new List<double>();var painted=new List<double>();var sections=new List<Dictionary<string,double>>();
     for(int i=0;i<30;i++){
      var tab=tabs[(i+1)%2];PerfProbe.Start();var watch=Stopwatch.StartNew();
      PerfProbe.Begin("click");tab.PerformClick();PerfProbe.End();click.Add(watch.Elapsed.TotalMilliseconds);
      PerfProbe.Begin("paint");Application.DoEvents();PerfProbe.End();painted.Add(watch.Elapsed.TotalMilliseconds);
      sections.Add(PerfProbe.Stop());Pump(30);
     }
     var saves=new List<double>();for(int i=0;i<10;i++){var watch=Stopwatch.StartNew();Store.Save(settings);saves.Add(watch.Elapsed.TotalMilliseconds);}
     result.AppendLine("PASS: 30 switches between "+settings.Layouts[0].Keys.Count+" and "+settings.Layouts[1].Keys.Count+" keys");
     result.AppendLine("click: "+Stats(click));result.AppendLine("click+paint: "+Stats(painted));result.AppendLine("Store.Save: "+Stats(saves));
     Breakdown(result,sections);
     Pump(600);int keys=KeyTile.Paints,tabPaints=TabButton.Paints;Pump(1000);
     result.AppendLine("idle for 1 s on the device page: "+(KeyTile.Paints-keys)+" key paints, "+(TabButton.Paints-tabPaints)+" tab paints");
     // No screen to read (locked, display off, disconnected session): the timings above still count.
     try{result.AppendLine(SampleScreen(form,tabs));}catch(System.ComponentModel.Win32Exception ex){result.AppendLine("screen: not sampled, screen capture unavailable ("+ex.Message+")");}
     form.Close();
    }
    File.WriteAllText(report,result.ToString());
   }catch(Exception ex){File.WriteAllText(report,"FAIL: "+ex);Environment.ExitCode=1;}
   finally{Store.Folder=original;if(Directory.Exists(temp))Directory.Delete(temp,true);}
  }

  // Average milliseconds per click for each timed section. Even rounds switch to the second (large) page, odd rounds back.
  static void Breakdown(StringBuilder result,List<Dictionary<string,double>> clicks){
   result.AppendLine("sections, average ms per click (all / to the large page / back):");
   foreach(string name in PerfProbe.Names){
    var values=clicks.Select(c=>{double v;c.TryGetValue(name,out v);return v;}).ToList();
    result.AppendLine(string.Format(System.Globalization.CultureInfo.InvariantCulture,"{0,-44}{1,8:0.00}{2,8:0.00}{3,8:0.00}",name,values.Average(),values.Where((v,i)=>i%2==0).Average(),values.Where((v,i)=>i%2==1).Average()));
   }
  }

  static ulong ScreenHash(Rectangle area){
   using(var shot=new Bitmap(area.Width,area.Height,PixelFormat.Format32bppRgb)){
    using(var g=Graphics.FromImage(shot))g.CopyFromScreen(area.Location,Point.Empty,area.Size);
    var data=shot.LockBits(new Rectangle(Point.Empty,area.Size),ImageLockMode.ReadOnly,PixelFormat.Format32bppRgb);
    var bytes=new byte[data.Stride*data.Height];Marshal.Copy(data.Scan0,bytes,0,bytes.Length);shot.UnlockBits(data);
    ulong hash=14695981039346656037UL;for(int i=0;i<bytes.Length;i+=4)hash=unchecked((hash^BitConverter.ToUInt32(bytes,i))*1099511628211UL);return hash;
   }
  }

  // Samples the pad area on screen while switching. A sample that is neither of the two resting pictures is a mixed frame.
  static string SampleScreen(Form form,RoundButton[] tabs){
   form.TopMost=true;form.Activate();var pad=Descendants(form).OfType<PadView>().Single();var rest=new ulong[2];
   for(int i=0;i<2;i++){tabs[i].PerformClick();Pump(400);rest[i]=ScreenHash(pad.RectangleToScreen(pad.ClientRectangle));}
   if(rest[0]==rest[1])return "screen: not sampled, both pages look the same on screen";
   var area=pad.RectangleToScreen(pad.ClientRectangle);int samples=0,mixed=0,switches=0;
   for(int i=0;i<12;i++){
    var seen=new List<ulong>();bool stop=false;
    var sampler=new Thread(delegate(){while(!Volatile.Read(ref stop))seen.Add(ScreenHash(area));});sampler.Start();
    Thread.Sleep(60);tabs[i%2].PerformClick();Pump(350);Volatile.Write(ref stop,true);sampler.Join();
    int bad=seen.Count(h=>h!=rest[0]&&h!=rest[1]);samples+=seen.Count;mixed+=bad;if(bad>0)switches++;
   }
   return "screen: "+mixed+" mixed frames in "+samples+" samples, "+switches+" of 12 switches affected";
  }
 }
}
