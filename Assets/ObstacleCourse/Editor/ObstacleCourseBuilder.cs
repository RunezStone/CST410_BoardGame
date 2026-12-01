using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Convergence > Obstacle Course > Build Scene
//
// Makes Assets/ObstacleCourse/ObstacleCourse.unity: a copy of GamePlay.unity (same characters, same
// click-to-move controller, same camera) set to the Obstacle Course scenario, standing on a Unity Terrain
// sculpted with the terrain API and painted with three blended tiling textures:
//   grass (Hand Painted Grass, Unity Asset Store), plus dirt and rock (seamless textures generated here).
public static class ObstacleCourseBuilder
{
    const string Root = "Assets/ObstacleCourse";
    const string Gen = Root + "/Generated";
    const string ScenePath = Root + "/ObstacleCourse.unity";
    const string ScenarioPath = Root + "/Obstacle Course.asset";
    const string GamePlayPath = "Assets/Ysabelle/GamePlay.unity";
    const string GrassPath = "Assets/Art/Textures/Hand Painted Grass  Texture/Texture/Grass_Base_Color.png";
    const string GrassNormalPath = "Assets/Art/Textures/Hand Painted Grass  Texture/Texture/Grass_Normal.png";

    // Terrain shape (metres). The board is about 10.25 x 15.4 and centred on the origin.
    const float Size = 90f, MaxHeight = 14f, BaseY = -0.12f;
    const float FlatHalfX = 8f, FlatHalfZ = 10.5f;   // flat ground under and around the board
    const int HeightRes = 257, AlphaRes = 256;

    [MenuItem("Convergence/Obstacle Course/Build Scene")]
    public static void Build()
    {
        Directory.CreateDirectory(Gen);

        Texture2D dirt = SaveTexture(MakeSeamless(512, 7, new Color(0.45f, 0.33f, 0.2f), new Color(0.62f, 0.48f, 0.3f), 0.0f), "Dirt_Seamless");
        Texture2D rock = SaveTexture(MakeSeamless(512, 11, new Color(0.36f, 0.36f, 0.38f), new Color(0.62f, 0.61f, 0.6f), 0.35f), "Rock_Seamless");
        Texture2D grass = AssetDatabase.LoadAssetAtPath<Texture2D>(GrassPath);
        Texture2D grassNormal = AssetDatabase.LoadAssetAtPath<Texture2D>(GrassNormalPath);

        TerrainLayer grassLayer = SaveLayer("Grass", grass, grassNormal, 6f);
        TerrainLayer dirtLayer = SaveLayer("Dirt", dirt, null, 4f);
        TerrainLayer rockLayer = SaveLayer("Rock", rock, null, 7f);

        // Save the TerrainData as an asset FIRST: the splat (blend) maps are sub-assets that only persist
        // if they are created after the TerrainData is already in the AssetDatabase.
        AssetDatabase.DeleteAsset(Gen + "/ObstacleCourseTerrain.asset");
        TerrainData data = new TerrainData();
        AssetDatabase.CreateAsset(data, Gen + "/ObstacleCourseTerrain.asset");
        data.heightmapResolution = HeightRes;
        data.alphamapResolution = AlphaRes;
        data.size = new Vector3(Size, MaxHeight, Size);
        data.terrainLayers = new[] { grassLayer, dirtLayer, rockLayer };
        Sculpt(data);
        Paint(data);
        EditorUtility.SetDirty(data);
        AssetDatabase.SaveAssets();

        // Same scene as the board game, so the characters and controls are identical.
        AssetDatabase.DeleteAsset(ScenePath);
        AssetDatabase.CopyAsset(GamePlayPath, ScenePath);
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        GameObject terrainGo = Terrain.CreateTerrainGameObject(data);
        terrainGo.name = "Obstacle Course Terrain";
        terrainGo.transform.position = new Vector3(-Size / 2f, BaseY, -Size / 2f);
        Terrain terrain = terrainGo.GetComponent<Terrain>();
        Shader terrainShader = Shader.Find("Universal Render Pipeline/Terrain/Lit");
        if (terrainShader != null)
        {
            Material mat = new Material(terrainShader);
            AssetDatabase.DeleteAsset(Gen + "/ObstacleCourseTerrain.mat");
            AssetDatabase.CreateAsset(mat, Gen + "/ObstacleCourseTerrain.mat");
            terrain.materialTemplate = mat;
        }

        // Point the scene's GameManager at the Obstacle Course scenario.
        ScenarioConfig scenario = AssetDatabase.LoadAssetAtPath<ScenarioConfig>(ScenarioPath);
        GameManager gm = Object.FindAnyObjectByType<GameManager>();
        var so = new SerializedObject(gm);
        so.FindProperty("editorTestScenario").objectReferenceValue = scenario;
        so.ApplyModifiedPropertiesWithoutUndo();

        // Camera: same free camera, tuned for a bigger play space (faster, can roam over the hills).
        CameraMovement cam = Object.FindAnyObjectByType<CameraMovement>();
        if (cam != null)
        {
            var cs = new SerializedObject(cam);
            cs.FindProperty("flySpeed").floatValue = 8f;
            cs.FindProperty("maxFlySpeed").floatValue = 40f;
            cs.FindProperty("maxHeight").floatValue = 40f;
            cs.FindProperty("boundsMin").vector2Value = new Vector2(-40f, -40f);
            cs.FindProperty("boundsMax").vector2Value = new Vector2(40f, 40f);
            cs.ApplyModifiedPropertiesWithoutUndo();
        }

        EditorSceneManager.SaveScene(scene);
        AddToBuild(ScenePath);
        AssetDatabase.SaveAssets();
        Debug.Log($"Built {ScenePath}: terrain {Size}x{Size} m, {data.terrainLayers.Length} layers, scenario '{scenario?.displayName}'.");
    }

