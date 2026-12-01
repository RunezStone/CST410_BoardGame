using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;
using static Convergence.Rules.RuleLab;

namespace Convergence.Rules
{
    // Build 7 evidence: one block per rule id. For a legality rule it shows that the illegal action is NOT in
    // LegalMoves.For (path 1) and that a direct TurnStateMachine.Attempt is refused with that rule id (path 2),
    // and, where there is one, that the legal version is offered. Resolution rules are checked by outcome.
    // Pure C#: runs from the Unity menu (Convergence > Build 7 > Run Rule Checks) and headless.
    public static class RuleCheckRun
    {
        static StringBuilder sb;
        static int passed, failed;
        static string currentRule;
        static readonly HashSet<string> covered = new HashSet<string>();

        public static string Run(out int passCount, out int failCount)
        {
            sb = new StringBuilder();
            passed = failed = 0;
            covered.Clear();

            sb.AppendLine("Build 7 rule checks: the rewritten Convergence rulesheet as code that refuses illegal moves");
            sb.AppendLine($"{RuleBook.All.Count} rules on the list ({RuleBook.All.Count(r => r.kind == RuleKind.Legality)} legality, " +
                          $"{RuleBook.All.Count(r => r.kind == RuleKind.Setup)} setup, {RuleBook.All.Count(r => r.kind == RuleKind.Resolution)} resolution); " +
                          $"{RuleBook.Excluded.Count} left out (end of file).");
            sb.AppendLine("Path 1 = not offered by LegalMoves.For. Path 2 = TurnStateMachine.Attempt refuses it and names the rule.");
            sb.AppendLine();

            foreach (var t in Tests())
            {
                currentRule = t.Key;
                var rule = RuleBook.Get(t.Key);
                sb.AppendLine($"== {rule.id} {rule.title} ({rule.kind}, rulesheet section {rule.section})");
                sb.AppendLine($"   \"{rule.text}\"");
                try { t.Value(); }
                catch (Exception e) { Fail($"threw {e.GetType().Name}: {e.Message}"); }
                sb.AppendLine();
            }

            foreach (var r in RuleBook.All.Where(r => !covered.Contains(r.id)))
                Fail($"{r.id} has no check");

            sb.AppendLine("== Playtest reproductions (the same situations as the Rules Lab scene)");
            foreach (var p in Playtests)
            {
                sb.AppendLine($"-- {p.id}: {p.title}");
                sb.AppendLine($"   {p.source}");
                p.run(line => sb.AppendLine(line));
                sb.AppendLine();
            }

            sb.AppendLine("== Left off the list (depends on something the table has not designed)");
            foreach (var (rule, why) in RuleBook.Excluded) { sb.AppendLine($"- {rule}"); sb.AppendLine($"  Why: {why}"); }
            sb.AppendLine();
            sb.AppendLine($"RESULT: {passed} passed, {failed} failed, {covered.Count}/{RuleBook.All.Count} rule ids checked.");

            passCount = passed;
            failCount = failed;
            return sb.ToString();
        }

        // ---------------- helpers ----------------

        static void Pass(string what) { passed++; covered.Add(currentRule); sb.AppendLine("   PASS  " + what); }
        static void Fail(string what) { failed++; sb.AppendLine("   FAIL  " + what); }
        static void That(bool ok, string what) { if (ok) Pass(what); else Fail(what); }

        // Both paths for an illegal action.
        static void Refused(TurnStateMachine m, GameAction a, string expectId)
        {
            bool offered = Offered(m, a);
            var r = m.Attempt(a);
            That(!offered, $"path 1, not offered: {a.actor.name} {a}");
            That(r != null && r.ruleId == expectId, $"path 2, refused: {(r == null ? "NOT REFUSED" : r.ToString())}");
        }

        // A legal action is offered and passes the check (it is not performed).
        static void Allowed(TurnStateMachine m, GameAction a)
        {
            var r = RuleChecks.Check(m.State, a);
            That(Offered(m, a) && r == null, $"legal and offered: {a.actor.name} {a}" + (r != null ? $"  ({r})" : ""));
        }

        static void Do(TurnStateMachine m, GameAction a)
        {
            var r = m.Attempt(a);
            if (r != null) Fail($"setup step refused: {r}");
        }

        static (Role, int, int)[] Std(params (Role, int, int)[] extra)
        {
            var list = new List<(Role, int, int)> { (Role.Fighter, 4, 4), (Role.Villain, 4, 12), (Role.Monk, 2, 2), (Role.Wizard, 6, 2), (Role.Cleric, 8, 2) };
            foreach (var e in extra)
            {
                list.RemoveAll(x => x.Item1 == e.Item1 && e.Item1 != Role.Minion);
                list.Add(e);
            }
            return list.ToArray();
        }

