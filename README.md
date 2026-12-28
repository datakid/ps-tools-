# PS Tools

A small native Windows tool for the folder you are looking at. Right-click and pick from a native PS Tools menu that shows only what fits what you clicked. It also has a console that runs PowerShell, PowerShell 7 or cmd with history and a safety check, a cheat sheet of 400 PowerShell commands written as tasks, and a folder of your own scripts that become menu items.

One `PSTools.exe` (C# and WinForms on the .NET Framework that Windows already has). No installer, no background process, no administrator rights for the app itself.

**Download:** https://github.com/datakid/ps-tools-/releases

![The PS Tools menus on a right-clicked folder](docs/img/menu.png)

## The 30-second tour

**Home.** Pick the working folder (type it, Browse, or drop a folder on the window). Home shows what fits that folder, your favorites, what you ran recently, and a short get-started list.

![Home](docs/img/home.png)

**Right-click menu.** Real Explorer menus, no popup and nothing to start until you click an entry: PS Tools for daily actions, PS Tools: Copy and PS Tools: More for the rest. Images get convert and resize, zips get Extract, text files get contents and line endings, programs and downloads get Unblock. Drives never offer zip or paste. Entries that need git, VS Code, Node, Python or FFmpeg appear only when the tool is installed. Starred actions move to the top of PS Tools, hidden actions disappear, and your recipes and script actions appear under PS Tools: Mine. Explorer shows at most 16 entries per menu. Inside the app, Ctrl+K searches every action and the cheat sheet, forgives small typos, and runs a command when you start with `>`, for example `> git status`.

**Actions.** The whole tree with search and a details card: what the action does, where its result goes, what it changes, and the PowerShell behind it. Run it, star it, copy the command, open it in the Run console, duplicate it as your own, or hide it.

![Actions](docs/img/actions.png)

**Run console.** Type any command and press Enter. Shift+Enter starts a new line, and `cd` changes the working folder. Preview (Ctrl+Shift+Enter) shows what a PowerShell command would change without changing it, and refuses commands it cannot preview. Refine sorts, filters, counts or saves the results without typing. A mistyped or bash command gets a suggested PowerShell version. Output streams in, Stop ends the whole process tree, Ctrl+R searches history, commands that change files are flagged before they run, and Save as action turns a command into a menu item with the folder filled in for you.

![Run console](docs/img/run-console.png)

**Cheat sheet.** 399 entries in 25 categories, plus tables that translate cmd and bash commands to PowerShell. Search by what you want to do or by the command you already know: typing `grep` finds Select-String. Try here opens the example in the Run console and never runs it for you.

![Cheat sheet](docs/img/cheatsheet.png)

**Settings.** Theme, the Explorer menu (install, remove, favorites with order, a preview of what Explorer will show), your actions folder with its problems list, Run console options, data and privacy, About.

![Settings](docs/img/settings.png)

## What it does not do

- It runs on Windows only. It uses WinForms, the registry and Explorer.
- It has no installer and no background process. While a PS Tools window is open it may keep one idle PowerShell process ready so commands start faster; it ends with the app. The app itself needs no administrator rights. Administrator actions show the exact script first and need UAC.
- The Explorer menu filters by what you clicked (file type, folder, empty space, drive, number of items) and by installed tools. Native menus cannot look inside a folder, so Git entries also show in folders that are not repositories.
- Explorer cannot hide single-item actions when several items are selected; PS Tools tells you instead of running them.
- After installing a new tool such as git, open PS Tools once to refresh the menu.
- Undo covers actions that change files: moves, renames, new folders, pasted and downloaded files, zips, extractions, converted images, links, timestamps, attributes and text rewrites. The history keeps the last 10 operations and at most 1 GB of backups. Scripts you run from the Run console or your own actions folder are not covered by Undo.
- Deletions use the Recycle Bin, except force delete and build-folder delete, which say so.
- Recipes can only chain actions that finish without opening a window or asking a question. Result lists, clipboard-paste actions, administrator actions and the System module are not offered as steps.
- Saving recipes fails if the exe sits in a protected folder such as Program Files. Move it somewhere you can write to.

## Privacy

The app's own code makes one kind of network request: the download-link action, which fetches the address you copied. The local server action serves a folder on localhost only. The app reads your theme and accent colour from the registry. Commands you run yourself in the Run console, and the cheat sheet entries you choose to try, do whatever those commands do. The registry keys and folders the app writes are listed under Footprint and clean uninstall.

## Built with

- C# 5 and WinForms on the .NET Framework 4 that Windows already has. `app\build.cmd` compiles it with the `csc.exe` from that framework. No SDK is needed.
- References only framework assemblies: System, System.Core, System.Drawing, System.Windows.Forms, Microsoft.VisualBasic, System.Web.Extensions, System.IO.Compression and System.IO.Compression.FileSystem. No NuGet packages.
- Everything is drawn in code. No images or fonts ship with it, and the only runtime files are `actions.json`, `cheatsheet.json` and `commands.json`.

## Install

Download the zip from the releases page, unzip all of it into one folder and run `PSTools.exe`. `actions.json`, `cheatsheet.json` and `commands.json` must stay next to the exe. The first run shows one screen with two choices: add PS Tools to the Explorer menu, and (Windows 11) switch to the classic right-click menu so entries show without "Show more options". Check the download against `SHA256.txt`.

The exe is not code-signed, so SmartScreen may warn the first time.

## Build (Windows, no SDK)
```
cd app
build.cmd          -> app\out\PSTools.exe, actions.json, cheatsheet.json, commands.json
```
Uses `%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe`. The source is C# 5 only: no string interpolation, no `?.`, no expression-bodied members. CI checks this by building with the real compiler.

## Your own actions
Drop a `.ps1`, `.cmd` or `.bat` file into `%LOCALAPPDATA%\PSTools\actions\` (Settings, Actions folder, Open folder). The folder structure is the menu path inside the app; in Explorer the scripts are listed under PS Tools: Mine. A comment header sets the title, where it shows, what it outputs and how risky it is:

```powershell
<#
@title   Git branch name
@menu    Copy/Git
@when    folder, background
@output  clipboard
@risk    safe
@requires git
#>
git -C {dir} rev-parse --abbrev-ref HEAD
```

`{dir}`, `{path}`, `{clip}`, `{input:Label}` and the other placeholders are quoted for you. See [docs/USER_ACTIONS.md](docs/USER_ACTIONS.md) for every key, every placeholder and ten copy-paste examples. A bad file is skipped and listed under Settings, Actions folder, Problems.

## Safety
Each action has a risk level. Safe ones run at once. Ones that change files ask once and, for the built-in file actions, can be undone (**Undo last** or **Undo history**). Destructive ones always ask and show the exact script; Undo does not cover scripts. The Run console classifies what you type the same way and asks before running anything that changes files (turn that off in Settings, Run console). Everything in `actions.json`, `cheatsheet.json` and the built-in scripts is parsed with Windows PowerShell 5.1 in CI, and every cheat sheet entry marked safe is executed there.

## Command line
```
PSTools.exe                         open the window
PSTools.exe open "<folder>"         open the window on a folder
PSTools.exe run "<folder>"          open the Run console in a folder
PSTools.exe cheatsheet "<folder>"   open the Cheat sheet (--query text to start a search)
PSTools.exe menu "<path>"           the popup menu for an item
PSTools.exe menu-bg "<folder>"      the popup menu for empty space in a folder
PSTools.exe <action-id> "<path>"    run one action
PSTools.exe --install | --uninstall | --repair | --status
PSTools.exe --list-actions [--json]
PSTools.exe --dump-menu | --dump-tree | --dump-snippets
PSTools.exe --risk-classify-json <file>   classify commands as safe, modifies or destructive
PSTools.exe --selftest              internal checks, exit code 0 when all pass
```

## Footprint and clean uninstall
Writes only:
- `HKCU\Software\Classes\Directory\shell\PSTools*`, `...\Directory\Background\shell\PSTools*`, `...\Drive\shell\PSTools*`, `...\*\shell\PSTools*`
- `%LOCALAPPDATA%\PSTools\` (settings, run history, undo data, your actions folder, temporary files)
- only if you use them: the Explorer hidden-files and extensions values and the classic-menu key, tracked in `changes.txt` and restored by Full uninstall

Settings, Remove Explorer menu removes only the menu. Full uninstall (or `--uninstall`) also removes the data folder and restores the Windows settings PS Tools changed. `PSTools.exe` itself stays until you delete it. If you move the exe, starting it from the new place repairs the menu entries, or run `--repair`. `app\tools\footprint-check.ps1` proves this on a machine: it snapshots, installs, runs an action, uninstalls and fails if anything differs.

## Coming from v3
First start migrates your settings and keeps a backup next to them. Pins you changed become favorites, recipes and undo history are untouched, and every v3 action id still works on the command line. The old presets and the separate menu preview window are gone; Settings shows a preview of the menu instead.

## Testing
CI (`.github/workflows/ci.yml`) builds with the real compiler on `windows-latest` and runs: the self-test, the action tests with golden files and undo checks, a parse of every command with Windows PowerShell 5.1, the cheat sheet check, a check that the example actions load, the footprint check, UI Automation scenarios (including a keyboard-only tour) and light and dark screenshots at 100% and 150% with a pixel lint and a diff against `app/tests/ui/baseline`. The UI gallery for each pull request is posted as a comment.

## Project layout
```
app/src/            the program (Program.cs entry, MainWindow.cs, HomePage.cs, ActionsPage.cs, SettingsPage.cs,
                    PowerMenu.cs, RunForm.cs, CheatSheetForm.cs, ActionCatalog.cs, Executor.cs, Shell.cs, Settings.cs ...)
app/actions.json    actions that ship as data
app/cheatsheet.json the cheat sheet
app/commands.json   the command library
app/tests/          check scripts and fixtures, UI scenarios and baselines
app/tools/          footprint, layout and snippet checks
docs/               USER_ACTIONS.md, examples, v4 planning documents and FINDINGS.md
```

## License

MIT. See `LICENSE`.
