using UnityEngine;

// Build 5: the physical foam board, as it stands after Thursday's Board Build and Break repair (GDD v5.0 5.5, Part 6).
// The board itself (size, start zones, edges) is the same in every scenario; scenarios only move tiles and figures
// on it. TileManager builds the spaces and re-derives the adjacency from this asset plus the scenario's tiles.
[CreateAssetMenu(menuName = "Convergence/Board Definition", fileName = "Board")]
public class BoardDefinition : ScriptableObject
{
    public string displayName = "Foam board";

    [Tooltip("Columns, numbered 0..columns-1 left to right.")]
    public int columns;     // Build 8: the numbers are on each board asset
    [Tooltip("Rows, numbered 0..rows-1 from the heroes' edge.")]
    public int rows;
    [Tooltip("Rows at each short end that form the start zones (rows 0-1 and 13-14).")]
    public int startZoneRows;

    [Header("Look")]
    public Color openColor = Color.white;          // multiplies the grass material
    public Color startZoneColor = new Color(0.85f, 0.95f, 1f);   // not balance: colour
    public Color riverColor = new Color(0.25f, 0.5f, 0.95f);   // not balance: colour
    public Color bridgeColor = new Color(0.6f, 0.42f, 0.22f);   // not balance: colour
    public Color rockColor = new Color(0.5f, 0.5f, 0.52f);   // not balance: colour
    public Color houseColor = new Color(0.7f, 0.3f, 0.25f);   // not balance: colour
    public Color bushColor = new Color(0.15f, 0.45f, 0.15f);   // not balance: colour

    public int SpaceCount => columns * rows;

    public bool InBounds(Vector2Int p) => p.x >= 0 && p.y >= 0 && p.x < columns && p.y < rows;

    public bool InStartZone(Vector2Int p) => p.y < startZoneRows || p.y >= rows - startZoneRows;

    public Color ColorFor(TerrainType t)
    {
        switch (t)
        {
            case TerrainType.River: return riverColor;
            case TerrainType.Bridge: return bridgeColor;
            case TerrainType.Rock: return rockColor;
            case TerrainType.House: return houseColor;
            case TerrainType.Bush: return bushColor;
            default: return openColor;
        }
    }
}
