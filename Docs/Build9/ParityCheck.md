# Parity check: the box beside the build (Build 9)

**Goal:** set up the physical game and the digital game side by side, and confirm they reach the same starting position.

## How to run it

1. In Unity, select the `GameManager` in `GamePlay.unity` and set **Setup Seed** to `410`. With a seed, the build makes the same shuffles and rolls every time, so the table can copy them.
   (The cold start check already ran seed 410. Its starting position is at the bottom of `Build9_ColdStart.txt` and is copied below.)
2. Launch: Start Screen → Begin → **Full Game (Rule Sheet Setup)** → Play. The "Setting up" panel at the top left lists each step as it runs. Press F2 to hide it. The message board shows every roll, draw and placement.
3. At the table, seat the players clockwise in the order on the GameBox asset: Villain, Fighter, Monk, Wizard, Cleric. Then follow the rule sheet's **The Setup** step by step, using the digital rolls and draws wherever there is a die or a shuffle (the setup log lists them in order).
4. At each step, compare the table with the screen and fill in the table below.

## Starting position the build reached (seed 410, from `Build9_ColdStart.txt`)

```
Board 10 x 15, start zones rows 0-1 (heroes) and 13-14 (Villain)
Environment pieces rolled: 5
  Building/roof  (9,6)                              placed by Player_Cleric (Building)
  Tree           (5,2)                              placed by Player_Warlock (Tree)
  Building/roof  (4,2)                              placed by Player_Fighter (Building)
  Big rock       (8,5)                              placed by Player_Monk (Big Rock)
  River          (0,11) (1,11) (2,11) (3,11) (4,11) placed by Player_Wizard (River)
  Bridge         (2,11)                             placed by Player_Cleric (bridge for the river)
  Player_Cleric    (7,1)    HP 24/24  points 3/3  hand (2): Haste, Heal            deck 6
  Player_Warlock   (5,13)   HP 40/40  points 5/5  hand (4): Summon, Absorb, Short Rest, Eldritch Blast  deck 3
  Player_Fighter   (1,1)    HP 30/30  points 3/3  hand (2): Rage, Bow Shot         deck 4
  Player_Monk      (3,1)    HP 24/24  points 4/4  hand (2): Swap, Palm Strike      deck 5
  Player_Wizard    (5,1)    HP 18/18  points 3/3  hand (2): Surge, Lightning Strike deck 5
First player: Player_Cleric. Order: Cleric -> Villain -> Fighter -> Monk -> Wizard
```

The Fighter's HP should read 30, the value on the BalanceConfig asset. If the build shows 45, someone changed the asset in the Inspector and has not saved it (see the Build 9 notes).

## Step by step: the table compared with the build

"Code" is what the build does. "Table" and "Same?" are for the team to fill in with the box open. **[TEAM: fill in during the parity session.]**

| Step | Rule sheet | Code | Table | Same? |
|---|---|---|---|---|
| 0 | (not printed) Open the box, sit down | 5 figures seated clockwise; minions out: 4 | | |
| 1.1 | Shuffle your deck, take your character card | Deck shuffled; card stats put on the figure (HP, Defense, Attack, Move, Points, Actions) | | |
| 1.2 | Heroes draw 4, keep 2, shuffle 2 back | Draws 4, **keeps the 2 cheapest** (judgement → rule) | | |
| 1.3 | Villain takes Must Have out, shuffles, draws 3: 4 cards | Summon + 3 = 4 cards | | |
| 2.1 | Lay out the board, 2-row start zones | 10 x 15, rows 0-1 and 13-14 | | |
| 2.2 | One player rolls 1d6 | 1d6 (seat 1 rolls) | | |
| 2.3 | Everyone rolls 1d20, highest places first, clockwise, reroll ties | Same | | |
| 2.4 | Draw environment card, place the piece; no start zone; path stays open; river → next player places a bridge, or move the river | Same rules, **squares chosen at random among the legal ones** (judgement → rule); river is 10 squares in a row (the full board width) | | |
| 2.5 | Pieces block movement and attacks | Every piece blocks both (trees too, **fixed this week**) | | |
| 3.1 | Heroes choose a starting edge | **Always the row-0 edge** (judgement → rule) | | |
| 3.2 | Each player places their figure anywhere in their zone | **Heroes spread along the front row; the Villain in the middle of its front row** (judgement → rule) | | |
| 3.3 | HP and points to the card's maximum | Same | | |
| 4 | Everyone rolls 1d20, highest first, clockwise, reroll ties | Same; the turn loop runs in that order | | |

## Differences found, and what was done

Fixed this week:
- **Hands.** The build dealt every character its whole deck (a Build 6 digital choice). The box deals 4, keeps 2 (Villain: Must Have + 3). The `GamePlay` scene now has Whole Deck In Hand **off**, so step 1 deals what the table deals.
- **Missing cards.** Steal (Villain) and Ribbit (Wizard) were in the box but not in the digital hands. Both are built and dealt.
- **Trees and attacks.** The rule sheet says every piece blocks attacks. The code let attacks through trees (bushes). Trees now block attacks.
- **Turn order.** The build always played in scene order, so the Fighter went first. Step 4 now rolls d20 for every player and plays clockwise from the winner.
- **Pieces.** Build 5 scenarios fix their tiles. The box rolls a d6 and draws environment cards. The Full Game scenario now does that, from the GameBox stock, so it can never place more of a piece than the box holds.

Still different (listed, not fixed):
- **Judgement steps** (1.2 which cards to keep, 2.4 where a piece goes and which square gets the bridge, 3.1 which edge, 3.2 which square). The code follows a fixed rule. With the same seed, the table has to copy the build's choice to reach the same position. Copying is easy, since the log names every square.
- **The river's shape.** The paper river is a curved strip. The build lays a straight 10-square river along one row, spanning the full width of the board.
- **Environment card faces.** The build assumes 2 Building, 2 Big Rock, 2 Tree, 2 River. [TEAM: check against the 8 cards.]
- **The headless rules engine** (`TurnStateMachine.NewGame`, Builds 4 and 7) still rolls one d20 per team for piece placement, as the older rulesheet said. The GamePlay build follows the finished rule sheet (one d20 per player). The engine is a test harness, and the starting position players see comes from GamePlay.
- **Bridges beyond the roll.** "This can go over the rolled number of pieces": the build places the bridge without counting it toward the d6. The rule sheet doesn't say whether the bridge uses up the next player's placing turn. The build says it does.
