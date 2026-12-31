using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
namespace MacroDeck {
 public static class PlaybackTests {
  public static void Run(){var report=new List<string>();try{
   double now=0;var samples=new List<double>();var steps=Enumerable.Range(0,100).Select(i=>new MacroStep{Key=65,Up=i%2!=0,Delay=10}).ToList();
   MacroPlayback.Schedule(steps,()=>true,()=>now,d=>now=d+7,s=>{samples.Add(now);now+=2;});
   if(samples.Count!=100||Math.Abs(samples.Last()-1007)>.001)throw new Exception("Cumulative drift regression");report.Add("PASS: 100 events with simulated 7ms timer overshoot and 2ms output overhead end at 1007ms, not 1900ms.");
   now=0;bool enabled=true;int emitted=0;MacroPlayback.Schedule(new[]{new MacroStep{Key=65,Delay=60000}},()=>enabled,()=>now,d=>{now=50;enabled=false;},s=>emitted++);if(emitted!=0)throw new Exception("Disabled playback emitted input");report.Add("PASS: cancellation during a long delay emits no event.");
   bool wasEnabled=MacroSupport.Enabled;int wasGuard=MacroSupport.BounceGuardMs;MacroSupport.Enabled=true;MacroSupport.BounceGuardMs=0;try{if(!MacroSupport.BeginPlayback()||!MacroSupport.KeepPlaying())throw new Exception("Macro did not start");now=0;emitted=0;MacroPlayback.Schedule(new[]{new MacroStep{Key=65,Delay=60000}},MacroSupport.KeepPlaying,()=>now,d=>{now=50;if(MacroSupport.BeginPlayback())throw new Exception("Second macro started during playback");},s=>emitted++);if(emitted!=0||now!=50||MacroSupport.KeepPlaying()||MacroSupport.BeginPlayback())throw new Exception("Second key press did not stop the running macro");MacroSupport.EndPlayback();if(!MacroSupport.BeginPlayback()||!MacroSupport.KeepPlaying())throw new Exception("Cancel carried into the next run");MacroSupport.EndPlayback();MacroSupport.BounceGuardMs=60000;if(!MacroSupport.BeginPlayback()||MacroSupport.BeginPlayback()||!MacroSupport.KeepPlaying())throw new Exception("A switch bounce stopped the macro it started");}finally{MacroSupport.EndPlayback();MacroSupport.Enabled=wasEnabled;MacroSupport.BounceGuardMs=wasGuard;}report.Add("PASS: a second macro key press stops the running macro and the next press starts again.");
   now=0;var positions=new List<double>();MacroPlayback.Schedule(new[]{new MacroStep{Kind="Delay",Delay=100},new MacroStep{Key=65,Delay=25},new MacroStep{Kind="Mouse",Value="Left click",Delay=50},new MacroStep{Key=65,Up=true}},()=>true,()=>now,d=>now=d,s=>positions.Add(now));if(!positions.SequenceEqual(new double[]{125,175,175}))throw new Exception("Legacy/explicit delay ordering");report.Add("PASS: explicit delay, legacy delay-before, mouse and zero-delay event ordering.");
   samples.Clear();var watch=Stopwatch.StartNew();MacroPlayback.Run(steps,()=>true,s=>samples.Add(watch.Elapsed.TotalMilliseconds));double actual=samples.Last();if(samples.Count!=100||actual<995||actual>1100)throw new Exception("Live timing outside tolerance: "+actual.ToString("F2")+"ms for 1000ms");report.Add("PASS: live 100 x 10ms sequence: "+actual.ToString("F2")+"ms (target 1000ms); no real input emitted.");
   watch.Restart();foreach(var step in steps)for(int left=step.Delay;left>0;left-=50)Task.Delay(Math.Min(left,50)).GetAwaiter().GetResult();report.Add("Comparison: previous Task.Delay loop on this machine: "+watch.Elapsed.TotalMilliseconds.ToString("F2")+"ms for the same 1000ms sequence.");
   File.WriteAllLines(Path.Combine(Store.Folder,"timing-test-results.txt"),report);
  }catch(Exception ex){report.Add("FAIL: "+ex);File.WriteAllLines(Path.Combine(Store.Folder,"timing-test-results.txt"),report);Environment.ExitCode=1;}}
 }
}
