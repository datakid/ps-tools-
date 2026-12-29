# PS Tools 4.5.1

- Fixed: pressing Enter twice could run a delete command. Confirmations for deleting and other destructive actions now default to Cancel.
- Fixed: bash options such as `ls -la` now get a suggested PowerShell command.
- Fixed: Remove empty folders could break a Git repository, and Duplicate files could pre-tick files inside `.git`. File tools now stay out of `.git`, `.hg` and `.svn`; sizes and dated copies still include them.
- Name and search prompts now use the app's own dialog, including in dark mode.
