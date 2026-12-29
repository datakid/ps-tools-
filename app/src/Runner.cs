using System;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows.Forms;

namespace PSTools
{
    static class Runner
    {
        static string ClipText()
        {
            if (TestSink.Active) return TestSink.ClipboardIn;
            try
            {
                if (!Clipboard.ContainsText()) return "";
                string t = Clipboard.GetText();
                return t.Length > 5000 ? t.Substring(0, 5000) : t;
            }
            catch { return ""; }
        }

        public static void Execute(Action a, string[] paths, IWin32Window owner)
        {
            foreach (var p in paths)
                if (!Directory.Exists(p) && !File.Exists(p)) { Program.Msg("Not found:\n" + p); return; }

            if (a.Window != null)
            {
                if (Program.Quiet) { Program.Msg(a.Label + " opens a window and cannot run with --quiet."); return; }
                ShowForm(a.Window(paths), owner);
                return;
            }

            string what = Actions.Describe(paths);
            var spec = ActionCatalog.Current.Find(a.Id);
            bool destructive = spec != null && spec.Risk == Risk.Destructive;

            if (a.Script != null)
            {
                string script;
                try { script = a.Script(paths); }
                catch (Exception ex) { Program.Msg(ex.Message); return; }
                if (!Program.AskDanger(a.Label + "\n\nThis runs in an elevated PowerShell window (Windows will ask for permission):\n\n" + script.Trim())) return;
                try { Launch.Console(script, true, false); }
                catch (Win32Exception) { }
                catch (Exception ex) { Program.Msg(ex.Message); }
                return;
            }

            if (a.Confirm != null)
            {
                string question = string.Format(a.Confirm, what);
                if (!(destructive ? Program.AskDanger(question) : Program.Ask(question))) return;
            }

            Result result = null; Exception error = null;
            var ctx = new Ctx { ClipboardText = ClipText() };
            Journal.Wrote = false;

            if (a.Fast || Program.Quiet)
            {
                try { result = a.Run(paths, ctx); }
                catch (Exception ex) { error = ex; }
            }
            else
            {
                using (var dlg = new ProgressForm(a.Label, ctx))
                {
                    ctx.Report = s => { try { dlg.BeginInvoke((MethodInvoker)(() => dlg.Status = s)); } catch { } };
                    var t = new Thread(() =>
                    {
                        try { result = a.Run(paths, ctx); }
                        catch (Exception ex) { error = ex; }
                        try { dlg.BeginInvoke((MethodInvoker)dlg.Close); } catch { }
                    });
                    t.IsBackground = true;
                    dlg.Shown += (s, e) => t.Start();
                    dlg.ShowDialog(owner);
                    t.Join();
                }
            }

            Finish(a, paths, result, error, owner);
        }

        static void Finish(Action a, string[] paths, Result result, Exception error, IWin32Window owner)
        {
            if (error is OperationCanceledException) { Program.Msg("Cancelled. Changes made so far can be reverted with Undo last."); return; }
            if (error != null) { Program.Fail(error.Message); return; }
            if (result == null) return;

            if (TestSink.Active && result.Rows != null) TestSink.Tables.Add(TestSink.Render(result));
            if (result.ClipText != null)
            {
                Clip.Set(result.ClipText);
                Notify(owner, result.Summary, Journal.Wrote);
                return;
            }
            if (Program.Quiet && result.Rows != null) { Program.Msg(result.Summary); return; }
            if (result.Rows != null && result.Rows.Count > 0)
            {
                ShowForm(new ResultsForm(a.Label + "  -  " + Actions.Describe(paths), result), owner);
                return;
            }
            string s = result.Summary ?? "";
            if ((a.Fast || Program.Quiet || Journal.Wrote) && s.IndexOf('\n') < 0 && s.Length < 160) Notify(owner, s, Journal.Wrote);
            else Program.Msg(s);
        }

        public static void Notify(IWin32Window owner, string text, bool undoable)
        {
            if (TestSink.Active) { TestSink.Toasts.Add(text); return; }
            var m = owner as MainForm;
            if (m != null) m.SetStatus(text);
            else if (Program.Quiet) Console.WriteLine(text);
            else Toast.Run(text, undoable);
        }

        public static void ShowForm(Form f, IWin32Window owner)
        {
            UI.Apply(f);
            if (owner == null) Application.Run(f);
            else f.Show(owner);
        }
    }

    class ProgressForm : Form
    {
        readonly Label status = new Label { Dock = DockStyle.Top, Height = 28, Text = "Working...", AutoEllipsis = true };
        public string Status { set { status.Text = value; } }

        public ProgressForm(string title, Ctx ctx)
        {
            Text = title; FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen; ClientSize = new Size(420, 112); Font = UI.Font;
            Padding = new Padding(18, 16, 18, 14); ShowInTaskbar = true;
            var bar = new FProgress { Dock = DockStyle.Top, Height = 10 };
            var cancel = new FButton { Text = "Cancel", Width = 96, Height = 32, Anchor = AnchorStyles.Right | AnchorStyles.Bottom, Location = new Point(306, 66) };
            cancel.Click += (s, e) => { ctx.Cancel = true; cancel.Enabled = false; status.Text = "Cancelling..."; };
            Controls.Add(cancel); Controls.Add(bar); Controls.Add(status);
            FormClosing += (s, e) => { ctx.Cancel = true; };
            UI.Apply(this);
        }
    }
}
