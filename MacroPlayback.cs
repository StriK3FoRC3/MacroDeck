using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
namespace MacroDeck {
 // One monotonic timeline: timer overshoot and input overhead do not extend every later delay.
 public static class MacroPlayback {
  internal static void Schedule(IList<MacroStep> steps,Func<bool> enabled,Func<double> elapsed,Action<double> waitUntil,Action<MacroStep> emit){double deadline=0;foreach(var step in steps){if(!enabled())break;deadline+=step.Delay;while(enabled()&&elapsed()<deadline)waitUntil(deadline);if(!enabled())break;if(step.Kind!="Delay")emit(step);}}
  public static void Run(IList<MacroStep> steps,Func<bool> enabled,Action<MacroStep> emit){using(var timer=new PlaybackTimer()){var clock=Stopwatch.StartNew();Schedule(steps,enabled,()=>clock.Elapsed.TotalMilliseconds,deadline=>timer.Wait(Math.Min(50,Math.Max(0,deadline-clock.Elapsed.TotalMilliseconds))),emit);}}
 }
 internal sealed class PlaybackTimer:IDisposable {
  [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]static extern IntPtr CreateWaitableTimerExW(IntPtr attributes,string name,uint flags,uint access);
  [DllImport("kernel32.dll",SetLastError=true)]static extern bool SetWaitableTimer(IntPtr timer,ref long due,int period,IntPtr callback,IntPtr arg,bool resume);
  [DllImport("kernel32.dll",SetLastError=true)]static extern uint WaitForSingleObject(IntPtr handle,uint timeout);
  [DllImport("kernel32.dll")]static extern bool CloseHandle(IntPtr handle);
  IntPtr handle;
  internal PlaybackTimer(){try{handle=CreateWaitableTimerExW(IntPtr.Zero,null,2,0x100002);if(handle==IntPtr.Zero)handle=CreateWaitableTimerExW(IntPtr.Zero,null,0,0x100002);}catch(EntryPointNotFoundException){}}
  internal void Wait(double ms){if(ms<=0)return;if(handle==IntPtr.Zero){Thread.Sleep(Math.Max(1,(int)Math.Min(50,ms)));return;}long due=-Math.Max(1,(long)Math.Ceiling(ms*10000));if(!SetWaitableTimer(handle,ref due,0,IntPtr.Zero,IntPtr.Zero,false))throw new Win32Exception(Marshal.GetLastWin32Error());uint result=WaitForSingleObject(handle,1000);if(result==0xFFFFFFFF)throw new Win32Exception(Marshal.GetLastWin32Error());}
  public void Dispose(){if(handle!=IntPtr.Zero){CloseHandle(handle);handle=IntPtr.Zero;}}
 }
}
