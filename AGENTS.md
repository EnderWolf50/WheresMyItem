# WheresMyItem Taiwan API 13 branch

`api13` holds WheresMyItem, EnderWolf50's own plugin and not a fork: one search bar that marks matching items in every open bag and shop window and lists where they are stored, for the Taiwan client (game 7.3) on Dalamud API 13. `docs/TW_API13_CHANGES.md` records where its facts come from and what is still unconfirmed in game. Read that record before changing this branch.

## Invariants

- `WheresMyItem/Core/` references neither Dalamud, FFXIVClientStructs nor Lumina: `WheresMyItem.Tests` compiles those files on plain .NET, so the rules stay testable without the game. Everything that touches the game goes in `WheresMyItem/Game/`, everything ImGui in `WheresMyItem/Windows/`.
- `SearchSession` alone decides whether a search is on, for what text, and what it found. The window, the result list and the highlighter read it and keep no copy.
- `NodeTint` is the only writer of node colours. It takes over the current colour as the original whenever that colour is not the one it wrote last, because the game and other plugins repaint the same nodes. The node pointers it remembers are keys only: never dereference one that was not just read from a live addon.
- Slots are addressed by display index through the client's `ItemOrderModule` sorters (`SortedContainers`), never by container slot, since the client shows items in its own sorted order. Worn gear is the exception: it has no sorter, and `WindowLayout.Equipment` names one node per equipment slot.
- Every storage has one entry in `StorageKind`, `StorageContainers` and `LocationText`, and in `PlaceWindows` the command that opens its window, if the player has one. Which window and tab show it is derived from `WindowLayout`, not listed again. The twelve armoury kinds stay in the client's section order: tabs and sorters are indexed by it.
- `SearchPlacement` keeps places as fractions of the screen, and null means the default place or a list that follows the box. Only `Placement` turns them into pixels and back.
- The search draws with the client's own textures, read at runtime through `UiTextures`. Never commit one or pack it into the plugin. `images/icon.png` is original art, generated for this plugin, in a frame drawn for it.
