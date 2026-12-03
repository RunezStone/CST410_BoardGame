using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;

namespace Convergence.Rules
{
    // Build 7: sets up exact board situations for the rules engine, so a moment from the playtest can be
    // reproduced square for square and the refusal shown. Used by the rule check run (RuleCheckRun) and by
    // the Rules Lab scene (Build7/RulesLab.unity).
    public static class RuleLab
    {
        // A board with the given figures, every character holding its whole deck (so any card can be tried),
        // full HP and AP, and `active` at the start of its Choice phase. Turn order = the order the figures are
        // listed (minions excluded). `pieces` are environment pieces.
        public static TurnStateMachine Setup(Action<string> log, int seed, Role active,
                                             (Role role, int x, int y)[] figures, params Vector2Int[] pieces)
        {
            var s = new GameState(null, new DiceService(seed));
            foreach (var p in pieces) s.blocked[p.x, p.y] = true;
            foreach (var f in figures)
            {
                if (f.role == Role.Minion) { s.SpawnMinion(new Vector2Int(f.x, f.y)); continue; }
                var c = CardCatalog.Create(f.role);
                c.pos = new Vector2Int(f.x, f.y);
                c.hand = CardCatalog.DeckFor(f.role);
                s.characters.Add(c);
                s.turnOrder.Add(c);
            }
            s.turnIndex = s.turnOrder.FindIndex(c => c.role == active);
            var m = new TurnStateMachine(s, null, log ?? (_ => { }));
            m.RunToChoice();
            return m;
        }

        public static Character Get(GameState s, Role r) => s.characters.First(c => c.role == r);
        public static Character Minion(GameState s, int i = 0) => s.MinionsOnBoard[i];
        public static CardDef CardOf(Character c, string name) =>
            c.hand.Concat(c.stolen.Select(x => x.card)).FirstOrDefault(h => h.name == name)
            ?? CardCatalog.DeckFor(c.role).FirstOrDefault(h => h.name == name);

        public static GameAction Move(Character c, int x, int y) =>
            new GameAction { verb = PlayerAction.Move, actor = c, square = new Vector2Int(x, y) };

        public static GameAction Play(Character c, string card, Character target = null, Vector2Int? square = null,
                                      Vector2Int direction = default, List<Vector2Int> squares = null)
        {
            var def = CardOf(c, card);
            return new GameAction { verb = def.verb, actor = c, card = def, target = target, square = square, direction = direction, squares = squares };
        }

        public static GameAction Help(Character c, Character target) => new GameAction { verb = PlayerAction.Help, actor = c, target = target };
        public static GameAction Bite(Character c, Character target) => new GameAction { verb = PlayerAction.Bite, actor = c, target = target };
        public static GameAction End(Character c) => GameAction.EndTurn(c);

        public static bool Same(GameAction a, GameAction b) =>
            a.verb == b.verb && a.actor == b.actor && a.card == b.card && a.target == b.target &&
            a.square == b.square && a.direction == b.direction;

        public static bool Offered(TurnStateMachine m, GameAction a) =>
            LegalMoves.For(m.State, a.actor).Any(x => Same(x, a));

        // ASCII board: row 14 (Villain edge) at the top. # piece, letters = figures, lower case = downed.
        public static string Draw(GameState s, int fromRow = -1, int toRow = 0)
        {
            var sb = new StringBuilder();
            sb.AppendLine("       " + string.Join(" ", Enumerable.Range(0, GameState.Columns)));
            if (fromRow < 0) fromRow = GameState.Rows - 1;
            for (int y = fromRow; y >= toRow; y--)
            {
                sb.Append($"   {y,2}  ");
                for (int x = 0; x < GameState.Columns; x++)
                {
                    var p = new Vector2Int(x, y);
                    var c = s.CharacterAt(p);
                    char ch = s.IsBlocked(p) ? '#' : c == null ? '.' : Letter(c);
                    sb.Append(ch).Append(' ');
                }
                sb.AppendLine();
            }
            sb.Append("   F Fighter  M Monk  W Wizard  C Cleric  V Villain  m minion  # environment piece  (lower case = downed)");
            return sb.ToString();
        }

        static char Letter(Character c)
        {
            char l = c.role == Role.Minion ? 'm' : c.role.ToString()[0];
            return c.IsDowned && !c.IsMinion ? char.ToLowerInvariant(l) : l;
        }

        // ================= Playtest reproductions =================

        public sealed class Playtest
        {
            public string id, title, source;
            public Action<Action<string>> run;
        }

        public static readonly List<Playtest> Playtests = new List<Playtest>
        {
            new Playtest
            {
                id = "P1", title = "The Heroes box the Villain into a corner",
                source = "Stranger test confusions #1 and #2 (Dominant Strategy): \"Heroes would box the villain\", \"Villain had no way to move out of the way after being boxed into the corner.\"",
                run = BoxedInVillain
            },
            new Playtest
            {
                id = "P2", title = "A downed Fighter and the revive line",
                source = "Stranger test confusion #4 (Dominant Strategy): \"Revival Mechanic is too broken.\" The draft said \"higher than 10\" in one place and \"equal to or greater than 10\" in another.",
                run = DownedFighter
            },
            new Playtest
            {
                id = "P3", title = "Actions are not action points; cards stay in hand",
                source = "November 12 playtest: action points were hard to track, and players were not sure whether a played card is discarded (the hands-only setup check caught players discarding after one use).",
                run = ActionsVersusPoints
            },
            new Playtest
            {
                id = "P4", title = "Range around a wall (the rule the code needed stated exactly)",
                source = "Found while writing the R-19 check: \"Range is counted ... the same way as movement\", and Eldritch Blast \"ignores environment pieces\". The testers never shot around a piece, so nobody had asked what that means.",
                run = RangeAroundAWall
            },
        };

