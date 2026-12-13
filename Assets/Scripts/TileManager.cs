// literal-audit: presentation only - builds the board's tiles and props. Its numbers are layout, colour, timing or ids, not balance (Build 8 audit).
using System.Collections.Generic;
using UnityEngine;

// Builds the board from the repaired foam board (BoardDefinition) and the chosen scenario's tiles.
//
// Build 5: the board is re-derived, not patched. Every call to InitializeBoard throws the old spaces away,
// counts the squares from the BoardDefinition, places the scenario's tiles, and then derives the adjacency
// list from scratch (BuildAdjacency). Nothing about any one scenario is written here.
public class TileManager : MonoBehaviour
{
    public static TileManager instance;

    [SerializeField] public GameObject baseSpace;
    public GameObject[,] spaces;

    [SerializeField] float spacing = 1.025f;

    [Header("Build 5: board")]
    [Tooltip("The repaired foam board. Empty = the one in Resources/Board.")]
    [SerializeField] BoardDefinition board;

    public BoardDefinition Board => board;
    public int Columns => board != null ? board.columns : 0;
    public int Rows => board != null ? board.rows : 0;

    // Filled by BuildAdjacency, for the start-up log and the smoke test.
    public int OpenSquares { get; private set; }
    public int AdjacencyEdges { get; private set; }

    private void Awake()
    {
        instance = this;
    }

    public static BoardDefinition LoadDefaultBoard()
    {
        BoardDefinition[] boards = Resources.LoadAll<BoardDefinition>("Board");
        return boards.Length > 0 ? boards[0] : null;
    }

    // Builds the board for a scenario. Called once by GameManager at start-up.
    // Build 9: placeTiles = false lays out the empty board only (setup step 2.1); the pieces come in step 2.4.
    public void InitializeBoard(ScenarioConfig scenario, bool placeTiles = true)
    {
        if (scenario != null && scenario.board != null) board = scenario.board;
        if (board == null) board = LoadDefaultBoard();
        if (board == null)
        {
            Debug.LogError("TileManager: no BoardDefinition found (assign one or put it in Resources/Board).");
            return;
        }

        ClearBoard();

        int cols = board.columns, rows = board.rows;
        spaces = new GameObject[cols, rows];
        for (int i = 0; i < cols; i++)
        {
            for (int j = 0; j < rows; j++)
            {
                GameObject go = Instantiate(baseSpace);
                go.name = $"Space ({i},{j})";
                spaces[i, j] = go;

                Space space = go.GetComponent<Space>();
                space.id[0] = i;
                space.id[1] = j;
                // Centred on the origin, same layout as before: x across the columns, z along the rows.
                go.transform.position = new Vector3((i - (cols - 1) / 2f) * spacing, 0, (j - (rows - 1) / 2f) * spacing);

                space.SetTerrain(TerrainType.Open, null);
            }
        }
        DrawLines();

        if (scenario != null && placeTiles)
            foreach (TilePlacement t in scenario.tiles)
                PlaceTile(t);

        BuildAdjacency();
    }

    // Kept for anything that still calls the old signature.
    public void InitializeBoard() => InitializeBoard(null);

    // Sprint 3: the marker lines of the foam board. An ink slab shows through the gaps between the paper squares,
    // and a thicker line closes off the start zone at each end.
    GameObject lines;

    void DrawLines()
    {
        if (lines != null) Destroy(lines);
        lines = new GameObject("Board Lines (ink)");
        float w = Columns * spacing + 0.06f, top = spaces[0, 0].GetComponent<Renderer>().bounds.max.y;
        Slab(new Vector3(0, top - 0.15f, 0), new Vector3(w, 0.02f, Rows * spacing + 0.06f));
        for (int j = 0; j + 1 < Rows; j++)
            if (board.InStartZone(new Vector2Int(0, j)) != board.InStartZone(new Vector2Int(0, j + 1)))
                Slab(new Vector3(0, top + 0.003f, (j + 0.5f - (Rows - 1) / 2f) * spacing), new Vector3(w, 0.006f, 0.12f));
    }

    void Slab(Vector3 at, Vector3 size)
    {
        GameObject s = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Destroy(s.GetComponent<Collider>());
        s.transform.SetParent(lines.transform, false);
        s.transform.localScale = size;
        s.transform.position = at;
        s.GetComponent<Renderer>().sharedMaterial = Palette.Flat(PaletteRole.Ink);
    }

    void ClearBoard()
    {
        if (spaces == null) return;
        foreach (GameObject go in spaces)
            if (go != null) Destroy(go);
        spaces = null;
    }

    void PlaceTile(TilePlacement t)
    {
        Space space = GetSpace(t.square);
        if (space == null)
        {
            Debug.LogWarning($"Scenario tile {t.type} at {t.square} is off the board; skipped.");
            return;
        }
        space.SetTerrain(t.type, MakeProp(space, t.type));
    }

    // Build 9 (setup step 2.4): pieces are placed one at a time while the board is being built, and the path rule is
    // checked after each one. Both calls re-derive the adjacency, so StartZonesConnected() sees the board as it is now.
    public void PlacePiece(TerrainType type, Vector2Int square)
    {
        PlaceTile(new TilePlacement { type = type, square = square });
        BuildAdjacency();
    }

