param([Parameter(Mandatory = $true)][string]$Exe, [string]$Shots)

$ErrorActionPreference = 'Stop'
$Exe = (Resolve-Path $Exe).Path

Add-Type -ReferencedAssemblies System.Windows.Forms, System.Drawing -TypeDefinition @"
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using System.Drawing;
using System.Drawing.Imaging;
using System.Windows.Forms;

public static class ShellMenu
{
    public static string ShotDir = "", ShotName = "";

    [DllImport("user32.dll")] static extern bool TrackPopupMenuEx(IntPtr menu, uint flags, int x, int y, IntPtr hwnd, IntPtr parameters);
    [DllImport("user32.dll")] static extern bool EndMenu();
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr hwnd);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindWindow(string cls, string name);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr hwnd, out Bounds bounds);

    [StructLayout(LayoutKind.Sequential)]
    struct Bounds { public int left, top, right, bottom; }

    static void Picture(IntPtr menu, string file)
    {
        using (var owner = new Form { Width = 10, Height = 10, StartPosition = FormStartPosition.Manual, Left = 0, Top = 0, FormBorderStyle = FormBorderStyle.None })
        using (var timer = new Timer { Interval = 900 })
        {
            owner.Show();
            SetForegroundWindow(owner.Handle);
            timer.Tick += (s, e) =>
            {
                timer.Stop();
                try
                {
                    Bounds r;
                    IntPtr popup = FindWindow("#32768", null);
                    if (popup != IntPtr.Zero && GetWindowRect(popup, out r) && r.right > r.left && r.bottom > r.top)
                        using (var bmp = new Bitmap(r.right - r.left, r.bottom - r.top))
                        {
                            using (var g = Graphics.FromImage(bmp)) g.CopyFromScreen(r.left, r.top, 0, 0, bmp.Size);
                            bmp.Save(file, ImageFormat.Png);
                        }
                }
                finally { EndMenu(); }
            };
            timer.Start();
            TrackPopupMenuEx(menu, 0, 20, 20, owner.Handle, IntPtr.Zero);
        }
    }
    [ComImport, Guid("000214E6-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IShellFolder
    {
        void ParseDisplayName(IntPtr hwnd, IntPtr bc, [MarshalAs(UnmanagedType.LPWStr)] string name, IntPtr eaten, out IntPtr pidl, IntPtr attributes);
        void EnumObjects(IntPtr hwnd, int flags, out IntPtr list);
        void BindToObject(IntPtr pidl, IntPtr bc, ref Guid riid, out IntPtr ppv);
        void BindToStorage(IntPtr pidl, IntPtr bc, ref Guid riid, out IntPtr ppv);
        [PreserveSig] int CompareIDs(IntPtr lparam, IntPtr a, IntPtr b);
        void CreateViewObject(IntPtr hwnd, ref Guid riid, out IntPtr ppv);
        void GetAttributesOf(uint count, [MarshalAs(UnmanagedType.LPArray)] IntPtr[] pidls, ref uint attributes);
        void GetUIObjectOf(IntPtr hwnd, uint count, [MarshalAs(UnmanagedType.LPArray)] IntPtr[] pidls, ref Guid riid, IntPtr reserved, out IntPtr ppv);
    }

    [ComImport, Guid("BCFCE0A0-EC17-11D0-8D10-00A0C90F2719"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IContextMenu3
    {
        [PreserveSig] int QueryContextMenu(IntPtr menu, uint index, uint first, uint last, uint flags);
        [PreserveSig] int InvokeCommand(IntPtr info);
        [PreserveSig] int GetCommandString(IntPtr id, uint flags, IntPtr reserved, IntPtr name, uint max);
        [PreserveSig] int HandleMenuMsg(uint msg, IntPtr w, IntPtr l);
        [PreserveSig] int HandleMenuMsg2(uint msg, IntPtr w, IntPtr l, IntPtr result);
    }

    [ComImport, Guid("DFD3B6B5-C10C-4BE9-85F6-A66969F402F6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IExplorerBrowser
    {
        void Initialize(IntPtr parent, ref RECT rect, ref FOLDERSETTINGS settings);
        void Destroy();
        void SetRect(IntPtr defer, RECT rect);
        void SetPropertyBag([MarshalAs(UnmanagedType.LPWStr)] string bag);
        void SetEmptyText([MarshalAs(UnmanagedType.LPWStr)] string text);
        void SetFolderSettings(ref FOLDERSETTINGS settings);
        void Advise(IntPtr events, out uint cookie);
        void Unadvise(uint cookie);
        void SetOptions(uint options);
        void GetOptions(out uint options);
        void BrowseToIDList(IntPtr pidl, uint flags);
        void BrowseToObject(IntPtr unknown, uint flags);
        void FillFromObject(IntPtr unknown, uint flags);
        void RemoveAll();
        void GetCurrentView(ref Guid riid, out IntPtr view);
    }

    [ComImport, Guid("000214E3-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IShellView
    {
        void GetWindow(out IntPtr hwnd);
        void ContextSensitiveHelp(bool enter);
        [PreserveSig] int TranslateAccelerator(IntPtr msg);
        void EnableModeless(bool enable);
        void UIActivate(uint state);
        void Refresh();
        void CreateViewWindow(IntPtr previous, IntPtr settings, IntPtr browser, IntPtr rect, out IntPtr hwnd);
        void DestroyViewWindow();
        void GetCurrentInfo(IntPtr settings);
        void AddPropertySheetPages(uint reserved, IntPtr add, IntPtr lparam);
        void SaveViewState();
        void SelectItem(IntPtr pidl, uint flags);
        void GetItemObject(uint item, ref Guid riid, out IntPtr ppv);
    }

    [StructLayout(LayoutKind.Sequential)]
    struct RECT { public int left, top, right, bottom; }

    [StructLayout(LayoutKind.Sequential)]
    struct FOLDERSETTINGS { public uint mode, flags; }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern IntPtr CreateWindowEx(int ex, string cls, string name, int style, int x, int y, int w, int h, IntPtr parent, IntPtr menu, IntPtr instance, IntPtr param);
    [DllImport("user32.dll")] static extern bool DestroyWindow(IntPtr hwnd);

    [StructLayout(LayoutKind.Sequential)]
    struct MENUITEMINFO
    {
        public uint cbSize, fMask, fType, fState, wID;
        public IntPtr hSubMenu, hbmpChecked, hbmpUnchecked, dwItemData, dwTypeData;
        public uint cch;
        public IntPtr hbmpItem;
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = false)]
    static extern void SHParseDisplayName(string name, IntPtr bc, out IntPtr pidl, uint sfgao, out uint psfgao);
    [DllImport("shell32.dll", PreserveSig = false)]
    static extern void SHBindToParent(IntPtr pidl, ref Guid riid, out IShellFolder folder, out IntPtr child);
    [DllImport("shell32.dll", PreserveSig = false)]
    static extern void SHGetDesktopFolder(out IShellFolder folder);
    [DllImport("user32.dll")] static extern IntPtr CreatePopupMenu();
    [DllImport("user32.dll")] static extern bool DestroyMenu(IntPtr menu);
    [DllImport("user32.dll")] static extern int GetMenuItemCount(IntPtr menu);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern bool GetMenuItemInfo(IntPtr menu, uint item, bool byPosition, ref MENUITEMINFO info);

    static readonly Guid FolderId = new Guid("000214E6-0000-0000-C000-000000000046");
    static readonly Guid MenuId = new Guid("000214E4-0000-0000-C000-000000000046");

    public static string[] ForItems(string[] paths)
    {
        var children = new IntPtr[paths.Length];
        IShellFolder parent = null;
        for (int i = 0; i < paths.Length; i++)
        {
            IntPtr full; uint attr;
            SHParseDisplayName(paths[i], IntPtr.Zero, out full, 0, out attr);
            Guid fid = FolderId;
            IShellFolder folder;
            SHBindToParent(full, ref fid, out folder, out children[i]);
            if (parent == null) parent = folder;
        }
        Guid mid = MenuId;
        IntPtr menu;
        parent.GetUIObjectOf(IntPtr.Zero, (uint)children.Length, children, ref mid, IntPtr.Zero, out menu);
        return Read(menu);
    }

    public static string[] ForBackground(string path)
    {
        IntPtr full; uint attr;
        SHParseDisplayName(path, IntPtr.Zero, out full, 0, out attr);
        IntPtr window = CreateWindowEx(0, "Static", "host", 0x00CF0000, 0, 0, 800, 600, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero);
        var browser = (IExplorerBrowser)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("71F96385-DDD6-48D3-A0C1-AE06E8B055FB")));
        var rect = new RECT { right = 780, bottom = 560 };
        var settings = new FOLDERSETTINGS { mode = 1 };
        browser.Initialize(window, ref rect, ref settings);
        browser.BrowseToIDList(full, 0);
        Guid viewId = new Guid("000214E3-0000-0000-C000-000000000046");
        IntPtr raw;
        browser.GetCurrentView(ref viewId, out raw);
        var view = (IShellView)Marshal.GetObjectForIUnknown(raw);
        Guid mid = MenuId;
        IntPtr menu;
        view.GetItemObject(0, ref mid, out menu);
        Site = view;
        var lines = Read(menu);
        Site = null;
        browser.Destroy();
        DestroyWindow(window);
        return lines;
    }

    [ComImport, Guid("FC4801A3-2BA9-11CF-A229-00AA003D7352"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IObjectWithSite
    {
        void SetSite([MarshalAs(UnmanagedType.IUnknown)] object site);
        void GetSite(ref Guid riid, out IntPtr site);
    }

    static object Site;

    static string[] Read(IntPtr unknown)
    {
        var cm = (IContextMenu3)Marshal.GetObjectForIUnknown(unknown);
        var withSite = cm as IObjectWithSite;
        if (withSite != null && Site != null) withSite.SetSite(Site);
        IntPtr menu = CreatePopupMenu();
        var lines = new List<string>();
        cm.QueryContextMenu(menu, 0, 1, 0x7FFF, 0);
        int count = GetMenuItemCount(menu);
        int pictures = 0;
        for (int i = 0; i < count; i++)
        {
            string text; IntPtr sub;
            Item(menu, i, out text, out sub);
            if (!text.StartsWith("PS Tools") || sub == IntPtr.Zero) continue;
            cm.HandleMenuMsg(0x117, sub, (IntPtr)i);
            Walk(cm, sub, text + " > ", lines);
            if (ShotDir.Length > 0) Picture(sub, System.IO.Path.Combine(ShotDir, "part-" + ShotName + "-" + (++pictures) + ".png"));
        }
        if (ShotDir.Length > 0) Picture(menu, System.IO.Path.Combine(ShotDir, "part-" + ShotName + "-0.png"));
        DestroyMenu(menu);
        return lines.ToArray();
    }

    static void Walk(IContextMenu3 cm, IntPtr menu, string prefix, List<string> lines)
    {
        int count = GetMenuItemCount(menu);
        for (int i = 0; i < count; i++)
        {
            string text; IntPtr sub;
            Item(menu, i, out text, out sub);
            if (text.Length == 0) continue;
            lines.Add(prefix + text);
            if (sub == IntPtr.Zero) continue;
            cm.HandleMenuMsg(0x117, sub, (IntPtr)i);
            Walk(cm, sub, prefix + text + " > ", lines);
        }
    }

    static void Item(IntPtr menu, int index, out string text, out IntPtr sub)
    {
        var info = new MENUITEMINFO();
        info.cbSize = (uint)Marshal.SizeOf(typeof(MENUITEMINFO));
        info.fMask = 0x4 | 0x40 | 0x100;
        IntPtr buffer = Marshal.AllocHGlobal(1024);
        Marshal.WriteInt16(buffer, 0);
        info.dwTypeData = buffer;
        info.cch = 511;
        GetMenuItemInfo(menu, (uint)index, true, ref info);
        text = (info.fType & 0x800) != 0 ? "" : (Marshal.PtrToStringUni(buffer) ?? "").Replace("&", "");
        sub = info.hSubMenu;
        Marshal.FreeHGlobal(buffer);
    }
}
"@

$root = Join-Path ([IO.Path]::GetTempPath()) ('pstools-shell-' + [guid]::NewGuid().ToString('N'))
$data = Join-Path $root 'data'
$work = Join-Path $root 'work'
New-Item -ItemType Directory -Force $data, $work, (Join-Path $work 'sub') | Out-Null
foreach ($n in 'a.txt', 'b.txt', 'c.png', 'd.zip', 'e.exe') { [IO.File]::WriteAllText((Join-Path $work $n), 'x') }

function Run-Exe([string[]]$Arguments) {
    $p = Start-Process -FilePath $Exe -ArgumentList $Arguments -Wait -PassThru -WindowStyle Hidden
    if ($p.ExitCode -ne 0) { throw ('PSTools ' + ($Arguments -join ' ') + ' exited ' + $p.ExitCode) }
}

function Join-MenuPictures([string]$Folder) {
    Add-Type -AssemblyName System.Drawing
    Get-ChildItem -LiteralPath $Folder -Filter 'part-*.png' | Group-Object { ($_.BaseName -split '-')[1] } | ForEach-Object {
        $images = @($_.Group | Sort-Object Name | ForEach-Object { [Drawing.Image]::FromFile($_.FullName) })
        $width = ($images | Measure-Object Width -Sum).Sum + 12 * ($images.Count + 1)
        $height = ($images | Measure-Object Height -Maximum).Maximum + 24
        $canvas = New-Object Drawing.Bitmap ([int]$width), ([int]$height)
        $g = [Drawing.Graphics]::FromImage($canvas)
        $g.Clear([Drawing.Color]::FromArgb(120, 130, 145))
        $x = 12
        foreach ($image in $images) { $g.DrawImage($image, $x, 12, $image.Width, $image.Height); $x += $image.Width + 12; $image.Dispose() }
        $g.Dispose()
        $canvas.Save((Join-Path $Folder ('menu-' + $_.Name + '.png')), [Drawing.Imaging.ImageFormat]::Png)
        $canvas.Dispose()
    }
    Remove-Item -Path (Join-Path $Folder 'part-*.png') -Force
}

$script:failed = 0
function Check([string]$Name, [bool]$Ok) {
    if ($Ok) { Write-Host "PASS $Name" }
    else { Write-Host "FAIL $Name"; Write-Host "::error title=Explorer menu::$Name"; $script:failed++ }
}
function Show([string]$Name, $Lines) {
    Write-Host "== $Name"
    $Lines | ForEach-Object { Write-Host "   $_" }
    Write-Host ("::notice title=Explorer menu $Name::" + (($Lines -join '%0A') -replace "`r|`n", ''))
}
function Has($Lines, [string]$Entry) { return [bool]($Lines | Where-Object { $_ -eq $Entry -or $_.EndsWith(' > ' + $Entry) }) }

try {
    Run-Exe '--install', '--quiet', '--data-dir', "`"$data`""
    if ($Shots) {
        New-Item -ItemType Directory -Force $Shots | Out-Null
        [ShellMenu]::ShotDir = (Resolve-Path $Shots).Path
    }
    function Items($Name, [string[]]$Paths) { [ShellMenu]::ShotName = $Name; return [ShellMenu]::ForItems($Paths) }
    $txt = Items 'text' @((Join-Path $work 'a.txt'))
    $png = Items 'image' @((Join-Path $work 'c.png'))
    $zip = Items 'zip' @((Join-Path $work 'd.zip'))
    $bin = Items 'program' @((Join-Path $work 'e.exe'))
    $two = Items 'two' @((Join-Path $work 'a.txt'), (Join-Path $work 'b.txt'))
    $dir = Items 'folder' @((Join-Path $work 'sub'))
    [ShellMenu]::ShotName = 'background'
    $back = [ShellMenu]::ForBackground($work)
    $drive = Items 'drive' @('C:\')
    if ($Shots) { Join-MenuPictures ([ShellMenu]::ShotDir) }

    Show 'text file' $txt
    Show 'image' $png
    Show 'two files' $two
    Show 'folder' $dir
    Show 'background' $back
    Show 'drive' $drive

    Check 'text file has Copy path and Zip' ((Has $txt 'Path (quoted)') -and (Has $txt 'Zip (skip build folders)'))
    Check 'text file has no image or extract entries' (-not (Has $txt 'Convert to JPEG') -and -not (Has $txt 'Extract here (smart)'))
    Check 'text file offers file contents and line endings' ((Has $txt 'File contents') -and (Has $txt 'Line endings to LF'))
    Check 'image offers Convert to JPEG but not PNG to PNG' ((Has $png 'Convert to JPEG') -and -not (Has $png 'Convert to PNG'))
    Check 'image hides text entries' (-not (Has $png 'File contents') -and -not (Has $png 'Line endings to LF'))
    Check 'zip offers Extract here' (Has $zip 'Extract here (smart)')
    Check 'program offers Unblock' (Has $bin 'Unblock selected files')
    Check 'two files keep the menu' (Has $two 'SHA-256')
    Check 'folder has the daily entries' ((Has $dir 'Open in PS Tools') -and (Has $dir 'Paste image as PNG') -and (Has $dir 'Tree (ASCII)'))
    Check 'force delete and take ownership are not in the default menu' (-not (Has $dir 'Force delete') -and -not (Has $txt 'Take ownership'))
    Check 'background has Undo last' (Has $back 'Undo last action')
    Check 'drive offers no zip or paste' ((@($drive).Count -gt 0) -and -not (@($drive) -match 'Zip|Paste'))

    $target = Join-Path $work 'a.txt'
    $verb = Get-ChildItem -LiteralPath 'Registry::HKEY_CURRENT_USER\Software\Classes\*\shell\PSTools\shell' | Where-Object { $_.PSChildName -like '*copy.path.quoted' } | Select-Object -First 1
    $command = (Get-Item -LiteralPath ($verb.PSPath + '\command')).GetValue('').Replace('%1', $target)
    $split = $command.IndexOf('" ') + 1
    $file = $command.Substring(1, $split - 2)
    $arguments = $command.Substring($split + 1)
    $expected = '"' + $target + '"'
    $times = @(foreach ($i in 1..7) {
        Set-Clipboard -Value 'stale'
        $watch = [Diagnostics.Stopwatch]::StartNew()
        $process = Start-Process -FilePath $file -ArgumentList $arguments -PassThru
        while ($watch.ElapsedMilliseconds -lt 15000 -and ([string](Get-Clipboard -Raw)).Trim() -ne $expected) { Start-Sleep -Milliseconds 15 }
        $watch.ElapsedMilliseconds
        $process.WaitForExit(20000) | Out-Null
    })
    Check 'clicking Path (quoted) puts the quoted path on the clipboard' (([string](Get-Clipboard -Raw)).Trim() -eq $expected)
    $sorted = @($times | Sort-Object)
    Write-Host ('::notice title=Click to clipboard::median {0:N0} ms, fastest {1:N0} ms, slowest {2:N0} ms over {3} runs' -f $sorted[3], $sorted[0], $sorted[6], $sorted.Count)

    $many = Join-Path $root 'many'
    New-Item -ItemType Directory -Force $many | Out-Null
    $paths = @(foreach ($i in 1..40) { $f = Join-Path $many ('file{0:D2}.txt' -f $i); [IO.File]::WriteAllText($f, 'x'); $f })
    Set-Clipboard -Value 'stale'
    $running = @(foreach ($p in $paths) { Start-Process -FilePath $file -ArgumentList ($arguments.Replace($target, $p)) -PassThru })
    foreach ($r in $running) { $r.WaitForExit(30000) | Out-Null }
    $lines = @((Get-Clipboard) | Where-Object { $_ })
    Check ('40 selected files arrive as one copy, got ' + $lines.Count) ($lines.Count -eq 40)

    $shown = @{ 'Directory\shell' = $dir; 'Directory\Background\shell' = $back; 'Drive\shell' = $drive; '*\shell' = $txt }
    foreach ($base in $shown.Keys) {
        $missing = @()
        foreach ($menu in Get-ChildItem -LiteralPath ('Registry::HKEY_CURRENT_USER\Software\Classes\' + $base) | Where-Object { $_.PSChildName -like 'PSTools*' }) {
            foreach ($item in Get-ChildItem -LiteralPath ($menu.PSPath + '\shell')) {
                if (($null -ne $item.GetValue('AppliesTo')) -or ($null -ne $item.GetValue('Extended'))) { continue }
                $want = $menu.GetValue('MUIVerb') + ' > ' + $item.GetValue('MUIVerb')
                if (-not (@($shown[$base]) -contains $want)) { $missing += $want }
            }
        }
        Check ("$base shows every registered entry " + ($missing -join ', ')) ($missing.Count -eq 0)
    }
}
finally {
    Run-Exe '--uninstall', '--quiet', '--data-dir', "`"$data`""
    Remove-Item -LiteralPath $root -Recurse -Force -ErrorAction SilentlyContinue
}
if ($script:failed -gt 0) { exit 1 }
exit 0
