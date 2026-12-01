using System.Linq;
using UnityEngine;

namespace Convergence.Rules
{
    // Build 7: the legality check for the rules engine. Give it the state and a fully-parameterised action and
    // it returns null (legal) or the first rule the action breaks. Every caller goes through here:
    //   - LegalMoves.For builds every candidate and keeps only those Check passes, so an illegal action never
    //     appears as an option;
    //   - TurnStateMachine.Attempt runs Check before anything resolves, so a direct attempt is still refused.
    // The rule logic itself lives in Rulings (shared with the GamePlay scene); this file only gathers the facts.
    public static class RuleChecks
    {
        public static Refusal Check(GameState s, GameAction a)
        {
            if (a == null || a.actor == null) return new Refusal("R-08", "No character is acting.");
            var me = a.actor;
            Refusal r;

            if ((r = Rulings.GameOver(s.gameOver)) != null) return r;                                  // R-07

            // R-30: a minion may act only in its slot after the Villain has finished.
            if (me.IsMinion && s.activeMinion != me)
                return Rulings.MinionTurnNow(s.activeMinion != null) ?? Rulings.OnTurn(me.name, false);
            if ((r = Rulings.OnTurn(me.name, s.Active == me)) != null) return r;                       // R-08

            if (a.IsEndTurn) return null;                                                              // R-11

            if ((r = Rulings.NotDowned(me.name, me.IsDowned)) != null) return r;                       // R-09
            if ((r = Rulings.NotStunned(me.name, me.stunned)) != null) return r;                       // R-10

            switch (a.verb)
            {
                case PlayerAction.Move: return CheckMove(s, a);
                case PlayerAction.Bite: return CheckBite(s, a);
                case PlayerAction.Help: return CheckHelp(s, a);
                default: return CheckCard(s, a);
            }
        }

        public static bool IsLegal(GameState s, GameAction a) => Check(s, a) == null;

        // ---------------- Move (R-12, R-13, R-14, R-15, R-30) ----------------

        static Refusal CheckMove(GameState s, GameAction a)
        {
            var me = a.actor;
            Refusal r;
            if (!a.square.HasValue) return new Refusal("R-13", "A move needs a destination square.");
            if (me.IsMinion && (r = Rulings.MinionMayMove(me.hasBitten)) != null) return r;            // R-30
            if ((r = Rulings.MoveOnce(me.name, me.hasMoved)) != null) return r;                        // R-12
            if ((r = Rulings.NotFrozen(me.name, me.IsFrozen)) != null) return r;                       // R-15

            var to = a.square.Value;
            if (!GameState.InBounds(to)) return new Refusal("R-13", $"{GameAction.Sq(to)} is off the board.");
            var other = s.CharacterAt(to);
            return Rulings.MoveTo(me.name, s.IsBlocked(to), other != null && other != me,
                                  GameState.Orthogonal(me.pos, to), s.WalkDistance(me.pos, to), me.Movement); // R-13, R-14
        }

        // ---------------- Bite (R-30, R-31, R-20) ----------------

        static Refusal CheckBite(GameState s, GameAction a)
        {
            var me = a.actor;
            Refusal r;
            if ((r = Rulings.OnlyMinionsBite(me.IsMinion)) != null) return r;                          // R-31
            if ((r = Rulings.MinionMayBite(me.hasBitten)) != null) return r;                           // R-30
            if ((r = TargetOnBoard(a, "Bite")) != null) return r;
            return Rulings.IsAdjacent("Bite", GameState.Adjacent(me.pos, a.target.pos));               // R-20
        }

        // ---------------- Help a downed ally (R-16, R-29) ----------------

        static Refusal CheckHelp(GameState s, GameAction a)
        {
            var me = a.actor;
            Refusal r;
            if (me.IsMinion) return new Refusal("R-30", "A minion may only move and Bite.");
            if ((r = Rulings.HasAction(me.name, me.actionsLeft, me.ActionsPerTurn)) != null) return r; // R-16
            if ((r = TargetOnBoard(a, "Help a downed ally")) != null) return r;
            var t = a.target;
            return Rulings.HelpDownedAlly(GameState.Adjacent(me.pos, t.pos), t.IsDowned,
                                          t.IsHero, me.IsAllyOf(t));                                    // R-29
        }

        // ---------------- Cards ----------------

