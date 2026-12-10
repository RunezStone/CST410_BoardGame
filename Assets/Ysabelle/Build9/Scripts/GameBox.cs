using System;
using System.Collections.Generic;
using UnityEngine;

// Build 9: what is physically in the box, as one asset:
//   Assets/Ysabelle/Build9/Resources/Box/GameBox.asset
// It is the data collection behind these rows of the component manifest (Docs/Build9/ComponentManifest.md):
// the 12 environment hazard pieces, the 8 environment cards, the 19 dice, the minion figures, and the seating
// order the setup procedure goes "clockwise" in. Cards, characters and the board have their own assets
// (Card assets, BalanceConfig, BoardDefinition); this one holds the rest.
//
// The setup procedure (SetupProcedure.cs) draws environment cards from this deck and places pieces from this stock,
// so it can never place a piece the box doesn't have.
[CreateAssetMenu(menuName = "Convergence/Game Box", fileName = "GameBox")]
public class GameBox : ScriptableObject
{
    public const string ResourcePath = "Box/GameBox";

    [Serializable]
    public struct PieceStock
    {
        [Tooltip("The name the box and the component manifest use (Building/roof, Big rock, Tree, Bridge, River).")]
        public string tableName;
        [Tooltip("What the piece does on the board.")]
        public TerrainType terrain;
        [Tooltip("How many of this piece are in the box.")]
        public int count;
        [Tooltip("Squares one piece covers, laid in a straight line across a row. The paper river is a long strip.")]
        public int squares;
    }

    [Serializable]
    public struct EnvironmentCard
    {
        public string cardName;
        [Tooltip("The piece the card tells you to place (setup step 2.4).")]
        public TerrainType piece;
        [TextArea(2, 4)] public string text;
    }

    [Serializable]
    public struct DiceStock
    {
        public int sides;
        public int count;
        [Tooltip("3D die used by the dice roller. Empty = the die is only rolled as a number (DiceService).")]
        public GameObject prefab;
    }

    [Header("Environment hazard pieces (component manifest: 12 pieces)")]
    public List<PieceStock> pieces = new List<PieceStock>();

    [Header("Environment cards (component manifest: 8 cards)")]
    public List<EnvironmentCard> environmentDeck = new List<EnvironmentCard>();

    [Header("Dice (component manifest: 19 dice)")]
    public List<DiceStock> dice = new List<DiceStock>();

    [Header("Figures")]
    [Tooltip("Minion figures in the box. A scenario may put fewer out (ScenarioConfig.minionFiguresAvailable).")]
    public int minionFigures;

    [Header("Seating (setup steps 2.3 and 4 go clockwise from the first player)")]
    [Tooltip("The seats around the table, clockwise. Every player who is in the game sits in this order.")]
    public List<CharacterRole> seatsClockwise = new List<CharacterRole>();

    public PieceStock Stock(TerrainType t)
    {
        foreach (PieceStock p in pieces) if (p.terrain == t) return p;
        return new PieceStock { tableName = t.ToString(), terrain = t, count = 0, squares = 1 };
    }

    public int TotalPieces()
    {
        int n = 0;
        foreach (PieceStock p in pieces) n += p.count;
        return n;
    }

    public int TotalDice()
    {
        int n = 0;
        foreach (DiceStock d in dice) n += d.count;
        return n;
    }

    public int SeatOf(CharacterRole role)
    {
        int i = seatsClockwise.IndexOf(role);
        return i < 0 ? int.MaxValue : i;
    }

    static GameBox current;

    public static GameBox Current
    {
        get
        {
            if (current == null)
            {
                current = Resources.Load<GameBox>(ResourcePath);
                if (current == null)
                    throw new InvalidOperationException($"GameBox not found at Resources/{ResourcePath}. Restore it from git.");
            }
            return current;
        }
    }

    public List<string> Validate()
    {
        var problems = new List<string>();
        foreach (EnvironmentCard c in environmentDeck)
            if (Stock(c.piece).count <= 0) problems.Add($"Environment card '{c.cardName}' names a {c.piece}, which is not in the box.");
        foreach (PieceStock p in pieces)
            if (p.squares < 1) problems.Add($"{p.tableName} covers {p.squares} squares.");
        if (Stock(TerrainType.River).count > 0 && Stock(TerrainType.Bridge).count < Stock(TerrainType.River).count)
            problems.Add("Fewer bridges than rivers: a second river could not be crossed.");
        if (seatsClockwise.Count == 0) problems.Add("No seats listed.");
        return problems;
    }
}
