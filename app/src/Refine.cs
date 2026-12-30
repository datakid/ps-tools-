using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace PSTools
{
    static class Refine
    {
        public const string Blank = "text";
        const int MaxColumns = 25;

        static readonly HashSet<string> Readers = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "gci", "ls", "dir", "gps", "ps", "gsv", "gc", "cat", "type", "gi", "import-csv", "select-string", "sls"
        };

        static readonly Regex Plain = new Regex("^[A-Za-z_][A-Za-z0-9_]*$", RegexOptions.Compiled);

        static string Name(string column)
        {
            return Plain.IsMatch(column) ? column : Placeholders.Quote(column, ActionShell.PowerShell);
        }

        public static string Append(string command, string stage)
        {
            string c = (command ?? "").Trim();
            if (c.IndexOfAny(new[] { ';', '\n', '\r', '#' }) >= 0) return "& {\r\n" + c + "\r\n} | " + stage;
            return c.TrimEnd('|', ' ') + " | " + stage;
        }

        public static bool CanRepeat(string command)
        {
            string c = (command ?? "").Trim();
            if (c.IndexOfAny(new[] { ';', '\n', '\r', '&' }) >= 0) return false;
            string first = c.Split(new[] { ' ', '\t', '|' }, StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? "";
            if (!first.StartsWith("Get-", StringComparison.OrdinalIgnoreCase) && !Readers.Contains(first)) return false;
            return RiskScan.Classify(c, ActionShell.PowerShell).Risk == Risk.Safe;
        }

        public static List<string> Ordered(List<string> found)
        {
            var has = new HashSet<string>(found, StringComparer.OrdinalIgnoreCase);
            string lead = null;
            if (has.Contains("FullName") && has.Contains("LastWriteTime")) lead = "Name Length LastWriteTime Extension FullName CreationTime";
            else if (has.Contains("ProcessName") && has.Contains("Id")) lead = "Name Id CPU WorkingSet StartTime Path";
            else if (has.Contains("ServiceName") && has.Contains("Status")) lead = "Name DisplayName Status StartType";
            if (lead == null) return found;
            var first = lead.Split(' ').Where(has.Contains).ToList();
            return first.Concat(found.Where(c => !first.Contains(c, StringComparer.OrdinalIgnoreCase))).ToList();
        }

        static void Each(ContextMenuStrip menu, string title, List<string> columns, Func<string, string> stage, Action<string, bool> apply, bool run)
        {
            var parent = new ToolStripMenuItem(title);
            foreach (string column in columns)
            {
                string text = stage(Name(column));
                parent.DropDownItems.Add(column.Replace("&", "&&"), null, (s, e) => apply(text, run));
            }
            menu.Items.Add(parent);
        }

        static void One(ContextMenuStrip menu, string title, string stage, Action<string, bool> apply, bool run)
        {
            menu.Items.Add(title, null, (s, e) => apply(stage, run));
        }

        public static ContextMenuStrip Menu(List<string> found, Action<string, bool> apply)
        {
            var columns = Ordered(found).Take(MaxColumns).ToList();
            var menu = new ContextMenuStrip();
            Fx.ThemeMenu(menu);
            Each(menu, "Only rows where", columns, c => "Where-Object { $_." + c + " -like '*" + Blank + "*' }", apply, false);
            Each(menu, "Sort, largest first", columns, c => "Sort-Object " + c + " -Descending", apply, true);
            Each(menu, "Sort, smallest first", columns, c => "Sort-Object " + c, apply, true);
            Each(menu, "Count by", columns, c => "Group-Object " + c + " -NoElement | Sort-Object Count -Descending", apply, true);
            Each(menu, "Show only the column", columns, c => "Select-Object " + c, apply, true);
            menu.Items.Add(new ToolStripSeparator());
            One(menu, "First 20 rows", "Select-Object -First 20", apply, true);
            One(menu, "How many", "Measure-Object | Select-Object Count", apply, true);
            One(menu, "Every detail", "Format-List *", apply, true);
            menu.Items.Add(new ToolStripSeparator());
            One(menu, "Save as CSV...", "Export-Csv -Path .\\results.csv -NoTypeInformation", apply, false);
            One(menu, "Save as JSON...", "ConvertTo-Json -Depth 3 | Set-Content -Path .\\results.json", apply, false);
            return menu;
        }
    }

    class CommandHint
    {
        public string Message, Button, Text;

        static readonly Regex Missing = new Regex(@"ObjectNotFound: \(([^:()]+):String\)", RegexOptions.Compiled);
        static readonly Regex Term = new Regex(@"'([^'\s]+)' is not recognized", RegexOptions.Compiled);

        static string FirstWord(string s)
        {
            return (s ?? "").Split(new[] { ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? "";
        }

        static string Head(string s)
        {
            return string.Join(" ", (s ?? "").Split(new[] { ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries).Take(2).ToArray());
        }

        static CommandHint BadOption(string script, string flat)
        {
            if (flat.IndexOf("NamedParameterNotFound", StringComparison.Ordinal) < 0 && flat.IndexOf("PositionalParameterNotFound", StringComparison.Ordinal) < 0) return null;
            var sheet = CheatSheetData.Current;
            var all = sheet.Bash.Concat(sheet.Cmd).Where(t => !t.To.TrimStart().StartsWith("#")).ToList();
            var hit = all.FirstOrDefault(t => string.Equals(t.From.Trim(), script.Trim(), StringComparison.OrdinalIgnoreCase))
                ?? all.FirstOrDefault(t => string.Equals(Head(t.From), Head(script), StringComparison.OrdinalIgnoreCase));
            if (hit == null) return null;
            return new CommandHint { Message = "PowerShell does not take those options. Similar: " + hit.To, Button = "Use this example", Text = hit.To };
        }

        public static CommandHint For(string script, string errors)
        {
            string flat = Regex.Replace(errors ?? "", @"\s+", " ");
            var m = Term.Match(flat);
            if (!m.Success && flat.IndexOf("CommandNotFoundException", StringComparison.Ordinal) >= 0) m = Missing.Match(flat);
            if (!m.Success) return BadOption(script, flat);
            string word = m.Groups[1].Value.Trim();
            var sheet = CheatSheetData.Current;
            var same = sheet.Bash.Concat(sheet.Cmd)
                .Where(t => !t.To.TrimStart().StartsWith("#") && string.Equals(FirstWord(t.From), word, StringComparison.OrdinalIgnoreCase)).ToList();
            var hit = same.FirstOrDefault(t => string.Equals(t.From.Trim(), script.Trim(), StringComparison.OrdinalIgnoreCase)) ?? same.FirstOrDefault();
            if (hit != null) return new CommandHint { Message = "PowerShell has no " + word + ". Similar: " + hit.To, Button = "Use this example", Text = hit.To };
            string near = RunComplete.Nearest(word);
            if (near == null) return null;
            int at = script.IndexOf(word, StringComparison.OrdinalIgnoreCase);
            if (at < 0) return null;
            return new CommandHint { Message = word + " was not found. Did you mean " + near + "?", Button = "Use " + near, Text = script.Substring(0, at) + near + script.Substring(at + word.Length) };
        }
    }
}
