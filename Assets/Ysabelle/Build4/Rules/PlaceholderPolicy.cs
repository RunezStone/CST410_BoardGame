// literal-audit: presentation only - the unattended test player's preferences, not the game's rules. Its numbers are layout, colour, timing or ids, not balance (Build 8 audit).
using System.Collections.Generic;
using System.Linq;

namespace Convergence.Rules
{
    // Placeholder decisions so the state machine can run unattended. NOT balanced, NOT smart:
    // it only ever picks from the legal list it is handed (so it can never break a rule), and every tie is
    // broken by the seeded DiceService so the whole run repeats exactly for the same seed.
    //
    //   1. Take a useful action if there is one (hit an enemy, help a downed ally, heal someone hurt, Summon).
    //   2. Otherwise walk toward the nearest standing enemy.
    //   3. Otherwise End turn.
    public class PlaceholderPolicy : IDecisionMaker
    {
        public GameAction Choose(GameState s, Character actor, TurnPhase phase, List<GameAction> legal)
        {
            if (legal.Count == 0) return null;

            var scored = legal.Where(a => !a.IsEndTurn && a.verb != PlayerAction.Move)
                              .Select(a => (a, score: Score(s, a)))
                              .Where(x => x.score > 0)
                              .ToList();
            if (scored.Count > 0)
            {
                int best = scored.Max(x => x.score);
                var top = scored.Where(x => x.score == best).Select(x => x.a).ToList();
                if (best >= 2 || actor.hasMoved) return s.dice.Pick(top);
            }

            var moves = legal.Where(a => a.verb == PlayerAction.Move).ToList();
            var enemy = s.NearestEnemy(actor);
            if (moves.Count > 0 && enemy != null)
            {
                int now = GameState.Orthogonal(actor.pos, enemy.pos);
                int bestDist = moves.Min(m => GameState.Orthogonal(m.square.Value, enemy.pos));
                if (bestDist < now && now > 1)
                    return s.dice.Pick(moves.Where(m => GameState.Orthogonal(m.square.Value, enemy.pos) == bestDist).ToList());
            }

            if (scored.Count > 0) return s.dice.Pick(scored.Where(x => x.score == scored.Max(y => y.score)).Select(x => x.a).ToList());
            return legal.First(a => a.IsEndTurn);
        }

        static int Score(GameState s, GameAction a)
        {
            var me = a.actor;
            switch (a.verb)
            {
                case PlayerAction.Strike:
                    if (a.card.targeting == Targeting.AllAdjacent || a.card.targeting == Targeting.LinePierce)
                    {
                        var hit = a.card.targeting == Targeting.AllAdjacent
                            ? s.characters.Where(c => c != me && c.onBoard && !c.IsDowned && GameState.Adjacent(me.pos, c.pos))
                            : s.LineSquares(me.pos, a.direction, a.card.range).Select(s.CharacterAt).Where(c => c != null && !c.IsDowned);
                        int net = hit.Count(c => !c.IsAllyOf(me)) - hit.Count(c => c.IsAllyOf(me));
                        return net > 0 ? 3 : 0;
                    }
                    return a.target.IsAllyOf(me) || a.target.IsDowned ? 0 : 3;   // don't hit friends or the downed on purpose
                case PlayerAction.Bite:     return a.target.IsAllyOf(me) || a.target.IsDowned ? 0 : 3;
                case PlayerAction.Help:     return 4;
                case PlayerAction.Summon:   return 2;
                case PlayerAction.Steal:    return 1;
                case PlayerAction.Disable:  return a.target.IsAllyOf(me) || a.target.IsDowned ? 0 : 2;
                case PlayerAction.Support:
                    if (!a.card.heal.IsNone)
                    {
                        if (a.card.targeting == Targeting.AllLivingHeroes) return s.Heroes.Count(h => !h.IsDowned && h.hp <= h.maxHp / 2) >= 2 ? 2 : 0;
                        var t = a.target ?? me;
                        return !t.IsDowned && t.hp <= t.maxHp / 2 ? 2 : 0;
                    }
                    if (!a.card.restoreTarget.IsNone) return a.target.points == 0 ? 1 : 0;
                    return a.card.buffName != null && (a.target ?? me).HasEffect(a.card.buffName) ? 0 : 1;
                case PlayerAction.Rest:     return me.points <= 1 ? 1 : 0;
                default:                    return 0;
            }
        }
    }
}