        static Refusal CheckCard(GameState s, GameAction a)
        {
            var me = a.actor;
            var card = a.card;
            Refusal r;
            if (me.IsMinion) return new Refusal("R-30", "A minion may only move and Bite; it does not use the Villain's cards, actions or action points.");
            if (card == null) return new Refusal("R-18", $"{a.verb} needs a card.");

            // R-18 (and R-28 for a stolen card)
            var stolen = me.stolen.Find(x => x.card == card);
            if (stolen != null) { if ((r = Rulings.StolenCardPlayable(card.name, stolen.usableNow)) != null) return r; }
            else if ((r = Rulings.InHand(me.name, card.name, me.hand.Contains(card))) != null) return r;

            if ((r = Rulings.HasAction(me.name, me.actionsLeft, me.ActionsPerTurn)) != null) return r; // R-16
            if ((r = Rulings.CanPay(me.name, card.name, me.points, card.cost)) != null) return r;      // R-17

            if (card.notAtFullHp && (r = Rulings.MeditationNotFull(me.hp, me.maxHp)) != null) return r;           // R-24
            if (card.notAtFullPoints && (r = Rulings.ShortRestNotFull(me.points, me.maxPoints)) != null) return r; // R-25
            if (card.cannotReplayWhileActive && (r = Rulings.RageNotActive(me.HasEffect(card.buffName))) != null) return r; // R-26
            if (card.verb == PlayerAction.Reposition && (r = Rulings.NotFrozen(me.name, me.IsFrozen, "teleport or swap")) != null) return r; // R-15

            return CheckTargets(s, a);
        }

        static Refusal CheckTargets(GameState s, GameAction a)
        {
            var me = a.actor;
            var card = a.card;
            Refusal r;

            switch (card.targeting)
            {
                case Targeting.Self:
                case Targeting.AllAdjacent:
                case Targeting.AllLivingHeroes:
                    return null;

                case Targeting.Adjacent:
                    if ((r = TargetOnBoard(a, card.name)) != null) return r;
                    if (a.target == me) return Rulings.IsAdjacent(card.name, false);
                    return Rulings.IsAdjacent(card.name, GameState.Adjacent(me.pos, a.target.pos));          // R-20

                case Targeting.Range:
                case Targeting.RangeIgnoresPieces:
                    if ((r = TargetOnBoard(a, card.name)) != null) return r;
                    if (a.target == me) return new Refusal("R-19", $"{card.name} targets another character, not yourself.");
                    int d = card.targeting == Targeting.RangeIgnoresPieces
                          ? GameState.Orthogonal(me.pos, a.target.pos)
                          : s.RangeDistance(me.pos, a.target.pos);
                    return Rulings.InRange(card.name, d, card.range);                                         // R-19

                case Targeting.Line:
                    if ((r = TargetOnBoard(a, card.name)) != null) return r;
                    return CheckLine(s, me, a.target, card);                                                   // R-21

                case Targeting.LinePierce:
                    return Rulings.FirstInLine(card.name, GameState.Straight.Contains(a.direction), true, false); // R-21

                case Targeting.Ally:
                    if ((r = TargetOnBoard(a, card.name)) != null) return r;
                    if ((r = CheckHelpTarget(me, a.target, card)) != null) return r;                          // R-22
                    if (card.swap && (r = Rulings.NotFrozen(a.target.name, a.target.IsFrozen, "be swapped")) != null) return r; // R-15
                    if (card.range > 0) return Rulings.InRange(card.name, s.RangeDistance(me.pos, a.target.pos), card.range); // R-19
                    return null;

                case Targeting.Enemy:
                    if ((r = TargetOnBoard(a, card.name)) != null) return r;
                    if ((r = Rulings.HelpTarget(card.name, !me.IsAllyOf(a.target), "an enemy")) != null) return r;   // R-22
                    return Rulings.InRange(card.name, s.RangeDistance(me.pos, a.target.pos), card.range);       // R-19

                case Targeting.EmptySquare:
                    if (!a.square.HasValue) return new Refusal("R-23", $"{card.name} needs a destination square.");
                    if ((r = Rulings.EmptyDestination(card.name, s.IsEmpty(a.square.Value))) != null) return r;    // R-23
                    return Rulings.InRange(card.name, GameState.Orthogonal(me.pos, a.square.Value), card.range);  // R-19 (teleports count straight)

                case Targeting.Summon:
                    if ((r = Rulings.MinionRoom(s.MinionsOnBoard.Count, s.HeroesNotDowned)) != null) return r;    // R-27
                    foreach (var sq in a.squares ?? new System.Collections.Generic.List<Vector2Int>())
                    {
                        if ((r = Rulings.EmptyDestination(card.name, s.IsEmpty(sq))) != null) return r;          // R-23
                        if ((r = Rulings.InRange(card.name, GameState.Orthogonal(me.pos, sq), card.range)) != null) return r; // R-19
                    }
                    return null;

                case Targeting.HeroHand:
                    if ((r = TargetOnBoard(a, card.name)) != null) return r;
                    return Rulings.StealTarget(a.target.IsHero, a.target.hand.Count);                          // R-28
            }
            return null;
        }

