using System.Collections.Generic;

namespace Convergence.Rules
{
    // Character stats and decks, Build 7: copied from the rewritten rulesheet (section 2 table and the
    // section 5 card tables), card for card. Build 4 took these from GDD v4.0 and the dice lab; the rulesheet
    // is now the specification, so where they differ the rulesheet wins (see Build7_NOTES.md).
    public static class CardCatalog
    {
        public static List<CardDef> DeckFor(Role role)
        {
            switch (role)
            {
                case Role.Fighter: return new List<CardDef>   // 6 cards, maximum 3 action points
                {
                    Attack("Great Sword Attack", 0, Targeting.Adjacent, 0, new DiceSpec(2, 4)),
                    Attack("Bow Shot", 0, Targeting.Line, 5, new DiceSpec(1, 4)),
                    SelfHeal("Second Wind", 1, new DiceSpec(1, 12)),
                    Teleport("Tactical Shift", 1, 5),
                    new CardDef { name = "Rage", verb = PlayerAction.Support, cost = 1, targeting = Targeting.Self,
                                  buffName = "Rage", buffTurns = 3, buffDamage = 5, buffMove = 1, cannotReplayWhileActive = true },
                    Attack("Secret Sword Technique", 3, Targeting.Adjacent, 0, new DiceSpec(4, 6)),
                };

                case Role.Monk: return new List<CardDef>      // 7 cards, maximum 4
                {
                    Attack("Unarmed Strike", 0, Targeting.Adjacent, 0, new DiceSpec(2, 4)),
                    new CardDef { name = "Defensive Stance", verb = PlayerAction.Support, cost = 1, targeting = Targeting.Self,
                                  buffName = "Defensive Stance", buffTurns = 3, buffDefense = 3, buffTick = EffectTick.StartOfTurn },
                    new CardDef { name = "Stunning Strike", verb = PlayerAction.Disable, cost = 1, targeting = Targeting.Adjacent,
                                  stun = true, saveDC = 15 },
                    new CardDef { name = "Meditation", verb = PlayerAction.Support, cost = 1, targeting = Targeting.Self,
                                  heal = new DiceSpec(2, 6), notAtFullHp = true },
                    new CardDef { name = "Palm Strike", verb = PlayerAction.Strike, cost = 1, targeting = Targeting.Adjacent,
                                  damage = new DiceSpec(2, 6), push = 6, pushOnAthleticsSave = true },
                    new CardDef { name = "Swap", verb = PlayerAction.Reposition, cost = 1, targeting = Targeting.Ally, range = 0, swap = true },
                    Attack("Roundhouse Kick", 2, Targeting.AllAdjacent, 0, new DiceSpec(2, 12)),
                };

                case Role.Wizard: return new List<CardDef>    // 7 cards, maximum 3
                {
                    Attack("Spitfire Cantrip", 0, Targeting.Range, 7, new DiceSpec(1, 12)),
                    Attack("Acid Lick", 0, Targeting.Range, 4, new DiceSpec(2, 6)),
                    Teleport("Misty Step", 1, 5),
                    Push(Attack("Bubble Beam", 1, Targeting.LinePierce, 5, new DiceSpec(1, 8)), 1),
                    Arc(Attack("Lightning Strike", 1, Targeting.Range, 6, new DiceSpec(2, 12))),
                    new CardDef { name = "Surge", verb = PlayerAction.Support, cost = 1, targeting = Targeting.Ally, range = 6,
                                  buffName = "Surge", buffTurns = 1, buffDamage = 3 },
                    Attack("Ribbit", 3, Targeting.AllAdjacent, 0, new DiceSpec(3, 6)),
                };

                case Role.Cleric: return new List<CardDef>    // 8 cards, maximum 3
                {
                    Attack("Staff Strike", 0, Targeting.Adjacent, 0, new DiceSpec(1, 4)),
                    new CardDef { name = "Haste", verb = PlayerAction.Support, cost = 0, targeting = Targeting.Ally, range = 5,
                                  allyIncludesSelf = true, buffName = "Haste", buffTurns = 3, buffMove = 2, buffActions = 1 },
                    new CardDef { name = "Restore", verb = PlayerAction.Support, cost = 0, targeting = Targeting.Ally, range = 5,
                                  fighterMonkWizard = true, restoreTarget = new DiceSpec(0, 0, 1) },
                    new CardDef { name = "Heal", verb = PlayerAction.Support, cost = 1, targeting = Targeting.Ally, range = 10,
                                  allyIncludesSelf = true, heal = new DiceSpec(2, 6) },
                    new CardDef { name = "Judgement", verb = PlayerAction.Disable, cost = 1, targeting = Targeting.Enemy, range = 6,
                                  saveDC = 13, buffName = "Frozen", buffTurns = 2 },
                    new CardDef { name = "Beacon of Hope", verb = PlayerAction.Support, cost = 1, targeting = Targeting.Ally, range = 5,
                                  allyIncludesSelf = true, heroesOnly = true, buffName = "Beacon of Hope", buffTurns = 4, buffDamage = 2 },
                    new CardDef { name = "Greater Restore", verb = PlayerAction.Support, cost = 2, targeting = Targeting.Ally, range = 4,
                                  fighterMonkWizard = true, restoreTarget = new DiceSpec(1, 4) },
                    new CardDef { name = "Mass Heal", verb = PlayerAction.Support, cost = 3, targeting = Targeting.AllLivingHeroes,
                                  heal = new DiceSpec(3, 12) },
                };

                case Role.Villain: return new List<CardDef>   // 7 cards, maximum 5
                {
                    Attack("Eldritch Blast", 0, Targeting.RangeIgnoresPieces, 7, new DiceSpec(1, 12)),
                    new CardDef { name = "Short Rest", verb = PlayerAction.Rest, cost = 0, targeting = Targeting.Self,
                                  restorePoints = 2, notAtFullPoints = true },
                    Push(Attack("Force Blast", 1, Targeting.Line, 4, new DiceSpec(4, 4)), 7),
                    Teleport("Shadow Veil", 1, 7),
                    new CardDef { name = "Absorb", verb = PlayerAction.Strike, cost = 2, targeting = Targeting.AllAdjacent,
                                  damage = new DiceSpec(1, 6), absorb = true },
                    new CardDef { name = "Steal", verb = PlayerAction.Steal, cost = 2, targeting = Targeting.HeroHand },
                    new CardDef { name = SummonName, verb = PlayerAction.Summon, cost = 4, targeting = Targeting.Summon, range = 4,
                                  summonDice = new DiceSpec(1, 4) },
                };
            }
            return new List<CardDef>();
        }

