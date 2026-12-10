# Build 9: Everything in the box, and a cold start to the first turn

Tag: `build-9` on `main`. Branch: `build-9-setup`.

**What the table produced this week:** the final component pass, the **component manifest** (*Complete Paper Prototype*, Part 3: 5 figures + 4 minions, 49 cards, 19 dice, 12 hazard pieces), and the **setup procedure** (the rule sheet's "The Setup", Steps 1 to 4).

**See it:**
- **The manifest as a checklist:** `Docs/Build9/ComponentManifest.md`, one row per component with its count and the asset that stands for it. `Convergence > Build 9 > Run Manifest Check` counts each row in the project and writes `Build9_ManifestCheck.txt`. Result: **every row present, 49 of 49 cards**.
- **The setup procedure as code:** `Assets/Ysabelle/Build9/Scripts/SetupProcedure.cs` (`Convergence > Build 9 > Open Setup Procedure`). The header lists every line of the rule sheet next to the method that does it.
- **Cold start:** Play from the Start Screen → Begin → **Full Game (Rule Sheet Setup)** → Play. The board is laid out, decks are shuffled and dealt, characters are seated, trackers are set, turn order is rolled, and the first player's turn opens. Nothing is edited in the scene. `Convergence > Build 9 > Run Cold Start Check` does this for every scenario (4 seeds of the Full Game, plus all 7 Build 5 and Build 7 scenarios) and writes `Build9_ColdStart.txt`. Result: **all reach a first turn, every check passes**.
- **Parity check:** `Docs/Build9/ParityCheck.md`.
- **The box as data:** `Convergence > Build 9 > Select Game Box` opens `Build9/Resources/Box/GameBox.asset`: hazard pieces, environment cards, dice, minion figures and the seating order.

## What maps to which requirement

| Requirement | Where in the build |
|---|---|
| 1. Manifest as a checklist under Docs, one row per component, with its count and Unity asset | `Docs/Build9/ComponentManifest.md` |
| 2. Every component exists, or is out of scope with a reason | Built this week: **Steal** (`StealCard.cs` + prefab, R-28), **Ribbit's prefab**, the **8 environment cards**, the **12 hazard pieces** as box stock, **dice counts**, **minion figure count** and **seating** (`GameBox` asset). Out of scope: the 3D d10 model (no card rolls a d10). Checked by `Build9_ManifestCheck.txt`. |
| 3. Setup procedure as an initialization routine, same steps, same order, named after the step | `SetupProcedure.Run` calls `Step0_OpenTheBoxAndSeatThePlayers`, `Step1_1_ShuffleDeckAndTakeCharacterCard`, `Step1_2_HeroesDrawFourKeepTwo`, `Step1_3_VillainTakesMustHaveThenDrawsThree`, `Step2_1_LayOutTheBoard`, `Step2_2_RollD6ForEnvironmentPieces`, `Step2_3_RollD20ForWhoPlacesFirst`, `Step2_4_DrawCardsAndPlacePieces`, `Step2_5_PiecesBlockMovementAndAttacks`, `Step3_1_HeroesChooseAStartingEdge`, `Step3_2_PlaceFiguresInStartZones`, `Step3_3_SetHpAndPointsToMaximum`, `Step4_RollForTurnOrder`. `GameManager.Start` no longer sets anything up itself. |
| 4. Cold start end to end: launch, choose a Build 5 scenario, reach the first action | Start Screen → Scenario Select → GamePlay. Every Build 5 scenario runs the same 13 steps. Where its setup card fixes the pieces and start pads, those steps lay them out as listed. **Full Game** runs everything by the rule sheet. `Build9_ColdStart.txt` |
| 5. Parity check with the box open | `Docs/Build9/ParityCheck.md`: the seed-410 starting position, a step-by-step table for the session, differences fixed and differences listed |

## Where the table and the code disagreed

**The one for the video: "keep 2" is a choice at the table and a rule in the code (step 1.2).**
The rule sheet says "Heroes draw 4 cards, keep 2, and shuffle the other 2 back". A player looks at four cards and keeps the two they want. That is judgement, and it depends on the character, the board and the player. The code needs a rule that gives the same answer every time. Before Build 9 the code skipped the question entirely: Build 6 dealt every character its whole deck. Build 9 deals the table's hand and uses this rule: **keep the two cheapest cards** (fewest action points), with ties going to the card drawn first. The reason is that a character should be able to play something on its first turn. It is in `CardInventory.KeepAndShuffleBack`, and the setup log names the four cards seen and the two kept. For the parity check, the table copies the build's choice.

**The other judgement steps, and the rule each one became:**
- **2.4 Where a piece goes, and which river square gets the bridge.** The code collects every legal spot (empty, outside both start zones, path still open after the piece is down), shuffles them, and takes the first. For a river, it looks for a bridge square that opens the path. If there is none, it moves the river ("If no bridge can keep a path open, move the river").
- **3.1 Which edge the heroes take.** Always the row-0 edge. Both ends of the board are the same (no piece can go in a start zone), and every Build 5 setup card already calls row 0 the heroes' edge.
- **3.2 Which square in the start zone.** Heroes stand on the front row of their zone, spread evenly in seat order. The Villain stands in the middle of its front row.
- **"Clockwise."** The code has no table, so it needs a seating order. It is on the GameBox asset (Villain, Fighter, Monk, Wizard, Cleric), and steps 2.3 and 4 go around it.

**Places where the box and the code had different facts:**
- **Trees let attacks through in the code.** The rule sheet, step 2.5: "Environment pieces block movement and block attacks that would pass through them". The Build 5 code (from the old GDD) had bushes block movement only. Now every piece blocks both (`TerrainRules.BlocksAttacks`).
- **Steal and Ribbit were not in the digital hands.** The Villain held 6 of 7 cards and the Wizard 6 of 7. The engine already played both. GamePlay now does too.
- **Turn order was the scene's order**, so the Fighter always went first. Now everyone rolls d20, the highest goes first, and play goes clockwise (step 4).
- **The manifest's "7 action cards each" is an average.** The decks are 6, 7, 7 and 8, which total 28 = 4 x 7. The total of 49 cards matches.
- **The river is a curved strip on the table.** The code needs a length. It uses 5 squares in a straight line, which is marked for the team to measure.
- **Only the count of the environment cards is in the manifest**, not what each one says. The asset assumes 2 Building, 2 Big Rock, 2 Tree, 2 River, which is marked for the team to check.

## Also fixed while working the checklist

- The two playtest scenarios (Build 7) showed blank names on the select screen. The unquoted `: ` in their YAML `displayName` made Unity drop the value. The names are now quoted.
- A stolen card can be played only on the Villain's next 2 turns, not the turn it was stolen (R-28). `ActionCard.WhyNot` refuses it with the rule id, the same as any other illegal play.

## Checks run

- `Convergence > Build 9 > Run Manifest Check`: every row present (`Build9_ManifestCheck.txt`).
- `Convergence > Build 9 > Run Cold Start Check`: 11 runs, all pass (`Build9_ColdStart.txt`).
- Unity 6.6 compiles the project with 0 errors. The 16 warnings are the older Build 6 menu methods.
- `Convergence > Build 5 > Smoke Run All Scenarios`: all 5 pass, now with the table's opening hands. The smoke run skips the Full Game scenario, because that scenario has no fixed tiles to check.
- `Convergence > Build 7 > Run Rule Checks`: all 180 pass (`Build7_RuleChecks.txt`).
- All of the above ran after the editor's copy of the BalanceConfig asset was put back to the committed values. It held unsaved Inspector edits left from the Build 8 tuning demo (Fighter HP 45, 2 actions per turn), and with those edits R-16 failed. After a Build 8 Inspector demo, set the values back or reimport the asset before running the checks.

## The video (3 to 5 minutes): suggested outline

1. **(0:00) The artifacts from class.** Show the finished game (board photo) and the two documents: the component manifest and the rule sheet's "The Setup".
2. **(0:30) The manifest as a checklist.** Open `Docs/Build9/ComponentManifest.md`. Run `Convergence > Build 9 > Run Manifest Check` and show `Build9_ManifestCheck.txt`: 49 of 49 cards, every row present, and the d10 model out of scope with its reason. Mention what was built this week: Steal, Ribbit, the environment deck and the piece stock (`Select Game Box`).
3. **(1:20) The setup procedure as code.** Open `SetupProcedure.cs` and read the header beside the rule sheet: step 1.2 is `Step1_2_HeroesDrawFourKeepTwo`, and so on. Scroll to `Run()` to show the steps called in order.
4. **(2:00) Cold start.** Press Play on the Start Screen → Begin → Full Game (Rule Sheet Setup) → Play. Watch the "Setting up" panel tick through each step while the message board logs the rolls, draws and placements. End on the first player's turn. Optionally pick a Build 5 scenario too, to show it runs the same steps with its fixed pads.
5. **(3:00) Where the table and the code disagreed.** "Keep 2": a choice at the table, "keep the two cheapest" in the code, and why. Point out the log line naming the 4 seen and the 2 kept.
6. **(3:40) Parity.** Show the seed-410 position in `Build9_ColdStart.txt` beside the physical board set up the same way, and the list of differences in `Docs/Build9/ParityCheck.md`. End on the `build-9` tag on `main`.

## Credit note

- **Unity 6.6 (6000.6.0f1)** and its built-in packages (uGUI, TextMesh Pro, IMGUI, used for the setup step panel).
- **QuickOutline** (`Assets/QuickOutline`), Chris Nolet, Unity Asset Store (free), MIT license (carried over).
- **Hand Painted Grass Texture** (`Assets/Art/Textures/Hand Painted Grass  Texture`), Unity Asset Store (carried over).
- **Claude Code (Anthropic)** helped draft the Build 9 code (`SetupProcedure`, `GameBox`, `StealCard`, the Ribbit prefab, the `CardInventory` and `TileManager` setup helpers, `ColdStartRunner`, `Build9Tools`) and these documents. The team reviewed, tested and owns the result.
- The component manifest, the setup procedure and the physical components are the team's own, from the final component pass in class. No tutorials, forum snippets or sample code were used this week.
- **[TEAM: check]** `Assets/Jacob/Images` holds pictures that may not be the team's own (for example `chameleon-tangled.gif`, `flat,750x,075,f-pad,750x1000,f8f8f8.png`, `images-10.jpeg` to `images-12.jpeg`, and the dice face PNGs). If any came from the web, name the source here, or replace the picture.

## Contribution note

[TEAM: one sentence each, naming branches, scripts or assets. Edit before submitting.]

- **Ysabelle Trinidad**: Build 9 on branch `build-9-setup`: the component manifest checklist; `SetupProcedure` (the rule sheet's setup, one method per step) and the `GameManager` start-up that calls it; the `GameBox` asset; the Steal card and the Ribbit prefab; the Full Game scenario; trees blocking attacks; the manifest and cold start checks; the parity check document and these notes; the merge to `main` and the `build-9` tag.
- **Jacob Napoles**: [this week: ...]
- **Jorge Salazar**: [this week: ...]
- **Gabriel Veltri**: [this week: e.g. the final component pass and the component manifest ...]
