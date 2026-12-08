# Build 8: One balance config, and the two table changes

Tag: `build-8` on `main`. Branch: `build-8-balance`.

**See it:**
- **The config:** `Convergence > Build 8 > Select Balance Config` opens `Assets/Ysabelle/Build8/Resources/Balance/BalanceConfig.asset`. It holds every shared balance number: the five character cards and the minion card, the minion limit (B8-1), the end of round (B8-2), setup, and the dice and target numbers.
- **A card's own numbers:** select any Card asset in `Assets/Ysabelle/Build6/Resources/Build6/Cards`, for example Roundhouse Kick. Its cost, range, dice, push, DC, duration and bonuses sit under **Numbers (Build 8)**. The card prefab in GamePlay and the rules engine both read them from there, and the printed effect text fills in its `{tokens}` from them.
- **A scenario's own numbers:** each `ScenarioConfig` asset holds its round limit, starting pads, opening draws per pad (`-1` = use the config) and the minion figures in the box.
- **Evidence:**
  - `Convergence > Build 8 > Run Literal Audit` writes `Build8_LiteralAudit.txt`: **0 unexplained numbers** in the scripts that play the game. Every other number is marked on its line, or its file is marked as presentation, with the reason.
  - `Convergence > Build 8 > Run Tuning Check` writes `Build8_TuningCheck.txt`: both table changes, before, after and tuned, each made by editing only the asset. **All checks pass.**
  - The Build 7 rule checks still pass, 180 of 180 (the R-27 message now names the limit). The Build 5 smoke run passes in all 5 scenarios.
- **Changelog:** `CHANGELOG.md`, entries B8-1 and B8-2.

## What maps to which requirement

| Requirement | Where in the build |
|---|---|
| One balance configuration ScriptableObject | `BalanceConfig.cs` (`Assets/Ysabelle/Build8/Scripts`) and its one asset, loaded through `BalanceConfig.Current`. It throws an error if the asset is missing rather than falling back to numbers in code. Its fields have no initial values, so the numbers can only live in the asset. |
| Move every numeric literal out of the scripts: one card or one scenario stays on its asset, shared numbers go on the config | Shared numbers: `BalanceConfig` (commits `75c164a`, `36cf3ca`, `15801d2`). Card numbers: `CardData` and the 36 Card assets (`0242ed2`). The card scripts now hold no numbers: Great Sword Attack reads `Numbers.dice`, not `2d4`. Scenario numbers: `ScenarioConfig`, which lost its 7 copies of the hand limit, points per round and cards per round (`15801d2`). Checked by `Build8_LiteralAudit.txt` (`cd5c02e`). |
| Apply the two table changes, naming before and after | B8-1 minion limit: before a flat 4 **[CONFIRM]**, after 1 per Hero not downed. B8-2 end of round: before 0 points, after 1. See `CHANGELOG.md`. |
| If a change can't be made by editing a number, fix the structure | Neither change could be made by editing a number. **B8-1:** the old limit was one number, and "depends on how many heroes" is a rate. The config now has `minionsPerStandingHero` and `minionLimitFlat`, so both the old rule (0 and 4) and the new one (1 and 0) can be written in the Inspector. **B8-2:** the refill was a const in `Rulesheet` plus a field on each of 7 scenario assets, so changing it meant 8 edits that could drift apart. It is now one field, plus `roundPointsOverMax` for the question the table never answered (below). |
| Show tuning without code | The video: change a value in the Inspector, press Play, and a different outcome appears. `Build8_TuningCheck.txt` does the same headless. |
| Changelog with date, reason and the second playtest | `CHANGELOG.md` |
| Do not retune the game | Every value in the asset is the value the rulesheet and the table already had. The tuning check's "tuned" runs are made on a copy and put back. |

## Where the table and the code disagreed

**The one for the video: "you get another action point" is one value at the table and two in the code.**
The table says that at the end of every round you get another action point. The code had to answer something the table never says: **can that point take you past the maximum on your character card?** A Fighter (maximum 3) who ended the round on 3 either stays at 3 or goes to 4. At the table nobody notices, because a tracker that is full stays full. The code has to do one or the other. So the single table number became two config fields:
- `actionPointsPerRound = 1`, which is the table's number;
- `roundPointsOverMax = 0`, which means never past the card's maximum. That matches what players do with a full tracker, and it is what the Build 5 code already did with `Mathf.Min`.

The tuning check shows both: with `actionPointsPerRound = 3`, the Fighter still stops at 3.

**The same thing happened with the minion limit.** The table says the limit "depends on how many heroes are on the board". The code needs three numbers: how many minions per Hero (1); whether a downed Hero counts (no: rulesheet R-27 says "not downed", and Build 7 found that the GamePlay code had counted downed Heroes); and how many wolf figures are actually in the box (on each scenario asset, since that is a box limit, not balance).

