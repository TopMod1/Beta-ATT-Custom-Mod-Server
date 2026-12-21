# Roleplay prefab building library (v2.4)

Load the server DLL `ATTCustomMod.Server.v2.4.dll` in the server's MelonLoader Mods folder. Remove the previous server DLL from that Mods folder before starting the server. The client DLL is unnecessary for this feature. Use the server owner's console from a running ATT server.

```text
attbuild designs
attbuild paste Top cottage MyCottage
attbuild paste Top castle MyCastle
attbuild paste Top townhall TownHall
attbuild paste Top bighall BigHall1
attbuild paste Top outpost Outpost1
attbuild paste Top crystalspire CrystalSpire1
attbuild pasteboat Top vikingboat Viking1
attbuild list
attbuild delete MyCottage
```

Replace `Top` with the online player's exact name and pick a unique building name. Stand on clear, level ground and face the desired building site. The entrance faces the player, and the paste distance adjusts to the footprint. The original `attbuild paste Top MyCottage` shorthand still selects the cottage. Use `attbuild paste <player> <boat-design> <name>` for boat designs. The `attbuild pasteboat <player> <boat-design> <name>` alias uses identical placement and terrain checks. Boats are stationary native-prefab structures with accessible decks and no sailing simulation. All named placements use the same list and delete commands.

| Category | Design ID | Description | Prefabs |
| --- | --- | --- | ---: |
| Housing | `cottage` | 9 × 9m furnished cottage, dining nook, bookshelves and covered stairs | 89 |
| Housing | `manor` | 12 × 12m grand manor with dining hall, studies and covered porch | 138 |
| Medieval | `castle` | Approx. 24m fortress, four towers, paved courtyard and furnished keep | 233 |
| Medieval | `watchtower` | Enclosed 9 × 9m guard tower with four interior wraparound stair flights and a lookout | 84 |
| Village | `tavern` | 12 × 9m decorated tavern with bar, barrels and four seating groups | 127 |
| Village | `market` | 12 × 8m open pavilion, four merchant stalls with shelves, crates and lanterns | 49 |
| Landmark | `townhall` | 18 × 12m civic hall with raised council dais, public seating and portico | 193 |
| Township | `windmill` | Three-storey silhouette, four fixed wooden sails, mill room and packing annex | 108 |
| Township | `hillhouse` | 9 × 6m steep-roofed cottage, living room, rear rooms and veranda | 88 |
| Township | `riversideinn` | 12 × 9m inn with common hall, two guest rooms and covered porch | 142 |
| Township | `workshop` | Enclosed smithy, storage room, anvil and covered work apron | 87 |
| Township | `towerhouse` | Tall study tower linked to a furnished residence with separate rooms | 111 |
| Landmark | `bighall` | 12 × 18m ceremonial hall, tall timber bays, central aisle, raised dais and porch | 245 |
| Boats | `vikingboat` | Longboat with a tall bow, fixed timber sail, curved hull and rowing benches | 156 |
| Boats | `samuraiboat` | Covered coastal craft with a gabled passenger pavilion, curved hull and cargo deck | 165 |
| Boats | `villageboat` | Compact working boat with a curved hull, barrels, crates and a bench | 89 |
| Boats | `warboat` | Large warship with two fixed timber sails, curved hull and ramp-access command deck | 214 |
| Medieval | `outpost` | Tall fortified outpost, two open gates, accessible surrounding stone gallery, courtyard and crowned lookout | 594 |
| Landmark | `crystalspire` | 18 × 15m roleplay fortress with two furnished floors, roof terrace, watchtower and rounded green crystal formation | 437 |

