using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class Space : MonoBehaviour
{
    public Transform objectPlacement;

    public int[] id = new int[2]; // In Unity, Element 0 is X (column), Element 1 is Y (row)   // not balance: x and y
    public string displayName;
    public string spaceKind;

    // Build 5: what sits on this square (set by TileManager from the scenario).
    [SerializeField] TerrainType terrain = TerrainType.Open;

    // Build 5: the open squares one orthogonal step away (edges are hard walls; blocked tiles have none).
    // Re-derived by TileManager.BuildAdjacency() every time the board is built.
    public readonly List<Space> neighbors = new List<Space>();

    private bool isBlocked = false;
    private GameObject currentCharacter = null;
    private Color baseColor = Color.white;
    private GameObject terrainProp;

    public TerrainType Terrain => terrain;
    public Vector2Int Square => new Vector2Int(id[0], id[1]);

    public bool CharacterExistsInSpace()
    {
        return currentCharacter != null;
    }

    public void PlaceObject(GameObject character)
    {
        character.transform.position = objectPlacement.position;
        currentCharacter = character;
    }

    public void RemoveObject()
    {
        currentCharacter = null;
    }

    public void SetBlocked(bool blocked)
    {
        isBlocked = blocked;
    }

    // Blocks movement: a manual block, or a river, rock, house or bush tile.
    public bool IsBlocked()
    {
        return isBlocked || TerrainRules.BlocksMovement(terrain);
    }

    // Blocks line attacks passing through it: every environment piece (Build 9: trees too, rule sheet step 2.5).
    public bool BlocksAttacks()
    {
        return isBlocked || TerrainRules.BlocksAttacks(terrain);
    }

    // ---------------- Build 5: terrain and colour ----------------

    public void SetTerrain(TerrainType type, Color color, GameObject prop)
    {
        terrain = type;
        spaceKind = type.ToString();
        displayName = $"{type} ({id[0]},{id[1]})";
        if (terrainProp != null) Destroy(terrainProp);
        terrainProp = prop;
        SetBaseColor(color);
    }

    void OnDestroy()
    {
        if (terrainProp != null) Destroy(terrainProp);
    }

    public void SetBaseColor(Color color)
    {
        baseColor = color;
        ClearHighlight();
    }

    // Puts the square back to its own colour after a move/target highlight.
    public void ClearHighlight()
    {
        Renderer r = GetComponent<Renderer>();
        if (r != null) r.material.color = baseColor;
    }

    public void Highlight(Color color)
    {
        Renderer r = GetComponent<Renderer>();
        if (r != null) r.material.color = color;
    }
}
