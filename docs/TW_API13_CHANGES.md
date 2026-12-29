# CentralSearchBar Taiwan API 13 maintenance

## Lineage

CentralSearchBar has no upstream plugin; it was written for this branch on 2026-12-29. It has no remote yet. Its ideas and window facts come from these projects, read as source and not copied:

- `Tischel/InventorySearchBar` at `383b6c3037a16135275824b72ac280dbc525c88f` (AssemblyVersion 1.8.0.0, API 13): the addon names, tab node indices and dimming values in `InventorySearchBar/Inventories/`, and reading the keyboard with `GetKeyboardState` in `InventorySearchBar/Helpers/KeyboardHelper.cs`.
- `MidoriKami/VanillaPlus` at `5f5be8496f3562ec4ffc8f9425a68467d3853070` (Version 1.0.7.15, the last API 13 revision): slots reached through the typed addon structs in `VanillaPlus/Classes/InventorySearchController.cs`, and the settings file `VanillaPlus/InternalSystem/SystemConfiguration.cs` writes.

- `NightmareXIV/ECommons` at `01dbae99f2e3ecd9537867fb76e06d61d55b27d2`: clicking a button by sending the window the button's own registered event, in `ECommons/Automation/UIInput/ClickHelper.cs`.
- `EnderWolf50/SimpleTweaksPlugin` at `e2bba7293c628ce4b55fd0aa79f596c83f8da17a`: `Tweaks/UiAdjustment/GearPositions.cs` agrees with the gear node ids below.

The item lists of other storages come over IPC from Allagan Tools (`Critical-Impact/InventoryTools`), whose provider names and array layout are in `InventoryTools/IPC/IPCService.cs` and `CriticalCommonLib`'s `InventoryItem.ToNumeric`.

## Changes

There is no base to differ from. What the source files do not explain:

- `CentralSearchBar/Core/WindowLayout.cs`: which slots each window shows under each tab. The `TabIndex` fields and slot counts (35 bag and retainer, 70 saddlebag, 50 armoury) were checked against the `FFXIVClientStructs.dll` the Taiwan Dalamud ships; the tab node indices are InventorySearchBar's.
- `CentralSearchBar/Game/WindowHighlighter.cs`: repaints every frame while a search is on, because InventorySearchBar and the game write the same colours. A window that is hidden during a search gets its own colours back at once. Tabs without a match are dimmed; InventorySearchBar brightens the others to 250 instead, which burned out the armoury's icons in game.
- `CentralSearchBar/Core/SearchHotkeys.cs`, `CentralSearchBar/Plugin.cs`: a key this plugin acts on is cleared from the game's key state until it is released, so the hotkey and Escape do not also trigger the game's own binding.
- `CentralSearchBar/Windows/SearchWindow.cs`: Escape inside the box is taken from ImGui instead of the raw key state, so an Escape that only cancels an IME composition leaves the search open.
- `CentralSearchBar/Game/AllaganToolsSource.cs`: read when a search starts and once a second while it is on, with no event subscription. Allagan Tools counts as not ready until its answer covers the active character. On any failure the list falls back to game memory and names the reason; the log gets one line per change of source.
- `CentralSearchBar/Core/StorageContainers.cs`: a retainer's bag is one place without a page, because its seven containers of 25 slots do not line up with the five pages of 35 the client shows. House storerooms are two places, 庭具 and 傢俱, without pages. Currency, mail, key items and placed furniture are left out.
- `CentralSearchBar/Game/RetainerNames.cs`: retainer names are saved in the plugin's configuration by retainer id, since the client is expected to know them only once the summoning bell was used in the session (see Pending).
- `CentralSearchBar/Core/LocationText.cs`: the saddlebag places are 鞍囊 1 (regular) and 鞍囊 2 (premium) with 左/右 for the page, because the client's own tabs carry those numbers. That 鞍囊2 is the premium one is inferred from the two adjacent `Addon` rows and the window's two tabs.

- `CentralSearchBar/Core/WindowLayout.cs`, window `Character`: the gear slots are node ids 49 to 61 of the client's `ui/uld/Character.uld`. Hands are 54 and legs 53, since node 54 sits above 53. The gear nodes are not part of any tab's page, so they are marked whichever tab is open. Each is a component of a condition gauge (nodes 2 to 4) and the item (node 5); only the item is dimmed, or the gauge changes colour.
- `CentralSearchBar/Core/PlaceWindows.cs`, `CentralSearchBar/Core/PendingOpen.cs`, `CentralSearchBar/Game/WindowOpener.cs`: a click on a place runs the client's `MainCommand` for its window (2 角色, 10 物品, 25 兵裝庫, 77 陸行鳥鞍囊) unless the window is open already, waits up to two seconds for it, then turns it to the place's tab. The command toggles, so it is not sent again while its window is on the way.
- `CentralSearchBar/Core/AutoClose.cs`, `CentralSearchBar/Game/Keyboard.cs`: the left button is read from Windows' key state, because Dalamud passes ImGui only the clicks on its own windows. A click elsewhere closes the search only while none of the windows it marks is shown; closing the last of them closes it too.
- `CentralSearchBar/Windows/Look.cs`: the panels, icon frame, rule, magnifier, placing blocks, buttons and checkboxes are parts of the client's `ui/uld/` textures `ToolTipS`, `IconA_Frame`, `WindowA_Line`, `RecipeNoteBook`, `HudLayout`, `ButtonA` and `CheckBoxA` (each `_hr1.tex`), drawn at half size. A flat shape stands in while one is not loaded.
- `CentralSearchBar/Core/Hotkey.cs`: the hotkey is a Windows virtual-key code with its modifiers, Ctrl+Shift+F by default. A configuration from before 0.1.4.0 has none and gets the default. While the player chooses one, every key is cleared from the game's key state.
- `CentralSearchBar/Core/Placement.cs`, `CentralSearchBar/Windows/PlacementEditor.cs`: the player places the box and the list as two blocks, with a toolbar that keeps clear of both. The list's block is all the room a long list takes, 40% of the screen's height. A place is a fraction of the screen, stored in the configuration when a drag ends; a configuration of 0.1.0.0 has none and gets the default.

