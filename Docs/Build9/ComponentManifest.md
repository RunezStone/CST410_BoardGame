# Component manifest checklist (Build 9)

Source: the component manifest from the finished box (*Complete Paper Prototype*, Part 3, "Components"), and the rule sheet's "The Setup".
There is no physical box: the finished game is the board and every piece on it. "In the box" below means "in the finished game".

`Convergence > Build 9 > Run Manifest Check` counts every row in the project and writes `Build9_ManifestCheck.txt`. Its last run: **every row is in the project, 49 of 49 cards.**

Legend: **[x]** exists in the project · **[~]** exists, with a gap noted · **[ ] out of scope**, with the reason.

## Board and rules

| | Component | Count | Unity asset, prefab or data that stands for it |
|---|---|---|---|
| [x] | Board (grid, start zone of 2 rows at each short edge) | 1 | `Assets/Ysabelle/Build5/Resources/Board/RepairedFoamBoard.asset` (10 x 15, `startZoneRows` 2), laid out by `TileManager.InitializeBoard` in setup step 2.1 |
| [x] | Rule sheet | 1 | Rules: `Build7/Rules/RuleBook.cs` (R-01 to R-43), `Rulesheet.cs`, `Rulings.cs`. Player-facing: `Build6/Resources/Build6/PlayerAid.asset` and `Build6/Prefabs/HelpPanel.prefab`. **The Setup** section: `Build9/Scripts/SetupProcedure.cs` |

## Figures

| | Component | Count | Unity asset, prefab or data |
|---|---|---|---|
| [x] | Hero figures: Fighter, Monk, Wizard, Cleric | 4 | `Player_Fighter`, `Player_Monk`, `Player_Wizard`, `Player_Cleric` GameObjects in `Assets/Ysabelle/GamePlay.unity` (`PlayerManager`, `PlayerData`, `CardInventory`) |
| [x] | Villain figure | 1 | `Player_Warlock` in `GamePlay.unity` |
| [x] | Minion figures | 4 | `Assets/Ysabelle/Player/Warlock/Minion/Minion.prefab`, spawned by `MinionManager`. `GameBox.minionFigures` = 4; a scenario may put out fewer (`ScenarioConfig.minionFiguresAvailable`) |

## Cards (49)

| | Component | Count | Unity asset, prefab or data |
|---|---|---|---|
| [x] | Character stat cards (Fighter, Monk, Wizard, Cleric, Villain) | 5 | Rows `fighter`, `monk`, `wizard`, `cleric`, `villain` on `Build8/Resources/Balance/BalanceConfig.asset`; put on the figure in setup step 1.1 (`GameManager.ApplyCharacterCard`) |
| [x] | Fighter action cards | 6 | Card assets in `Build6/Resources/Build6/Cards` (+ `Decks/`), prefabs in `Player/Fighter/FighterDeck/Prefabs` |
| [x] | Monk action cards | 7 | Card assets, prefabs in `Player/Monk/MonkCardPrefabs` |
| [x] | Wizard action cards | 7 | Card assets, prefabs in `Player/Wizard/Cards/WizardCardPrefabs`. **Ribbit's prefab was missing: built this week** (`RibbitCard.prefab`) and added to the Wizard's hand |
| [x] | Cleric action cards | 8 | Card assets, prefabs in `Player/Cleric/ClericCardsPrefabs` |
| [x] | Villain action cards (Summon is the Must Have card) | 7 | Card assets, prefabs in `Player/Warlock/CardPrefabs`. **Steal was missing: built this week** (`StealCard.cs`, `StealCard.prefab`, rule R-28) and added to the Villain's hand |
| [x] | Minion card (minion stats and its action) | 1 | `BalanceConfig.minion` (stats) + `Decks/Minion 1 Bite.asset` |
| [~] | Environment cards | 8 | `GameBox.environmentDeck` on `Build9/Resources/Box/GameBox.asset`, shuffled and drawn in setup step 2.4. **Gap:** the manifest gives the count but not what each card says. The asset holds 2 Building, 2 Big Rock, 2 Tree, 2 River. **[TEAM: confirm against the 8 physical cards and correct the asset.]** |

The manifest's "each player has 8 cards, 7 action cards and 1 stat card" is an average. The decks the rule sheet and the table use are Fighter 6, Monk 7, Wizard 7, Cleric 8 (28 = 4 x 7) and Villain 7, plus the minion card. 28 + 7 + 1 + 5 stat cards + 8 environment cards = **49**, which matches the manifest's total.

## Environment hazard pieces (12)

All on `GameBox.pieces`. Each piece's look is drawn by `TileManager.MakeProp`, and what it blocks comes from `TerrainRules`.

| | Component | Count | Unity |
|---|---|---|---|
| [x] | Buildings/roofs | 3 | `TerrainType.House` |
| [x] | Big rocks | 2 | `TerrainType.Rock` |
| [x] | Trees | 3 | `TerrainType.Bush` (the Build 5 name for the tree piece) |
| [x] | Bridges | 2 | `TerrainType.Bridge` (open ground) |
| [~] | Rivers | 2 | `TerrainType.River`, 5 squares in a straight line along one row. **Gap:** the paper river is a long curved strip. The code needs a length and a shape. **[TEAM: count how many squares the paper river covers and set `squares` on the River row of the GameBox asset.]** |

## Dice (19)

All on `GameBox.dice`. Every roll in the game goes through `DiceService` or `ActionCard.RollDie`, which roll any die.

| | Component | Count | Unity |
|---|---|---|---|
| [x] | d4 | 2 | `Assets/Ysabelle/DicePrefabs/BaseD4.prefab` |
| [x] | d6 | 7 | `BaseD6.prefab` |
| [x] | d8 | 2 | `BaseD8.prefab` |
| [ ] | d10 | 4 | Counted on `GameBox.dice` and rollable as a number. **Out of scope: the 3D d10 model.** No card or rule in the game rolls a d10 yet, so a model would never be shown. |
| [x] | d12 | 2 | `BaseD12.prefab` |
| [x] | d20 | 2 | `BaseD20.prefab` |

## Also in the project, not physical components

- **Scenarios** (Build 5 and 7): `Build5/Resources/Scenarios/*.asset`, plus **Full Game (Rule Sheet Setup)** (Build 9), which is the game straight out of the box.
- **Seating order** for "clockwise": `GameBox.seatsClockwise` (Villain, Fighter, Monk, Wizard, Cleric). **[TEAM: seat the table this way for the parity check, or change the list.]**
