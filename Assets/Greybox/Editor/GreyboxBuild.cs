using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// THROWAWAY: lays out the Rescue greybox. 10 objects (limit 12), greys only.
public static class GreyboxBuild
{
    const string Dir = "Assets/Greybox/";
    static int count;

    [MenuItem("Convergence/Greybox/Build Rescue Scene")]
    public static void Build()
    {
        count = 0;
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var cam = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>();
        cam.transform.SetPositionAndRotation(new Vector3(5, 20, 5), Quaternion.Euler(90, 0, 0));
        cam.orthographic = true;
        cam.orthographicSize = 5.6f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.95f, 0.95f, 0.95f);

        var tex = new Texture2D(320, 320);
        for (int x = 0; x < 320; x++)
            for (int y = 0; y < 320; y++)
                tex.SetPixel(x, y, x % 32 == 0 || y % 32 == 0 ? Color.grey : new Color(0.85f, 0.85f, 0.85f));
        tex.Apply();
        System.IO.File.WriteAllBytes(Dir + "Grid.png", tex.EncodeToPNG());
        AssetDatabase.ImportAsset(Dir + "Grid.png");

        Material board = Grey("Board", 1f);
        board.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(Dir + "Grid.png");
        Piece("Board 10x10", PrimitiveType.Cube, 5, 5, new Vector3(10, 0.1f, 10), board, false, -0.1f);
        Piece("Exit Line (the two rows below it are the exit)", PrimitiveType.Cube, 5, 2, new Vector3(10, 0.02f, 0.2f), Grey("Zone", 0.7f), false, 0f);
        Material hero = Grey("Hero", 0.55f), dark = Grey("Villain", 0.1f), wall = Grey("Wall", 0.35f);
        for (int i = 0; i < 4; i++) Piece("Hero " + (i + 1), PrimitiveType.Cylinder, 2 * i + 2.5f, 0.5f, new Vector3(0.7f, 0.2f, 0.7f), hero, true, 0.3f);
        Piece("Villain", PrimitiveType.Cylinder, 5.5f, 6.5f, new Vector3(0.9f, 0.2f, 0.9f), dark, true, 0.3f);
        Piece("Captive", PrimitiveType.Sphere, 5.5f, 8.5f, Vector3.one * 0.5f, Grey("Captive", 1f), true, 0.5f);
        Piece("Wall A", PrimitiveType.Cube, 3, 4.5f, new Vector3(2, 0.4f, 1), wall, false, 0.2f);
        Piece("Wall B", PrimitiveType.Cube, 8, 4.5f, new Vector3(2, 0.4f, 1), wall, false, 0.2f);
        EditorSceneManager.SaveScene(scene, Dir + "Greybox_Rescue.unity");
        Debug.Log("GREYBOX objects: " + count);

        var rt = new RenderTexture(1080, 1080, 24);
        cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
        var shot = new Texture2D(1080, 1080);
        shot.ReadPixels(new Rect(0, 0, 1080, 1080), 0, 0);
        System.IO.File.WriteAllBytes(Dir + "Greybox_Rescue.png", shot.EncodeToPNG());
        AssetDatabase.Refresh();
    }

    static Material Grey(string name, float v)
    {
        var m = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { color = new Color(v, v, v) };
        AssetDatabase.CreateAsset(m, Dir + name + ".mat");
        return m;
    }

    static void Piece(string name, PrimitiveType shape, float x, float z, Vector3 size, Material m, bool moves, float y)
    {
        GameObject go = GameObject.CreatePrimitive(shape);
        go.name = name;
        go.transform.position = new Vector3(x, y, z);
        go.transform.localScale = size;
        go.GetComponent<Renderer>().sharedMaterial = m;
        if (moves) go.AddComponent<GreyboxPiece>();
        count++;
    }
}
