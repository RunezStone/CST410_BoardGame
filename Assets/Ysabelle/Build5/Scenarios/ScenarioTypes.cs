using UnityEngine;

// Build 5: the small data types a ScenarioConfig is made of.
// Every value here comes from GDD v5.0 Part 5 ("The five dials we moved").

// Which character a figure is. Matches the five figures in the box (minions are spawned, not placed).
public enum CharacterRole
{
    None,       // not set: PlayerManager falls back to the GameObject name (Player_Fighter, ...)
    Fighter,
    Monk,
    Cleric,
    Wizard,
    Villain
}

// The liftable environment tiles (GDD v5.0 Section 4.1 and Appendix A): 9 river, 1 bridge, 2 rock, 2 house, 3 bush.
// Open = no tile on that square.
public enum TerrainType
{
    Open,
    River,
    Bridge,
    Rock,
    House,
    Bush
}

public static class TerrainRules
{
    // GDD 4.1 "Blocking": river, rock and house block movement and attacks; a bush blocks movement only;
    // a bridge is open ground.
    public static bool BlocksMovement(TerrainType t) =>
        t == TerrainType.River || t == TerrainType.Rock || t == TerrainType.House || t == TerrainType.Bush;

    // Build 9: the finished rule sheet (The Setup, step 2.5) says "Environment pieces block movement and block attacks
    // that would pass through them", with no exception for trees. Before Build 9 a bush (the tree piece) let attacks through.
    public static bool BlocksAttacks(TerrainType t) =>
        t == TerrainType.River || t == TerrainType.Rock || t == TerrainType.House || t == TerrainType.Bush;
}

// Victory-condition dial (GDD 5.1). Standard: heroes win when the Villain reaches 0 HP.
// NoHeroDowned: heroes win only if no hero is downed at the Check on which the Villain reaches 0 HP.
// CollectAll: heroes win when a hero has stood on every collectable square (the obstacle course).
public enum VictoryCondition
{
    Standard,
    NoHeroDowned,
    CollectAll      // obstacle course: heroes win when every collectable is picked up
}

// One tile placed on the board before turn one (map-shape dial). Coordinates are (column, row), row 0 on the heroes' edge.
[System.Serializable]
public struct TilePlacement
{
    public TerrainType type;
    public Vector2Int square;
}

// Where one figure stands before turn one, and its opening hand (starting-positions and component-budget dials).
[System.Serializable]
public class CharacterStart
{
    public CharacterRole role;

    [Tooltip("Start pad label from GDD 5.5: A-D for heroes, V for the Villain, '-' when the pads are not used.")]
    public string padLabel = "-";

    [Tooltip("(column, row), row 0 on the heroes' edge.")]
    public Vector2Int square;

    [Tooltip("Cards drawn for the opening hand. -1 = the BalanceConfig value (heroOpeningDraw, or villainOpeningDraw after Summon).")]
    public int openingDraw = -1;

    [Tooltip("Cards kept from the opening draw: heroOpeningKeep plus the pad bonus (A +0, B +1, C +1, D +2). -1 = the BalanceConfig value.")]
    public int cardsKept = -1;

    [Tooltip("Action points at the start of the game. -1 = start at the character's maximum.")]
    public int startingPoints = -1;

    [Tooltip("Squares this figure can move per turn in this scenario. -1 = the character's own Movement stat.")]
    public int movementOverride = -1;

    [Tooltip("Build 7 (playtest reproductions): HP at the start. -1 = the character card's HP (R-02). 0 = starts downed.")]
    public int startingHp = -1;

    // Build 8: -1 means "the shared number on the BalanceConfig asset". A scenario sets its own number only when
    // it differs (a pad bonus, a playtest reproduction). The Villain keeps everything it draws.
    public int Draw(bool villain) => openingDraw >= 0 ? openingDraw
        : villain ? BalanceConfig.Current.villainOpeningDraw : BalanceConfig.Current.heroOpeningDraw;

    public int Keep(bool villain) => cardsKept >= 0 ? cardsKept
        : villain ? Draw(true) : BalanceConfig.Current.heroOpeningKeep;
}