The v2.2 designs add masonry entrance details, upright barrels resting on native stands, a farther-out windmill sail assembly with a solid axle, a wraparound interior watchtower staircase, and Big Hall. The catalog has no verified standalone banner or complete boat; Big Hall omits banners, and all four boats are assembled from native pieces. The Township designs use steeper enclosed roofs, connected rooms and open circulation. The windmill has fixed decorative sails. Buggy signs are omitted across the library; lanterns are placed against native roof or deck undersides and omitted when no suitable mounting point exists. Saved indexes and v1.7 layouts remain stable for previously placed buildings. Delete and re-paste a placement to use v2.2 geometry. The refined designs use the native visible roof mesh dimensions with a 5mm row seam, stepped gable infill beneath the roof pitch, inward-facing shelf placement, wider doorways and adjusted stair and furniture clearance. Earlier native layouts are preserved under their original saved design revision. Delete and re-paste a named building to use the refined layout at a suitable site. All designs assemble existing ATT prefabs with their original textures and collision geometry:

| Prefab | Hash | Native collider layer |
| --- | ---: | --- |
| Temp Dynamic Wall | 31628 | Wall |
| Ruins Elevator Puzzle Square Large Variant | 4192 | Ground |
| woodenPlatform_Stairs_02 | 50940 | Ground and Wall |
| woodenPlatform_W2x2 | 50932 | Ground and Wall |
| woodenPlatform_1x2 | 50950 | Ground and Wall |
| Tall Support Beams | 5682 | Wall |

Decorative pieces are also native catalog assets: Placed Table (8520), Dummy Shelf Short (62404), Bookshelf (64316), Wall Shelf (15548), Ceiling Lantern Lit (32476), Lectern Flat (45828), Wooden Barrel (5890), Storage Crate Redwood Closed (59594), Campfire Infinite (63034), and Anvil (23182). Low wooden decks serve as benches. The mod preserves native decorative behavior and skips incompatible decorations while continuing construction. Broken decorations are recorded and do not repeatedly respawn for resources. Furnishings are part of the building; keep valuable player items in ordinary game-owned storage.

v2.4 reduces active hanging lanterns from 58 to 30 and campfires from six to three across the 19 designs. Saved decoration indexes remain stable, and excess lights are omitted when placements restore after restart. This also reduces the number of native lantern joint and rigidbody instances. The six green crystal crown pieces retain their landmark appearance. Construction and removal use a shared queue of up to one change per 150 ms, with a small scanning time budget. The configured limit is 24 named buildings and 3600 planned prefab instances per server. A successful paste records the placement; loaded pieces appear progressively. The mod checks the footprint, entrance, loaded chunks and overlap with other named builds. Prefab world positions and chunk references are cached per placement. Completed structures leave the construction queue, and entity destruction or unloading queues only the affected pieces. Unloaded districts are checked by distinct chunk at most every five seconds, with a slower refresh for stale chunk mappings. A bounded 45-second fallback audit catches missed destruction callbacks. Empty worlds poll every five seconds, while quiet worlds poll every two seconds. Deletion checks for remaining pieces once per full pass. Runtime load and FPS must be measured in-game. Building pieces are recreated as their world chunks load. Deletion removes the placement record and destroys tracked prefab instances, without searching for unrelated entities by name or hash.

For servers with a positive, stable server ID, placements live in `UserData/ATTCustomMod/houses-{serverId}.txt`. Local servers without a positive ID use `ATTCustomMod/houses.txt` inside their actual game Save directory (on this installation, `%APPDATA%/A Township Tale/Servers/-1/Save`). Preserve the placement file with the corresponding world save. Placements remain session-only only when neither storage identity is available. The mod owns placements and excludes the individual pieces from the game's ordinary save system. Previously placed v1.4 designs retain their exact classic footprints to protect neighboring builds. Delete and paste the new, larger design into a suitable site when ready. Previous cube-house records remain inactive and deletable. New records preserve the design revision and destroyed-decoration indexes.

The prefab catalog and serialized game assets were checked against the installed server game. The mod checks for enabled, non-trigger colliders on the correct game layers before and after spawning each piece. A live in-game test is still needed to confirm that walking on the floor, entering through the stairs, and contacting the walls work on connected clients, including Quest where supported. Native structures have their game-defined physical behavior; they are not guaranteed to be destructible with a weapon. There is no measured FPS or standalone Quest runtime result.













