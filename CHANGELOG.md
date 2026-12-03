# Convergence balance changelog

Every balance change the table makes goes here first, then into the asset that holds the number.
Shared numbers live on `Assets/Ysabelle/Build8/Resources/Balance/BalanceConfig.asset`. A card's own numbers live on its Card asset (`Assets/Ysabelle/Build6/Resources/Build6/Cards`), and a scenario's numbers live on its ScenarioConfig asset. No script holds a balance number: `Build8_LiteralAudit.txt` checks this, and `Build8_TuningCheck.txt` shows each change below being made by editing the asset alone.

The code did not retune anything. Both values below are the table's.

Lines marked **[CONFIRM]** are for the team to check against the paper prototype before submitting.

---

## B8-1: Minion limit follows the number of Heroes on the board

| | |
|---|---|
| **Date** | Decided at the table after Playtest 02 (Session 2, Thursday, November 5, 2026). Moved onto the BalanceConfig asset on December 3, 2026 (Build 8). |
| **Reason from the table** | Changelog entry 4 tuned the villain for a full table of four heroes, and it overcorrected. In Session 2, Rotation 1, "the villain dealt more damage than the heroes could counter", and the heroes "had no way to heal or block enough of it." Turn 1 of the villain's turn was also the hardest to run, because of the minions (Session 2 notes, minute 3). The team's fix, from the Playtest Sessions record: the number of minions the villain may spawn depends on how many heroes are on the board, so the game stays balanced with one hero or four. |
| **Before** | A fixed limit that did not depend on the heroes: `minionsPerStandingHero = 0`, `minionLimitFlat = 4` **[CONFIRM: the flat limit the paper prototype used before Session 2]** |
| **After** | One minion for each Hero who is not downed: `minionsPerStandingHero = 1`, `minionLimitFlat = 0` (rulesheet R-27). |
| **What the second playtest showed** | The villain had swung from too weak (Session 1: the heroes surrounded it and won by minute 20) to too strong (Session 2: more damage than the heroes could heal or block). Summoning made the villain's turn "significantly more complex" than the others. One exit survey found the villain "powerful but fair when played with the right strategy". This change is the team's answer to Session 2. No outside playtest has been run with it yet. |
| **Where in the build** | `BalanceConfig.MinionLimit`, read by the rules engine (`Rulings.MinionLimit`, R-27; `ActionResolver.Summon`) and by GamePlay (`MinionManager.Cap`, `SummonCard`). The scenario's `minionFiguresAvailable` is a separate cap: the wolves actually in the box. |
| **Evidence** | `Build8_TuningCheck.txt`, block B8-1: 4 Heroes with 2 downed and 2 minions out. Before, the limit is 4 and Summon is offered. After, the limit is 2 and Summon is refused (R-27). |

## B8-2: Every character regains an action point at the end of each round

| | |
|---|---|
| **Date** | Decided at the table after Playtest 02 (Session 2, Thursday, November 5, 2026) **[CONFIRM date]**. Moved onto the BalanceConfig asset on December 3, 2026 (Build 8). |
| **Reason from the table** | Action points were the one rule both groups misread in both sessions. In Session 2, 2 of 3 exit surveys said action points were "hard to keep track of from one turn to the next", and testers asked how they work. With no refill, a character that spent its points was stuck for the rest of the game. The team settled on one point back at the end of every round. |
| **Before** | No points back at the end of a round: `actionPointsPerRound = 0` **[CONFIRM]** |
| **After** | `actionPointsPerRound = 1`, and never past the character card's maximum (`roundPointsOverMax = 0`). |
| **What the second playtest showed** | "Both groups still misread action points." Testers spent points on movement (changelog entry 9) and asked what happens in each phase. The refill is meant to make points something you get back on a known beat rather than a pool you track for the whole game. No outside playtest has been run with it yet. |
| **Where in the build** | `BalanceConfig.PointsAfterRound`, read by the rules engine (`TurnStateMachine.EndOfRound`, R-40) and by GamePlay (`GameManager.EndOfRound`). Before Build 8, the same "1" was written in 8 places: a const in `Rulesheet` and a `pointsPerRound` field on each of the 7 scenario assets. |
| **Evidence** | `Build8_TuningCheck.txt`, block B8-2: the Fighter ends round 1 on 1 point. Before, it starts round 2 on 1. After, it starts on 2. Tuned to 2 in the asset, it starts on 3. Tuned to 3, it is capped at its maximum of 3. |
