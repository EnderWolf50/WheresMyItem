# CentralSearchBar Taiwan API 13 branch

`api13` holds CentralSearchBar, EnderWolf50's own plugin and not a fork: one search bar that marks matching items in every open bag window and lists where they are stored, for the Taiwan client (game 7.3) on Dalamud API 13. `docs/TW_API13_CHANGES.md` records where its facts come from and what is still unconfirmed in game. Read that record before changing this branch.

## Invariants

- `CentralSearchBar/Core/` references neither Dalamud, FFXIVClientStructs nor Lumina: `CentralSearchBar.Tests` compiles those files on plain .NET, so the rules stay testable without the game. Everything that touches the game goes in `CentralSearchBar/Game/`, everything ImGui in `CentralSearchBar/Windows/`.
- `SearchSession` alone decides whether a search is on, for what text, and what it found. The window, the result list and the highlighter read it and keep no copy.
- `NodeTint` is the only writer of node colours. It takes over the current colour as the original whenever that colour is not the one it wrote last, because the game and other plugins repaint the same nodes. The node pointers it remembers are keys only: never dereference one that was not just read from a live addon.
- Slots are addressed by display index through the client's `ItemOrderModule` sorters (`SortedContainers`), never by container slot, since the client shows items in its own sorted order.
- Every storage has one entry in `StorageKind`, `StorageContainers` and `LocationText`. The twelve armoury kinds stay in the client's section order: tabs and sorters are indexed by it.
