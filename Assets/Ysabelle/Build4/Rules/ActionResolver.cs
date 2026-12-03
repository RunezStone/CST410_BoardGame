using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Convergence.Rules
{
    // Phase 3 (Resolution) and Phase 4 (Payment). Build 7: everything here follows the rewritten rulesheet,
    // section 5, and uses the shared Rulings functions for the resolution rules (R-32 to R-42) so the
    // GamePlay scene computes them the same way. Only actions RuleChecks has passed ever get here.
    // Every roll goes through state.dice (the one seeded DiceService).
    public static class ActionResolver
    {
        // ================= Phase 3: Resolution =================

        public static void Resolve(GameState s, GameAction act, Action<string> log)
        {
            var a = act.actor;
            switch (act.verb)
            {
                case PlayerAction.Move:
                    log($"{a.name} moves {GameAction.Sq(a.pos)} -> {GameAction.Sq(act.square.Value)}");
                    a.pos = act.square.Value;
                    a.hasMoved = true;
                    break;

                case PlayerAction.Bite: Bite(s, act, log); break;
                case PlayerAction.Help: Help(s, act, log); break;
                case PlayerAction.Strike:
                    if (act.card.absorb) Absorb(s, act, log); else Strike(s, act, log);
                    break;

                case PlayerAction.Reposition:
                    if (act.card.swap)
                    {
                        (a.pos, act.target.pos) = (act.target.pos, a.pos);
                        log($"{a.name} swaps places with {act.target.name} (neither uses its move)");
                    }
                    else
                    {
                        log($"{a.name} {act.card.name}: teleports {GameAction.Sq(a.pos)} -> {GameAction.Sq(act.square.Value)} (move kept)");
                        a.pos = act.square.Value;
                    }
                    break;

                case PlayerAction.Support: Support(s, act, log); break;
                case PlayerAction.Disable: Disable(s, act, log); break;

                case PlayerAction.Rest:
                    int before = a.points;
                    a.points = Mathf.Min(a.maxPoints, a.points + act.card.restorePoints);
                    log($"{a.name} {act.card.name}: +{a.points - before} AP ({a.points}/{a.maxPoints})");
                    break;

                case PlayerAction.Summon: Summon(s, act, log); break;
                case PlayerAction.Steal: Steal(s, act, log); break;
            }
            CheckWin(s, log);
        }

        // ---------------- Attacks (R-32, R-33, R-34) ----------------

        static List<Character> StrikeTargets(GameState s, GameAction act)
        {
            var a = act.actor;
            switch (act.card.targeting)
            {
                case Targeting.AllAdjacent:
                    return s.characters.Where(c => c != a && c.onBoard && GameState.Adjacent(a.pos, c.pos)).ToList();
                case Targeting.LinePierce:
                    return s.LineSquares(a.pos, act.direction, act.card.range).Select(s.CharacterAt).Where(c => c != null).ToList();
                default:
                    return new List<Character> { act.target };
            }
        }

        // One d20 for every target, one damage roll for everyone hit; half hits take half, rounded down.
        static void Strike(GameState s, GameAction act, Action<string> log)
        {
            var a = act.actor;
            var card = act.card;
            var targets = StrikeTargets(s, act);
            if (targets.Count == 0) { log($"{a.name} {card.name}: nobody there"); return; }

            int d20 = s.dice.Roll(BalanceConfig.Current.d20Sides);
            int total = d20 + a.attackBonus;
            var full = new List<Character>();
            foreach (var t in targets)
            {
                bool isFull = Rulings.IsFullHit(d20, total, t.Defense);
                log($"{a.name} {card.name} vs {t.name}: d20 {d20} + {a.attackBonus} = {total} vs Defense {t.Defense} -> {(isFull ? "FULL hit" : "HALF hit")}");
                if (isFull) full.Add(t);
            }

            var faces = new List<int>();
            int dmg = s.dice.Roll(card.damage, faces) + a.DamageBonus;
            log($"    damage {card.damage} [{string.Join("+", faces)}]{(a.DamageBonus > 0 ? $" + {a.DamageBonus} bonus" : "")} = {dmg}");
            foreach (var t in targets)
                Damage(s, t, full.Contains(t) ? dmg : Rulings.HalfDamage(dmg), log);

            // R-34: extras on full hits only
            if (card.arcsToAdjacent && full.Contains(targets[0]))
            {
                var main = targets[0];
                int arc = Rulings.ArcDamage(dmg, card.arcPercent);
                foreach (var c in s.characters.ToList())
                {
                    if (c == a || c == main || !c.onBoard || !GameState.Adjacent(main.pos, c.pos)) continue;
                    log($"    the lightning arcs to {c.name} for {card.arcPercent}%, rounded up: {arc}");
                    Damage(s, c, arc, log);
                }
            }

            if (card.push > 0)
            {
                // R-35: farthest first
                foreach (var t in full.OrderByDescending(t => GameState.Orthogonal(a.pos, t.pos)))
                {
                    if (!t.onBoard || t.IsDowned) continue;
                    if (card.pushOnAthleticsSave)
                    {
                        int save = s.dice.Roll(BalanceConfig.Current.d20Sides), stotal = save + t.athletics;
                        bool pushed = stotal <= card.saveDC;
                        log($"    {t.name} Athletics: d20 {save} + {t.athletics} = {stotal} -> {(pushed ? $"{card.saveDC} or lower, pushed" : "holds its ground")}");
                        if (!pushed) continue;
                    }
                    var dir = act.direction != Vector2Int.zero ? act.direction : Dir(a.pos, t.pos);
                    Push(s, t, dir, card.push, log);
                }
            }
        }

        // Absorb: each character on the 8 squares loses 1d6, rolled separately. Enemies need a full or half hit
        // (a half hit loses half); minions do not. The Villain heals the total lost.
        static void Absorb(GameState s, GameAction act, Action<string> log)
        {
            var a = act.actor;
            var targets = StrikeTargets(s, act);
            int d20 = s.dice.Roll(BalanceConfig.Current.d20Sides), total = d20 + a.attackBonus, drained = 0;
            foreach (var t in targets)
            {
                int roll = s.dice.Roll(act.card.damage);
                int loss = roll;
                if (!a.IsAllyOf(t))
                {
                    bool isFull = Rulings.IsFullHit(d20, total, t.Defense);
                    if (!isFull) loss = Rulings.HalfDamage(roll);
                    log($"{a.name} Absorb vs {t.name}: d20 {d20} + {a.attackBonus} = {total} vs Defense {t.Defense} -> {(isFull ? "FULL" : "HALF")}, 1d6 = {roll}");
                }
                else log($"{a.name} Absorb drains {t.name} (minion, no roll): 1d6 = {roll}");
                drained += Damage(s, t, loss, log);
            }
            int before = a.hp;
            a.hp = Rulings.HealTo(a.hp, a.maxHp, drained, a.IsDowned);
            log($"    {a.name} heals the {drained} lost: +{a.hp - before} ({a.hp}/{a.maxHp})");
        }

        static void Bite(GameState s, GameAction act, Action<string> log)
        {
            var m = act.actor;
            var t = act.target;
            m.hasBitten = true;
            int d20 = s.dice.Roll(BalanceConfig.Current.d20Sides), total = d20 + m.attackBonus;
            bool isFull = Rulings.IsFullHit(d20, total, t.Defense);
            int dmg = s.dice.Roll(Rulesheet.BiteDamage);
            log($"{m.name} bites {t.name}: d20 {d20} + {m.attackBonus} = {total} vs Defense {t.Defense} -> {(isFull ? "FULL" : "HALF")}, 2d4 = {dmg}");
            Damage(s, t, isFull ? dmg : Rulings.HalfDamage(dmg), log);
        }

        // Returns the HP actually lost.
        public static int Damage(GameState s, Character t, int dmg, Action<string> log)
        {
            if (t.IsDowned) { log($"    {t.name} is downed; further damage has no effect"); return 0; }   // R-36
            int before = t.hp;
            t.hp = Mathf.Max(0, t.hp - dmg);
            log($"    {t.name} takes {dmg} ({t.hp}/{t.maxHp} HP)");
            if (t.IsDowned)
            {
                if (t.IsMinion)
                {
                    t.onBoard = false;
                    s.characters.Remove(t);
                    log($"    {t.name} is removed from the board (the Villain may summon it again)");
                }
                else log($"    {t.name} is DOWNED: the figure is laid on its side");
            }
            return before - t.hp;
        }

        static Vector2Int Dir(Vector2Int from, Vector2Int to) =>
            new Vector2Int(Math.Sign(to.x - from.x), Math.Sign(to.y - from.y));

        // R-35
        static void Push(GameState s, Character t, Vector2Int dir, int squares, Action<string> log)
        {
            var dest = t.pos;
            for (int i = 0; i < squares; i++)
            {
                var next = dest + dir;
                if (!s.IsEmpty(next)) break;      // edge, piece or another figure
                dest = next;
            }
            if (dest == t.pos) { log($"    {t.name} cannot move at all and stays put (no extra damage)"); return; }
            log($"    {t.name} is pushed {GameAction.Sq(t.pos)} -> {GameAction.Sq(dest)}");
            t.pos = dest;
        }

        // ---------------- Help a downed ally (R-37) ----------------

        static void Help(GameState s, GameAction act, Action<string> log)
        {
            var t = act.target;
            int d20 = s.dice.Roll(BalanceConfig.Current.d20Sides), total = d20 + t.con;
            bool up = Rulings.ReviveSucceeds(total);
            log($"{act.actor.name} helps {t.name}: d20 {d20} + Con {t.con} = {total} -> {(up ? $"{Rulings.ReviveTarget} or higher, stands up" : $"{Rulings.ReviveTarget - 1} or lower, nothing happens")}");
            if (up)
            {
                t.hp = Rulings.HelpReviveHp(t.maxHp);
                log($"    {t.name} is back up with {t.hp} HP (half of {t.maxHp}, rounded down)");
            }
        }

        // ---------------- Support ----------------

        static void Support(GameState s, GameAction act, Action<string> log)
        {
            var a = act.actor;
            var card = act.card;

            if (!card.heal.IsNone)
            {
                var faces = new List<int>();
                int amount = s.dice.Roll(card.heal, faces);
                IEnumerable<Character> who = card.targeting == Targeting.AllLivingHeroes ? s.Heroes.Where(h => !h.IsDowned).ToList()
                                           : card.targeting == Targeting.Self ? new[] { a }
                                           : new[] { act.target };
                foreach (var t in who)
                {
                    int before = t.hp;
                    t.hp = Rulings.HealTo(t.hp, t.maxHp, amount, t.IsDowned);       // R-38
                    log($"{a.name} {card.name}: {card.heal} [{string.Join("+", faces)}] -> {t.name} +{t.hp - before} HP ({t.hp}/{t.maxHp})" +
                        (t.IsDowned ? " (healing does not stand up a downed Hero)" : ""));
                }
            }

            if (!card.restoreTarget.IsNone)
            {
                var t = act.target;
                int amount = s.dice.Roll(card.restoreTarget);
                int before = t.points;
                t.points = Mathf.Min(t.maxPoints, t.points + amount);
                log($"{a.name} {card.name}: {t.name} regains {t.points - before} AP ({t.points}/{t.maxPoints})");
            }

            if (card.buffName != null)
                ApplyEffect(s, card.targeting == Targeting.Self ? a : act.target, card, log);
        }

        // R-39: an active buff resets to its full duration; two copies never stack.
        static void ApplyEffect(GameState s, Character t, CardDef card, Action<string> log)
        {
            var existing = t.GetEffect(card.buffName);
            if (existing != null)
            {
                existing.counter = card.buffTurns;
                log($"    {t.name}'s {card.buffName} resets to {card.buffTurns}");
                return;
            }
            t.effects.Add(new Effect
            {
                name = card.buffName, counter = card.buffTurns, tick = card.buffTick,
                damage = card.buffDamage, move = card.buffMove, defense = card.buffDefense, actions = card.buffActions,
                frozen = card.buffName == "Frozen"
            });
            // An extra action granted on your own turn can be used this turn.
            if (card.buffActions > 0 && s.Active == t) t.actionsLeft += card.buffActions;
            log($"    {t.name} gains {card.buffName} ({card.buffTurns})");
        }

        // ---------------- Disable ----------------

        static void Disable(GameState s, GameAction act, Action<string> log)
        {
            var t = act.target;
            int d20 = s.dice.Roll(BalanceConfig.Current.d20Sides), total = d20 + t.con;
            bool failed = total < act.card.saveDC;
            log($"{act.actor.name} {act.card.name}: {t.name} rolls d20 {d20} + Con {t.con} = {total} vs below {act.card.saveDC} -> {(failed ? "FAILED" : "resisted")}");
            if (!failed) return;
            if (act.card.stun) { t.stunned = true; log($"    {t.name} loses its next turn"); }
            else ApplyEffect(s, t, act.card, log);
        }

        // ---------------- Summon (R-27, R-23) ----------------

        static void Summon(GameState s, GameAction act, Action<string> log)
        {
            int roll = s.dice.Roll(act.card.summonDice);
            int room = Rulings.MinionLimit(s.HeroesNotDowned) - s.MinionsOnBoard.Count;
            int count = Mathf.Min(roll, room);
            log($"{act.actor.name} Summon (Must Have): {act.card.summonDice} = {roll}; room for {room} under the limit ({s.HeroesNotDowned} Heroes not downed)");
            int placed = 0;
            foreach (var sq in act.squares ?? new List<Vector2Int>())
            {
                if (placed >= count) break;
                if (!s.IsEmpty(sq)) continue;
                var m = s.SpawnMinion(sq);
                placed++;
                log($"    {m.name} placed at {GameAction.Sq(sq)}");
            }
            if (placed < roll) log($"    {roll - placed} minion(s) not placed (limit or no empty square within range {act.card.range})");
        }

        // ---------------- Steal (R-28) ----------------

        static void Steal(GameState s, GameAction act, Action<string> log)
        {
            var hero = act.target;
            var card = s.dice.Pick(hero.hand);
            hero.hand.Remove(card);
            act.actor.stolen.Add(new StolenCard { card = card, from = hero, turnsLeft = BalanceConfig.Current.stolenCardTurns, usableNow = false });
            log($"{act.actor.name} steals {card.name} from the {hero.name}'s hand (playable on its next {BalanceConfig.Current.stolenCardTurns} turns)");
        }

        // ================= Phase 4: Payment =================

        public static void Pay(GameState s, GameAction act, Action<string> log)
        {
            if (!act.UsesAction) return;
            var a = act.actor;
            a.actionsLeft--;
            if (act.Cost > 0)
            {
                a.points -= act.Cost;
                log($"{a.name} pays {act.Cost} AP ({a.points}/{a.maxPoints} left)");
            }
            log($"{a.name}: {a.actionsLeft} action(s) left" + (act.card != null ? $", {act.card.name} stays in hand (R-41)" : ""));
        }

        // R-07 / R-42: checked after every effect, so the game ends mid-turn.
        public static void CheckWin(GameState s, Action<string> log)
        {
            if (s.gameOver) return;
            var v = s.Villain;
            bool villainDowned = v != null && v.IsDowned;
            bool allHeroesDowned = s.Heroes.Count > 0 && s.Heroes.All(h => h.IsDowned);
            var w = Rulings.Winner(villainDowned, allHeroesDowned);
            if (w == null) return;
            s.gameOver = true;
            s.winner = w;
            log($"=== GAME OVER: {(w == Faction.Heroes ? "the Villain is downed" : "all four Heroes are downed")}. {w} win. (R-42) ===");
        }
    }
}
