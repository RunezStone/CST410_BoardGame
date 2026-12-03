using System;
using UnityEngine;
using Convergence.Rules;

// Build 8: every SHARED balance number in Convergence, in one asset:
//   Assets/Ysabelle/Build8/Resources/Balance/BalanceConfig.asset
// The table retunes a number -> someone edits it here in the Inspector -> both the GamePlay scene and the
// rules engine (Build 4/7) follow on the next Play. No script carries these numbers.
//
// Where the other numbers live:
//   - a number that belongs to ONE card (its cost, range, dice, push, DC, duration) is on that card's
//     Card asset (CardData, Assets/Ysabelle/Build6/Resources/Build6/Cards), read by both the card prefab and the engine;
//   - a number that belongs to ONE scenario (round limit, starting squares, opening draw per pad, minion figures
//     in the box) is on that scenario's ScenarioConfig asset.
//
// The fields have no initial values on purpose: the numbers are in the asset, not in this script.
[CreateAssetMenu(menuName = "Convergence/Balance Config", fileName = "BalanceConfig")]
public class BalanceConfig : ScriptableObject
{
    public const string ResourcePath = "Balance/BalanceConfig";

    // ---------------------------------------------------------------- character cards

    [Serializable]
    public struct CharacterNumbers
    {
        [Tooltip("Hit points printed on the character card. The tracker starts here (R-02).")]
        public int hp;
        public int defense;
        [Tooltip("Attack bonus; the Spell bonus is the same number.")]
        public int attackBonus;
        public int constitution;
        [Tooltip("Squares per move, counted up/down/left/right.")]
        public int movement;
        [Tooltip("Maximum action points (Fighter AP, Monk focus, Wizard and Villain spell points, Cleric holy points).")]
        public int maxPoints;
        [Tooltip("Actions each turn.")]
        public int actionsPerTurn;
        [Tooltip("Cards in this character's deck (rulesheet section 2).")]
        public int deckSize;
    }

    [Header("Character cards (rulesheet section 2)")]
    public CharacterNumbers fighter;
    public CharacterNumbers monk;
    public CharacterNumbers cleric;
    public CharacterNumbers wizard;
    public CharacterNumbers villain;

    [Header("Minions (rulesheet section 5, Summon and Bite)")]
    public CharacterNumbers minion;
    [Tooltip("Bite damage dice.")]
    public DiceSpec biteDamage;

    [Tooltip("Brain and Athletics are named on the cards but no value is printed yet. Everyone uses this until the table prints them.")]
    public int unprintedCheckValue;

    // ---------------------------------------------------------------- the two Build 8 table changes

    [Header("Minion limit (Build 8 change 1, changelog B8-1)")]
    [Tooltip("Minions allowed for each Hero who is not downed. Limit = minionsPerStandingHero x Heroes standing + minionLimitFlat.")]
    public int minionsPerStandingHero;
    [Tooltip("Minions allowed no matter how many Heroes stand. Before the table change this was the whole limit.")]
    public int minionLimitFlat;

    [Header("End of round (Build 8 change 2, changelog B8-2)")]
    [Tooltip("Action points every character regains at the end of each round.")]
    public int actionPointsPerRound;
    [Tooltip("How far the end-of-round point may take a character past its card's maximum. 0 = never past the maximum.")]
    public int roundPointsOverMax;
    [Tooltip("Cards every character draws at the end of each round.")]
    public int cardsPerRound;
    [Tooltip("Hand limit, checked at the end of each round. Extra cards go back into the deck.")]
    public int handLimit;

    // ---------------------------------------------------------------- setup

    [Header("Players and opening hands (rulesheet sections 1 and 3)")]
    public int minPlayers;
    public int maxPlayers;
    [Tooltip("Heroes in every game, shared out among the Hero players.")]
    public int heroCount;
    public int heroOpeningDraw;
    public int heroOpeningKeep;
    [Tooltip("Cards the Villain draws after taking Summon.")]
    public int villainOpeningDraw;
    [Tooltip("Rows at each short edge that form the start zones, for the rules engine's board.")]
    public int startZoneRows;
    [Tooltip("The board the rules engine plays on (size). GamePlay uses the scenario's board.")]
    public BoardDefinition engineBoard;
    [Tooltip("Die rolled to decide how many environment pieces go on the board.")]
    public int environmentPieceDie;

