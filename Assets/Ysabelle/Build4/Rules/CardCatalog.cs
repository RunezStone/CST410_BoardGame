using System.Collections.Generic;

namespace Convergence.Rules
{
    // Character decks for the rules engine.
    // Build 7: copied from the rewritten rulesheet (section 2 table and the section 5 card tables), card for card.
    // Build 8: the NUMBERS are no longer here. Each card's cost, range, dice, push, check and buff numbers are read
    // from its Card asset (CardData, Assets/Ysabelle/Build6/Resources/Build6/Cards), the same asset the GamePlay
    // card prefab reads. This file only says what KIND of card each one is (how it targets, what it does).
    // Before Build 8 the same numbers were typed here and on the prefabs, and they drifted: Roundhouse Kick was
    // 2d12 here and 12d2 on its prefab (Build8_NOTES.md).
    public static class CardCatalog
    {
        public static List<CardDef> DeckFor(Role role)
        {
            switch (role)
            {
                case Role.Fighter: return new List<CardDef>
                {
                    Attack("Great Sword Attack", Targeting.Adjacent),
                    Attack("Bow Shot", Targeting.Line),
                    SelfHeal("Second Wind"),
                    Teleport("Tactical Shift"),
                    Buff("Rage", Targeting.Self, c => c.cannotReplayWhileActive = true),
                    Attack("Secret Sword Technique", Targeting.Adjacent),
                };

                case Role.Monk: return new List<CardDef>
                {
                    Attack("Unarmed Strike", Targeting.Adjacent),
                    Buff("Defensive Stance", Targeting.Self, c => c.buffTick = EffectTick.StartOfTurn),
                    Def("Stunning Strike", PlayerAction.Disable, Targeting.Adjacent, c => c.stun = true),
                    Def("Meditation", PlayerAction.Support, Targeting.Self, c => { c.heal = c.damage; c.damage = default; c.notAtFullHp = true; }),
                    Def("Palm Strike", PlayerAction.Strike, Targeting.Adjacent, c => c.pushOnAthleticsSave = true),
                    Def("Swap", PlayerAction.Reposition, Targeting.Ally, c => { c.swap = true; c.damage = default; }),
                    Attack("Roundhouse Kick", Targeting.AllAdjacent),
                };

                case Role.Wizard: return new List<CardDef>
                {
                    Attack("Spitfire Cantrip", Targeting.Range),
                    Attack("Acid Lick", Targeting.Range),
                    Teleport("Misty Step"),
                    Attack("Bubble Beam", Targeting.LinePierce),
                    Def("Lightning Strike", PlayerAction.Strike, Targeting.Range, c => c.arcsToAdjacent = true),
                    Buff("Surge", Targeting.Ally),
                    Attack("Ribbit", Targeting.AllAdjacent),
                };

                case Role.Cleric: return new List<CardDef>
                {
                    Attack("Staff Strike", Targeting.Adjacent),
                    Buff("Haste", Targeting.Ally, c => c.allyIncludesSelf = true),
                    Def("Restore", PlayerAction.Support, Targeting.Ally, c => { c.fighterMonkWizard = true; c.restoreTarget = c.damage; c.damage = default; }),
                    Def("Heal", PlayerAction.Support, Targeting.Ally, c => { c.allyIncludesSelf = true; c.heal = c.damage; c.damage = default; }),
                    Def("Judgement", PlayerAction.Disable, Targeting.Enemy, c => c.buffName = "Frozen"),
                    Buff("Beacon of Hope", Targeting.Ally, c => { c.allyIncludesSelf = true; c.heroesOnly = true; }),
                    Def("Greater Restore", PlayerAction.Support, Targeting.Ally, c => { c.fighterMonkWizard = true; c.restoreTarget = c.damage; c.damage = default; }),
                    Def("Mass Heal", PlayerAction.Support, Targeting.AllLivingHeroes, c => { c.heal = c.damage; c.damage = default; }),
                };

                case Role.Villain: return new List<CardDef>
                {
                    Attack("Eldritch Blast", Targeting.RangeIgnoresPieces),
                    Def("Short Rest", PlayerAction.Rest, Targeting.Self, c => c.notAtFullPoints = true),
                    Attack("Force Blast", Targeting.Line),
                    Teleport("Shadow Veil"),
                    Def("Absorb", PlayerAction.Strike, Targeting.AllAdjacent, c => c.absorb = true),
                    Def("Steal", PlayerAction.Steal, Targeting.HeroHand),
                    Def(SummonName, PlayerAction.Summon, Targeting.Summon, c => { c.summonDice = c.damage; c.damage = default; }),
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

        // ---------------- helpers: the kind of card here, the numbers from its Card asset ----------------

        // Every number on the card, from the asset. `damage` carries the card's dice until the helper
        // above moves them to heal / restoreTarget / summonDice for the cards whose dice mean that.
        static CardDef Def(string name, PlayerAction verb, Targeting t, System.Action<CardDef> kind = null)
        {
            CardData n = CardData.Find(name);
            if (n == null) throw new System.InvalidOperationException($"No Card asset named '{name}' (Resources/{CardGallery.CardsResourcePath}).");
            var c = new CardDef
            {
                name = name, verb = verb, targeting = t,
                cost = n.cost, range = n.range, damage = n.dice, push = n.pushSquares, saveDC = n.checkDC,
                arcPercent = n.arcPercent,
                buffTurns = n.durationTurns, buffDamage = n.damageBonus, buffDefense = n.defenseBonus,
                buffMove = n.movementBonus, buffActions = n.extraActions, restorePoints = n.pointsRestored
            };
            kind?.Invoke(c);
            return c;
        }

        static CardDef Attack(string name, Targeting t) => Def(name, PlayerAction.Strike, t);

        static CardDef SelfHeal(string name) =>
            Def(name, PlayerAction.Support, Targeting.Self, c => { c.heal = c.damage; c.damage = default; });

        static CardDef Teleport(string name) => Def(name, PlayerAction.Reposition, Targeting.EmptySquare);

        static CardDef Buff(string name, Targeting t, System.Action<CardDef> more = null) =>
            Def(name, PlayerAction.Support, t, c => { c.buffName = name; more?.Invoke(c); });
    }
}
