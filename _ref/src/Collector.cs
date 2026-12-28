using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;

namespace PSTools
{
    static class Collector
    {
        const int StallMs = 4000;

        static bool TryLead(string gate)
        {
            for (int i = 0; i < 2; i++)
            {
                try
                {
                    using (File.Open(gate, FileMode.CreateNew, FileAccess.Write, FileShare.None)) { }
                    return true;
                }
                catch (IOException)
                {
                    try
                    {
                        if ((DateTime.UtcNow - File.GetLastWriteTimeUtc(gate)).TotalSeconds > 8) { File.Delete(gate); continue; }
                    }
                    catch { }
                    return false;
                }
            }
            return false;
        }

        static string TempDir { get { return Path.Combine(Journal.Dir, "tmp"); } }

        static string BusyPath(int pid) { return Path.Combine(TempDir, "busy-" + pid); }

        sealed class BusyMarker : IDisposable
        {
            readonly string file;

            public BusyMarker()
            {
                try
                {
                    Directory.CreateDirectory(TempDir);
                    file = BusyPath(System.Diagnostics.Process.GetCurrentProcess().Id);
                    File.WriteAllText(file, "");
                }
                catch { file = null; }
            }

            public void Dispose()
            {
                if (file == null) return;
                try { File.Delete(file); Directory.Delete(TempDir); }
                catch { }
            }
        }

        public static IDisposable Busy() { return new BusyMarker(); }

        static int RecentPeers(string exeName, int seconds)
        {
            int count = 0;
            try
            {
                int me = System.Diagnostics.Process.GetCurrentProcess().Id;
                foreach (var p in System.Diagnostics.Process.GetProcessesByName(exeName))
                {
                    try { if (p.Id != me && !File.Exists(BusyPath(p.Id)) && (DateTime.Now - p.StartTime).TotalSeconds < seconds && !p.HasExited && p.MainWindowHandle == IntPtr.Zero) count++; }
                    catch { }
                    finally { p.Dispose(); }
                }
            }
            catch { }
            return count;
        }

        public static string[] Gather(string id, string path, int waitMs = 320, bool settle = false, int maxMs = 10000)
        {
            string dir = TempDir;
            Directory.CreateDirectory(dir);
            string mine = Path.Combine(dir, "p-" + id + "-" + Guid.NewGuid().ToString("N") + ".txt");
            File.WriteAllText(mine, path, Encoding.UTF8);
            string gate = Path.Combine(dir, "lead-" + id + ".lock");
            if (!TryLead(gate)) return null;

            try
            {
                if (!settle) Thread.Sleep(waitMs);
                if (settle)
                {
                    int last = -1, stable = 0;
                    var watch = System.Diagnostics.Stopwatch.StartNew();
                    string exeName = System.Diagnostics.Process.GetCurrentProcess().ProcessName;
                    while (watch.ElapsedMilliseconds < maxMs)
                    {
                        try { File.SetLastWriteTimeUtc(gate, DateTime.UtcNow); } catch { }
                        int n = Directory.GetFiles(dir, "p-" + id + "-*.txt").Length;
                        if (n == last)
                        {
                            stable += 40;
                            if (stable >= waitMs && RecentPeers(exeName, 8) == 0) break;
                            if (stable >= StallMs) break;
                        }
                        else { stable = 0; last = n; }
                        Thread.Sleep(40);
                    }
                }
            }
            finally
            {
                try { File.Delete(gate); } catch { }
            }

            var list = new List<string>();
            foreach (var f in Directory.GetFiles(dir, "p-" + id + "-*.txt"))
            {
                try
                {
                    if ((DateTime.UtcNow - File.GetLastWriteTimeUtc(f)).TotalSeconds > 15) { File.Delete(f); continue; }
                    string claimed = Path.ChangeExtension(f, ".claimed");
                    File.Move(f, claimed);
                    list.Add(File.ReadAllText(claimed, Encoding.UTF8).Trim());
                    File.Delete(claimed);
                }
                catch { }
            }
            try { Directory.Delete(dir); } catch { }
            var result = list.Where(l => l.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
            return result.Length == 0 ? null : result;
        }
    }
}