        static Refusal TargetOnBoard(GameAction a, string card)
        {
            if (a.target == null) return new Refusal("R-19", $"{card} needs a target.");
            if (!a.target.onBoard) return new Refusal("R-19", $"{a.target.name} is not on the board.");
            return null;
        }

        // R-22, by the card's own wording.
        static Refusal CheckHelpTarget(Character me, Character t, CardDef card)
        {
            if (!me.IsAllyOf(t) || t.IsMinion) return Rulings.HelpTarget(card.name, false, "an ally");
            if (t == me && !card.allyIncludesSelf) return Rulings.HelpTarget(card.name, false, "an ally, not yourself");
            if (card.heroesOnly && !t.IsHero) return Rulings.HelpTarget(card.name, false, "a Hero or yourself");
            if (card.fighterMonkWizard && t.role != Role.Fighter && t.role != Role.Monk && t.role != Role.Wizard)
                return Rulings.HelpTarget(card.name, false, "the Fighter, Monk or Wizard");
            return null;
        }

        // R-21: same row or column, within range, no piece before it, and nobody standing in front of it.
        static Refusal CheckLine(GameState s, Character me, Character t, CardDef card)
        {
            var delta = t.pos - me.pos;
            bool straight = (delta.x == 0) != (delta.y == 0);
            if (!straight) return Rulings.FirstInLine(card.name, false, false, false);
            int dist = Mathf.Abs(delta.x) + Mathf.Abs(delta.y);
            Refusal r;
            if ((r = Rulings.InRange(card.name, dist, card.range)) != null) return r;
            var dir = new Vector2Int(System.Math.Sign(delta.x), System.Math.Sign(delta.y));
            for (int step = 1; step < dist; step++)
            {
                var q = me.pos + dir * step;
                if (s.IsBlocked(q)) return Rulings.FirstInLine(card.name, true, false, true);
                if (s.CharacterAt(q) != null) return Rulings.FirstInLine(card.name, true, false, false);
            }
            return null;
        }

        // ================= Setup (R-01 to R-06) =================

        public static Refusal CheckPiece(GameState s, Vector2Int sq)
        {
            Refusal r;
            if (!GameState.InBounds(sq)) return new Refusal("R-04", $"{GameAction.Sq(sq)} is off the board.");
            bool inZone = GameState.InStartZone(Faction.Heroes, sq) || GameState.InStartZone(Faction.Villain, sq);
            if ((r = Rulings.PiecePlacement(inZone, s.IsEmpty(sq), s.piecesPlaced, s.piecesRolled)) != null) return r;
            s.blocked[sq.x, sq.y] = true;                 // try it, then take it back
            bool open = s.StartZonesConnected();
            s.blocked[sq.x, sq.y] = false;
            return Rulings.PathStillOpen(open);
        }

        public static Refusal CheckFigure(GameState s, Character c, Vector2Int sq)
        {
            if (c.IsMinion) return new Refusal("R-06", "Minion figures stay off the board during setup.");
            return Rulings.StartingSquare(c.name, GameState.InStartZone(c.faction, sq), s.IsEmpty(sq));
        }

        public static Refusal CheckOpeningHand(Character c) =>
            Rulings.OpeningHand(c.name, c.IsVillain, c.hand.Count, c.hand.Any(h => h.name == CardCatalog.SummonName));

        public static Refusal CheckTracker(Character c)
        {
            var st = Rulesheet.For(c.role);
            return Rulings.TrackerStart(c.name, c.hp, st.hp, c.points, st.maxPoints);
        }
    }
}
