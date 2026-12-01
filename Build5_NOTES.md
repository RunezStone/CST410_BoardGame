# Build 5 — Scenarios and the repaired board

Tag: `build-5` on `main`.
Play it: open `Assets/Jacob/Start Screen.unity` → Play → choose a scenario → Play.
Code and data: `Assets/Ysabelle/Build5/` (scenario types in `Scenarios/`, assets in `Resources/`, select screen in `ScenarioSelectMenu.cs`, editor menu in `Editor/Build5Tools.cs`).
Evidence run: `Convergence > Build 5 > Smoke Run All Scenarios` → `Build5_SmokeRun.txt`.

## What maps to which table artifact

| Requirement | Table artifact | Where in the build |
|---|---|---|
| Scenario configuration ScriptableObject | The five dials in GDD v5.0 §5.1 (starting positions, component budget, map shape, victory condition, time limit) | `Build5/Scenarios/ScenarioConfig.cs` (+ `ScenarioTypes.cs`: `TilePlacement`, `CharacterStart`, `TerrainType`, `VictoryCondition`) |
| Five scenario assets, named as the table named them | Scenarios section of the Index Cards Padlet / GDD §5.2 | `Build5/Resources/Scenarios/`: `Open Field`, `The Last Bridge`, `No One Left Behind`, `Ambush at the Ford`, `Siege Clock` |
| Start-up scene that lists the scenarios | Teaching order, GDD §5.4 | `Build5/ScenarioSelect.unity` + `ScenarioSelectMenu.cs` (reads every asset in `Resources/Scenarios`, shows details and a papermap of the setup). Start Screen → ScenarioSelect → GamePlay |
| Game initializes from the chosen asset | Setup card | `GameManager.Start` → `TileManager.InitializeBoard(scenario)` → `SetUpFigures()` (positions, points, opening hands, minion figures) |
| Board rebuilt to the repaired foam board | Thursday's Board Build and Break, GDD §5.5 and Part 6 | `Build5/Resources/Board/RepairedFoamBoard.asset` (`BoardDefinition`: 10 × 15 = 150 spaces, start zones rows 0–1 and 13–14). `TileManager` builds every space from it, places the scenario's tiles, then re-derives the adjacency (`BuildAdjacency`) |
| Turn loop still runs under each | Build 4 turn loop | `GameManager.GameLoop` now counts rounds, does the end-of-round +1 point / +1 card, ends on the round limit, and applies the victory dial |

### Fields added to cover every scenario (none special-cased)

| Field | Why | Filled for all five |
|---|---|---|
| `removedCards` | Open Field removes Steal | Open Field: `Steal`; the other four: empty |
| `minionFiguresAvailable` | Open Field gives 3 figures, the others 4 | 3 / 4 / 4 / 4 / 4 |
| `victoryCondition` | No One Left Behind changes what wins | `NoHeroDowned` for No One Left Behind, `Standard` for the rest |
| `roundLimit` | Every scenario has a clock | 14 / 12 / 10 / 8 / 6 |
| `CharacterStart.cardsKept` / `padLabel` | Pad compensation (A +0, B +1, C +1, D +2); Ambush has no pads | Pads A–D for four scenarios; Ambush: 2 each, pad `-` |
| `chokepoint` | Shown on the select-screen papermap and checked in the smoke run | (4,7) for the four bridge scenarios, none for Open Field |
| `startingMinions` | "The Villain starts with no minions on the board" is part of the starting board state | Empty for all five |

## Smoke run (all five pass)

For each scenario `Build5_SmokeRun.txt` checks that the scene loads with that scenario, 150 spaces render, the open-square count matches the setup card (147 / 139 / 137 / 139 / 139), every tile is on its square, the bridge at (4,7) is the only crossing, the start zones are connected, every figure stands on its start square with the right hand size, and the turn loop passes the turn, reaches round 2 after a full round, and refills 1 point at the end of the round.

## What the repaired board broke from earlier weeks

- **`TileManager` had a hard-coded 10 × 15 loop and its own neighbour table** (`neighboringIds[4,2]`). It was replaced, not patched: the board size now comes from `RepairedFoamBoard.asset`, and adjacency is re-derived into `Space.neighbors` after the tiles are placed, so river, rock, house and bush squares have no links.
- **`GameManager` placed the five figures at hard-coded test squares** ((0,0), (5,5), (1,0), (3,0), (6,0)). These are gone. Every position now comes from the scenario.
- **Move/target highlighting painted tiles back to plain white**, which would have erased the river, bridge and start-zone colours after the first move. `PlayerManager.Paint` now restores each square's own colour (`Space.ClearHighlight`).
- **Line attacks (Bow Shot, Force Blast, Bubble Beam) stopped at any blocked square.** The table rule is that a bush blocks movement but not attacks, so lines now stop only at river, rock and house (`Space.BlocksAttacks`).
- **The card panel showed the whole deck.** Scenarios set how many cards each hero keeps, so `CardInventory` now has a hand (`cards`) and a `deck`, with the opening draw and the end-of-round draw.

