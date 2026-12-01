# Build 7: The rulesheet as code that refuses illegal moves

Tag: `build-7` on `main`. Branch: `build-7-rules`.

**See it:**
- **GamePlay:** Start Screen → Scenario Select → **Playtest P1: Boxed-in Villain** or **Playtest P2: Downed Fighter** (or any scenario). Every refused move puts a red banner across the top of the screen with the rule id, the reason and the rulesheet section, and posts the same line to the message board. Cards that can't be played right now are dimmed and badged "not legal: R-xx".
- **Rules Lab:** `Convergence > Build 7 > Create Rules Lab Scene` (one time), then open `Assets/Ysabelle/Build7/RulesLab.unity` and press Play. The buttons on the left replay playtest moments P1 to P4 through the rules engine. The last button runs every rule check.
- **Evidence:** `Convergence > Build 7 > Run Rule Checks` → `Build7_RuleChecks.txt` (180 checks, 43 of 43 rule ids, 0 failures). The committed copy was produced headless from the same source files.

**Code:** `Assets/Ysabelle/Build7/Rules/` holds `RuleBook` (the list), `Rulings` (the rules), `RuleChecks` (the engine's legality check), `Rulesheet` (the printed numbers), `RuleLab` (the reproductions) and `RuleCheckRun` (the evidence). `Assets/Ysabelle/Build4/Rules/` holds the Build 4 engine, now following the rulesheet. In GamePlay, `ActionCard.WhyNot`, `PlayerManager.WhyCantMoveTo`, `Build7/Scripts/RuleRefusals.cs` and `HelpDownedAllyButton.cs` carry the checks.

## What maps to which table artifact

| Part 2 step | Table artifact | Where in the build |
|---|---|---|
| 1. List every mechanically checkable rule, with ids | The rewritten rulesheet, sections 1 to 8 | `RuleBook.All`: **43 rules, R-01 to R-43** (6 setup, 25 legality, 12 resolution). The text for the Padlet Rules section is in `Docs/Build7/Padlet_Rules_Section.txt` (or `Convergence > Build 7 > Write Padlet Rules Section Text`). Advice and tone are not on it, for example "where you stand matters as much as what you play". |
| 2. Each rule is a legality check that refuses, naming the id | Same | `Rulings.cs` has one function per rule. Each returns `null` or a `Refusal("R-xx", reason)`. Nothing is applied and then undone: no points, actions or dice are spent on a refused move. |
| 3. Wire into the Build 4 legal-move function, two paths | Build 4 `LegalMoves.For` | **Path 1:** `LegalMoves.For` builds every candidate (every square, every card at every target, square and direction, Help on everyone, End turn) and keeps only those that pass `RuleChecks.Check`. The checks are now the definition of legal. **Path 2:** `TurnStateMachine.Attempt(action)` runs the same `Check` before anything resolves and returns the refusal. In GamePlay, illegal squares are not lit and illegal cards are dimmed (path 1). Clicking them anyway is refused with the id (path 2). |
| 4. Fix each stranger-test ambiguity in both media | Stranger test results and the Index Card Padlet confusions | The table below: the wording, and the commit that implements it |
| 5. Reproduce a playtest situation and show the refusal | Stranger test confusions #1, #2, #4 and the November 12 playtest | Rules Lab P1 to P4, and GamePlay scenarios **Playtest P1** and **Playtest P2** |

## The two paths, in one example (P1, the boxed-in Villain)

The Fighter, Monk and Wizard stand on the three squares next to the Villain's corner.
- `LegalMoves.For(villain)` returns `Move: none`, plus Eldritch Blast, Force Blast, Shadow Veil to any of 31 squares, Absorb, Steal, Summon and End turn.
- `Attempt(Move to [0,12])` → `REFUSED R-14 (Blocked squares): Every path there goes through an environment piece or another figure.`
- `Attempt(Move to [1,14])` → `REFUSED R-14 (Blocked squares): That square has another figure on it.`
- `Attempt(Shadow Veil to [4,11])` → OK, and the Villain is out.

`Build7_RuleChecks.txt` shows this for every legality rule. Each block lists "path 1, not offered", "path 2, refused: REFUSED R-xx ...", and the legal version passing.

## Stranger-test ambiguities, the wording settled on, and the commit

The stranger test logged 10 confusions. Four are balance or component notes, not rule ambiguities: #3 melee too weak, #5 Villain damage, #6 cards hard to tell apart, #8 forgetting HP. They have no check, although #8 led to R-02 below. The rest, plus the two "Too Long" posts and the November 12 notes:

| # | Ambiguity | Wording the team settled on (rulesheet) | Check | Commit |
|---|---|---|---|---|
| #4 | Revive line: the draft said "higher than 10" in one place and "equal to or greater than 10" in another. The GamePlay code had copied **both**: the self-revive used `> 10`, Help used `>= 10`. | Section 4 and 5: "d20 + Constitution. **On 10 or higher** it stands up" (alone: 1 HP and plays the turn; helped: half its maximum HP, rounded down). | R-36, R-37, R-29 | `7697ee1` (GamePlay), `66751aa` (engine), `dbc1c8b` (Playtest P2) |
| #1, #2 | Boxed-in Villain: what can it still do? | Section 7: "A Villain boxed into a corner may still play Shadow Veil, Force Blast or Eldritch Blast, which do not need open squares beside it." Proposed addition to section 5, Teleport: "**Teleport range is counted straight, through pieces and figures.**" | R-14, R-19, R-23 | `66751aa`, `dbc1c8b` (Playtest P1) |
| #7 | No win condition or end trigger in the draft. | Section 1: "The game ends **the moment** either win condition is met, even in the middle of a turn." | R-07, R-42 | `66751aa` (engine), `77c3662` (GamePlay now ends mid-turn; before, a player could keep acting after downing the Villain) |
| #9 | D&D terms used without definitions ("adjacent", "range", "check"). | Section 5 and glossary: "**Adjacent** means any of the 8 squares touching yours, diagonals included." "**Range** is counted in squares moving up, down, left or right." | R-19, R-20, R-13 | `66751aa` |
| #10, Nov 12 | Do played cards leave the hand? Are actions the same as action points? | Section 4: "Playing a card does not discard it." "An action is a use you get each turn; an action point is a resource you spend." | R-41, R-16, R-17 | `66751aa`, `d42981f` (hand shows which cards are not legal and why) |
| #8, Nov 12 | Trackers: players forgot HP, and AP was hard to track. | Section 3: "Set each tracker's HP to the HP printed on its character card." | R-02 | `a159f01`. GamePlay started every character at **20 HP** and the Wizard and Cleric at **6 AP**. They now start at the character card values (30/24/24/18/40 HP; 3/4/3/3/5 AP). |
| Too Long | Setup order, and everyone rolling to place pieces. | Section 3: one action per step; "One Hero player and the Villain player each roll 1 d20 ... teams take turns." | R-04, R-05, R-06, R-43 | `66751aa` (`TurnStateMachine.NewGame` follows the steps and refuses illegal placements; see `Docs/Build7/Engine_FullGame_Seed410.txt`) |

**Before submitting:** post the R-01 to R-43 cards to the Rules section of the Padlet, and copy the bold wording above onto the physical rulesheet. The two code-found items below that need new wording should go on as well.

## Where the table and the code disagreed

These are the rules the team believed were obvious until the code needed them stated exactly.

- **Range around a piece (R-19).** The rulesheet says range is counted "the same way as movement", and that Eldritch Blast "ignores environment pieces". Read together, that means other range cards don't ignore pieces, but nothing said how. The testers never shot past a piece, so nobody asked. The build counts range around environment pieces the way you would walk, with figures not in the way. Eldritch Blast and teleports count straight. Rules Lab P4 shows a Wizard 6 squares from the Villain through a wall, which is 20 around it, so Spitfire Cantrip is refused. **Proposed wording for section 5:** "Range is counted around environment pieces, the way you would walk. Figures do not block range. Eldritch Blast and teleports count straight."
- **Moving through figures (R-14).** The rulesheet says you may not move *onto* a square with a figure. The code had to know whether you may pass *through* one, and it can't (the Build 4 search never allowed it). It also had to know whether a downed figure still takes up its square. It does: it lies on its side but it is still there. **Wording:** "You may not move onto or through ... another figure, downed ones included."
- **Rage against "same buff twice" (R-26).** Rage says "Playing it again while active does nothing"; section 7 says "A buff that is already active resets." **Settled:** Rage cannot be played while active; every other buff resets. Section 7 should name Rage as the exception.
- **Half of 1 damage (R-32).** The rulesheet was right and the code was wrong. The code used "never less than 1"; the rulesheet says "never does 0 damage *unless* half of the roll rounds down to 0". Fixed in `0db678b`.
- **Second Wind at full HP.** The code was stricter than the table: it refused Second Wind (and the engine's heals) at full HP. Only Meditation has that rule (R-24); for everything else, healing just caps (R-38). Fixed in `d42981f`.
- **Minion limit (R-27).** The code counted downed Heroes ("they still stand on the board"); the rulesheet says "Heroes who are not downed". Fixed in `e4217b6`. The rulesheet also doesn't say what happens at exactly the limit. **Settled:** Summon can't be played when there is no room. Proposed for section 7: "If the board already holds as many minions as Heroes who are not downed, Summon cannot be played."
- **Minion order (R-30).** "Move up to 5 squares and then Bite once": the code needed to know whether a minion may move after biting. **Settled:** no. **Wording:** "A minion that has bitten cannot move."
- **Help a downed ally was never in the game.** `ReviveCard` had the rule in it since Build 3 but was never attached to anyone. Every Hero now gets it, with a **Help a downed ally (R-29)** button on a Hero's turn (`086363d`).
- **Stolen cards (R-28).** "For your next 2 turns you may play it": the build reads *next* literally, so a stolen card can't be played on the turn it is stolen. It goes back to the Hero at the end of the Villain's second turn after that.
- **The Build 4 engine had drifted.** It still played the GDD v4 game: three phases, drafts, a Command action, Fighter/Villain/Wizard/Villain turn order, 6-HP minions. It now follows the rulesheet (`66751aa`). Build 4's verb wall lost Command and Draft and gained Help, Bite and Steal, because the rulesheet's section 5 lists those actions.

## Left off the list, and why

- **River and bridge (section 3, step 19).** Section 2 still reads "[Describe each type.]", so a river has no shape or size, and there is no way to check which squares are "that river". The build places one-square pieces, and the path rule (R-05) still applies to every piece.
- **Palm Strike's Athletics number.** The rule (push on 12 or lower) is checked, but the section 2 table prints only Constitution. Brain and Athletics are named without values, so the engine uses 0 until the table prints them. No number was invented. GamePlay keeps the scene's existing values.
- **Component counts marked [Confirm].** They describe the box, not play.

## Steal in GamePlay

Steal is fully checked and played in the rules engine (R-28; see the R-28 block of `Build7_RuleChecks.txt`). GamePlay still has no Steal card prefab, the same as at Build 6.

## Credit note

- **Unity 6.6 (6000.6.0f1)** and its built-in packages: uGUI, TextMesh Pro, and IMGUI for the refusal banner, the Help button and the Rules Lab. The Rules Lab uses the Windows Consolas font through `Font.CreateDynamicFontFromOSFont`.
- **QuickOutline** (`Assets/QuickOutline`), Chris Nolet, Unity Asset Store (free), MIT license (carried over).
- **Hand Painted Grass Texture** (`Assets/Art/Textures/Hand Painted Grass  Texture`), Unity Asset Store (carried over).
- **Claude Code (Anthropic)** helped draft the Build 7 rules code (`Assets/Ysabelle/Build7/`, the rulesheet update to `Assets/Ysabelle/Build4/Rules/`, and the GamePlay refusals), the rule check run, and these notes. The team reviewed, tested and owns the result.
- The rulesheet, the stranger test and its confusions, and the November 12 playtest notes are the team's own. No outside tutorials, forum snippets or sample code were used this week.

## Contribution note

[TEAM: one sentence each, naming branches, scripts or assets. Edit before submitting.]

- **Ysabelle Trinidad**: Build 7 on branch `build-7-rules`: the rule list and Padlet Rules section (`RuleBook`, R-01 to R-43), `Rulings` and `RuleChecks` wired into `LegalMoves.For` and `TurnStateMachine.Attempt`, the Build 4 engine brought up to the rulesheet, GamePlay refusals (`RuleRefusals`, `ActionCard.WhyNot`, `PlayerManager.WhyCantMoveTo`, card conditions), the revive, minion-limit, tracker and Help fixes, the Playtest P1/P2 scenarios, the Rules Lab, the rule check evidence, and the merge to `main` with the `build-7` tag.
- **Jacob Napoles**: [this week: ...]
- **Jorge Salzar**: [this week: ...]
- **Gabriel Veltri**: [this week: ...]
