# Rescue greybox: rules card and count sheet

Throwaway test on branch `test/greybox-rescue`. Never merge it. Open `Assets/Greybox/Greybox_Rescue.unity`, press Play, and drag the pieces with the mouse. The scene enforces no rules.

**System:** the Rescue goal (backlog W-04). The Heroes win by carrying a captive out, not by defeating the Villain. The build has no such goal today.

**Question:** *In six turns, does the Villain stop the captive from getting closer to the exit on at least 2 turns?*

It can come out no: if the count is 0 or 1, the rescue is a race that the Villain cannot contest.

## Pieces (10 objects)
Board, exit line, 4 Heroes (grey), Villain (black), captive (white), 2 walls.

## Rules (draft, for this test only)
1. One turn = all four Heroes move, then the Villain moves.
2. A Hero moves up to 5 squares, up/down/left/right. The Villain moves up to 5. Nobody enters a wall or another figure.
3. A Hero who ends next to the captive may pick it up. The captive then moves with that Hero, who moves at most 3 squares a turn while carrying it.
4. Once per turn, if the Villain is next to a Hero, it may push that Hero 1 square. A carrier who is pushed drops the captive on the square they left.
5. The Heroes win when the captive crosses the exit line. Play at least six turns. If the captive gets out sooner, set up again and keep counting.

## Who does what
One person plays the Heroes, one plays the Villain, and **one is the scribe and does not play**. The scribe fills in this table during play, not afterwards.

| Turn | Captive's row at the start (top = 9, bottom = 0) | Row at the end | Was it being carried, or free to pick up? | Did the Villain stop it getting closer? (Y/N) | How (blocked, pushed, guarded) |
|---|---|---|---|---|---|
| 1 | | | | | |
| 2 | | | | | |
| 3 | | | | | |
| 4 | | | | | |
| 5 | | | | | |
| 6 | | | | | |

A turn counts as Y only if a Hero tried to pick up or carry the captive and it ended the turn no closer to the exit.

- Number of Y turns: ____ of ____
- Turn on which the answer was clear (the second Y, or the turn when 2 was out of reach): ____
- Rules somebody had to enforce by hand (tally each one): ____
- Rules somebody invented or had to ask about: ____
- Date, players, scribe: ____

**Decision (circle one):** GO / CHANGE: ______________ / NO-GO, time went to: ______________
