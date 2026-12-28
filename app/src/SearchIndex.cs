using System;
using System.Collections.Generic;
using System.Linq;

namespace PSTools
{
    class SearchText
    {
        public string Title, Description, Initials;
        public string[] Words, Keywords;
        string sourceTitle;
        List<string> sourceKeywords;

        public static SearchText Of(ActionSpec s)
        {
            var x = s.Index;
            if (x != null && ReferenceEquals(x.sourceTitle, s.Title) && ReferenceEquals(x.sourceKeywords, s.Keywords)) return x;
            x = new SearchText { sourceTitle = s.Title, sourceKeywords = s.Keywords };
            x.Title = s.Title.ToLowerInvariant();
            x.Description = s.Description.ToLowerInvariant();
            x.Words = MenuTree.Words(s.Title);
            x.Keywords = s.Keywords.Select(k => k.ToLowerInvariant()).ToArray();
            x.Initials = string.Concat(x.Words.Select(w => w.Substring(0, 1)).ToArray());
            s.Index = x;
            return x;
        }
    }

    class SearchPlan
    {
        public List<ActionSpec> Items;
        public Dictionary<string, int> Order;
        ActionCatalog catalog;
        ContextKind context;
        string[] paths;
        string folder;
        bool shift;
        IList<string> favorites;
        int favoriteCount;

        public static SearchPlan For(MenuQuery q)
        {
            var p = q.Plan;
            if (p != null && p.catalog == q.Catalog && p.context == q.Context && p.paths == q.Paths && p.folder == q.BackgroundFolder
                && p.shift == q.Shift && p.favorites == q.Favorites && p.favoriteCount == q.Favorites.Count) return p;
            p = new SearchPlan
            {
                catalog = q.Catalog, context = q.Context, paths = q.Paths, folder = q.BackgroundFolder,
                shift = q.Shift, favorites = q.Favorites, favoriteCount = q.Favorites.Count
            };
            p.Items = q.Catalog.All.Where(s => MenuTree.Applies(s, q, true)).ToList();
            p.Order = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            MenuTree.IndexOrder(MenuTree.Build(q), p.Order);
            q.Plan = p;
            return p;
        }
    }

    static class TextMatch
    {
        public static int Distance(string a, string b)
        {
            var d = new int[a.Length + 1, b.Length + 1];
            for (int i = 0; i <= a.Length; i++) d[i, 0] = i;
            for (int j = 0; j <= b.Length; j++) d[0, j] = j;
            for (int i = 1; i <= a.Length; i++)
                for (int j = 1; j <= b.Length; j++)
                {
                    int cost = a[i - 1] == b[j - 1] ? 0 : 1;
                    int v = Math.Min(Math.Min(d[i - 1, j] + 1, d[i, j - 1] + 1), d[i - 1, j - 1] + cost);
                    if (i > 1 && j > 1 && a[i - 1] == b[j - 2] && a[i - 2] == b[j - 1]) v = Math.Min(v, d[i - 2, j - 2] + 1);
                    d[i, j] = v;
                }
            return d[a.Length, b.Length];
        }

        public static bool Close(string typed, string word)
        {
            if (typed.Length < 4 || word.Length < 4 || Math.Abs(typed.Length - word.Length) > 1) return false;
            return Distance(typed, word) <= 1;
        }
    }
}