        public const string SummonName = "Summon (Must Have)";

        public static Character Create(Role role)
        {
            var s = Rulesheet.For(role);
            return new Character
            {
                name = role.ToString(), role = role,
                faction = role == Role.Villain ? Faction.Villain : Faction.Heroes,
                maxHp = s.hp, hp = s.hp, baseDefense = s.defense, attackBonus = s.attackBonus, con = s.constitution,
                athletics = Rulesheet.UndesignedCheck, baseMove = s.movement, maxPoints = s.maxPoints, points = s.maxPoints,
                baseActions = s.actions
            };
        }

        // ---------------- helpers ----------------

        static CardDef Attack(string name, int cost, Targeting t, int range, DiceSpec dmg) =>
            new CardDef { name = name, verb = PlayerAction.Strike, cost = cost, targeting = t, range = range, damage = dmg };

        static CardDef SelfHeal(string name, int cost, DiceSpec heal) =>
            new CardDef { name = name, verb = PlayerAction.Support, cost = cost, targeting = Targeting.Self, heal = heal };

        static CardDef Teleport(string name, int cost, int range) =>
            new CardDef { name = name, verb = PlayerAction.Reposition, cost = cost, targeting = Targeting.EmptySquare, range = range };

        static CardDef Push(CardDef c, int squares) { c.push = squares; return c; }
        static CardDef Arc(CardDef c) { c.arcsToAdjacent = true; return c; }
    }
}
