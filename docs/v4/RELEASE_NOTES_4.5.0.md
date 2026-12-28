# PS Tools 4.5.0

## Easier
- Home has a search button for Ctrl+K. It finds actions and cheat sheet commands, and forgives small typos.
- Start a search with `>` to run a command, or pick one you ran before.
- In the Run console, Enter runs a one-line command and Shift+Enter starts a new line. `cd` changes the working folder.
- A mistyped or bash command gets a suggested PowerShell version.
- Parameters are suggested as you type `-`.

## More power
- **Preview** shows what a PowerShell command would change without changing it. Commands that cannot be previewed are refused, not run.
- **Refine** sorts, filters, counts or saves the last results.
- Actions with console output now open in the Run console, with live output and Stop.

## Faster
- A PowerShell process is kept ready while a window is open, so commands start sooner. It ends with the app.
- Long output is drawn in batches, and search reuses its index between keystrokes.

## Fixed
- Show as table now asks before running a command that changes files, like Run does.
- Editing a command while its confirmation is showing cancels that confirmation.
- Preview now refuses commands that could switch preview off through default parameters.
- Refine no longer offers columns from an earlier command after Show as table.
