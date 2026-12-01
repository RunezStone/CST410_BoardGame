namespace Convergence.Rules
{
    // Build 7: the numbers printed in the rewritten rulesheet (section 2 "Character card values", section 5 minion
    // stats and Bite). One table for the rules engine AND the GamePlay scene, so a tracker can only start at
    // what the character card says (R-02).
    public static class Rulesheet
    {
        public struct Stats
        {
            public int hp, defense, attackBonus, constitution, movement, maxPoints, actions;

            public Stats(int hp, int defense, int attackBonus, int constitution, int movement, int maxPoints)
            {
                this.hp = hp; this.defense = defense; this.attackBonus = attackBonus;
                this.constitution = constitution; this.movement = movement; this.maxPoints = maxPoints;
                actions = 1;   // "Every character starts with 1 Action."
            }
        }

        //                                                    HP  Def  Atk  Con  Move  AP
        public static readonly Stats Fighter = new Stats(30, 13, 3, 2, 5, 3);
        public static readonly Stats Monk    = new Stats(24, 12, 3, 1, 6, 4);
        public static readonly Stats Cleric  = new Stats(24, 11, 2, 1, 5, 3);
        public static readonly Stats Wizard  = new Stats(18, 10, 2, -1, 5, 3);
        public static readonly Stats Villain = new Stats(40, 12, 2, 1, 4, 5);

        // Section 5, Summon: "Minion stats: HP 18, Defense 13, Attack Bonus +2, Constitution 0, Movement 5."
        public const int MinionHp = 18, MinionDefense = 13, MinionAttackBonus = 2, MinionConstitution = 0, MinionMovement = 5;
        // Section 5, Bite: "+2 for 2d4 damage".
        public static readonly DiceSpec BiteDamage = new DiceSpec(2, 4);

        // Not printed yet (see RuleBook.Excluded): Brain and Athletics. 0 until the table prints them.
        public const int UndesignedCheck = 0;

        public const int HandLimit = 5;           // section 4, end of round
        public const int PointsPerRound = 1;
        public const int CardsPerRound = 1;
        public const int HeroOpeningDraw = 4, HeroOpeningKeep = 2, VillainOpeningDraw = 3;

        public static Stats For(Role role)
        {
            switch (role)
            {
                case Role.Fighter: return Fighter;
                case Role.Monk: return Monk;
                case Role.Cleric: return Cleric;
                case Role.Wizard: return Wizard;
                default: return Villain;
            }
        }

        // Deck sizes, section 2: Fighter 6, Monk 7, Wizard 7, Cleric 8, Villain 7.
        public static int DeckSize(Role role)
        {
            switch (role)
            {
                case Role.Fighter: return 6;
                case Role.Cleric: return 8;
                default: return 7;
            }
        }
    }
}
