# CentralSearchBar Taiwan API 13 maintenance

## Lineage

CentralSearchBar has no upstream plugin; it was written for this branch on 2026-12-29. It has no remote yet. Its ideas and window facts come from two plugins, read as source and not copied:

- `Tischel/InventorySearchBar` at `383b6c3037a16135275824b72ac280dbc525c88f` (AssemblyVersion 1.8.0.0, API 13): the addon names, tab node indices and dimming values in `InventorySearchBar/Inventories/`, and reading the keyboard with `GetKeyboardState` in `InventorySearchBar/Helpers/KeyboardHelper.cs`.
- `MidoriKami/VanillaPlus` at `5f5be8496f3562ec4ffc8f9425a68467d3853070` (Version 1.0.7.15, the last API 13 revision): slots reached through the typed addon structs in `VanillaPlus/Classes/InventorySearchController.cs`, and the settings file `VanillaPlus/InternalSystem/SystemConfiguration.cs` writes.

The item lists of other storages come over IPC from Allagan Tools (`Critical-Impact/InventoryTools`), whose provider names and array layout are in `InventoryTools/IPC/IPCService.cs` and `CriticalCommonLib`'s `InventoryItem.ToNumeric`.

## Changes

There is no base to differ from. What the source files do not explain:

- `CentralSearchBar/Core/WindowLayout.cs`: which slots each window shows under each tab. The `TabIndex` fields and slot counts (35 bag and retainer, 70 saddlebag, 50 armoury) were checked against the `FFXIVClientStructs.dll` the Taiwan Dalamud ships; the tab node indices are InventorySearchBar's.
- `CentralSearchBar/Game/WindowHighlighter.cs`: repaints every frame while a search is on, because InventorySearchBar and the game write the same colours. A window that is hidden during a search gets its own colours back at once.
- `CentralSearchBar/Core/SearchHotkeys.cs`, `CentralSearchBar/Plugin.cs`: a key this plugin acts on is cleared from the game's key state until it is released, so Ctrl+F and Escape do not also trigger the game's own binding.
- `CentralSearchBar/Windows/SearchWindow.cs`: Escape inside the box is taken from ImGui instead of the raw key state, so an Escape that only cancels an IME composition leaves the search open.
- `CentralSearchBar/Game/AllaganToolsSource.cs`: read when a search starts and once a second while it is on, with no event subscription. Allagan Tools counts as not ready until its answer covers the active character. On any failure the list falls back to game memory and names the reason; the log gets one line per change of source.
- `CentralSearchBar/Core/StorageContainers.cs`: a retainer's bag is one place without a page, because its seven containers of 25 slots do not line up with the five pages of 35 the client shows. House storerooms are two places, 庭具 and 傢俱, without pages. Currency, mail, key items and placed furniture are left out.
- `CentralSearchBar/Game/RetainerNames.cs`: retainer names are saved in the plugin's configuration by retainer id, since the client is expected to know them only once the summoning bell was used in the session (see Pending).
- `CentralSearchBar/Core/LocationText.cs`: the saddlebag places are 鞍囊 1 (regular) and 鞍囊 2 (premium) with 左/右 for the page, because the client's own tabs carry those numbers. That 鞍囊2 is the premium one is inferred from the two adjacent `Addon` rows and the window's two tabs.

Taiwan client terms, read from the `Addon` sheet of the installed client (`ffxivgame.ver` 2026.11.05.0000.0000, language `TraditionalChinese`): 鞍囊1 (row 884), 鞍囊2 (row 885), 公會儲物櫃, 倉庫, 庭具, 傢俱, 出售中, 裝備中, 收藏櫃, 投影台, 靈魂水晶.

## Build and package

```bash
dotnet build CentralSearchBar/CentralSearchBar.csproj -c Release "-p:DalamudLibPath=${DALAMUD_HOME}\\"
dotnet test CentralSearchBar.Tests/CentralSearchBar.Tests.csproj
```

Last verified 2026-12-29: the build gives no warnings, all 178 tests pass, and `CentralSearchBar/bin/Release/CentralSearchBar/latest.zip` holds `DalamudApiLevel` 13 and `AssemblyVersion` 0.1.0.0. Not published.

## Runtime verification

Nothing is confirmed in game yet.

Checked outside the game on 2026-12-29: `CentralSearchBar/Core/` and `CentralSearchBar/Windows/` were run against the `cimgui.dll` the Taiwan Dalamud ships, with made-up items, placeholder icons and a copy of the key handling in `Plugin.cs`, at scale 1 and 2. The box takes the cursor on opening, typed text arrives, Escape, Enter and ✕ behave as the README says, and the list wraps, scrolls and draws as designed.

Pending:

- The plugin loads, unloads and survives a logout, and every window has its own colours afterwards.
- Dimmed slots and lit tabs are the right ones in each layout: normal, large and expanded bags, armoury, saddlebag (both tabs, also when opened from the summoning bell as `InventoryBuddy2`), and both retainer layouts.
- The colours also return after closing the search, after blanking the text, and after closing a window during a search.
- Ctrl+F and Escape do not reach the game while this plugin acts on them, and do reach it otherwise.
- Typing Chinese through an IME, and cancelling a composition with Escape.
- Allagan Tools' lists are complete and current, and reading them once a second causes no stutter.
- Retainer names appear after using the summoning bell and survive a restart.
- The fallback list without Allagan Tools.
- The notice when Inventory Search Bar or a VanillaPlus search bar is on.
- Icons, fonts and the clock mark in the real interface, at 4K with scale 2.

## Rebase policy

There is no upstream to rebase onto. When the Taiwan client moves to a newer game version, check the `AddonInventory*`, `AddonArmouryBoard` and `ItemOrderModule` structs in its `FFXIVClientStructs.dll` and the tab node indices in `CentralSearchBar/Core/WindowLayout.cs` first: those are the facts tied to the client.