    // ---------------- Terrain ----------------

    // Flat ground under the board, rising into rolling hills and a rocky ridge toward the edges.
    static void Sculpt(TerrainData data)
    {
        int res = data.heightmapResolution;
        float[,] h = new float[res, res];
        for (int zi = 0; zi < res; zi++)
        {
            for (int xi = 0; xi < res; xi++)
            {
                float x = (xi / (res - 1f) - 0.5f) * Size;
                float z = (zi / (res - 1f) - 0.5f) * Size;
                float d = DistanceOutsideFlat(x, z);
                float rise = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((d - 1.5f) / 22f));
                float hills = Mathf.PerlinNoise(x * 0.05f + 31f, z * 0.05f + 17f);
                float ridge = Mathf.PerlinNoise(x * 0.12f + 5f, z * 0.12f + 9f);
                float height = rise * (0.25f + 0.55f * hills + 0.2f * ridge * rise);
                h[zi, xi] = Mathf.Clamp01(height);   // TerrainData heights are [row = z, column = x]
            }
        }
        data.SetHeights(0, 0, h);
    }

    // Grass everywhere, a dirt apron around the board blending out into grass, rock on the steep and high ground.
    // Weights fade into each other, so the textures blend instead of meeting at hard edges.
    static void Paint(TerrainData data)
    {
        int res = data.alphamapResolution;
        float[,,] a = new float[res, res, 3];
        for (int zi = 0; zi < res; zi++)
        {
            for (int xi = 0; xi < res; xi++)
            {
                float u = xi / (res - 1f), v = zi / (res - 1f);
                float x = (u - 0.5f) * Size, z = (v - 0.5f) * Size;
                float d = DistanceOutsideFlat(x, z);

                float steep = data.GetSteepness(u, v);
                float height = data.GetInterpolatedHeight(u, v) / MaxHeight;
                float patch = Mathf.PerlinNoise(x * 0.15f + 70f, z * 0.15f + 40f);

                float dirt = Mathf.Clamp01(1f - (d - 0.5f) / 6f) * 0.85f + Mathf.Clamp01(patch - 0.6f) * 1.5f;
                float rock = Mathf.Clamp01((steep - 18f) / 16f) + Mathf.Clamp01((height - 0.55f) * 3f);
                float grass = 1f;

                float sum = grass + dirt + rock;
                a[zi, xi, 0] = grass / sum;
                a[zi, xi, 1] = dirt / sum;
                a[zi, xi, 2] = rock / sum;
            }
        }
        data.SetAlphamaps(0, 0, a);
    }

    static float DistanceOutsideFlat(float x, float z)
    {
        float dx = Mathf.Max(0f, Mathf.Abs(x) - FlatHalfX);
        float dz = Mathf.Max(0f, Mathf.Abs(z) - FlatHalfZ);
        return Mathf.Sqrt(dx * dx + dz * dz);
    }

    // ---------------- Textures ----------------

    // Tileable value noise: the lattice wraps, so the left edge matches the right and the top matches the bottom.
    static Texture2D MakeSeamless(int size, int seed, Color dark, Color light, float cracks)
    {
        Random.InitState(seed);
        int[] cells = { 4, 8, 16, 32, 64 };
        float[] weights = { 0.35f, 0.25f, 0.18f, 0.12f, 0.1f };
        List<float[,]> lattices = cells.Select(c =>
        {
            float[,] g = new float[c, c];
            for (int i = 0; i < c; i++) for (int j = 0; j < c; j++) g[i, j] = Random.value;
            return g;
        }).ToList();

        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
        Color[] px = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float n = 0f;
                for (int o = 0; o < cells.Length; o++)
                    n += weights[o] * WrapNoise(lattices[o], cells[o], x / (float)size, y / (float)size);
                if (cracks > 0f)
                {
                    float ridge = 1f - Mathf.Abs(WrapNoise(lattices[2], cells[2], x / (float)size, y / (float)size) * 2f - 1f);
                    n -= cracks * Mathf.Pow(ridge, 12f);
                }
                px[y * size + x] = Color.Lerp(dark, light, Mathf.Clamp01(n));
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        return tex;
    }

    static float WrapNoise(float[,] g, int c, float u, float v)
    {
        float fx = u * c, fy = v * c;
        int x0 = Mathf.FloorToInt(fx), y0 = Mathf.FloorToInt(fy);
        float tx = Mathf.SmoothStep(0, 1, fx - x0), ty = Mathf.SmoothStep(0, 1, fy - y0);
        int x1 = (x0 + 1) % c, y1 = (y0 + 1) % c;
        x0 %= c; y0 %= c;
        return Mathf.Lerp(Mathf.Lerp(g[x0, y0], g[x1, y0], tx), Mathf.Lerp(g[x0, y1], g[x1, y1], tx), ty);
    }

    static Texture2D SaveTexture(Texture2D tex, string name)
    {
        string path = $"{Gen}/{name}.png";
        File.WriteAllBytes(path, tex.EncodeToPNG());
        AssetDatabase.ImportAsset(path);
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        imp.wrapMode = TextureWrapMode.Repeat;
        imp.mipmapEnabled = true;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static TerrainLayer SaveLayer(string name, Texture2D diffuse, Texture2D normal, float tile)
    {
        string path = $"{Gen}/{name}.terrainlayer";
        AssetDatabase.DeleteAsset(path);
        TerrainLayer layer = new TerrainLayer { diffuseTexture = diffuse, normalMapTexture = normal, tileSize = new Vector2(tile, tile) };
        AssetDatabase.CreateAsset(layer, path);
        return layer;
    }

    static void AddToBuild(string path)
    {
        var scenes = EditorBuildSettings.scenes.ToList();
        if (!scenes.Any(s => s.path == path)) scenes.Add(new EditorBuildSettingsScene(path, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }

    // ---------------- Batch entry: build, then play-check ----------------

    // Unity.exe -batchmode -projectPath . -executeMethod ObstacleCourseBuilder.BatchBuildAndCheck
    public static void BatchBuildAndCheck()
    {
        Build();
        ObstacleCourseCheck.QuitWhenDone = true;
        RunCheck();
    }

    [MenuItem("Convergence/Obstacle Course/Run Check")]
    public static void RunCheck()
    {
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        ObstacleCourseCheck.Requested = true;
        EditorApplication.isPlaying = true;
    }
}
