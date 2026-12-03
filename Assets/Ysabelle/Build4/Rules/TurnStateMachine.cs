using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Convergence.Rules
{
    // Anything that picks from the legal list: the placeholder policy now, real UI/players later.
    public interface IDecisionMaker
    {
        GameAction Choose(GameState state, Character actor, TurnPhase phase, List<GameAction> legal);
    }

    // Walks a turn through the phases of the Build 4 phase card, now with the rulesheet's turn (section 4):
    // move and act in either order, end with "done", minions after the Villain, end-of-round upkeep.
    //
    // Two ways in, and both go through RuleChecks:
    //   Advance()          - one phase at a time; in Choice it asks the IDecisionMaker to pick from LegalMoves.
    //   Attempt(action)    - a direct request from any caller. Refused (with the rule id) unless RuleChecks passes.
    public class TurnStateMachine
    {
        public static readonly Dictionary<TurnPhase, TurnPhase[]> Transitions = new Dictionary<TurnPhase, TurnPhase[]>
        {
            { TurnPhase.StartOfTurn, new[] { TurnPhase.Choice, TurnPhase.EndOfTurn } },              // stunned / still downed: straight to 5
            { TurnPhase.Choice,      new[] { TurnPhase.Resolution, TurnPhase.EndOfTurn } },           // "done" skips to 5
            { TurnPhase.Resolution,  new[] { TurnPhase.Payment } },
            { TurnPhase.Payment,     new[] { TurnPhase.Choice, TurnPhase.Check } },                   // Check at once if the game just ended (R-07)
            { TurnPhase.EndOfTurn,   new[] { TurnPhase.Check } },
            { TurnPhase.Check,       new[] { TurnPhase.StartOfTurn } },
        };

        public GameState State { get; }
        public TurnPhase Phase { get; private set; } = TurnPhase.StartOfTurn;
        public List<GameAction> LastLegal { get; private set; } = new List<GameAction>();
        public GameAction LastChosen { get; private set; }
        public Refusal LastRefusal { get; private set; }
        public int RefusalCount { get; private set; }
        public bool GameOver => State.gameOver;

        readonly IDecisionMaker decider;
        readonly Action<string> log;
        bool losingThisTurn;

        public TurnStateMachine(GameState state, IDecisionMaker decider, Action<string> log)
        {
            State = state;
            this.decider = decider;
            this.log = log ?? (_ => { });
        }

        // ================= Setup (section 3; R-01 to R-06, R-43) =================

        public static readonly Role[] HeroRoles = { Role.Fighter, Role.Monk, Role.Wizard, Role.Cleric };

        public static GameState NewGame(DiceLabConfig lab, DiceService dice, Action<string> log, int players = -1)
        {
            log ??= (_ => { });
            if (players < 0) players = BalanceConfig.Current.maxPlayers;   // Build 8: a full table unless told otherwise
            var s = new GameState(lab, dice);

            // Choose sides (R-01). Seat 0 is the Villain; the Heroes are dealt to the other seats as the rulesheet splits them.
            var bad = Rulings.PlayerCount(players);
            if (bad != null) throw new ArgumentException(bad.ToString());
            var villain = CardCatalog.Create(Role.Villain);
            s.characters.Add(villain);
            s.seats.Add(new List<Character> { villain });
            int next = 0;
            foreach (int n in Rulings.HeroSplit(players))
            {
                var seat = new List<Character>();
                for (int i = 0; i < n; i++)
                {
                    var hero = CardCatalog.Create(HeroRoles[next++]);
                    s.characters.Add(hero);
                    seat.Add(hero);
                }
                s.seats.Add(seat);
            }
            log($"Players: {players}. " + string.Join("; ", s.seats.Select((seat, i) => $"seat {i + 1}: {string.Join(" + ", seat.Select(c => c.name))}")));

            // Set trackers (R-02) and draw opening hands (R-03)
            foreach (var c in s.characters)
            {
                c.deck = CardCatalog.DeckFor(c.role);
                if (c.IsVillain)
                {
                    var summon = c.deck.First(d => d.name == CardCatalog.SummonName);
                    c.deck.Remove(summon);
                    c.hand.Add(summon);
                    dice.Shuffle(c.deck);
                    Draw(c, Rulesheet.VillainOpeningDraw);
                }
                else
                {
                    dice.Shuffle(c.deck);
                    var seen = c.deck.Take(Rulesheet.HeroOpeningDraw).ToList();
                    c.deck.RemoveRange(0, seen.Count);
                    c.hand.AddRange(seen.Take(Rulesheet.HeroOpeningKeep));          // placeholder: keep the first 2
                    c.deck.AddRange(seen.Skip(Rulesheet.HeroOpeningKeep));
                    dice.Shuffle(c.deck);
                }
                Expect(RuleChecks.CheckTracker(c), log);
                Expect(RuleChecks.CheckOpeningHand(c), log);
            }

            // Build the board (R-04, R-05): 1 d6 pieces, the higher team d20 places first, teams alternate.
            s.piecesRolled = dice.Roll(BalanceConfig.Current.environmentPieceDie);
            int heroRoll, villainRoll;
            do { heroRoll = dice.Roll(BalanceConfig.Current.d20Sides); villainRoll = dice.Roll(BalanceConfig.Current.d20Sides); } while (heroRoll == villainRoll);
            var placing = heroRoll > villainRoll ? Faction.Heroes : Faction.Villain;
            log($"Environment: d6 = {s.piecesRolled} pieces. d20 Heroes {heroRoll}, Villain {villainRoll}: {placing} place first.");
            while (s.piecesPlaced < s.piecesRolled)
            {
                // Placeholder placement: any square on the board. The check refuses the illegal ones (start zones, path).
                var sq = new Vector2Int(dice.Range(0, GameState.Columns), dice.Range(0, GameState.Rows));
                var refusal = RuleChecks.CheckPiece(s, sq);
                if (refusal != null) { log($"    {placing} try a piece at {GameAction.Sq(sq)}: {refusal}"); continue; }
                s.blocked[sq.x, sq.y] = true;
                s.piecesPlaced++;
                log($"    {placing} place piece {s.piecesPlaced} at {GameAction.Sq(sq)}");
                placing = placing == Faction.Heroes ? Faction.Villain : Faction.Heroes;
            }

            // Place figures (R-06)
            foreach (var c in s.characters)
            {
                while (true)
                {
                    int row = c.IsHero ? dice.Range(0, GameState.StartZoneDepth) : dice.Range(GameState.Rows - GameState.StartZoneDepth, GameState.Rows);
                    var sq = new Vector2Int(dice.Range(0, GameState.Columns), row);
                    if (RuleChecks.CheckFigure(s, c, sq) != null) continue;
                    c.pos = sq;
                    break;
                }
            }

            // Turn order (R-43): every player rolls a d20, reroll ties for the highest; then clockwise.
            int first = RollForFirst(s, dice, log);
            for (int i = 0; i < s.seats.Count; i++)
                s.turnOrder.AddRange(s.seats[(first + i) % s.seats.Count]);
            log("Turn order: " + string.Join(" -> ", s.turnOrder.Select(c => c.name)) + " (minions act inside the Villain's turn)");
            foreach (var c in s.characters) log($"    {c.Status()}  hand: {string.Join(", ", c.hand.Select(h => h.name))}");
            return s;
        }

        static int RollForFirst(GameState s, DiceService dice, Action<string> log)
        {
            var contenders = Enumerable.Range(0, s.seats.Count).ToList();
            while (true)
            {
                var rolls = contenders.ToDictionary(i => i, i => dice.Roll(BalanceConfig.Current.d20Sides));
                log("Turn order roll: " + string.Join(", ", rolls.Select(kv => $"seat {kv.Key + 1} {kv.Value}")));
                int top = rolls.Values.Max();
                contenders = rolls.Where(kv => kv.Value == top).Select(kv => kv.Key).ToList();
                if (contenders.Count == 1) return contenders[0];
                log("    tie for the highest: reroll");
            }
        }

        static void Expect(Refusal r, Action<string> log)
        {
            if (r != null) throw new InvalidOperationException("Setup broke its own rule: " + r);
        }

        static void Draw(Character c, int n)
        {
            for (int i = 0; i < n && c.deck.Count > 0; i++) { c.hand.Add(c.deck[0]); c.deck.RemoveAt(0); }
        }

        // ================= Direct path =================

        // Any caller (UI, test, another script) asks for one action. Nothing happens unless RuleChecks passes;
        // otherwise the refusal (with its rule id) is returned and logged. A legal End turn runs the automatic
        // phases through to the next character's Choice.
        public Refusal Attempt(GameAction action)
        {
            if (Phase != TurnPhase.Choice && !State.gameOver) RunToChoice();

            var refusal = RuleChecks.Check(State, action);
            if (refusal != null)
            {
                LastRefusal = refusal;
                RefusalCount++;
                log($"{action?.actor?.name ?? "?"} tries {action}: {refusal}");
                return refusal;
            }

            LastChosen = action;
            if (action.IsEndTurn)
            {
                log($"{action.actor.name}: done");
                TransitionTo(TurnPhase.EndOfTurn);
                RunToChoice();
                return null;
            }

            TransitionTo(TurnPhase.Resolution);
            ActionResolver.Resolve(State, action, log);
            TransitionTo(TurnPhase.Payment);
            ActionResolver.Pay(State, action, log);
            TransitionTo(State.gameOver ? TurnPhase.Check : TurnPhase.Choice);
            return null;
        }

        // Runs the automatic phases (5, 6, 1) until someone has a choice to make or the game is over.
        public void RunToChoice()
        {
            int guard = 0;
            while (Phase != TurnPhase.Choice && !State.gameOver && guard++ < 1000) Advance();   // not balance: runaway guard
        }

        // ================= Step-by-step path (the driver) =================

        void TransitionTo(TurnPhase next)
        {
            if (!Transitions[Phase].Contains(next))
                throw new InvalidOperationException($"Illegal phase transition {Phase} -> {next}");
            Phase = next;
        }

        // Runs the current phase, then moves to the next one. Returns false once the game is over.
        public bool Advance()
        {
            if (State.gameOver) return false;
            LastChosen = null;

            switch (Phase)
            {
                case TurnPhase.StartOfTurn: StartOfTurn(); break;
                case TurnPhase.Choice:
                    LastLegal = LegalMoves.For(State, State.Active, Phase);
                    var choice = decider.Choose(State, State.Active, Phase, LastLegal) ?? GameAction.EndTurn(State.Active);
                    if (Attempt(choice) != null) Attempt(GameAction.EndTurn(State.Active));   // never happens with a legal-list decider
                    LastChosen = choice;
                    break;
                case TurnPhase.EndOfTurn: EndOfTurn(); break;
                case TurnPhase.Check: Check(); break;
                default: TransitionTo(TurnPhase.Choice); break;
            }
            return !State.gameOver;
        }

        // ---- Phase 1 ----
        void StartOfTurn()
        {
            var a = State.Active;
            losingThisTurn = false;
            a.hasMoved = false;
            a.hasBitten = false;
            a.actionsLeft = a.IsMinion ? 0 : a.ActionsPerTurn;

            foreach (var e in a.effects.Where(e => e.tick == EffectTick.StartOfTurn).ToList())
                if (--e.counter <= 0) { a.effects.Remove(e); log($"{a.name}'s {e.name} ends"); }

            if (a.IsVillain) foreach (var st in a.stolen) st.usableNow = true;

            // R-36: a downed Hero rolls to stand up
            if (a.IsDowned && a.IsHero)
            {
                int d20 = State.dice.Roll(BalanceConfig.Current.d20Sides), total = d20 + a.con;
                bool up = Rulings.ReviveSucceeds(total);
                log($"{a.name} is downed and rolls to stand: d20 {d20} + Con {a.con} = {total} -> {(up ? "stands up with 1 HP" : "turn ends")}");
                if (up) a.hp = Rulings.SelfReviveHp;
                else { losingThisTurn = true; TransitionTo(TurnPhase.EndOfTurn); return; }
            }

            if (a.stunned)
            {
                log($"{a.name} is stunned and loses this turn (R-10)");
                losingThisTurn = true;
                TransitionTo(TurnPhase.EndOfTurn);
                return;
            }

            if (a.IsFrozen) log($"{a.name} is Frozen: no moving or teleporting this turn (R-15)");
            TransitionTo(TurnPhase.Choice);
        }

        // ---- Phase 5 ----
        void EndOfTurn()
        {
            var a = State.Active;
            foreach (var e in a.effects.Where(e => e.tick == EffectTick.EndOfTurn).ToList())
                if (--e.counter <= 0) { a.effects.Remove(e); log($"{a.name}'s {e.name} ends"); }
            if (losingThisTurn && a.stunned) a.stunned = false;
            a.actionsLeft = 0;                                    // unused actions do not carry over (R-16)

            if (a.IsVillain) ReturnStolen(a);

            State.turnsTaken++;
            PassTurn(a);
            TransitionTo(TurnPhase.Check);
        }

        void ReturnStolen(Character v)
        {
            foreach (var st in v.stolen.ToList())
            {
                if (!st.usableNow) continue;                      // stolen this turn: its 2 turns start next turn
                if (--st.turnsLeft > 0) continue;
                v.stolen.Remove(st);
                st.from.hand.Add(st.card);
                log($"{st.card.name} goes back to the {st.from.name}'s hand (R-28)");
            }
        }

        // Villain -> its minions one at a time (R-30) -> next in turn order; end of round after the last (R-40).
        void PassTurn(Character finished)
        {
            var s = State;
            if (finished.IsVillain && finished == s.turnOrder[s.turnIndex] && s.activeMinion == null)
            {
                s.minionQueue.Clear();
                s.minionQueue.AddRange(s.MinionsOnBoard);
            }
            s.minionQueue.RemoveAll(m => !m.onBoard);              // bitten or blasted off the board meanwhile
            if (s.minionQueue.Count > 0)
            {
                s.activeMinion = s.minionQueue[0];
                s.minionQueue.RemoveAt(0);
                log($"Minion turn: {s.activeMinion.name} (move up to {s.activeMinion.Movement}, then Bite once)");
                return;
            }
            s.activeMinion = null;

            s.turnIndex++;
            if (s.turnIndex >= s.turnOrder.Count)
            {
                s.turnIndex = 0;
                EndOfRound();
                s.round++;
            }
            log($"Play passes to the {s.Active.name}");
        }

        // R-40
        void EndOfRound()
        {
            log($"--- End of round {State.round}: everyone regains {Rulesheet.PointsPerRound} AP and draws {Rulesheet.CardsPerRound} card; hand limit {Rulesheet.HandLimit} ---");
            foreach (var c in State.characters.Where(c => !c.IsMinion))
            {
                c.points = BalanceConfig.Current.PointsAfterRound(c.points, c.maxPoints);   // Build 8, change B8-2
                int before = c.hand.Count;
                Draw(c, Rulesheet.CardsPerRound);
                if (c.hand.Count == before) log($"    {c.name}'s deck is empty: draws nothing");
                while (c.hand.Count > Rulesheet.HandLimit)
                {
                    var back = c.hand[c.hand.Count - 1];          // placeholder choice: the card just drawn
                    c.hand.RemoveAt(c.hand.Count - 1);
                    c.deck.Add(back);                             // to the bottom of the deck
                    log($"    {c.name} holds more than {Rulesheet.HandLimit} and returns {back.name} to the bottom of its deck");
                }
            }
        }

        // ---- Phase 6 ----
        void Check()
        {
            ActionResolver.CheckWin(State, log);
            if (State.gameOver) return;
            TransitionTo(TurnPhase.StartOfTurn);
        }
    }
}
