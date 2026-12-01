using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;

namespace Convergence.Rules
{
    // "Give it the game state and a player and get back concrete actions with their parameters."
    //
    // Build 7: the list is no longer decided here. This function builds every action the actor could
    // conceivably ask for (every square, every card in hand at every character / square / direction, Help on
    // everyone, End turn) and keeps only those RuleChecks.Check passes. So the rule checks ARE the definition
    // of legal: an illegal action never appears as an option, and the same check refuses it if a caller
    // (a UI, a test, another script) asks for it directly through TurnStateMachine.Attempt.
    public static class LegalMoves
    {
        public static List<GameAction> For(GameState s, Character actor, TurnPhase phase = TurnPhase.Choice)
        {
            var list = new List<GameAction>();
            if (phase != TurnPhase.Choice || actor == null) return list;    // the other phases are automatic
            foreach (var a in Candidates(s, actor))
                if (RuleChecks.Check(s, a) == null) list.Add(a);
            return list;
        }

        // Everything the actor might ask for, legal or not.
        public static IEnumerable<GameAction> Candidates(GameState s, Character me)
        {
            yield return GameAction.EndTurn(me);

            foreach (var sq in GameState.AllSquares())
                yield return new GameAction { verb = PlayerAction.Move, actor = me, square = sq };

            var everyone = s.characters.Where(c => c.onBoard).ToList();
            foreach (var c in everyone)
            {
                yield return new GameAction { verb = PlayerAction.Help, actor = me, target = c };
                yield return new GameAction { verb = PlayerAction.Bite, actor = me, target = c };
            }

            var cards = me.hand.Concat(me.stolen.Select(x => x.card)).ToList();
            foreach (var card in cards)
                foreach (var a in CardCandidates(s, me, card, everyone))
                    yield return a;
        }

        static IEnumerable<GameAction> CardCandidates(GameState s, Character me, CardDef card, List<Character> everyone)
        {
            GameAction Make() => new GameAction { verb = card.verb, actor = me, card = card };

            switch (card.targeting)
            {
                case Targeting.Self:
                case Targeting.AllAdjacent:
                case Targeting.AllLivingHeroes:
                    yield return Make();
                    break;

                case Targeting.LinePierce:
                    foreach (var dir in GameState.Straight) { var a = Make(); a.direction = dir; yield return a; }
                    break;

                case Targeting.EmptySquare:
                    foreach (var sq in GameState.AllSquares()) { var a = Make(); a.square = sq; yield return a; }
                    break;

                case Targeting.Summon:
                {
                    // One Summon: the player's placement squares, nearest first. Resolution places 1d4, up to the limit.
                    var a = Make();
                    a.squares = GameState.AllSquares()
                        .Where(q => s.IsEmpty(q) && GameState.Orthogonal(me.pos, q) <= card.range)
                        .OrderBy(q => GameState.Orthogonal(me.pos, q)).ThenBy(q => q.y).ThenBy(q => q.x).ToList();
                    yield return a;
                    break;
                }

                default:   // one target character
                    foreach (var c in everyone) { var a = Make(); a.target = c; yield return a; }
                    break;
            }
        }

        // ---------------- Printing ----------------

        // Compact listing: the move squares are folded onto one line so the rest stays readable.
        public static string Format(List<GameAction> actions, bool full = true)
        {
            if (actions.Count == 0) return "    (none - this phase is automatic)";

            var moves = actions.Where(x => x.verb == PlayerAction.Move).ToList();
            var others = actions.Where(x => x.verb != PlayerAction.Move).ToList();

            if (!full)
            {
                var counts = actions.GroupBy(x => x.IsEndTurn ? "End turn" : x.verb.ToString())
                                    .Select(g => $"{g.Key} x{g.Count()}");
                return $"    {actions.Count} legal: " + string.Join(", ", counts);
            }

            var sb = new StringBuilder();
            if (moves.Count > 0)
                sb.AppendLine($"    Move to any of {moves.Count} squares: " +
                              string.Join(" ", moves.Select(m => GameAction.Sq(m.square.Value))));
            else sb.AppendLine("    Move: none");

            // Teleports to many squares are folded the same way.
            foreach (var g in others.GroupBy(o => o.card != null && o.card.targeting == Targeting.EmptySquare ? o.card.name : null))
            {
                if (g.Key != null)
                {
                    sb.AppendLine($"    Reposition - {g.Key} to any of {g.Count()} squares ({g.First().Cost} AP)");
                    continue;
                }
                foreach (var a in g) sb.AppendLine("    " + a);
            }
            return sb.ToString().TrimEnd();
        }
    }
}