    // ---------------------------------------------------------------- dice and target numbers

    [Header("Dice and target numbers (rulesheet section 6)")]
    [Tooltip("Attack rolls, saving throws, revives and setup rolls all use this die.")]
    public int d20Sides;
    [Tooltip("A natural roll at or above this is always a full hit.")]
    public int naturalFullHit;
    [Tooltip("A natural roll at or below this is always a half hit.")]
    public int naturalHalfHit;
    [Tooltip("A half hit does damage / this, rounded down.")]
    public int halfHitDivisor;
    [Tooltip("Revive: d20 + Constitution at or above this stands the Hero up (R-36, R-37).")]
    public int reviveTarget;
    [Tooltip("HP after getting up alone (R-36).")]
    public int selfReviveHp;
    [Tooltip("HP after being helped up = maximum HP / this, rounded down (R-37).")]
    public int helpReviveHpDivisor;

    [Header("Reach and other limits")]
    [Tooltip("Squares that count as adjacent (melee, Help, the arc). 1 = the 8 squares touching yours.")]
    public int adjacentReach;
    [Tooltip("Villain turns a stolen card can be played on (R-28).")]
    public int stolenCardTurns;

    // ---------------------------------------------------------------- lookups

    public CharacterNumbers For(CharacterRole role) => role switch
    {
        CharacterRole.Fighter => fighter,
        CharacterRole.Monk => monk,
        CharacterRole.Cleric => cleric,
        CharacterRole.Wizard => wizard,
        _ => villain
    };

    public CharacterNumbers For(Role role) => role switch
    {
        Role.Fighter => fighter,
        Role.Monk => monk,
        Role.Cleric => cleric,
        Role.Wizard => wizard,
        Role.Minion => minion,
        _ => villain
    };

    // Change 1: the minion limit for a number of Heroes who are not downed.
    public int MinionLimit(int heroesStanding) =>
        Mathf.Max(0, minionsPerStandingHero * Mathf.Max(0, heroesStanding) + minionLimitFlat);

    // Change 2: points after the end-of-round refill.
    public int PointsAfterRound(int points, int maxPoints) =>
        Mathf.Max(points, Mathf.Min(maxPoints + roundPointsOverMax, points + actionPointsPerRound));

    // ---------------------------------------------------------------- loading

    static BalanceConfig current;

    // The one asset everyone reads. Use() swaps it for tests and tuning checks.
    public static BalanceConfig Current
    {
        get
        {
            if (current == null)
            {
                current = Resources.Load<BalanceConfig>(ResourcePath);
                if (current == null)
                    throw new InvalidOperationException(
                        $"BalanceConfig not found at Resources/{ResourcePath}. It holds every balance number; restore it from git.");
            }
            return current;
        }
    }

    public static void Use(BalanceConfig config) => current = config;

    // Problems a typo in the Inspector would cause, before they show up mid-game.
    public System.Collections.Generic.List<string> Validate()
    {
        var problems = new System.Collections.Generic.List<string>();
        foreach (CharacterRole r in new[] { CharacterRole.Fighter, CharacterRole.Monk, CharacterRole.Cleric, CharacterRole.Wizard, CharacterRole.Villain })
        {
            var c = For(r);
            if (c.hp <= 0) problems.Add($"{r} HP is {c.hp}.");
            if (c.actionsPerTurn <= 0) problems.Add($"{r} gets {c.actionsPerTurn} actions a turn.");
        }
        if (minion.hp <= 0) problems.Add($"Minion HP is {minion.hp}.");
        if (d20Sides <= 0) problems.Add("d20Sides is not set.");
        if (halfHitDivisor <= 0) problems.Add("halfHitDivisor must be at least 1.");
        if (helpReviveHpDivisor <= 0) problems.Add("helpReviveHpDivisor must be at least 1.");
        if (minPlayers > maxPlayers) problems.Add($"minPlayers {minPlayers} > maxPlayers {maxPlayers}.");
        if (engineBoard == null) problems.Add("No engine board assigned.");
        return problems;
    }
}