        static TurnStateMachine Board(Role active, int seed = 1, (Role, int, int)[] figures = null, params Vector2Int[] pieces) =>
            Setup(null, seed, active, figures ?? Std(), pieces);

        // ---------------- the checks, one block per rule ----------------

        static IEnumerable<KeyValuePair<string, Action>> Tests()
        {
            KeyValuePair<string, Action> T(string id, Action a) => new KeyValuePair<string, Action>(id, a);

            yield return T("R-01", () =>
            {
                That(Rulings.PlayerCount(6)?.ruleId == "R-01" && Rulings.PlayerCount(1)?.ruleId == "R-01", "6 players and 1 player refused (R-01)");
                That(string.Join(",", Rulings.HeroSplit(2)) == "4" && string.Join(",", Rulings.HeroSplit(3)) == "2,2" &&
                     string.Join(",", Rulings.HeroSplit(4)) == "2,1,1" && string.Join(",", Rulings.HeroSplit(5)) == "1,1,1,1",
                     "Hero split 2p: 4 | 3p: 2,2 | 4p: 2,1,1 | 5p: 1,1,1,1");
                bool threw = false;
                try { TurnStateMachine.NewGame(null, new DiceService(1), null, 6); } catch (ArgumentException) { threw = true; }
                That(threw, "NewGame refuses a 6-player game");
                var g = TurnStateMachine.NewGame(null, new DiceService(1), null, 3);
                That(g.seats.Count == 3 && g.seats[0][0].IsVillain && g.seats[1].Count == 2 && g.seats[2].Count == 2, "3-player game: Villain seat + two seats of 2 Heroes");
            });

            yield return T("R-02", () =>
            {
                var g = TurnStateMachine.NewGame(null, new DiceService(2), null);
                That(g.characters.All(c => RuleChecks.CheckTracker(c) == null),
                     "every tracker starts at the printed HP/AP: " + string.Join(", ", g.characters.Select(c => $"{c.name} {c.hp}/{c.points}")));
                var f = g.characters.First(c => c.role == Role.Fighter);
                f.hp = 20;
                That(RuleChecks.CheckTracker(f)?.ruleId == "R-02", "a Fighter tracker at 20 HP is refused: " + RuleChecks.CheckTracker(f));
            });

            yield return T("R-03", () =>
            {
                var g = TurnStateMachine.NewGame(null, new DiceService(3), null);
                That(g.characters.All(c => RuleChecks.CheckOpeningHand(c) == null),
                     "opening hands: " + string.Join(", ", g.characters.Select(c => $"{c.name} {c.hand.Count}")));
                var v = g.Villain;
                That(v.hand.Any(h => h.name == CardCatalog.SummonName), "the Villain holds Summon (Must Have)");
                var monk = g.characters.First(c => c.role == Role.Monk);
                monk.hand.Add(monk.deck[0]);
                That(RuleChecks.CheckOpeningHand(monk)?.ruleId == "R-03", "a Hero keeping 3 is refused: " + RuleChecks.CheckOpeningHand(monk));
                v.hand.RemoveAll(h => h.name == CardCatalog.SummonName);
                That(RuleChecks.CheckOpeningHand(v)?.ruleId == "R-03", "a Villain hand without Summon is refused");
            });

            yield return T("R-04", () =>
            {
                var s = new GameState(null, new DiceService(4)) { piecesRolled = 2 };
                That(RuleChecks.CheckPiece(s, new Vector2Int(3, 1))?.ruleId == "R-04", "a piece in the Hero start zone is refused: " + RuleChecks.CheckPiece(s, new Vector2Int(3, 1)));
                That(RuleChecks.CheckPiece(s, new Vector2Int(3, 13))?.ruleId == "R-04", "a piece in the Villain start zone is refused");
                That(RuleChecks.CheckPiece(s, new Vector2Int(3, 7)) == null, "a piece on [3,7] is legal");
                s.blocked[3, 7] = true; s.piecesPlaced = 1;
                That(RuleChecks.CheckPiece(s, new Vector2Int(3, 7))?.ruleId == "R-04", "a piece on an occupied square is refused");
                s.piecesPlaced = 2;
                That(RuleChecks.CheckPiece(s, new Vector2Int(5, 7))?.ruleId == "R-04", "a 3rd piece after a d6 of 2 is refused: " + RuleChecks.CheckPiece(s, new Vector2Int(5, 7)));
                var g = TurnStateMachine.NewGame(null, new DiceService(4), null);
                That(g.piecesPlaced == g.piecesRolled, $"NewGame placed exactly the {g.piecesRolled} pieces the d6 showed");
            });

            yield return T("R-05", () =>
            {
                var s = new GameState(null, new DiceService(5)) { piecesRolled = 6 };
                for (int x = 0; x < GameState.Columns - 1; x++) s.blocked[x, 7] = true;   // a wall with one gap at [9,7]
                That(s.StartZonesConnected(), "a wall with a gap still leaves a path");
                That(RuleChecks.CheckPiece(s, new Vector2Int(9, 7))?.ruleId == "R-05", "plugging the last gap is refused: " + RuleChecks.CheckPiece(s, new Vector2Int(9, 7)));
                That(!s.blocked[9, 7], "the refused piece was not left on the board");
                That(RuleChecks.CheckPiece(s, new Vector2Int(4, 9)) == null, "a piece elsewhere is legal");
            });

            yield return T("R-06", () =>
            {
                var s = new GameState(null, new DiceService(6));
                var f = CardCatalog.Create(Role.Fighter);
                var v = CardCatalog.Create(Role.Villain);
                That(RuleChecks.CheckFigure(s, f, new Vector2Int(4, 13))?.ruleId == "R-06", "a Hero in the Villain start zone is refused: " + RuleChecks.CheckFigure(s, f, new Vector2Int(4, 13)));
                That(RuleChecks.CheckFigure(s, v, new Vector2Int(4, 5))?.ruleId == "R-06", "the Villain outside its start zone is refused");
                That(RuleChecks.CheckFigure(s, f, new Vector2Int(4, 1)) == null && RuleChecks.CheckFigure(s, v, new Vector2Int(4, 14)) == null, "own start zones are legal");
                var g = TurnStateMachine.NewGame(null, new DiceService(6), null);
                That(g.MinionsOnBoard.Count == 0 && g.characters.All(c => GameState.InStartZone(c.faction, c.pos)), "NewGame: every figure in its own zone, no minions on the board");
            });

            yield return T("R-07", () =>
            {
                var m = Board(Role.Fighter, 1, Std((Role.Villain, 4, 5)));
                var v = Get(m.State, Role.Villain);
                var f = Get(m.State, Role.Fighter);
                v.hp = 1;
                Do(m, Play(f, "Great Sword Attack", v));
                That(m.State.gameOver && m.State.winner == Faction.Heroes, "the Villain at 0 HP ends the game in the middle of the Fighter's turn");
                Refused(m, Move(f, 4, 3), "R-07");
                Refused(m, End(f), "R-07");
                That(LegalMoves.For(m.State, f).Count == 0, "LegalMoves is empty once the game is over");
            });

            yield return T("R-08", () =>
            {
                var m = Board(Role.Fighter);
                var v = Get(m.State, Role.Villain);
                Refused(m, Play(v, "Eldritch Blast", Get(m.State, Role.Fighter)), "R-08");
                Refused(m, End(v), "R-08");
                That(LegalMoves.For(m.State, v).Count == 0, "LegalMoves lists nothing for a character whose turn it is not");
            });

            yield return T("R-09", () =>
            {
                var m = Board(Role.Fighter);
                var f = Get(m.State, Role.Fighter);
                f.hp = 0;
                Refused(m, Move(f, 4, 5), "R-09");
                Refused(m, Play(f, "Second Wind"), "R-09");
                Allowed(m, End(f));
            });

            yield return T("R-10", () =>
            {
                var m = Board(Role.Fighter);
                var f = Get(m.State, Role.Fighter);
                f.stunned = true;
                Refused(m, Move(f, 4, 5), "R-10");
                var m2 = Board(Role.Fighter);
                var v = Get(m2.State, Role.Villain);
                v.stunned = true;
                Do(m2, End(Get(m2.State, Role.Fighter)));
                That(m2.State.Active.role == Role.Monk && !v.stunned, $"a stunned Villain loses its turn: after the Fighter, play passes straight to the {m2.State.Active.name}");
            });

            yield return T("R-11", () =>
            {
                var m = Board(Role.Villain, 1, new[] { (Role.Villain, 0, 14), (Role.Fighter, 1, 14), (Role.Monk, 0, 13), (Role.Wizard, 1, 13), (Role.Cleric, 5, 5) });
                var v = Get(m.State, Role.Villain);
                v.points = 0;
                var legal = LegalMoves.For(m.State, v);
                That(legal.Any(a => a.IsEndTurn) && !legal.Any(a => a.verb == PlayerAction.Move), "boxed in with 0 AP: no move, End turn still listed");
                That(m.Attempt(End(v)) == null, "End turn is accepted");
            });

            yield return T("R-12", () =>
            {
                var m = Board(Role.Fighter);
                var f = Get(m.State, Role.Fighter);
                Allowed(m, Move(f, 4, 6));
                Do(m, Move(f, 4, 6));
                Refused(m, Move(f, 4, 7), "R-12");
                That(!LegalMoves.For(m.State, f).Any(a => a.verb == PlayerAction.Move), "no Move left in the legal list after moving");
            });

            yield return T("R-13", () =>
            {
                var m = Board(Role.Fighter);
                var f = Get(m.State, Role.Fighter);
                Allowed(m, Move(f, 4, 9));
                Refused(m, Move(f, 4, 10), "R-13");
                Refused(m, Move(f, 7, 7), "R-13");   // 3 across and 3 up: 3 diagonal steps, but 6 squares up/down/left/right
                Allowed(m, Move(f, 5, 5));            // diagonal neighbour reached in 2 orthogonal steps
            });

            yield return T("R-14", () =>
            {
                var m = Board(Role.Fighter, 1, Std((Role.Minion, 4, 5)), new Vector2Int(3, 4), new Vector2Int(5, 4), new Vector2Int(4, 3));
                var f = Get(m.State, Role.Fighter);
                Refused(m, Move(f, 5, 4), "R-14");   // piece
                Refused(m, Move(f, 4, 5), "R-14");   // figure
                Refused(m, Move(f, 4, 6), "R-14");   // only way out is through the minion
                var m2 = Board(Role.Fighter, 1, Std((Role.Monk, 4, 5)));
                Get(m2.State, Role.Monk).hp = 0;
                Refused(m2, Move(Get(m2.State, Role.Fighter), 4, 5), "R-14");   // a downed figure still occupies its square
            });

            yield return T("R-15", () =>
            {
                var m = Board(Role.Fighter, 1, Std((Role.Villain, 4, 5)));
                var f = Get(m.State, Role.Fighter);
                f.effects.Add(new Effect { name = "Frozen", counter = 2, frozen = true });
                Refused(m, Move(f, 3, 4), "R-15");
                Refused(m, Play(f, "Tactical Shift", square: new Vector2Int(4, 7)), "R-15");
                Allowed(m, Play(f, "Great Sword Attack", Get(m.State, Role.Villain)));   // Frozen stops moving, not attacking
                var m2 = Board(Role.Monk);
                Get(m2.State, Role.Wizard).effects.Add(new Effect { name = "Frozen", counter = 2, frozen = true });
                Refused(m2, Play(Get(m2.State, Role.Monk), "Swap", Get(m2.State, Role.Wizard)), "R-15");
            });

            yield return T("R-16", () =>
            {
                var m = Board(Role.Fighter, 1, Std((Role.Villain, 4, 5)));
                var f = Get(m.State, Role.Fighter);
                var v = Get(m.State, Role.Villain);
                Do(m, Play(f, "Great Sword Attack", v));
                Refused(m, Play(f, "Bow Shot", v), "R-16");
                var m2 = Board(Role.Cleric, 2, Std((Role.Villain, 8, 3)));
                var c = Get(m2.State, Role.Cleric);
                Do(m2, Play(c, "Haste", c));
                Allowed(m2, Play(c, "Staff Strike", Get(m2.State, Role.Villain)));   // Haste on yourself: 1 extra action this turn
            });

            yield return T("R-17", () =>
            {
                var m = Board(Role.Fighter, 1, Std((Role.Villain, 4, 5)));
                var f = Get(m.State, Role.Fighter);
                f.points = 2;
                Refused(m, Play(f, "Secret Sword Technique", Get(m.State, Role.Villain)), "R-17");
                Allowed(m, Play(f, "Great Sword Attack", Get(m.State, Role.Villain)));
            });

            yield return T("R-18", () =>
            {
                var m = Board(Role.Fighter, 1, Std((Role.Villain, 4, 5)));
                var f = Get(m.State, Role.Fighter);
                var monkCard = CardOf(Get(m.State, Role.Monk), "Unarmed Strike");
                Refused(m, new GameAction { verb = PlayerAction.Strike, actor = f, card = monkCard, target = Get(m.State, Role.Villain) }, "R-18");
                f.hand.RemoveAll(h => h.name == "Rage");
                Refused(m, new GameAction { verb = PlayerAction.Support, actor = f, card = CardCatalog.DeckFor(Role.Fighter).First(h => h.name == "Rage") }, "R-18");
            });

            yield return T("R-19", () =>
            {
                var m = Board(Role.Wizard, 1, Std((Role.Wizard, 2, 3), (Role.Villain, 2, 11)));
                var w = Get(m.State, Role.Wizard);
                Refused(m, Play(w, "Spitfire Cantrip", Get(m.State, Role.Villain)), "R-19");   // 8 away, range 7
                Allowed(m, Play(w, "Spitfire Cantrip", Get(m.State, Role.Monk)));
                var wall = Enumerable.Range(0, 9).Select(x => new Vector2Int(x, 8)).ToArray();
                var m2 = Board(Role.Wizard, 1, Std((Role.Wizard, 2, 5), (Role.Villain, 2, 11)), wall);
                Refused(m2, Play(Get(m2.State, Role.Wizard), "Spitfire Cantrip", Get(m2.State, Role.Villain)), "R-19");  // 6 straight, 20 around
                Do(m2, End(Get(m2.State, Role.Wizard)));
                while (m2.State.Active.role != Role.Villain) Do(m2, End(m2.State.Active));
                Allowed(m2, Play(Get(m2.State, Role.Villain), "Eldritch Blast", Get(m2.State, Role.Wizard)));             // ignores pieces
            });

            yield return T("R-20", () =>
            {
                var m = Board(Role.Fighter, 1, Std((Role.Villain, 5, 5)));
                var f = Get(m.State, Role.Fighter);
                Allowed(m, Play(f, "Great Sword Attack", Get(m.State, Role.Villain)));          // diagonal counts as adjacent
                var m2 = Board(Role.Fighter, 1, Std((Role.Villain, 4, 6)));
                Refused(m2, Play(Get(m2.State, Role.Fighter), "Great Sword Attack", Get(m2.State, Role.Villain)), "R-20");
            });

            yield return T("R-21", () =>
            {
                var m = Board(Role.Fighter, 1, Std((Role.Villain, 4, 8), (Role.Minion, 4, 6), (Role.Monk, 6, 6)));
                var f = Get(m.State, Role.Fighter);
                Refused(m, Play(f, "Bow Shot", Get(m.State, Role.Villain)), "R-21");   // the minion is in front
                Allowed(m, Play(f, "Bow Shot", Minion(m.State)));
                Refused(m, Play(f, "Bow Shot", Get(m.State, Role.Monk)), "R-21");     // diagonal
                var m2 = Board(Role.Fighter, 1, Std((Role.Villain, 4, 7)), new Vector2Int(4, 6));
                Refused(m2, Play(Get(m2.State, Role.Fighter), "Bow Shot", Get(m2.State, Role.Villain)), "R-21");   // piece in the way
            });

            yield return T("R-22", () =>
            {
                var m = Board(Role.Cleric, 1, Std((Role.Villain, 8, 5)));
                var c = Get(m.State, Role.Cleric);
                Refused(m, Play(c, "Heal", Get(m.State, Role.Villain)), "R-22");
                Refused(m, Play(c, "Restore", c), "R-22");                       // the Fighter, Monk or Wizard
                Allowed(m, Play(c, "Restore", Get(m.State, Role.Wizard)));
                Refused(m, Play(c, "Judgement", Get(m.State, Role.Fighter)), "R-22");
                var m2 = Board(Role.Wizard);
                var w = Get(m2.State, Role.Wizard);
                Refused(m2, Play(w, "Surge", w), "R-22");                         // "One ally": not yourself
                Allowed(m2, Play(w, "Surge", Get(m2.State, Role.Monk)));
            });

            yield return T("R-23", () =>
            {
                var m = Board(Role.Wizard, 1, null, new Vector2Int(6, 5));
                var w = Get(m.State, Role.Wizard);
                Refused(m, Play(w, "Misty Step", square: new Vector2Int(8, 2)), "R-23");   // the Cleric is there
                Refused(m, Play(w, "Misty Step", square: new Vector2Int(6, 5)), "R-23");   // piece
                Allowed(m, Play(w, "Misty Step", square: new Vector2Int(6, 6)));
            });

            yield return T("R-24", () =>
            {
                var m = Board(Role.Monk);
                var monk = Get(m.State, Role.Monk);
                Refused(m, Play(monk, "Meditation"), "R-24");
                monk.hp -= 5;
                Allowed(m, Play(monk, "Meditation"));
            });

            yield return T("R-25", () =>
            {
                var m = Board(Role.Villain);
                var v = Get(m.State, Role.Villain);
                Refused(m, Play(v, "Short Rest"), "R-25");
                v.points = 3;
                Allowed(m, Play(v, "Short Rest"));
            });

            yield return T("R-26", () =>
            {
                var m = Board(Role.Fighter);
                var f = Get(m.State, Role.Fighter);
                f.effects.Add(new Effect { name = "Rage", counter = 2, damage = 5, move = 1 });
                Refused(m, Play(f, "Rage"), "R-26");
                var m2 = Board(Role.Monk);
                var monk = Get(m2.State, Role.Monk);
                monk.effects.Add(new Effect { name = "Defensive Stance", counter = 1, defense = 3, tick = EffectTick.StartOfTurn });
                Allowed(m2, Play(monk, "Defensive Stance"));   // every other buff may be played again; it resets (R-39)
            });

            yield return T("R-27", () =>
            {
                var m = Board(Role.Villain, 1, Std((Role.Minion, 1, 10), (Role.Minion, 2, 10), (Role.Minion, 3, 10)));
                var v = Get(m.State, Role.Villain);
                Allowed(m, LegalMoves.For(m.State, v).First(a => a.verb == PlayerAction.Summon));
                Get(m.State, Role.Cleric).hp = 0;   // 3 Heroes standing, 3 minions on the board
                var summon = Play(v, CardCatalog.SummonName, squares: new List<Vector2Int> { new Vector2Int(5, 11) });
                Refused(m, summon, "R-27");
                var m2 = Board(Role.Villain, 9, Std((Role.Minion, 1, 10), (Role.Minion, 2, 10)));
                var v2 = Get(m2.State, Role.Villain);
                Do(m2, LegalMoves.For(m2.State, v2).First(a => a.verb == PlayerAction.Summon));
                That(m2.State.MinionsOnBoard.Count <= m2.State.HeroesNotDowned, $"after Summon: {m2.State.MinionsOnBoard.Count} minions, {m2.State.HeroesNotDowned} Heroes standing (never more)");
            });

            yield return T("R-28", () =>
            {
                var m = Board(Role.Villain, 1, Std((Role.Minion, 1, 10)));
                var v = Get(m.State, Role.Villain);
                var f = Get(m.State, Role.Fighter);
                Refused(m, Play(v, "Steal", Minion(m.State)), "R-28");
                f.hand.Clear();
                Refused(m, Play(v, "Steal", f), "R-28");
                var monk = Get(m.State, Role.Monk);
                monk.hand = monk.hand.Take(3).ToList();   // under the hand limit, so the end-of-round return doesn't touch it
                Do(m, Play(v, "Steal", monk));
                var st = v.stolen[0];
                That(!monk.hand.Contains(st.card), $"the Monk no longer holds {st.card.name}");
                v.actionsLeft = 1;   // pretend Haste: show the stolen card is not playable the turn it is stolen
                var tryNow = new GameAction { verb = st.card.verb, actor = v, card = st.card, target = monk, square = new Vector2Int(4, 13) };
                That(RuleChecks.Check(m.State, tryNow)?.ruleId == "R-28", "the stolen card is refused on the turn it was stolen: " + RuleChecks.Check(m.State, tryNow));
                for (int turn = 1; turn <= 3; turn++)
                {
                    Do(m, End(v));
                    while (m.State.Active != v) Do(m, End(m.State.Active));
                    That((turn <= 2) == v.stolen.Contains(st), $"Villain turn +{turn}: stolen card {(v.stolen.Contains(st) ? "still held, usable" : "returned to the Monk")}");
                }
                That(monk.hand.Contains(st.card), "the Monk has it back after the Villain's 2 turns");
            });

            yield return T("R-29", () =>
            {
                var m = Board(Role.Cleric, 1, Std((Role.Cleric, 6, 6), (Role.Fighter, 4, 6), (Role.Villain, 7, 7)));
                var c = Get(m.State, Role.Cleric);
                var f = Get(m.State, Role.Fighter);
                Refused(m, Help(c, f), "R-29");                                  // not downed
                f.hp = 0;
                Refused(m, Help(c, f), "R-29");                                  // not adjacent
                Refused(m, Help(c, Get(m.State, Role.Villain)), "R-29");         // the Villain cannot be helped
                Do(m, Move(c, 5, 6));
                c.points = 0;
                Allowed(m, Help(c, f));                                          // 0 action points needed
            });

            yield return T("R-30", () =>
            {
                var m = Board(Role.Villain, 1, Std((Role.Minion, 4, 5)));
                var v = Get(m.State, Role.Villain);
                var mn = Minion(m.State);
                Refused(m, Bite(mn, Get(m.State, Role.Fighter)), "R-30");         // still the Villain's own turn
                Do(m, End(v));
                That(m.State.Active == mn, "after the Villain says done, the minion acts");
                Refused(m, Move(mn, 9, 6), "R-13");                               // 6 squares, Movement 5
                var blast = CardOf(v, "Eldritch Blast");
                Refused(m, new GameAction { verb = blast.verb, actor = mn, card = blast, target = Get(m.State, Role.Fighter) }, "R-30");
                Do(m, Bite(mn, Get(m.State, Role.Fighter)));
                Refused(m, Move(mn, 4, 7), "R-30");                               // no moving after the Bite
                Refused(m, Bite(mn, Get(m.State, Role.Fighter)), "R-30");         // once
                That(v.points == v.maxPoints, "the minion used none of the Villain's action points");
            });

            yield return T("R-31", () =>
            {
                var m = Board(Role.Fighter, 1, Std((Role.Villain, 4, 5)));
                Refused(m, Bite(Get(m.State, Role.Fighter), Get(m.State, Role.Villain)), "R-31");
            });

            // ---------------- Resolution ----------------

            yield return T("R-32", () =>
            {
                That(!Rulings.IsFullHit(11, 13, 13), "total 13 vs Defense 13: half hit (equal is not higher)");
                That(Rulings.IsFullHit(12, 14, 13), "total 14 vs Defense 13: full hit");
                That(Rulings.IsFullHit(20, 22, 30), "natural 20: full hit even below Defense");
                That(!Rulings.IsFullHit(1, 30, 10), "natural 1: half hit even above Defense");
                That(Rulings.HalfDamage(7) == 3 && Rulings.HalfDamage(1) == 0, "half of 7 = 3; half of 1 = 0 (\"unless half of the roll rounds down to 0\")");
            });

            yield return T("R-33", () =>
            {
                var m = Board(Role.Monk, 1, Std((Role.Monk, 4, 7), (Role.Villain, 4, 8), (Role.Minion, 5, 8), (Role.Minion, 3, 6)));
                int before = m.State.dice.RollCount;
                Do(m, Play(Get(m.State, Role.Monk), "Roundhouse Kick"));
                That(m.State.dice.RollCount - before == 3, $"Roundhouse Kick on 3 characters threw {m.State.dice.RollCount - before} dice: one d20 and one 2d12, not one per target");
            });

            yield return T("R-34", () =>
            {
                int fullArc = 0, halfNoArc = 0, bad = 0;
                for (int seed = 1; seed <= 40; seed++)
                {
                    var lines = new List<string>();
                    var m = Setup(lines.Add, seed, Role.Wizard, Std((Role.Wizard, 4, 4), (Role.Villain, 4, 9), (Role.Minion, 5, 9)));
                    var mn = Minion(m.State);
                    m.Attempt(Play(Get(m.State, Role.Wizard), "Lightning Strike", Get(m.State, Role.Villain)));
                    bool full = lines.Any(l => l.Contains("FULL hit"));
                    bool arced = mn.hp < mn.maxHp;
                    if (full && arced) fullArc++; else if (!full && !arced) halfNoArc++; else bad++;
                }
                That(bad == 0 && fullArc > 0 && halfNoArc > 0, $"Lightning Strike over 40 seeds: {fullArc} full hits all arced, {halfNoArc} half hits never arced, {bad} wrong");
            });

            yield return T("R-35", () =>
            {
                bool checkedOne = false;
                for (int seed = 1; seed <= 40 && !checkedOne; seed++)
                {
                    var lines = new List<string>();
                    var m = Setup(lines.Add, seed, Role.Villain, Std((Role.Villain, 4, 12), (Role.Fighter, 4, 9)), new Vector2Int(4, 6));
                    m.Attempt(Play(Get(m.State, Role.Villain), "Force Blast", Get(m.State, Role.Fighter)));
                    if (!lines.Any(l => l.Contains("FULL hit"))) continue;
                    checkedOne = true;
                    var f = Get(m.State, Role.Fighter);
                    That(f.pos == new Vector2Int(4, 7), $"Force Blast (push 7) from [4,12] stops the Fighter at {GameAction.Sq(f.pos)}, in front of the piece on [4,6]");
                }
                if (!checkedOne) Fail("no full hit in 40 seeds");
            });

            yield return T("R-36", () =>
            {
                That(Rulings.ReviveSucceeds(10) && !Rulings.ReviveSucceeds(9), "d20 + Con: 10 stands up, 9 stays down");
                var m = Board(Role.Fighter);
                var f = Get(m.State, Role.Fighter);
                f.hp = 0;
                That(ActionResolver.Damage(m.State, f, 8, _ => { }) == 0 && f.hp == 0, "damage to a downed character has no effect");
                int up = 0, down = 0;
                for (int seed = 1; seed <= 30; seed++)
                {
                    var lines = new List<string>();
                    var mm = Setup(lines.Add, seed, Role.Villain, Std());
                    var ff = Get(mm.State, Role.Fighter);
                    ff.hp = 0;
                    while (!lines.Any(l => l.Contains("rolls to stand"))) mm.Attempt(End(mm.State.Active));
                    if (ff.hp == 1 && mm.State.Active == ff) up++;
                    else if (ff.hp == 0 && mm.State.Active != ff) down++;
                    if (up > 0 && down > 0) break;
                }
                That(up > 0 && down > 0, $"start of a downed Fighter's turn: stood up with 1 HP in {up} run(s), stayed down and lost the turn in {down}");
            });

            yield return T("R-37", () =>
            {
                That(Rulings.HelpReviveHp(30) == 15 && Rulings.HelpReviveHp(18) == 9 && Rulings.HelpReviveHp(24) == 12,
                     "helped up: Fighter 15, Wizard 9, Monk/Cleric 12 (half of max, rounded down)");
            });

            yield return T("R-38", () =>
            {
                That(Rulings.HealTo(28, 30, 6, false) == 30, "28/30 healed 6 -> 30, not 34");
                That(Rulings.HealTo(0, 30, 6, true) == 0, "a downed Hero healed 6 stays at 0");
                var m = Board(Role.Cleric);
                var monk = Get(m.State, Role.Monk);
                monk.hp = 0;
                Get(m.State, Role.Wizard).hp = 5;
                Do(m, Play(Get(m.State, Role.Cleric), "Mass Heal"));
                That(monk.hp == 0 && Get(m.State, Role.Wizard).hp > 5, "Mass Heal skips the downed Monk and heals the Wizard");
            });

            yield return T("R-39", () =>
            {
                var m = Board(Role.Monk);
                var monk = Get(m.State, Role.Monk);
                monk.effects.Add(new Effect { name = "Defensive Stance", counter = 1, defense = 3, tick = EffectTick.StartOfTurn });
                Do(m, Play(monk, "Defensive Stance"));
                That(monk.effects.Count(e => e.name == "Defensive Stance") == 1 && monk.GetEffect("Defensive Stance").counter == 3 && monk.Defense == 15,
                     $"played again: one copy, reset to 3, Defense {monk.Defense} (12 + 3, not + 6)");
            });

            yield return T("R-40", () =>
            {
                var m = Board(Role.Fighter);
                var s = m.State;
                var f = Get(s, Role.Fighter);
                var v = Get(s, Role.Villain);
                var monk = Get(s, Role.Monk);
                f.points = 1;
                f.deck = f.hand.Skip(3).ToList(); f.hand = f.hand.Take(3).ToList();
                v.points = v.maxPoints;
                v.deck.Clear();
                v.hand = v.hand.Take(4).ToList();
                int vHand = v.hand.Count;
                monk.deck = new List<CardDef> { CardCatalog.DeckFor(Role.Monk)[0] };
                int round = s.round;
                while (s.round == round) Do(m, End(s.Active));
                That(f.points == 2 && f.hand.Count == 4, $"Fighter: AP 1 -> {f.points}, hand 3 -> {f.hand.Count}");
                That(v.points == v.maxPoints, $"Villain already at max stays at {v.points}");
                That(v.hand.Count == vHand, "Villain's empty deck: draws nothing");
                That(monk.hand.Count == 5 && monk.deck.Count == 3, $"Monk held 7 + drew 1 = 8, returned 3: hand {monk.hand.Count}");
            });

            yield return T("R-41", () =>
            {
                var m = Board(Role.Fighter, 1, Std((Role.Villain, 4, 5)));
                var f = Get(m.State, Role.Fighter);
                var card = CardOf(f, "Great Sword Attack");
                Do(m, Play(f, "Great Sword Attack", Get(m.State, Role.Villain)));
                That(f.hand.Contains(card), "Great Sword Attack is still in the Fighter's hand after it is played");
            });

            yield return T("R-42", () =>
            {
                That(Rulings.Winner(true, true) == Faction.Heroes, "Villain and last Hero downed by one effect: the Heroes win");
                That(Rulings.Winner(false, true) == Faction.Villain && Rulings.Winner(false, false) == null, "all Heroes downed: the Villain wins; otherwise nobody yet");
                var m = Board(Role.Villain, 1, Std((Role.Villain, 4, 5)));
                foreach (var h in m.State.Heroes.Where(h => h.role != Role.Fighter)) h.hp = 0;
                var f = Get(m.State, Role.Fighter);
                f.hp = 1;
                Do(m, Play(Get(m.State, Role.Villain), "Force Blast", f));
                That(m.State.gameOver && m.State.winner == Faction.Villain, "the Villain's Force Blast downs the last Hero: Villain wins at once");
            });

            yield return T("R-43", () =>
            {
                var g = TurnStateMachine.NewGame(null, new DiceService(8), null, 3);
                var order = g.turnOrder;
                int a = order.FindIndex(c => c == g.seats[1][0]);
                That(order.Count == 5 && order.IndexOf(g.seats[1][1]) == (a + 1) % 5,
                     "3 players: " + string.Join(" -> ", order.Select(c => c.name)) + " (the 2-Hero player's turns are back to back)");
            });
        }
    }
}
