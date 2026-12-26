# RecruitTracker: notes for agents

| File | Role |
|---|---|
| `RecruitTable.cs` | Finds and reads `ConquerorsAtlasRecruits.dat` (soldier, power, faction, tags). |
| `Outposts.cs` | Reads outposts from `GameUi.AtlasMaps`, remembers them in memory (never on disk), finds routes. |
| `RecruitTrackerCore.cs` | Plugin lifecycle, settings, atlas labels and route. |
| `RecruitTrackerCore.Window.cs` | The list window. |

**Display only.** Never click, type, move the mouse or send input to the game. Memory access is read-only (`Core.Process.TryRead`).

## Game layout (PoE2 1.0.0c, Dec 2026)

- Outposts are atlas nodes with map id `Conquerors_Endgame_Recruit`. Each has exactly one connection, so it is always the end of a route.
- Node widget `+0x369` (byte; 0x367 before game patch 1.0.1): row in `ConquerorsAtlasRecruits.dat`. It is 0 on every other map, and row 0 is a real soldier. `OutpostTracker.LayoutLooksRight` relies on that to detect a moved offset.
- Soldier faction: troop row `+8`, pointer to a `ConquerorsFactions.dat` row (188 bytes, `+0` id, `+20` name; rows: None, Karui, Ezomyte, Maraketh, Vampire, Wild). Skulking Ghoul has a `Vampire/` id but no faction.
- Player faction: castle data, byte `+0` = faction row (seen only with Maraketh = 3); `+4` is gold. Reached by ServerData `+0x28C8` -> `+0x1B8`, and by GameUi `+0x9F8` (castle panel) -> `+0x360`. Both must agree.
- Units left to hire: stat `map_num_recruits_remaining` in the node's stat list (`+0x390`, 0x388 before 1.0.1; read through `AtlasNodeOffsets.ContentVector`; vector of int32 pairs: stat id, value). `AtlasMapNode.ContentTokens` is the same list packed, but caps values at 1023. Verified: 716 at an open outpost. An open outpost without the stat has 0 (verified at (-42, 21), where the hire panel shows 0).
- The game's own id for the stat moves with patches, so it is looked up by name in `GameStats` at run time.
- Node `+0x368` and `+0x36A` (int16): -1 until the outpost opens, then two numbers of unknown meaning.
- `ConquerorsAtlasRecruits.dat`: 65-byte rows, `+24` pointer to the `ConquerorsTroopTypes.dat` row, `+40` int hire cost (only used to check that rows look right). `ConquerorsRecruits.dat` is a different table (campaign rewards).
- Troop row: `+0` id, `+29` name, `+77` power, `+221` tag list (count, pointer to 16-byte references).
- The table isn't referenced from the atlas. `RecruitTable.FindFile` walks the loaded-files root (`Core.CurrentAreaLoadedFiles.Address`, 16 buckets of `{hash, file}` entries). File object: `+0x08` name, `+0x18` name length, `+0x28` pointer to `{first row, end}`.

Checked against tooltips: index 49 = Gemling Shieldbearer, index 21 = Iron Thaumaturgist (cost 200).

- Draw only while `IsGameOrOverlayFocused()`: the game or one of the overlay's windows has focus.
