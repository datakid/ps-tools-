using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;

namespace PSTools
{
    static class MenuIcons
    {
        static readonly Color Accent = Color.FromArgb(58, 134, 232);
        static readonly Color Danger = Color.FromArgb(222, 88, 80);
        static readonly int[] Sizes = { 16, 20, 24, 32, 40, 48 };

        static readonly string[] Map =
        {
            "copy.names E8EC", "copy.path.uri E774", "copy.path.wsl E756", "copy.path.parent E74A", "copy.path E71B",
            "copy.hash.verify E73E", "copy.hash E8D7", "copy.contents E8A5", "copy.tree E8FD", "copy.list E8FD", "copy.ai E8FD",
            "copy.size E9D9", "copy.image EB9F", "copy.datauri E943", "copy. E8C8",
            "archive.extract E838", "archive. F012", "image. EB9F", "media.to-mp3 E8D6", "media. E714",
            "new.download E896", "new.paste-image EB9F", "new.paste-text E77F", "new.dated E787", "new.file E8A5", "new.snapshot E722", "new.unwrap E8DA", "new. E8F4",
            "search.recent E81C", "search.duplicates E8C8", "search.empty E8B7", "search. E721",
            "inspect.space EB05", "inspect.sizes E9D2", "inspect.locking E72E", "inspect. E946",
            "open.vscode E943", "open.notepad E70F", "open.admin E7EF", "open. E756",
            "system.undo-last E7A7", "system. E81C", "rename. E8AC", "organize. E8CB",
            "fix.unblock E785", "fix.touch E787", "fix.attr E713", "fix.eol E8D2", "fix.bom E8D2", "fix.force-delete !E74D", "fix.take-ownership EA18", "fix. E90F",
            "clean. !E74D", "dev.clean !E74D", "dev. E943", "compare. E8AB", "links. E71B", "git. F003"
        };

        public static readonly Dictionary<string, string> MenuGlyphs = new Dictionary<string, string>
        {
            { "1Copy", "E8C8" }, { "2More", "E712" }, { "3Mine", "E734" }
        };

        public static string Folder { get { return Journal.Dir + "\\icons"; } }

        public static string PathFor(string code)
        {
            return Folder + "\\v1-" + (code[0] == '!' ? "r" + code.Substring(1) : "b" + code) + ".ico";
        }

        public static string CodeFor(ActionSpec s)
        {
            foreach (var entry in Map)
            {
                int space = entry.IndexOf(' ');
                if (s.Id.StartsWith(entry.Substring(0, space), StringComparison.OrdinalIgnoreCase)) return entry.Substring(space + 1);
            }
            string glyph = PowerMenu.GlyphFor(s);
            return glyph.Length > 0 ? ((int)glyph[0]).ToString("X4") : "E8B7";
        }

        public static void Write(IEnumerable<string> paths)
        {
            if (UI.IconFamily == null) return;
            try
            {
                Directory.CreateDirectory(Folder);
                using (var family = new FontFamily(UI.IconFamily))
                {
                    foreach (var path in paths)
                    {
                        if (File.Exists(path)) continue;
                        string name = Path.GetFileNameWithoutExtension(path);
                        int code = int.Parse(name.Substring(name.Length - 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
                        Color color = name[name.Length - 5] == 'r' ? Danger : Accent;
                        File.WriteAllBytes(path, Icon(family, ((char)code).ToString(), color));
                    }
                }
            }
            catch { }
        }

        static byte[] Icon(FontFamily family, string glyph, Color color)
        {
            var images = new List<byte[]>();
            foreach (int size in Sizes)
            {
                using (var bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb))
                using (var g = Graphics.FromImage(bmp))
                using (var shape = new GraphicsPath())
                using (var brush = new SolidBrush(color))
                using (var png = new MemoryStream())
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    shape.AddString(glyph, family, (int)FontStyle.Regular, size * 0.94f, new PointF(0, 0), StringFormat.GenericTypographic);
                    var b = shape.GetBounds();
                    g.TranslateTransform(size / 2f - (b.Left + b.Width / 2f), size / 2f - (b.Top + b.Height / 2f));
                    g.FillPath(brush, shape);
                    bmp.Save(png, ImageFormat.Png);
                    images.Add(png.ToArray());
                }
            }
            using (var output = new MemoryStream())
            using (var w = new BinaryWriter(output))
            {
                w.Write((ushort)0);
                w.Write((ushort)1);
                w.Write((ushort)images.Count);
                int offset = 6 + 16 * images.Count;
                for (int i = 0; i < images.Count; i++)
                {
                    w.Write((byte)Sizes[i]);
                    w.Write((byte)Sizes[i]);
                    w.Write((byte)0);
                    w.Write((byte)0);
                    w.Write((ushort)1);
                    w.Write((ushort)32);
                    w.Write(images[i].Length);
                    w.Write(offset);
                    offset += images[i].Length;
                }
                foreach (var image in images) w.Write(image);
                w.Flush();
                return output.ToArray();
            }
        }
    }
}
