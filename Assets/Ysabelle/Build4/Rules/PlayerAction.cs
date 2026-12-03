using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Convergence.Rules
{
    // One entry per kind of thing a player can do. Build 4 named these after the Week 5 verb wall;
    // Build 7 brings them in line with the rulesheet (section 5 "The actions"):
    //   - Command and Draft are gone: the rulesheet has no Command action (minions take their own turns
    //     inside the Villain's turn, R-30) and no draft (Convergence is one battle).
    //   - Rest is only the Villain's Short Rest card; the rulesheet has no basic Rest action.
    //   - Help (Help a downed ally), Bite (minions only) and Steal are actions on the rulesheet, so they are verbs.
    public enum PlayerAction
    {
        Move,        // move up to your Movement, once per turn (R-12, R-13, R-14)
        Strike,      // attack with an attack card
        Reposition,  // Tactical Shift, Misty Step, Shadow Veil, Swap
        Support,     // heal or buff an ally (or yourself), Restore
        Disable,     // Stunning Strike, Judgement
        Rest,        // Short Rest (Villain card)
        Summon,      // Summon (Must Have)
        Steal,       // Steal (Villain card)
        Help,        // Help a downed ally (everyone, 0 points)
        Bite         // minions only
    }

    // A concrete, fully-parameterised move: the verb plus everything needed to resolve it.
    public class GameAction
    {
        // null = "End turn" (always legal, R-11).
        public PlayerAction? verb;
        public Character actor;

        public CardDef card;                 // card being played (null for Move, Help, Bite)
        public Vector2Int? square;           // Move / teleport destination
        public Character target;             // single target
        public Vector2Int direction;         // line cards that pick a direction (Bubble Beam)
        public List<Vector2Int> squares;     // Summon: where the minions go, in order of preference

        public bool IsEndTurn => verb == null;
        public int Cost => card != null ? card.cost : 0;
        public bool UsesAction => verb != null && verb != PlayerAction.Move && verb != PlayerAction.Bite;

        public static GameAction EndTurn(Character actor) => new GameAction { verb = null, actor = actor };

        public override string ToString()
        {
            if (IsEndTurn) return "End turn";

            var sb = new StringBuilder(verb.ToString());
            if (card != null) sb.Append(" - ").Append(card.name);

            switch (verb)
            {
                case PlayerAction.Move:
                    sb.Append(" to ").Append(square.HasValue ? Sq(square.Value) : "?");
                    break;
                case PlayerAction.Summon:
                    if (squares != null && squares.Count > 0)
                        sb.Append(" onto ").Append(string.Join(" ", squares.ConvertAll(Sq).GetRange(0, Mathf.Min(4, squares.Count))))   // not balance: squares shown in the log
                          .Append(squares.Count > 4 ? " ..." : "");   // not balance: squares shown in the log
                    break;
                default:
                    if (target != null) sb.Append(" -> ").Append(target.name).Append(" ").Append(Sq(target.pos));
                    else if (square.HasValue) sb.Append(" -> ").Append(Sq(square.Value));
                    else if (direction != Vector2Int.zero) sb.Append(" toward ").Append(DirName(direction));
                    break;
            }

            if (Cost > 0) sb.Append(" (").Append(Cost).Append(" AP)");
            return sb.ToString();
        }

        public static string Sq(Vector2Int p) => $"[{p.x},{p.y}]";

        public static string DirName(Vector2Int d)
        {
            if (d == Vector2Int.up) return "up";
            if (d == Vector2Int.down) return "down";
            if (d == Vector2Int.left) return "left";
            if (d == Vector2Int.right) return "right";
            return d.ToString();
        }
    }
}
