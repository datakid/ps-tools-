using System;
using System.Diagnostics;
using System.Text;
using System.Threading;

namespace PSTools
{
    static class WarmShell
    {
        const int MaxAgeMinutes = 10;

        public static volatile bool Keep;

        static readonly object gate = new object();
        static Process spare;
        static ActionShell spareShell;
        static DateTime born;
        static bool starting;
        static Timer reaper;

        const string Bootstrap =
            "$ProgressPreference = 'SilentlyContinue'\n" +
            "[Console]::OutputEncoding = [Text.Encoding]::UTF8\n" +
            "$null = Get-Item -LiteralPath $env:windir | Where-Object { $_ } | Sort-Object Name | Select-Object Name | Out-String\n" +
            "$__l = [Console]::In.ReadLine()\n" +
            "if (-not $__l) { exit 0 }\n" +
            "$__s = [Text.Encoding]::UTF8.GetString([Convert]::FromBase64String(($__l -replace '[^A-Za-z0-9+/=]', '')))\n" +
            ". ([ScriptBlock]::Create($__s))\n";

        static bool Allowed { get { return !TestSink.Active && !Program.Quiet; } }

        static bool Usable(Process p)
        {
            try { return p != null && !p.HasExited && (DateTime.UtcNow - born).TotalMinutes < MaxAgeMinutes; }
            catch { return false; }
        }

        public static void PrepareDefault()
        {
            if (!Allowed) return;
            int known = RunHistory.All.Count;
            if (known < 0 || RunHistory.LastShell == "cmd") return;
            Prepare(RunHistory.LastShell == "pwsh" && RunEngine.FindPwsh() != null ? ActionShell.Pwsh : ActionShell.PowerShell);
        }

        public static void PrepareAny()
        {
            lock (gate) { if (starting || Usable(spare)) return; }
            Prepare(ActionShell.PowerShell);
        }

        public static void Prepare(ActionShell shell)
        {
            if (!Allowed || (shell != ActionShell.PowerShell && shell != ActionShell.Pwsh)) return;
            lock (gate)
            {
                if (starting) return;
                if (spareShell == shell && Usable(spare)) return;
                starting = true;
            }
            ThreadPool.QueueUserWorkItem(state =>
            {
                Process fresh = null;
                try { fresh = Process.Start(RunEngine.ShellStart(shell, Bootstrap, Environment.SystemDirectory)); }
                catch { }
                Process old;
                lock (gate)
                {
                    old = spare;
                    spare = fresh;
                    spareShell = shell;
                    born = DateTime.UtcNow;
                    starting = false;
                    if (reaper == null) reaper = new Timer(Reap, null, 60000, 60000);
                }
                Drop(old);
            });
        }

        public static Process Take(RunRequest r)
        {
            if (!Allowed) return null;
            Process p;
            lock (gate)
            {
                if (spareShell != r.Shell || !Usable(spare)) return null;
                p = spare;
                spare = null;
            }
            try
            {
                string script = RunEngine.BuildScript(r);
                string here = !string.IsNullOrEmpty(r.Dir) && System.IO.Directory.Exists(r.Dir) ? r.Dir : Environment.CurrentDirectory;
                string quoted = Placeholders.Quote(here, ActionShell.PowerShell);
                script = "[Environment]::CurrentDirectory = " + quoted + "\nSet-Location -LiteralPath " + quoted + "\n" + script;
                p.StandardInput.WriteLine(Convert.ToBase64String(Encoding.UTF8.GetBytes(script)));
                p.StandardInput.Close();
                return p;
            }
            catch
            {
                Drop(p);
                return null;
            }
        }

        static void Reap(object state)
        {
            Process old = null;
            lock (gate)
            {
                if (spare != null && !Usable(spare)) { old = spare; spare = null; }
            }
            Drop(old);
        }

        static void Drop(Process p)
        {
            if (p == null) return;
            try { if (!p.HasExited) p.Kill(); } catch { }
            try { p.Dispose(); } catch { }
        }
    }
}
