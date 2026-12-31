using System;
using System.Diagnostics;
using System.IO;
using System.Threading;

namespace MacroDeck {
    internal sealed class CrashDiagnostics : IDisposable {
        const int CheckInterval = 1000;
        const int HangThreshold = 15000;
        readonly string logPath;
        readonly string markerPath;
        readonly object logLock = new object();
        readonly Stopwatch clock = Stopwatch.StartNew();
        readonly System.Windows.Forms.Timer heartbeat = new System.Windows.Forms.Timer { Interval = 1000 };
        readonly Timer watchdog;
        readonly Microsoft.Win32.SessionEndedEventHandler sessionEnded;
        static CrashDiagnostics current;
        long lastHeartbeat;
        long lastCheck;
        long ignoreHangUntil;
        bool hangReported;
        bool disposed;
        int checking;

        internal CrashDiagnostics(string folder, int sessionId) {
            logPath = Path.Combine(folder, "MacroDeck-diagnostics.log");
            markerPath = Path.Combine(folder, "MacroDeck-running-" + sessionId + ".marker");
            var started = DateTimeOffset.Now.ToString("o");
            try {
                if (File.Exists(markerPath)) {
                    string previous = File.ReadAllText(markerPath).Trim();
                    Write("Unclean shutdown", "Previous session started at " + previous + ". A crash, forced exit, or power loss can leave this marker.");
                }
                File.WriteAllText(markerPath, started);
            } catch (IOException ex) { Write("Session marker unavailable", ex.Message); }
              catch (UnauthorizedAccessException ex) { Write("Session marker unavailable", ex.Message); }
            AppDomain.CurrentDomain.UnhandledException += OnUnhandledException;
            sessionEnded = delegate { RemoveMarker(); };
            Microsoft.Win32.SystemEvents.SessionEnded += sessionEnded;
            heartbeat.Tick += delegate { Interlocked.Exchange(ref lastHeartbeat, clock.ElapsedMilliseconds); };
            heartbeat.Start();
            watchdog = new Timer(Check, null, CheckInterval, CheckInterval);
            current = this;
        }

        // Lets other parts of the app add a line to the diagnostics log. A no-op in test and preview runs.
        internal static void Note(string kind, string detail) {
            var c = current;
            if (c != null) c.Write(kind, detail);
        }

        void Check(object unused) {
            if (Interlocked.Exchange(ref checking, 1) != 0) return;
            try {
                long now = clock.ElapsedMilliseconds;
                // After sleep or a long scheduling gap, give the UI time to respond again.
                if (now - lastCheck > CheckInterval * 4) ignoreHangUntil = now + HangThreshold;
                lastCheck = now;
                long idle = now - Interlocked.Read(ref lastHeartbeat);
                if (idle >= HangThreshold && now >= ignoreHangUntil && !hangReported) {
                    hangReported = true;
                    Write("Possible freeze", "The UI stopped responding for " + (idle / 1000) + " seconds.");
                } else if (idle < HangThreshold && hangReported) {
                    hangReported = false;
                    Write("UI recovered", "The app is responding again.");
                }
            } finally { Interlocked.Exchange(ref checking, 0); }
        }

        void OnUnhandledException(object sender, UnhandledExceptionEventArgs e) {
            Write("Unhandled exception", Convert.ToString(e.ExceptionObject));
            try { HoldKeys.ReleaseAll(); } catch (Exception) {}
        }

        void RemoveMarker() { try { File.Delete(markerPath); } catch (IOException) {} catch (UnauthorizedAccessException) {} }

        internal void RecordException(string context, Exception exception) {
            Write(context, exception.ToString());
        }

        void Write(string kind, string detail) {
            lock (logLock) {
                if (disposed) return;
                try {
                    if (new FileInfo(logPath).Exists && new FileInfo(logPath).Length >= 1024 * 1024) {
                        string previous = logPath + ".old";
                        File.Delete(previous);
                        File.Move(logPath, previous);
                    }
                    File.AppendAllText(logPath, DateTimeOffset.Now.ToString("o") + " | " + kind + Environment.NewLine + detail + Environment.NewLine + Environment.NewLine);
                } catch (IOException) {} catch (UnauthorizedAccessException) {}
            }
        }

        public void Dispose() {
            current = null;
            heartbeat.Dispose();
            watchdog.Dispose();
            AppDomain.CurrentDomain.UnhandledException -= OnUnhandledException;
            Microsoft.Win32.SystemEvents.SessionEnded -= sessionEnded;
            lock (logLock) {
                disposed = true;
                RemoveMarker();
            }
        }
    }
}