**Other places the code and the table disagreed, found while moving the numbers:**
- **Roundhouse Kick did 12d2 in GamePlay and 2d12 everywhere else.** The prefab's `numOfDice` and `typeOfDice` were swapped. The rulesheet, the engine and the script comment all said 2d12. A 12d2 averages 18 with almost no spread, and a 2d12 averages 13 and ranges from 2 to 24. The number lived in two places, and one of them drifted. Each card's dice now live once, on its Card asset (`0242ed2`). The tuning check confirms the engine and the asset agree.
- **The Dice Lab was a second balance config.** `DiceLab.asset` (Build 4) still held minion Defense 9 and HP 6, while the rulesheet and play use 13 and 18. Its balance lines were removed and it reads the BalanceConfig; it keeps only its seed (`15801d2`).
- **The printed effect text held the numbers too.** "2d4 damage" on the face of Great Sword Attack and `2d4` in its script would separate as soon as anyone retuned it. The effect text now writes `{dice}` and fills it in from the asset, so the face always matches what the game rolls.
- **Start zone depth was in two places.** It sat on the board asset and on the config. It now lives only on the board asset (`cd5c02e`).

## The video (3 to 5 minutes): suggested outline

1. **(0:00) The config.** `Convergence > Build 8 > Select Balance Config`. Walk through the headers: character cards, minions, **Minion limit (B8-1)**, **End of round (B8-2)**, setup, dice.
2. **(0:40) The two table changes.** Show `CHANGELOG.md`: the date, the reason from Session 2, before and after. Show the fields in the Inspector holding the "after" values.
3. **(1:30) Tuning without code.** Make three edits, entering Play after each:
   - Set `fighter.hp` 30 → 45. Press Play and pick any scenario. The Fighter's HP shows 45. Stop and set it back to 30.
   - Set `actionPointsPerRound` 1 → 2. Press Play, end every turn in a round, and the message board says "End of round 1: everyone regains 2 action point(s)", with each player's before and after. Set it back to 1.
   - Select the Roundhouse Kick Card asset and change its dice 2d12 → 3d12. The card face in the hand reads 3d12 and the roll uses 3 dice. Set it back.
   (Edits made while not in Play mode are saved to the asset, so put each value back.)
4. **(3:00) Where the table and the code disagreed.** The end-of-round point: one number at the table and two in the code (`roundPointsOverMax`). Mention Roundhouse Kick 12d2 against 2d12 as the bug this structure would have prevented.
5. **(3:40) Evidence.** Run Literal Audit: 0 unexplained. Run Tuning Check: all pass. Show the `build-8` tag on `main`.

## Left as they are, and why

- **Editor scripts** (`Editor/` folders) generate assets once and write evidence. They run in the Editor and not in play, so they are out of the audit's scope. The Build 6 card generator only writes numbers into a card asset when it creates the asset, so it never overwrites a tuned card.
- **Test fixtures** (`RuleCheckRun`, `RuleLab`) place figures on chosen squares to reproduce a rule. Those squares are the test, not balance.
- **Brain and Athletics** still have no printed value (Build 7). The config's `unprintedCheckValue` (0) is used until the table prints them. No number was invented.
- **`SpaceButtonRoll.cs:15`** (Jacob's dice roller) throws a NullReferenceException every frame in the batch smoke run, where it has no camera. It did this before Build 8 and is not a balance issue.
- The committed `Build5_SmokeRun.txt` had been stale since Build 5 (HP 20 for every figure). Re-running it shows the character-card HP that Build 7 fixed (30/40/24/18/24).

## Credit note

- **Unity 6.6 (6000.6.0f1)** and its built-in packages (uGUI, TextMesh Pro, IMGUI).
- **QuickOutline** (`Assets/QuickOutline`), Chris Nolet, Unity Asset Store (free), MIT license (carried over).
- **Hand Painted Grass Texture** (`Assets/Art/Textures/Hand Painted Grass  Texture`), Unity Asset Store (carried over).
- **Claude Code (Anthropic)** helped draft the Build 8 code (`BalanceConfig`, the Card asset numbers and `{token}` effect text, moving the numbers out of the card, character, game and rules scripts, `Build8Tools`), the audit and tuning evidence, the changelog and these notes. The team reviewed, tested and owns the result.
- The two balance changes, their reasons and the playtest results are the team's own, from the Session 1 and Session 2 playtests and the Playtest Sessions record. No outside tutorials, forum snippets or sample code were used this week.

## Contribution note

[TEAM: one sentence each, naming branches, scripts or assets. Edit before submitting.]

- **Ysabelle Trinidad**: Build 8 on branch `build-8-balance`: the `BalanceConfig` ScriptableObject and asset; the card numbers moved onto the Card assets with `{token}` effect text; every card, character, game-loop and rules-engine script moved onto them; B8-1 and B8-2 restructured so they are made in the Inspector; the literal audit and tuning check; the changelog and these notes; and the merge to `main` with the `build-8` tag.
- **Jacob Napoles**: the start screen menu (`jacobstartscreen2`, merged Dec 1) that deals with choosing which characters are on the board that inputs the choices in a text file
- **Jorge Salazar**: Lab Questions and play testing
- **Gabriel Veltri**: Physical components and figuring out where the game needed edits
