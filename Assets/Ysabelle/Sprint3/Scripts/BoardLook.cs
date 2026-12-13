using UnityEngine;

// The board in the five colours: paper squares ruled in ink, like the foam board.
//   river = dominant square; bridge = secondary plank over it; rock, house and tree stand on an ink square (= blocked).
//   start zones = a frame in the side's colour; legal move = dominant dot; legal target = accent square.
public static class BoardLook
{
    public static PaletteRole Tile(TerrainType t) => t switch
    {
        TerrainType.Open => PaletteRole.Paper,
        TerrainType.River or TerrainType.Bridge => PaletteRole.Dominant,
        _ => PaletteRole.Ink,
    };

    public static PaletteRole Piece(TerrainType t) => t switch
    {
        TerrainType.River => PaletteRole.Dominant,
        TerrainType.Bridge or TerrainType.House => PaletteRole.Secondary,
        TerrainType.Rock => PaletteRole.Paper,
        _ => PaletteRole.Dominant,   // trees
    };

    public static GameObject Patch(Transform tile, string name, PrimitiveType shape, PaletteRole role, float size, float lift)
    {
        var go = GameObject.CreatePrimitive(shape);
        go.name = name;
        Object.Destroy(go.GetComponent<Collider>());   // clicks still hit the square
        var r = go.GetComponent<Renderer>();
        r.sharedMaterial = Palette.Flat(role);
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var b = tile.GetComponent<Renderer>().bounds;
        go.transform.localScale = new Vector3(size, 0.004f, size);
        go.transform.position = new Vector3(tile.position.x, b.max.y + lift, tile.position.z);
        go.transform.SetParent(tile, true);
        return go;
    }
}