    public void RemovePiece(Vector2Int square)
    {
        Space space = GetSpace(square);
        if (space == null) return;
        space.SetTerrain(TerrainType.Open, null);
        BuildAdjacency();
    }

    // A simple piece standing on the square so the tile reads from the camera (no collider, so clicks hit the square).
    GameObject MakeProp(Space space, TerrainType type)
    {
        PrimitiveType shape;
        Vector3 size;
        switch (type)
        {
            case TerrainType.River:  shape = PrimitiveType.Cube;     size = new Vector3(0.98f, 0.06f, 0.98f); break;
            case TerrainType.Bridge: shape = PrimitiveType.Cube;     size = new Vector3(0.6f, 0.12f, 1.0f); break;
            case TerrainType.Rock:   shape = PrimitiveType.Sphere;   size = new Vector3(0.75f, 0.5f, 0.75f); break;
            case TerrainType.House:  shape = PrimitiveType.Cube;     size = new Vector3(0.7f, 0.5f, 0.7f); break;
            case TerrainType.Bush:   shape = PrimitiveType.Sphere;   size = new Vector3(0.7f, 0.55f, 0.7f); break;
            default: return null;
        }

        GameObject prop = GameObject.CreatePrimitive(shape);
        prop.name = $"{type} tile";
        Destroy(prop.GetComponent<Collider>());

        Renderer tile = space.GetComponent<Renderer>();
        float top = tile != null ? tile.bounds.max.y : space.transform.position.y;
        Vector3 s = size * spacing;
        prop.transform.localScale = s;
        prop.transform.position = new Vector3(space.transform.position.x, top + s.y / 2f, space.transform.position.z);

        Renderer pr = prop.GetComponent<Renderer>();
        if (pr != null) pr.sharedMaterial = Palette.Flat(BoardLook.Piece(type));
        return prop;
    }

    // Re-derives the adjacency list from the board as it is now: each open square is linked to the open squares
    // one orthogonal step away. Edges are hard walls; blocked tiles (river, rock, house, bush) have no links.
    public void BuildAdjacency()
    {
        OpenSquares = 0;
        AdjacencyEdges = 0;
        Vector2Int[] dirs = { Vector2Int.up, Vector2Int.left, Vector2Int.right, Vector2Int.down };

        for (int i = 0; i < Columns; i++)
        {
            for (int j = 0; j < Rows; j++)
            {
                Space space = spaces[i, j].GetComponent<Space>();
                space.neighbors.Clear();
                if (space.IsBlocked()) continue;
                OpenSquares++;

                foreach (Vector2Int d in dirs)
                {
                    Space n = GetSpace(new Vector2Int(i + d.x, j + d.y));
                    if (n == null || n.IsBlocked()) continue;
                    space.neighbors.Add(n);
                    AdjacencyEdges++;
                }
            }
        }
        AdjacencyEdges /= 2;   // every link was counted from both ends   // not balance: each link counted from both ends
    }

    public Space GetSpace(Vector2Int square)
    {
        if (spaces == null || square.x < 0 || square.y < 0 || square.x >= Columns || square.y >= Rows) return null;
        GameObject go = spaces[square.x, square.y];
        return go != null ? go.GetComponent<Space>() : null;
    }

    // True if an orthogonal path of open squares joins the two start zones (the build rule in GDD 4.1).
    public bool StartZonesConnected()
    {
        Queue<Space> queue = new Queue<Space>();
        HashSet<Space> seen = new HashSet<Space>();
        for (int i = 0; i < Columns; i++)
        {
            Space s = GetSpace(new Vector2Int(i, 0));
            if (s != null && !s.IsBlocked() && seen.Add(s)) queue.Enqueue(s);
        }
        while (queue.Count > 0)
        {
            Space s = queue.Dequeue();
            if (s.id[1] == Rows - 1) return true;
            foreach (Space n in s.neighbors)
                if (seen.Add(n)) queue.Enqueue(n);
        }
        return false;
    }

    // Get all valid spaces the player can move to within their movement limit
    public List<Space> GetValidMovementSpaces(Space currentSpace, int movementPoints)
    {
        List<Space> validSpaces = new List<Space>();
        Queue<(Space space, int costUsed)> queue = new Queue<(Space, int)>();
        HashSet<Space> visited = new HashSet<Space>();

        queue.Enqueue((currentSpace, 0));
        visited.Add(currentSpace);

        while (queue.Count > 0)
        {
            var (space, costUsed) = queue.Dequeue();

            // Walk the derived adjacency list (open orthogonal neighbours only)
            foreach (Space neighborSpace in space.neighbors)
            {
                // Skip if already visited
                if (visited.Contains(neighborSpace))
                    continue;

                // Skip if blocked or occupied
                if (neighborSpace.IsBlocked() || neighborSpace.CharacterExistsInSpace())
                    continue;

                int newCost = costUsed + 1;

                // Add to valid spaces if within movement budget
                if (newCost <= movementPoints)
                {
                    validSpaces.Add(neighborSpace);
                    visited.Add(neighborSpace);
                    queue.Enqueue((neighborSpace, newCost));
                }
            }
        }

        return validSpaces;
    }
}
