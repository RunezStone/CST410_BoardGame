namespace Convergence.Rules
{
    // Build 7: the numbers printed in the rewritten rulesheet (section 2 "Character card values", section 5 minion
    // stats and Bite), shared by the rules engine AND the GamePlay scene, so a tracker can only start at
    // what the character card says (R-02).
    // Build 8: the numbers themselves moved to the BalanceConfig asset (Assets/Ysabelle/Build8/Resources/Balance).
    // This class only reads them, so the existing callers did not change.
    public static class Rulesheet
    {
        public struct Stats
        {
            public int hp, defense, attackBonus, constitution, movement, maxPoints, actions;

            public Stats(BalanceConfig.CharacterNumbers n)
            {
                hp = n.hp; defense = n.defense; attackBonus = n.attackBonus; constitution = n.constitution;
                movement = n.movement; maxPoints = n.maxPoints; actions = n.actionsPerTurn;
            }
        }

        static BalanceConfig B => BalanceConfig.Current;

        public static Stats Fighter => new Stats(B.fighter);
        public static Stats Monk    => new Stats(B.monk);
        public static Stats Cleric  => new Stats(B.cleric);
        public static Stats Wizard  => new Stats(B.wizard);
        public static Stats Villain => new Stats(B.villain);

        // Section 5, Summon: minion stats.
        public static int MinionHp => B.minion.hp;
        public static int MinionDefense => B.minion.defense;
        public static int MinionAttackBonus => B.minion.attackBonus;
        public static int MinionConstitution => B.minion.constitution;
        public static int MinionMovement => B.minion.movement;
        public static int MinionActions => B.minion.actionsPerTurn;
        // Section 5, Bite: one card, so its dice are on the Bite card asset.
        public static DiceSpec BiteDamage => CardData.Find("Bite").dice;

        // Not printed yet (see RuleBook.Excluded): Brain and Athletics.
        public static int UndesignedCheck => B.unprintedCheckValue;

        public static int HandLimit => B.handLimit;              // section 4, end of round
        public static int PointsPerRound => B.actionPointsPerRound;
        public static int CardsPerRound => B.cardsPerRound;
        public static int HeroOpeningDraw => B.heroOpeningDraw;
        public static int HeroOpeningKeep => B.heroOpeningKeep;
        public static int VillainOpeningDraw => B.villainOpeningDraw;

        public static Stats For(Role role) => new Stats(B.For(role));

        // Deck sizes, section 2.
        public static int DeckSize(Role role) => B.For(role).deckSize;
    }
}