## Where the table and the code disagreed

- **Steal is in the table's Villain deck but not in the code.** Open Field says "the Steal card is removed from the Villain deck (6 cards)", but the Unity Villain only has Summon, Eldritch Blast and Short Rest in its inventory, and Steal has never been built. We kept it as configuration rather than a special case: `removedCards: [Steal]` on Open Field, which is harmless until Steal exists. The smoke run also shows that the Villain draws only 2 extra cards instead of 3 because its deck is short.
- **Players choose at the table; the code needs a rule.** At the table, heroes pick their own pads, and each hero picks which 2 of its 4 drawn cards to keep. The asset fixes a default pad assignment (Fighter A, Monk B, Wizard C, Cleric D), and the code keeps the first cards drawn. A keep/discard choice screen would be a later feature.
- **Character numbers in `GamePlay.unity` don't match the GDD statistics table.** Every figure has 20 HP (the GDD says Fighter 30, Monk 24, Cleric 24, Wizard 18, Villain 40), and the Wizard and Cleric have 6 max points instead of 3. Scenarios say "starts at its maximum action points (Fighter 3, Monk 4, Cleric 3, Wizard 3)". The code does start everyone at their maximum, but those maximums come from the scene. [TEAM: fix the `PlayerData` values or say why.]
- **Turn order.** The table rolls a d20 to set turn order. The scene still uses its list order (Fighter, Warlock, Monk, Wizard, Cleric). That isn't a scenario dial, so it was left for now.

## Credit note

- **Unity 6.6 (6000.6.0f1)** and its built-in packages (uGUI/TextMesh Pro, Input System, Test Framework). Scenario Select is built from uGUI and TextMesh Pro components; tile pieces are Unity primitive shapes.
- **QuickOutline** (`Assets/QuickOutline`), Chris Nolet, Unity Asset Store (free), MIT license (carried over).
- **Hand Painted Grass Texture** (`Assets/Art/Textures/Hand Painted Grass  Texture`), Unity Asset Store (carried over). [TEAM: confirm publisher]
- **Claude Code (Anthropic)** helped draft the Build 5 scripts in `Assets/Ysabelle/Build5/` and the changes to `TileManager`, `Space`, `GameManager`, `CardInventory`, `MinionManager`, `PlayerManager` and `GameUIManager`; the team reviewed, tested and owns the result.
- Scenario values come from the team's own GDD v5.0 Part 5 and Index Cards Padlet.
- [TEAM: add any tutorials, forum snippets or sample code used this week]

## Contribution note

[TEAM: one sentence each, naming branches / scripts / assets. Edit before submitting.]

- **Ysabelle Trinidad** — Build 5 scenario system on branch `build-5-scenarios`: `ScenarioConfig`, `BoardDefinition`, the five scenario assets, `ScenarioSelectMenu` and the ScenarioSelect scene, the scenario-driven `GameManager`/`TileManager` rebuild, the smoke run, and the merge to `main` with the `build-5` tag.
- **Jacob Napoles** — Start Screen scene (`Assets/Jacob/Start Screen.unity`, now leads to Scenario Select); [this week: …]
- **Jorge Salzar** — [this week: scenarios / foam-board repair at the table …]
- **Gabriel Veltri** — original board code (`Assets/Scripts/TileManager.cs`, `Space.cs`), rebuilt this week for the repaired board; [this week: …]

## Video outline (3–5 min)

1. Start Screen → Scenario Select: show the five scenarios in teaching order and their papermaps (0:00–0:45).
2. Play The Last Bridge: river, bridge chokepoint at (4,7), rocks, pads A–D, round marker "Round 1 / 12" (0:45–1:45).
3. Back out and play Ambush at the Ford: split corners and the Villain at (4,9). Same code, different asset (1:45–2:30).
4. Open a scenario asset in the Inspector: point out the five dials and that a new scenario is a new asset (2:30–3:15).
5. What broke (hard-coded positions, white repaint, bush blocking lines) and the disagreement (Steal / table choices) (3:15–4:15).
6. `Build5_SmokeRun.txt`: all five load, render, and run a full round (4:15–4:45).
