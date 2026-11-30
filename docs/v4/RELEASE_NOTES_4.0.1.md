# PS Tools 4.0.1

Patch release on top of 4.0.0. It fixes the popup freezing and the slow right-click, restores the missing Explorer menu entry handling, and ships a new icon.

## What is fixed since 4.0.0
- **Faster right-click.** Tool checks (git, code, winget and the like) no longer start a `cmd /c where` process before every popup. PATH and PATHEXT are searched inside the app instead.
- **No more hung helper processes.** Commands run by the app read both output streams asynchronously, so the timeout applies and a hung process is killed.
- **Multi-selection.** The popup now keeps waiting while selected files are still arriving, up to 10 seconds, and stops after 4 seconds without a new file. Selecting 200 files lists all 200 in one popup. A leftover lock from a crashed popup clears after 8 seconds.
- **Explorer menu registration.** The registry plan is built before anything is changed, empty values are skipped, and a single broken favorite is dropped instead of removing the whole PS Tools menu.
- **Popup focus.** The Power menu retries taking foreground and focus after it is shown.
- **Main window.** One tooltip is reused instead of creating a new one on every activation.

## What is new
- **New icon.** Blue tile with a gear, a prompt and a magnifier, in `app.ico` at 16, 24, 32, 48, 64 and 256 px. `app/make-icon.ps1` redraws the same icon.
- **CI failure annotations.** Failed UI scenarios, script exceptions, visual diffs and strict lint issues are printed as annotations, so a red run shows its cause without downloading logs.

## Known gaps
- Not tested on real hardware. In particular, how Windows 11 shows the entries in its modern right-click menu on a real PC.
- The exe is not code-signed, so SmartScreen may warn the first time.
- The v3 dialogs that v4 does not redesign (Recipes, Rename, Search, Structure, Library, Results grid, Space map) keep their v3 look and still have pixel lint warnings.

## Install
Unzip all files into one folder and run `PSTools.exe`. `actions.json`, `cheatsheet.json` and `commands.json` must stay next to the exe. No installer and no background process. Settings and history are kept under `%LOCALAPPDATA%\PSTools` and in HKCU. Check the download with `SHA256.txt`.
