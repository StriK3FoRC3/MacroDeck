using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;

namespace MacroDeck {
 // Decides which key events are keyboard chatter. No Windows calls, so it can be tested directly.
 public sealed class ChatterGate {
  readonly Dictionary<int,long> lastUp = new Dictionary<int,long>();
  readonly HashSet<int> down = new HashSet<int>();
  readonly HashSet<int> dropped = new HashSet<int>();

  // Returns true when the event must be swallowed.
  public bool Block(int key, bool isUp, long nowMs, int thresholdMs) {
   if (thresholdMs <= 0) return false;
   if (isUp) {
    down.Remove(key);
    lastUp[key] = nowMs; // every physical release restarts the quiet window
    return dropped.Remove(key);
   }
   long released;
   bool recent = lastUp.TryGetValue(key, out released) && nowMs - released < thresholdMs;
   if (!down.Add(key)) {
    // Auto-repeat is never filtered, but a dropped press stays dropped until the window has passed.
    if (!dropped.Contains(key)) return false;
    if (recent) return true;
    dropped.Remove(key);
    return false;
   }
   if (recent) { dropped.Add(key); return true; }
   return false;
  }

  public void Reset() { lastUp.Clear(); down.Clear(); dropped.Clear(); }
 }

 // Low-level keyboard hook on its own thread, installed only while the threshold is above zero.
 // Keeps per-key timestamps in memory and a counter; typed keys are never logged or stored.
 public sealed class ChatterFilter : IDisposable {
  delegate IntPtr Hook(int code, IntPtr message, IntPtr data);
  [StructLayout(LayoutKind.Sequential)] struct KeyData { public uint Key, Scan, Flags, Time; public UIntPtr Extra; }
  [StructLayout(LayoutKind.Sequential)] struct Message { public IntPtr Window; public uint Id; public UIntPtr WParam; public IntPtr LParam; public uint Time; public int X, Y; }
  [DllImport("user32.dll", SetLastError = true)] static extern IntPtr SetWindowsHookExW(int id, Hook proc, IntPtr module, uint thread);
  [DllImport("user32.dll")] static extern bool UnhookWindowsHookEx(IntPtr hook);
  [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr hook, int code, IntPtr message, IntPtr data);
  [DllImport("user32.dll")] static extern int GetMessageW(out Message message, IntPtr window, uint first, uint last);
  [DllImport("user32.dll")] static extern bool PeekMessageW(out Message message, IntPtr window, uint first, uint last, uint remove);
  [DllImport("user32.dll")] static extern bool PostThreadMessageW(uint thread, uint message, UIntPtr wParam, IntPtr lParam);
  [DllImport("kernel32.dll")] static extern uint GetCurrentThreadId();
  [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern IntPtr GetModuleHandle(string name);

  readonly ChatterGate gate = new ChatterGate();
  readonly Hook proc; // held in a field so the GC cannot collect it
  readonly bool includeInjected;
  Thread thread;
  uint threadId;
  volatile int thresholdMs;
  int blocked;
  bool disposed;

  public ChatterFilter() : this(false) { }
  // includeInjected is for tests only.
  internal ChatterFilter(bool includeInjected) { this.includeInjected = includeInjected; proc = Callback; }

  public int ThresholdMs {
   get { return thresholdMs; }
   set {
    if (disposed) return;
    thresholdMs = value;
    if (value <= 0) Stop();
    else if (thread == null) Start();
    else if (!thread.IsAlive) { gate.Reset(); thread = null; Start(); } // a slow stop has finished meanwhile
   }
  }
  public int BlockedCount { get { return Interlocked.CompareExchange(ref blocked, 0, 0); } }
  // Never filtered: Shift/Ctrl/Alt/Win (a dropped modifier press would stay lost while the key is held)
  // and browser/volume/media/launch keys (a volume knob sends fast taps on purpose).
  internal static bool Exempt(uint vk) { return (vk >= 0x10 && vk <= 0x12) || vk == 0x5B || vk == 0x5C || (vk >= 0xA0 && vk <= 0xB7); }
  internal bool Installed { get { return thread != null; } }

  void Start() {
   int error = 0;
   var ready = new ManualResetEvent(false);
   var worker = new Thread(delegate() {
    Message message;
    PeekMessageW(out message, IntPtr.Zero, 0, 0, 0); // creates the queue that WM_QUIT is posted to
    threadId = GetCurrentThreadId();
    IntPtr hook = SetWindowsHookExW(13, proc, GetModuleHandle(null), 0);
    if (hook == IntPtr.Zero) error = Marshal.GetLastWin32Error();
    ready.Set();
    if (hook == IntPtr.Zero) return;
    try { while (GetMessageW(out message, IntPtr.Zero, 0, 0) > 0) { } }
    finally { UnhookWindowsHookEx(hook); GC.KeepAlive(proc); } // the hook must never outlive its delegate
   });
   worker.IsBackground = true;
   worker.Name = "Double-press filter";
   worker.Priority = ThreadPriority.Highest;
   worker.Start();
   ready.WaitOne();
   ready.Close();
   if (error != 0) { worker.Join(); throw new Win32Exception(error); }
   thread = worker;
  }

  void Stop() {
   if (thread == null) return;
   PostThreadMessageW(threadId, 0x12, UIntPtr.Zero, IntPtr.Zero);
   if (!thread.Join(2000)) return; // still ending: keep it, so a second hook thread never runs beside it
   gate.Reset();
   thread = null;
  }

  IntPtr Callback(int code, IntPtr message, IntPtr data) {
   if (code >= 0) {
    try {
     var input = (KeyData)Marshal.PtrToStructure(data, typeof(KeyData));
     // Synthetic input and MacroDeck's own output are never filtered.
     if ((includeInjected || (input.Flags & 0x10) == 0) && input.Extra.ToUInt64() != Native.OutputTag && !Exempt(input.Key)) {
      int key = input.Scan == 0 ? 0x10000 | (int)input.Key : (int)input.Scan | ((input.Flags & 1) != 0 ? 0x100 : 0);
      bool up = (input.Flags & 0x80) != 0;
      long now = Stopwatch.GetTimestamp() * 1000 / Stopwatch.Frequency;
      if (gate.Block(key, up, now, thresholdMs)) {
       if (!up) Interlocked.Increment(ref blocked);
       return (IntPtr)1;
      }
     }
    }
    catch (Exception) { } // a filter fault must never cost the user a keystroke
   }
   return CallNextHookEx(IntPtr.Zero, code, message, data);
  }

  public void Dispose() {
   if (disposed) return;
   Stop();
   disposed = true;
  }
 }
}
