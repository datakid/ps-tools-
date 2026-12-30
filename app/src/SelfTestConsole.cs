using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace PSTools
{
    static partial class SelfTest
    {
        static void CheckConsoleHelp()
        {
            var problems = new List<string>();
            if (TextMatch.Distance("gti", "git") != 1) problems.Add("swapped letters must count as one edit");
            if (!TextMatch.Close("renmae", "rename") || TextMatch.Close("tree", "zip")) problems.Add("typo matching is wrong");

            var q = Query(ContextKind.Folder, new[] { @"C:\x\src" }, t => true);
            if (!MenuTree.Search(q, "emtpy").Any(n => n.Title.IndexOf("empty", StringComparison.OrdinalIgnoreCase) >= 0)) problems.Add("'emtpy' must find the empty folder action");

            string near = RunComplete.Nearest("Get-ChildItm");
            if (near != "Get-ChildItem") problems.Add("nearest command to Get-ChildItm was " + (near ?? "nothing"));
            foreach (string typed in new[] { "Get-ChildItem -Re", "gci -Re", "Get-Date; ls -Re" })
                if (!RunComplete.Suggest(typed, typed.Length, null).Contains("-Recurse")) problems.Add("'" + typed + "' must suggest -Recurse");

            if (Refine.Append("Get-Process", "Sort-Object CPU") != "Get-Process | Sort-Object CPU") problems.Add("a stage must be added with a pipe");
            if (!Refine.Append("$a = 1; Get-Process", "Sort-Object CPU").StartsWith("& {")) problems.Add("several statements must be grouped before adding a stage");
            if (!Refine.CanRepeat("Get-Process | Sort-Object CPU")) problems.Add("a read-only command must be repeatable");
            var files = Refine.Ordered(new List<string> { "Mode", "VersionInfo", "FullName", "LastWriteTime", "Name", "Length" });
            if (files[0] != "Name" || files[1] != "Length" || files[2] != "LastWriteTime" || files.Count != 6) problems.Add("file columns must lead with Name, Length and LastWriteTime");
            var other = new List<string> { "Zed", "Name" };
            if (string.Join(",", Refine.Ordered(other).ToArray()) != "Zed,Name") problems.Add("other data must keep its own column order");
            foreach (string c in new[] { "Remove-Item a.txt", "Get-ChildItem | Remove-Item", "Get-Date > a.txt", "git status" })
                if (Refine.CanRepeat(c)) problems.Add("'" + c + "' must not be repeated without asking");

            var hint = CommandHint.For("Get-ChildItm -Recurse", "The term 'Get-ChildItm' is not recognized as the name of a cmdlet");
            if (hint == null || hint.Text != "Get-ChildItem -Recurse") problems.Add("a mistyped command must be corrected and keep its parameters");
            if (CommandHint.For("grep TODO a.txt", "The term 'grep' is not recognized as the name of a cmdlet") == null) problems.Add("grep must get a PowerShell example");
            if (CommandHint.For("Get-Item x", "Cannot find path 'x' because it does not exist.") != null) problems.Add("other errors must not get a command hint");
            Report("Run console: typo search, parameters, refine and hints", problems, "");
        }

        static void CheckVcsFolders()
        {
            var problems = new List<string>();
            string root = Path.Combine(Path.GetTempPath(), "pstools-vcs-" + Guid.NewGuid().ToString("N"));
            try
            {
                Directory.CreateDirectory(Path.Combine(root, ".git", "refs", "tags"));
                Directory.CreateDirectory(Path.Combine(root, "empty"));
                File.WriteAllText(Path.Combine(root, ".git", "config"), "x");
                File.WriteAllText(Path.Combine(root, "a.txt"), "x");
                if (Fs.Files(root, true).Count() != 1) problems.Add("recursive file lists must skip .git");
                if (Fs.DirsDeepestFirst(root).Count != 1) problems.Add("empty folder removal must skip .git");
                if (Fs.Files(root, true, true).Count() != 2) problems.Add("sizes and snapshots must still see .git");
                if (Fs.DirsDeepestFirst(root, true).Count != 4) problems.Add("snapshots must still copy .git folders");
            }
            catch (Exception ex) { problems.Add(ex.Message); }
            finally { try { Directory.Delete(root, true); } catch { } }
            Report("Git folders: recursive tools stay out", problems, "file lists and folder cleanup");
        }

        static void CheckPreview()
        {
            if (Environment.OSVersion.Platform != PlatformID.Win32NT) { Line("WARN", "Run console: preview", "skipped, needs Windows"); return; }
            var problems = new List<string>();
            string previousDir = Journal.DirOverride;
            string root = Path.Combine(Path.GetTempPath(), "pstools-preview-" + Guid.NewGuid().ToString("N"));
            try
            {
                Directory.CreateDirectory(root);
                Journal.DirOverride = Path.Combine(root, "data");
                string file = Path.Combine(root, "keep.txt");
                File.WriteAllText(file, "keep");
                var allowed = new[] { "Remove-Item keep.txt", "Get-ChildItem *.txt | Remove-Item -Force", "Set-Content keep.txt 'changed'", "Move-Item keep.txt moved.txt" };
                var blocked = new[]
                {
                    "cmd /c del keep.txt", "Get-ChildItem *.txt | ForEach-Object { $_.Delete() }", "[IO.File]::Delete('keep.txt')",
                    "Remove-Item keep.txt -WhatIf:$false", "'changed' > keep.txt", "$WhatIfPreference = $false; Remove-Item keep.txt",
                    "${c:keep.txt} = 'changed'", "[IO.StreamWriter]'keep.txt'", "'keep.txt' -as [IO.StreamWriter]"
                };
                foreach (string c in allowed.Concat(blocked))
                {
                    int code;
                    string text = RunEngine.RunSync(new RunRequest { Script = c, Dir = root, WhatIf = true }, out code, 60);
                    int expected = blocked.Contains(c) ? PreviewGuard.BlockedExit : 0;
                    if (code != expected) problems.Add("'" + c + "' gave exit " + code + ", expected " + expected + ": " + text.Trim());
                    if (!File.Exists(file) || File.ReadAllText(file) != "keep")
                    {
                        problems.Add("'" + c + "' changed the file during a preview");
                        File.WriteAllText(file, "keep");
                    }
                }
            }
            catch (Exception ex) { problems.Add(ex.GetType().Name + ": " + ex.Message); }
            finally
            {
                Journal.DirOverride = previousDir;
                try { Directory.Delete(root, true); } catch { }
            }
            Report("Run console: preview never changes files", problems, "");
        }
    }
}
