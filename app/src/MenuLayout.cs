using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace PSTools
{
    class ShellItem
    {
        public string Key = "", Title = "", AppliesTo, Only = "";
        public ActionSpec Spec;
        public bool Open, Extended, Shield, SeparatorBefore;
        public List<ShellItem> Children = new List<ShellItem>();
    }

    static class MenuLayout
    {
        public const int MaxPerMenu = 16;

        class Menu
        {
            public string Suffix, Title, Ids;
        }

        static Menu M(string suffix, string title, string ids)
        {
            return new Menu { Suffix = suffix, Title = title, Ids = ids };
        }

        static string[] Split(string ids)
        {
            return ids.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        }

        const string Main = "", CopyMenu = "1Copy", MoreMenu = "2More", MineMenu = "3Mine";

        const string FolderCopy = "copy.path.quoted copy.path copy.path.fwd copy.path.parent copy.path.wsl copy.size | copy.tree.ascii copy.tree.folders copy.tree.markdown copy.tree.window copy.list.subfolder-paths-rel copy.list.names-inside copy.ai.folder | git.copy.branch git.copy.remote";

        const string FolderMore = "rename.batch organize.by-type organize.by-month organize.flatten | search.duplicates clean.empty-folders-delete dev.clean-build fix.unblock-recursive | inspect.sizes inspect.space-map search.large search.recent search.text | git.status.repos git.pull.repos dev.serve";

        static readonly Menu[] FileMenus =
        {
            M(Main, "PS Tools", "copy.names.selected copy.path.quoted archive.zip-smart archive.extract archive.extract-tar | image.png image.jpg image.resize-1600 image.resize-800 image.strip media.compress-video media.to-mp3 media.gif fix.unblock open.notepad open.vscode | new.group-selected inspect.locking fix.force-delete fix.take-ownership"),
            M(CopyMenu, "PS Tools: Copy", "copy.path copy.path.fwd copy.path.parent copy.path.wsl copy.path.uri copy.names.stem copy.size | copy.hash.sha256 copy.hash.verify copy.contents copy.contents.fenced copy.file.clipboard copy.datauri copy.image.clipboard image.dimensions | git.copy.permalink git.copy.branch"),
            M(MoreMenu, "PS Tools: More", "rename.lower rename.kebab rename.snake rename.number rename.date-prefix | fix.touch fix.attr.readonly-on fix.attr.readonly-off fix.eol.lf fix.eol.crlf fix.bom.remove | inspect.facts inspect.origin compare.mark | git.log.file git.blame.file")
        };

        static readonly Menu[] FolderMenus =
        {
            M(Main, "PS Tools", "copy.names.selected new.download-clip new.paste-image new.paste-text archive.zip-smart search.here | new.dated-folder new.group-selected | open.ps open.terminal open.cmd open.vscode fix.force-delete fix.take-ownership"),
            M(CopyMenu, "PS Tools: Copy", FolderCopy),
            M(MoreMenu, "PS Tools: More", FolderMore)
        };

        static readonly Menu[] BackgroundMenus =
        {
            M(Main, "PS Tools", "system.undo-last new.download-clip new.paste-image new.paste-text archive.zip-smart search.here copy.names.selected | new.dated-folder new.file new.folder-from-clip | open.ps open.terminal open.cmd open.vscode"),
            M(CopyMenu, "PS Tools: Copy", FolderCopy),
            M(MoreMenu, "PS Tools: More", FolderMore)
        };

        static readonly Menu[] DriveMenus =
        {
            M(Main, "PS Tools", "copy.path search.here | inspect.space-map inspect.sizes search.large search.duplicates copy.tree.folders | open.ps open.terminal open.cmd open.wsl")
        };

        public static readonly string[] Suffixes = { Main, CopyMenu, MoreMenu, MineMenu };

        static readonly HashSet<string> ShiftOnly = new HashSet<string> { "fix.force-delete", "fix.take-ownership" };

        static readonly string[] Images = { "png", "jpg", "jpeg", "bmp", "gif", "tif", "tiff" };
        static readonly string[] Binary = Split("png jpg jpeg bmp gif tif tiff webp ico zip 7z rar gz tgz tar exe dll msi iso mp3 mp4 mkv mov avi webm wmv flv m4v wav flac pdf docx xlsx pptx doc xls ppt bin sys");
        static readonly string[] Downloaded = Split("exe msi dll ps1 psm1 psd1 bat cmd vbs js zip 7z rar docx xlsx xlsm pptx pdf chm iso");
        static readonly HashSet<string> TextOnly = new HashSet<string>(Split("copy.contents copy.contents.fenced open.notepad fix.eol.lf fix.eol.crlf fix.bom.add fix.bom.remove git.blame.file"));

        public static string ExtQuery(IEnumerable<string> exts)
        {
            return string.Join(" OR ", exts.Select(e => "System.FileExtension:=\"." + e + "\"").ToArray());
        }

        static void Filter(ActionSpec s, ContextKind ctx, out string query, out string only)
        {
            query = null;
            only = "";
            if (ctx != ContextKind.File) return;
            if (TextOnly.Contains(s.Id))
            {
                query = "NOT (" + ExtQuery(Binary) + ")";
                only = "text files";
                return;
            }
            if (s.Id == "fix.unblock")
            {
                query = ExtQuery(Downloaded);
                only = "programs, scripts, downloads";
                return;
            }
            IEnumerable<string> exts = s.MatchExt;
            if (s.Id == "image.png") exts = Images.Where(e => e != "png");
            if (s.Id == "image.jpg") exts = Images.Where(e => e != "jpg" && e != "jpeg");
            var list = exts.ToList();
            if (list.Count == 0) return;
            query = ExtQuery(list);
            only = list.Count > 3 ? string.Join(", ", list.Take(3).ToArray()) + "..." : string.Join(", ", list.ToArray());
        }

        static bool Usable(ActionSpec s, ContextKind ctx)
        {
            if (s == null || s.AppOnly || s.UserHidden || (s.When & ctx) == 0) return false;
            foreach (var r in s.Requires) if (!Tools.Has(r)) return false;
            return s.Legacy != null || s.IsScript;
        }

        static ShellItem Leaf(ActionSpec s, ContextKind ctx)
        {
            var i = new ShellItem { Key = s.Id, Title = string.IsNullOrEmpty(s.Title) ? s.Id : s.Title, Spec = s, Extended = s.Extended || ShiftOnly.Contains(s.Id), Shield = s.Admin };
            Filter(s, ctx, out i.AppliesTo, out i.Only);
            return i;
        }

        public static List<ShellItem> For(ContextKind ctx, IList<string> favorites, ActionCatalog cat)
        {
            var layout = ctx == ContextKind.File ? FileMenus : ctx == ContextKind.Background ? BackgroundMenus : ctx == ContextKind.Drive ? DriveMenus : FolderMenus;
            var result = new List<ShellItem>();
            var starred = new List<ActionSpec>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var id in favorites)
            {
                if (starred.Count >= Shell.MaxFavoritesPerContext) break;
                var s = cat.Find(id);
                if (Usable(s, ctx) && seen.Add(s.Id)) starred.Add(s);
            }
            foreach (var menu in layout)
            {
                var items = new List<ShellItem>();
                bool separate = false;
                if (menu.Suffix == Main)
                {
                    if (ctx != ContextKind.File) items.Add(new ShellItem { Key = "open", Title = "Open in PS Tools", Open = true });
                    items.AddRange(starred.Select(s => Leaf(s, ctx)));
                    separate = starred.Count > 0;
                }
                foreach (var id in Split(menu.Ids))
                {
                    if (id == "|") { separate = items.Count > 0; continue; }
                    var s = cat.Find(id);
                    if (!Usable(s, ctx) || (menu.Suffix == Main && seen.Contains(s.Id))) continue;
                    var leaf = Leaf(s, ctx);
                    leaf.SeparatorBefore = separate;
                    separate = false;
                    items.Add(leaf);
                }
                if (items.Count > 0) result.Add(new ShellItem { Key = menu.Suffix, Title = menu.Title, Children = items });
            }
            var mine = cat.All.Where(s => Usable(s, ctx) && !seen.Contains(s.Id) && (s.Source == SpecSource.User || (s.Source == SpecSource.Recipe && s.Legacy != null && RecipeData.InMenu(s.Legacy.Id)))).Take(MaxPerMenu).Select(s => Leaf(s, ctx)).ToList();
            if (mine.Count > 0) result.Add(new ShellItem { Key = MineMenu, Title = "PS Tools: Mine", Children = mine });
            return result;
        }

        public static string Describe(List<ShellItem> items)
        {
            var sb = new StringBuilder();
            Describe(sb, items, "");
            return sb.ToString().TrimEnd();
        }

        static void Describe(StringBuilder sb, List<ShellItem> items, string indent)
        {
            foreach (var i in items)
            {
                if (i.SeparatorBefore) sb.AppendLine(indent + "------");
                string note = i.Only.Length > 0 ? "  (" + i.Only + ")" : "";
                if (i.Extended) note += "  (Shift)";
                sb.AppendLine(indent + i.Title + note);
                Describe(sb, i.Children, indent + "    ");
            }
        }
    }
}
