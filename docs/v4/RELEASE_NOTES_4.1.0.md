# PS Tools 4.1.0

- The right-click menu is native Explorer menus again, as in v2: PS Tools, PS Tools: Copy and PS Tools: More. The popup is no longer part of the Explorer menu.
- Fixed: Explorer cuts a cascading menu off after 16 entries, counting nested ones, so earlier versions silently lost entries.
- The menu shows what fits the thing you clicked: file type, folder, empty space, drive, one or many items, installed tools.
- Fixed: folder, empty space and drive menus were identical because the default favorites were merged into one list. Untouched default favorites are cleared on first start.
- Copy and other multi-item actions wait less before running, and script actions with options now ask for them when run from the menu.

Open PS Tools once after updating so the menu is rewritten.
