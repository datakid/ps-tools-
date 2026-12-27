using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace PSTools
{
    class LibCmd
    {
        public string Id, CatId, CatLabel, Tags, Title, Desc, Code, Risk, Note, Requires;
        public bool Admin;
    }

    static class LibraryData
    {
        public static string JsonPath { get { return Path.Combine(Program.ExeDir, "commands.json"); } }

        static string S(Dictionary<string, object> d, string k) { object v; return d.TryGetValue(k, out v) && v != null ? v.ToString() : ""; }

        public static List<LibCmd> Load(out string error)
        {
            error = null;
            var cmds = new List<LibCmd>();
            if (!File.Exists(JsonPath)) return cmds;
            try
            {
                var js = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
                var root = (Dictionary<string, object>)js.DeserializeObject(File.ReadAllText(JsonPath, Encoding.UTF8));
                var cats = new Dictionary<string, string>();
                object o;
                if (root.TryGetValue("categories", out o))
                    foreach (Dictionary<string, object> c in (IEnumerable)o) cats[S(c, "id")] = S(c, "label");
                foreach (Dictionary<string, object> c in (IEnumerable)root["commands"])
                {
                    string cat = S(c, "category"); string label;
                    var tags = c.ContainsKey("tags") ? string.Join(" ", ((IEnumerable)c["tags"]).Cast<object>()) : "";
                    cmds.Add(new LibCmd
                    {
                        Id = S(c, "id"), CatId = cat, CatLabel = cats.TryGetValue(cat, out label) ? label : cat, Tags = tags, Title = S(c, "title"),
                        Desc = S(c, "description"), Code = S(c, "command"), Risk = S(c, "risk"), Note = S(c, "note"), Requires = S(c, "requires"),
                        Admin = c.ContainsKey("admin") && c["admin"] is bool && (bool)c["admin"]
                    });
                }
            }
            catch (Exception ex) { error = ex.Message; }
            return cmds;
        }

        public static string Fill(string code, string folder)
        {
            return code.Replace("{path}", (folder ?? "").Replace("'", "''"));
        }

        public static bool RunHere(IWin32Window owner, string folder, LibCmd c, string code)
        {
            string script = Fill(code, folder);
            bool admin = c != null && c.Admin;
            bool review = c == null || c.Risk != "safe" || admin;
            if (review && !ScriptReview.Confirm(owner, c == null ? "Run script" : c.Title, folder, script, c != null && c.Risk == "destructive", admin)) return false;
            try
            {
                if (admin) Launch.Console("Set-Location -LiteralPath '" + folder.Replace("'", "''") + "'\r\n" + script, true, false);
                else Launch.PowerShell(folder, script, false);
                return true;
            }
            catch (System.ComponentModel.Win32Exception) { return false; }
            catch (Exception ex) { Program.Msg(ex.Message); return false; }
        }

        public static void OpenShell(string folder, LibCmd c)
        {
            string intro = "Write-Host 'Command copied. Press Ctrl+V to paste it, review, then Enter.' -ForegroundColor Cyan";
            if (c != null && c.Risk == "destructive") intro += "; Write-Host 'This command deletes or overwrites data. Read it first.' -ForegroundColor Yellow";
            try { Launch.PowerShell(folder, intro, c != null && c.Admin); } catch { }
        }
    }

    static partial class Actions
    {
        static IEnumerable<Action> PinnedModule()
        {
            if (Settings.Pins.Count == 0) yield break;
            string err;
            foreach (var c in LibraryData.Load(out err).Where(x => Settings.Pins.Contains(x.Id)))
            {
                var cmd = c;
                yield return new Action
                {
                    Id = "lib-" + cmd.Id, Group = "Library", Label = cmd.Title, Targets = Target.Dirs, Fast = true,
                    Tier = cmd.Admin ? Tier.Elevated : Tier.Instant, Ps = cmd.Code,
                    Hint = cmd.Desc + "\n\nRuns in PowerShell in the folder you click. Read-only snippets start right away; anything that changes files shows you the exact script first.",
                    Run = (paths, ctx) =>
                    {
                        return LibraryData.RunHere(null, DirOf(paths[0]), cmd, cmd.Code) ? new Result { Summary = "Started in PowerShell" } : null;
                    }
                };
            }
        }
    }

    class LibraryForm : Form
    {
        readonly string folder;
        readonly List<LibCmd> cmds;
        readonly ListView lv = new ListView();
        readonly TextBox search = new TextBox(), code = new TextBox();
        readonly Label desc = new Label();
        readonly Button pin = new FButton { Text = "Pin to menu", Width = 110, Height = 30 };

        public LibraryForm(string folder)
        {
            this.folder = folder;
            Text = "Command library  -  " + folder; Font = UI.Font; ClientSize = new Size(1000, 620); StartPosition = FormStartPosition.CenterScreen;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
            string err;
            cmds = LibraryData.Load(out err);
            if (err != null) Program.Msg("Could not read commands.json:\n" + err);

            var top = new Panel { Dock = DockStyle.Top, Height = 44, Padding = new Padding(10, 9, 10, 4), BackColor = UI.Panel };
            search.Dock = DockStyle.Fill; ResultsForm.SetCue(search, "Search commands, tags, categories...");
            search.TextChanged += (s, e) => Fill(); top.Controls.Add(search);
            var edit = new FButton { Text = "Edit commands.json", Width = 150, Height = 30, Dock = DockStyle.Right };
            edit.Click += (s, e) => { try { Process.Start("notepad.exe", "\"" + LibraryData.JsonPath + "\""); } catch { } };
            top.Controls.Add(new Panel { Dock = DockStyle.Right, Width = 8 }); top.Controls.Add(edit);

            var split = new SplitContainer { Dock = DockStyle.Fill, FixedPanel = FixedPanel.Panel1 };
            Load += (s, e) => { try { split.SplitterDistance = UI.S(440); } catch { } };
            lv.Dock = DockStyle.Fill; lv.View = View.Details; lv.FullRowSelect = true; lv.HideSelection = false; lv.MultiSelect = false; lv.BorderStyle = BorderStyle.None;
            lv.Columns.Add("Command", 290); lv.Columns.Add("Risk", 100); lv.Columns.Add("", 50);
            FList.Attach(lv, 30, null);
            lv.Resize += (s, e) => { if (lv.Columns.Count == 3) { lv.Columns[1].Width = UI.S(80); lv.Columns[2].Width = UI.S(50); lv.Columns[0].Width = Math.Max(UI.S(120), lv.ClientSize.Width - lv.Columns[1].Width - lv.Columns[2].Width); UI.HideHScroll(lv); } };
            lv.SelectedIndexChanged += (s, e) => Show_();
            lv.DoubleClick += (s, e) => Open();
            split.Panel1.Controls.Add(lv);

            var right = new Panel { Dock = DockStyle.Fill, Padding = new Padding(16, 12, 16, 10) };
            desc.Dock = DockStyle.Top; desc.Height = 110;
            right.Resize += (s, e) => desc.Height = UI.TextHeight(desc, 48);
            code.Dock = DockStyle.Fill; code.Multiline = true; code.ScrollBars = ScrollBars.Both; code.WordWrap = false; code.Tag = "code";
            code.Font = UI.Mono; code.BackColor = Color.FromArgb(30, 30, 30); code.ForeColor = Color.FromArgb(225, 225, 225);
            var btns = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 46, Padding = new Padding(0, 8, 0, 0), WrapContents = false };
            var copy = new FButton { Text = "Copy", Width = 90, Height = 30 }; copy.Click += (s, e) => { if (code.Text.Length > 0) Clip.Set(LibraryData.Fill(code.Text, folder)); };
            var runHere = new FButton { Text = "Run here", Width = 100, Height = 30 };
            UI.Primary(runHere); runHere.Click += (s, e) => RunHere();
            var shell = new FButton { Text = "Open PowerShell here", Width = 170, Height = 30 };
            shell.Click += (s, e) => Open();
            pin.Click += (s, e) => TogglePin();
            btns.Controls.Add(runHere); btns.Controls.Add(shell); btns.Controls.Add(copy); btns.Controls.Add(pin);
            var hint = new Label { Dock = DockStyle.Bottom, Height = 36, ForeColor = UI.Muted, Text = "{path} in the code becomes the folder shown in the title. Edit the code before running. Run here shows changing commands for review first. Open PowerShell here runs nothing: the command is on your clipboard." };
            hint.Resize += (s2, e2) => hint.Height = UI.TextHeight(hint, 36);
            right.Controls.Add(code); right.Controls.Add(desc); right.Controls.Add(hint); right.Controls.Add(btns);
            split.Panel2.Controls.Add(right);

            Controls.Add(split); Controls.Add(top);
            UI.Apply(this);
            code.BackColor = Color.FromArgb(30, 30, 30); code.ForeColor = Color.FromArgb(225, 225, 225);
            Fill();
        }

        LibCmd Current { get { return lv.SelectedItems.Count == 0 ? null : lv.SelectedItems[0].Tag as LibCmd; } }

        void Fill()
        {
            string q = search.Text.Trim();
            var selected = Current;
            string keep = selected == null ? null : selected.Id;
            lv.BeginUpdate(); lv.Items.Clear();
            var shown = cmds.Where(c => q.Length == 0 || (c.Title + " " + c.Desc + " " + c.CatLabel + " " + c.Tags + " " + c.Code).IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0).ToList();
            string lastCat = null;
            foreach (var c in shown.GroupBy(x => x.CatId).SelectMany(g => g))
            {
                if (c.CatId != lastCat) { lv.Items.Add(FList.Header(c.CatLabel)); lastCat = c.CatId; }
                var it = new ListViewItem(new[] { (Settings.Pins.Contains(c.Id) ? "\u2605 " : "") + c.Title, c.Risk, c.Admin ? "admin" : "" }) { Tag = c };
                it.UseItemStyleForSubItems = false;
                if (c.Risk == "destructive") it.SubItems[1].ForeColor = UI.Danger;
                lv.Items.Add(it);
            }
            lv.EndUpdate();
            ListViewItem pick = null;
            if (keep != null) foreach (ListViewItem it in lv.Items) { var lc = it.Tag as LibCmd; if (lc != null && lc.Id == keep) { pick = it; break; } }
            if (pick == null) pick = FList.FirstRow(lv);
            if (pick != null) { pick.Selected = true; pick.EnsureVisible(); } else { code.Text = ""; desc.Text = cmds.Count == 0 ? "commands.json was not found next to PSTools.exe." : "No match."; }
        }

        void Show_()
        {
            var c = Current;
            if (c == null) return;
            var sb = new StringBuilder();
            sb.Append(c.Desc);
            if (c.Note.Length > 0) sb.Append("\n\nNote: ").Append(c.Note);
            if (c.Requires.Length > 0) sb.Append("\nRequires: ").Append(c.Requires);
            if (c.Admin) sb.Append("\nNeeds an elevated (admin) PowerShell.");
            desc.Text = sb.ToString();
            desc.Height = UI.TextHeight(desc, 48);
            code.Text = c.Code.Replace("\r\n", "\n").Replace("\n", "\r\n");
            pin.Text = Settings.Pins.Contains(c.Id) ? "Unpin from menu" : "Pin to menu";
        }

        void TogglePin()
        {
            var c = Current;
            if (c == null) return;
            Settings.TogglePin(c.Id);
            Show_();
            Fill();
            if (Shell.IsInstalled())
            {
                try { Shell.Install(); }
                catch (Exception ex) { Program.Msg("Could not update the Explorer menu:\n" + ex.Message); }
            }
            else Program.Msg("Pinned commands appear in the Explorer menu once it is installed (Menu page, Install Explorer menu).");
        }

        void Open()
        {
            if (code.Text.Length == 0) return;
            Clip.Set(LibraryData.Fill(code.Text, folder));
            LibraryData.OpenShell(folder, Current);
        }

        void RunHere()
        {
            if (code.Text.Length == 0) return;
            LibraryData.RunHere(this, folder, Current, code.Text);
        }
    }

    class ScriptReview : Form
    {
        public static bool Confirm(IWin32Window owner, string title, string folder, string script, bool destructive, bool admin)
        {
            using (var f = new ScriptReview(title, folder, script, destructive, admin)) return f.ShowDialog(owner) == DialogResult.OK;
        }

        ScriptReview(string title, string folder, string script, bool destructive, bool admin)
        {
            Text = title; Font = UI.Font; ClientSize = new Size(780, 520); StartPosition = FormStartPosition.CenterScreen;
            MinimizeBox = false; MaximizeBox = false; FormBorderStyle = FormBorderStyle.FixedDialog;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
            string note = "Runs in PowerShell in:  " + folder;
            if (admin) note += "\nAdministrator rights: Windows will ask for permission.";
            if (destructive) note += "\nThis can delete or overwrite data. Read it first.";
            var head = new Label { Dock = DockStyle.Top, Height = 66, Padding = new Padding(14, 12, 14, 0), Text = note, BackColor = UI.Panel, ForeColor = destructive ? UI.Danger : UI.Text };
            head.Resize += (s2, e2) => head.Height = UI.TextHeight(head, 66);
            var code = new TextBox { Dock = DockStyle.Fill, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Both, WordWrap = false, Tag = "code", Font = UI.Mono };
            code.Text = script.Replace("\r\n", "\n").Replace("\n", "\r\n");
            var bar = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 50, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(10, 8, 10, 4), BackColor = UI.Panel };
            var run = new FButton { Text = "Run in PowerShell", Width = 160, Height = 32, DialogResult = DialogResult.OK };
            UI.Primary(run);
            var cancel = new FButton { Text = "Cancel", Width = 100, Height = 32, DialogResult = DialogResult.Cancel };
            bar.Controls.Add(run); bar.Controls.Add(cancel);
            Controls.Add(code); Controls.Add(bar); Controls.Add(head);
            AcceptButton = run; CancelButton = cancel;
            UI.Apply(this);
            code.BackColor = Color.FromArgb(30, 30, 30); code.ForeColor = Color.FromArgb(225, 225, 225);
            Shown += (s, e) => { code.SelectionStart = 0; code.SelectionLength = 0; run.Focus(); };
        }
    }
}