Taiwan client terms, read from the `Addon` sheet of the installed client (`ffxivgame.ver` 2026.11.05.0000.0000, language `TraditionalChinese`): 鞍囊1 (row 884), 鞍囊2 (row 885), 公會儲物櫃, 倉庫, 庭具, 傢俱, 出售中, 裝備中, 收藏櫃, 投影台, 靈魂水晶.

## Build and package

```bash
dotnet build CentralSearchBar/CentralSearchBar.csproj -c Release "-p:DalamudLibPath=${DALAMUD_HOME}\\"
dotnet test CentralSearchBar.Tests/CentralSearchBar.Tests.csproj
```

Last verified 2026-12-29: the build gives no warnings, all 291 tests pass, and `CentralSearchBar/bin/Release/CentralSearchBar/latest.zip` holds `DalamudApiLevel` 13 and `AssemblyVersion` 0.1.10.0. Not published.

## Runtime verification

Confirmed in game: 0.1.0.0 loaded as a dev plugin on 2026-12-29 and read its item storage from Allagan Tools (`dalamud.log`). 0.1.1.0 ran there the same day: the user's screenshots show the armoury and the character window dimming the slots that do not match, and showed the burned-out tabs and tinted condition gauges that 0.1.2.0 fixes. 0.1.2.0 ran on 2026-12-29 and the user confirmed its three fixes: the search closes with the last marked window and not before, the armoury's tabs are no longer burned out and tell which hold a match, and the condition gauges keep their colour during and after a search. The user's screenshots of 0.1.3.0 show the box, the list and the placing blocks drawn with the client's textures, and a list longer than its block, which 0.1.4.0 fixes. Nothing else is confirmed yet, and 0.1.10.0, which draws the settings as a plain Dalamud window, has not been checked in game.

Checked outside the game on 2026-12-29: `CentralSearchBar/Core/` and `CentralSearchBar/Windows/` were run against the `cimgui.dll` the Taiwan Dalamud ships, with made-up items, the client's own textures and a copy of the input handling in `Plugin.cs`, at scale 1 and 2. The box takes the cursor on opening, typed text arrives, Escape, Enter, clicks elsewhere and dragging behave as the README says, and the list wraps, scrolls and draws as designed. The configuration survives a round trip through Dalamud's serializer settings.

Pending:

- The plugin unloads and survives a logout, and every window has its own colours afterwards.
- Dimmed slots and dimmed tabs are the right ones in each layout: normal, large and expanded bags, armoury, saddlebag (both tabs, also when opened from the summoning bell as `InventoryBuddy2`), and both retainer layouts.
- The colours also return after closing the search, after blanking the text, and after closing a window during a search.
- The hotkey and Escape do not reach the game while this plugin acts on them, and do reach it otherwise.
- Typing Chinese through an IME, and cancelling a composition with Escape.
- Allagan Tools' lists are complete and current, and reading them once a second causes no stutter.
- Retainer names appear after using the summoning bell and survive a restart.
- The fallback list without Allagan Tools.
- The notice when Inventory Search Bar or a VanillaPlus search bar is on.
- Icons, fonts, textures and the clock mark in the real interface, at 4K with scale 2, also with an interface texture mod.
- A click on a place opens its window and lands on the right tab, in each layout: normal, large and expanded bags, armoury, saddlebag (both tabs) and the character window; also when the window is already open on another tab.
- The character window dims and restores its gear slots, on every tab.
- A left click elsewhere closes the search only while no marked window is shown, and a click on the box or the list never does.
- Choosing another hotkey, with no key reaching the game meanwhile, and the choice after a restart.
- Dragging the box and the list while placing, the toolbar's checkbox and buttons, and both places after a restart and after a change of resolution or scale.

## Rebase policy

There is no upstream to rebase onto. When the Taiwan client moves to a newer game version, check the `AddonInventory*`, `AddonArmouryBoard` and `ItemOrderModule` structs in its `FFXIVClientStructs.dll` and the tab node indices in `CentralSearchBar/Core/WindowLayout.cs` first: those are the facts tied to the client.
