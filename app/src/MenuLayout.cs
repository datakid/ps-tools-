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
        public bool Open, Extended, Single, Shield, SeparatorBefore;
        public List<ShellItem> Children = new List<ShellItem>();

        public bool IsGroup { get { return Spec == null && !Open; } }
    }

    static class MenuLayout
    {
        public const int MaxPerGroup = 16;

        class Group
        {
            public string Name;
            public string[] Ids;
        }

        class Layout
        {
            public string[] Flat;
            public Group[] Groups;
        }

        static Group G(string name, string ids)
        {
            return new Group { Name = name, Ids = Split(ids) };
        }

        static string[] Split(string ids)
        {
            return ids.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        }

        static readonly Layout FileLayout = new Layout
        {
            Flat = Split("copy.names.selected copy.path.quoted archive.zip-smart archive.extract archive.extract-tar"),
            Groups = new[]
            {
                G("Image", "image.png image.jpg image.resize-1600 image.resize-800 image.strip copy.image.clipboard image.dimensions"),
                G("Media", "media.compress-video media.gif media.to-mp3"),
                G("Copy", "copy.path copy.path.fwd copy.path.parent copy.path.wsl copy.path.uri copy.names.stem copy.size copy.hash.sha256 copy.hash.verify copy.contents copy.contents.fenced copy.file.clipboard copy.datauri"),
                G("Organize", "new.group-selected rename.lower rename.title rename.kebab rename.snake rename.ext-lower rename.number rename.date-prefix"),
                G("Fix", "fix.unblock fix.touch fix.attr.readonly-on fix.attr.readonly-off fix.attr.hide fix.attr.unhide fix.eol.lf fix.eol.crlf fix.bom.add fix.bom.remove fix.force-delete fix.take-ownership"),
                G("Inspect", "inspect.locking inspect.facts inspect.origin compare.mark"),
                G("Git", "git.log.file git.blame.file git.copy.permalink git.copy.branch"),
                G("Open with", "open.notepad open.vscode open.ps open.terminal open.cmd")
            }
        };

        static readonly Layout FolderLayout = new Layout
        {
            Flat = Split("copy.names.selected new.download-clip new.paste-image new.paste-text archive.zip-smart search.here"),
            Groups = new[]
            {
                G("Copy", "copy.path.quoted copy.path copy.path.fwd copy.path.parent copy.tree.ascii copy.tree.folders copy.tree.markdown copy.list.subfolder-paths-rel copy.list.names-inside copy.ai.folder copy.size copy.tree.window"),
                G("New", "new.dated-folder new.file new.folder-from-clip new.from-clip-tree new.group-selected new.snapshot new.unwrap system.undo-history"),
                G("Organize", "rename.batch organize.by-type organize.by-ext organize.by-month organize.flatten rename.lower rename.kebab"),
                G("Clean up", "search.duplicates search.empty clean.empty-folders-delete dev.clean-build fix.unblock-recursive fix.force-delete fix.take-ownership"),
                G("Inspect", "inspect.sizes inspect.space-map inspect.types search.large search.recent search.long-paths search.text inspect.locking compare.mark compare.with-marked"),
                G("Git", "git.status.repos git.pull.repos git.fetch.repos git.open.web git.copy.branch git.copy.remote"),
                G("Dev", "dev.serve dev.npm-install dev.pip-venv links.junction links.symlink links.hard"),
                G("Open", "open.ps open.pwsh open.terminal open.cmd open.wsl open.vscode open.gitbash open.admin")
            }
        };

        static readonly Layout BackgroundLayout = new Layout
        {
            Flat = Split("copy.names.selected system.undo-last new.download-clip new.paste-image new.paste-text archive.zip-smart search.here"),
            Groups = FolderLayout.Groups
        };

        static readonly Layout DriveLayout = new Layout
        {
            Flat = Split("copy.path inspect.space-map search.here open.ps"),
            Groups = new[]
            {
                G("Copy", "copy.tree.ascii copy.tree.folders copy.list.subfolder-paths copy.list.names-inside copy.size"),
                G("Inspect", "inspect.sizes inspect.types search.large search.recent search.long-paths search.duplicates"),
                G("Open", "open.pwsh open.terminal open.cmd open.wsl open.vscode open.admin")
            }
        };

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
            var i = new ShellItem { Key = s.Id, Title = string.IsNullOrEmpty(s.Title) ? s.Id : s.Title, Spec = s, Extended = s.Extended, Single = s.Multi == MultiMode.Single, Shield = s.Admin };
            Filter(s, ctx, out i.AppliesTo, out i.Only);
            return i;
        }

        static ShellItem Folder(string name, List<ShellItem> children)
        {
            var g = new ShellItem { Key = "m-" + RecipeData.Slug(name), Title = name, Children = children };
            g.Extended = children.All(c => c.Extended);
            g.Single = children.All(c => c.Single);
            if (children.All(c => c.AppliesTo != null))
            {
                var parts = children.Select(c => c.AppliesTo).Distinct().ToList();
                g.AppliesTo = parts.Count == 1 ? parts[0] : string.Join(" OR ", parts.Select(p => "(" + p + ")").ToArray());
                g.Only = children.Select(c => c.Only).Distinct().Count() == 1 ? children[0].Only : "matching files";
            }
            return g;
        }

        public static List<ShellItem> For(ContextKind ctx, IList<string> favorites, ActionCatalog cat)
        {
            var layout = ctx == ContextKind.File ? FileLayout : ctx == ContextKind.Background ? BackgroundLayout : ctx == ContextKind.Drive ? DriveLayout : FolderLayout;
            var items = new List<ShellItem>();
            var top = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (ctx != ContextKind.File) items.Add(new ShellItem { Key = "open", Title = "Open in PS Tools", Open = true });

            int favs = 0;
            foreach (var id in favorites)
            {
                if (favs >= Shell.MaxFavoritesPerContext) break;
                var s = cat.Find(id);
                if (!Usable(s, ctx) || !top.Add(s.Id)) continue;
                items.Add(Leaf(s, ctx));
                favs++;
            }
            int firstDefault = items.Count;
            foreach (var id in layout.Flat)
            {
                var s = cat.Find(id);
                if (Usable(s, ctx) && top.Add(s.Id)) items.Add(Leaf(s, ctx));
            }
            if (favs > 0 && items.Count > firstDefault) items[firstDefault].SeparatorBefore = true;

            var groups = new List<ShellItem>();
            foreach (var g in layout.Groups)
            {
                var children = new List<ShellItem>();
                foreach (var id in g.Ids)
                {
                    var s = cat.Find(id);
                    if (Usable(s, ctx) && !top.Contains(s.Id) && children.Count < MaxPerGroup) children.Add(Leaf(s, ctx));
                }
                if (children.Count > 0) groups.Add(Folder(g.Name, children));
            }
            var recipes = cat.All.Where(s => s.Source == SpecSource.Recipe && s.Legacy != null && RecipeData.InMenu(s.Legacy.Id) && Usable(s, ctx) && !top.Contains(s.Id)).Take(MaxPerGroup).Select(s => Leaf(s, ctx)).ToList();
            if (recipes.Count > 0) groups.Add(Folder("Recipes", recipes));
            var mine = cat.All.Where(s => s.Source == SpecSource.User && Usable(s, ctx) && !top.Contains(s.Id)).Take(MaxPerGroup).Select(s => Leaf(s, ctx)).ToList();
            if (mine.Count > 0) groups.Add(Folder("My actions", mine));
            if (groups.Count > 0 && items.Count > 0) groups[0].SeparatorBefore = true;
            items.AddRange(groups);
            return items;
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
                string note = i.Only.Length > 0 && !i.IsGroup ? "  (" + i.Only + ")" : "";
                if (i.Extended) note += "  (Shift)";
                sb.AppendLine(indent + i.Title + note);
                Describe(sb, i.Children, indent + "    ");
            }
        }
    }
}