        static void Try(TurnStateMachine m, GameAction a, Action<string> say)
        {
            bool offered = Offered(m, a);
            var r = m.Attempt(a);
            say(r == null ? $"  > {a.actor.name}: {a}  -> OK" : $"  > {a.actor.name} tries: {a}");
            if (r != null) say($"      {r}   [offered in the legal list: {(offered ? "yes" : "no")}]");
        }

        static void ShowLegal(TurnStateMachine m, Character who, Action<string> say)
        {
            say($"  Legal for the {who.name} now (LegalMoves.For, filtered by RuleChecks):");
            say(LegalMoves.Format(LegalMoves.For(m.State, who)));
        }

        static void BoxedInVillain(Action<string> say)
        {
            var m = Setup(null, 7, Role.Villain, new[]
            {
                (Role.Villain, 0, 14), (Role.Fighter, 1, 14), (Role.Monk, 0, 13), (Role.Wizard, 1, 13), (Role.Cleric, 3, 10)
            });
            var s = m.State;
            var v = Get(s, Role.Villain);
            say(Draw(s, 14, 9));
            say("  The Fighter, Monk and Wizard stand on all three squares next to the Villain's corner.");
            Try(m, Move(v, 0, 12), say);
            Try(m, Move(v, 1, 14), say);
            ShowLegal(m, v, say);
            say("  Rulesheet section 7 now says a boxed-in Villain may still play Shadow Veil, Force Blast or Eldritch Blast.");
            say("  The build agrees: none of the three needs an open square beside the Villain.");
            Try(m, Play(v, "Shadow Veil", square: new Vector2Int(4, 11)), say);
            say(Draw(s, 14, 9));
        }

        static void DownedFighter(Action<string> say)
        {
            bool echo = false;
            var m = Setup(l => { if (echo) say("      " + l); }, 4, Role.Cleric, new[]
            {
                (Role.Cleric, 6, 6), (Role.Fighter, 4, 6), (Role.Monk, 2, 2), (Role.Wizard, 3, 2), (Role.Villain, 5, 13)
            });
            var s = m.State;
            var f = Get(s, Role.Fighter);
            var c = Get(s, Role.Cleric);
            f.hp = 0;
            say(Draw(s, 8, 4));
            say("  The Fighter is downed at [4,6]. The Cleric is 2 squares away.");
            Try(m, Help(c, f), say);
            Try(m, Move(c, 5, 6), say);
            say("  Now adjacent. Help costs 1 action and 0 action points (R-29); the Fighter rolls d20 + Constitution (+2).");
            echo = true;
            Try(m, Help(c, f), say);
            echo = false;
            say($"  Fighter: {f.hp}/{f.maxHp} HP" + (f.IsDowned ? " (still downed)" : $" (half of {f.maxHp}, rounded down, R-37)"));
            say("  The line the team settled on, used for BOTH the self-revive (R-36) and Help (R-37): d20 + Constitution, 10 or higher.");
            for (int total = 8; total <= 11; total++)
                say($"      total {total,2}: {(Rulings.ReviveSucceeds(total) ? "stands up" : "stays down")}" +
                    (total == 10 ? "   <- the draft's \"higher than 10\" kept this one down; the GamePlay code did too until Build 7" : ""));
        }

        static void ActionsVersusPoints(Action<string> say)
        {
            var m = Setup(null, 11, Role.Fighter, new[]
            {
                (Role.Fighter, 4, 8), (Role.Villain, 4, 9), (Role.Monk, 2, 2), (Role.Wizard, 3, 2), (Role.Cleric, 6, 2)
            });
            var s = m.State;
            var f = Get(s, Role.Fighter);
            var v = Get(s, Role.Villain);
            say(Draw(s, 11, 6));
            say($"  Fighter: 1 action, {f.points}/{f.maxPoints} action points.");
            Try(m, Play(f, "Great Sword Attack", v), say);
            say($"  Great Sword Attack cost 0 action points but used the Fighter's 1 action. Hand: {string.Join(", ", f.hand.Select(h => h.name))}");
            Try(m, Play(f, "Bow Shot", v), say);
            Try(m, Play(f, "Great Sword Attack", v), say);
            say("  Both refusals are R-16: the action is spent, even though the card costs 0 points and is still in hand (R-41).");
            Try(m, End(f), say);
            Try(m, Play(f, "Great Sword Attack", v), say);
            say($"  It is now the {s.Active.name}'s turn.");
        }

        static void RangeAroundAWall(Action<string> say)
        {
            var wall = Enumerable.Range(0, 9).Select(x => new Vector2Int(x, 8)).ToArray();
            var m = Setup(null, 5, Role.Wizard, new[]
            {
                (Role.Wizard, 2, 5), (Role.Villain, 2, 11), (Role.Fighter, 6, 2), (Role.Monk, 7, 2), (Role.Cleric, 8, 2)
            }, wall);
            var s = m.State;
            var w = Get(s, Role.Wizard);
            var v = Get(s, Role.Villain);
            say(Draw(s, 12, 3));
            say($"  A wall of pieces on row 8 with a gap at [9,8]. Wizard at [2,5], Villain at [2,11]: 6 squares straight through the wall,");
            say($"  {s.RangeDistance(w.pos, v.pos)} squares around it through the gap.");
            Try(m, Play(w, "Spitfire Cantrip", v), say);
            Try(m, Play(w, "Lightning Strike", v), say);
            say("  Settled wording (R-19): range is counted around environment pieces, the way you would walk. Eldritch Blast and teleports count straight.");
            Try(m, End(w), say);
            Try(m, Play(v, "Eldritch Blast", w), say);
        }
    }
}
