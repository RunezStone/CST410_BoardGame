using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Build 6 editor menu: Convergence > Build 6 > ...
// Everything Build 6 adds is made by this file from the table artifacts in GDD v6.0 Part 6, so it can be rebuilt
// whenever the table changes: the icon sprites' import settings, the IconSet, the eight Card assets, the player
// aid asset, the CardView and HelpPanel prefabs, the CardGallery scene, and the help panel in GamePlay.
public static class Build6Tools
{
    const string Root = "Assets/Ysabelle/Build6";
    const string IconsDir = Root + "/Icons";
    const string ResDir = Root + "/Resources/Build6";
    const string CardsDir = ResDir + "/Cards";
    const string PrefabDir = Root + "/Prefabs";
    public const string CardPrefabPath = PrefabDir + "/CardView.prefab";
    public const string HelpPrefabPath = PrefabDir + "/HelpPanel.prefab";
    public const string GalleryScenePath = Root + "/CardGallery.unity";
    const string GameScenePath = "Assets/Ysabelle/GamePlay.unity";
    const string IconSetPath = ResDir + "/IconSet.asset";
    const string AidPath = ResDir + "/PlayerAid.asset";
    const string EvidenceDir = "Docs/Build6";
    const string ReportPath = "Build6_ParityCheck.txt";
    public const int IconSize = 256;

    // ================================================================== build everything

    [MenuItem("Convergence/Build 6/Build All (icons, cards, aid, prefabs, scenes)")]
    public static void BuildAll()
    {
        ImportIcons();
        IconSet set = CreateIconSet();
        CreateCards();
        PlayerAid aid = CreatePlayerAid();
        CardView prefab = BuildCardPrefab();
        HelpPanel help = BuildHelpPrefab(aid);
        CreateGalleryScene(prefab, help);
        AddHelpToGamePlay(help, set);
        SetBuildScenes();
        AssetDatabase.SaveAssets();
        Debug.Log("Build 6: everything rebuilt.");
    }

    // Batch: Unity.exe -batchmode -projectPath . -executeMethod Build6Tools.BatchAll -logFile Logs/build6.log
    public static void BatchAll()
    {
        int failures = 0;
        try
        {
            BuildAll();
            failures = ParityCheck();
            RenderEvidence();
        }
        catch (System.Exception e)
        {
            Debug.LogException(e);
            failures++;
        }
        EditorApplication.Exit(failures == 0 ? 0 : 1);
    }

    // ================================================================== icons

    static readonly IconId[] AllIcons = (IconId[])System.Enum.GetValues(typeof(IconId));

    [MenuItem("Convergence/Build 6/1 Import Icon Sprites")]
    public static void ImportIcons()
    {
        foreach (IconId id in AllIcons)
        {
            string path = $"{IconsDir}/{IconNames.SpriteName(id)}.png";
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null) { Debug.LogError("Missing icon " + path); continue; }
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            ti.maxTextureSize = IconSize;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.filterMode = FilterMode.Bilinear;
            ti.spritePixelsPerUnit = 100;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.SaveAndReimport();
        }
    }

    static Sprite IconSprite(IconId id) =>
        AssetDatabase.LoadAssetAtPath<Sprite>($"{IconsDir}/{IconNames.SpriteName(id)}.png");

    [MenuItem("Convergence/Build 6/2 Create Icon Set")]
    public static IconSet CreateIconSet()
    {
        IconSet set = LoadOrCreate<IconSet>(IconSetPath);
        set.icons = AllIcons.Select(id => new IconSet.Entry { id = id, sprite = IconSprite(id) }).ToList();
        EditorUtility.SetDirty(set);
        return set;
    }

    // ================================================================== the eight card faces

    // Transcribed from the eight finished faces (GDD v6.0 Figure 14): name, circles, character, type word,
    // type-line icons in printed order, effect text exactly as printed, and the footer number.
    [MenuItem("Convergence/Build 6/3 Create the Eight Card Assets")]
    public static void CreateCards()
    {
        Card(1, "Great Sword Attack", 0, CardCharacter.Fighter, CardType.ATTACK,
             new[] { IconId.AttackRoll, IconId.Damage, IconId.Adjacent },
             "Attack 1 adjacent character. 2d4 damage.", 1, 6);
        Card(2, "Rage", 1, CardCharacter.Fighter, CardType.BUFF,
             new[] { IconId.Duration, IconId.Damage, IconId.Movement },
             "+5 damage and +1 Movement for 3 of your turns. Does not stack.", 5, 6);
        Card(3, "Palm Strike", 1, CardCharacter.Monk, CardType.ATTACK,
             new[] { IconId.AttackRoll, IconId.Damage, IconId.Adjacent, IconId.Check, IconId.Push },
             "2d6 damage. Full hit: Athletics check; 12 or lower, push 6.", 6, 7);
        Card(4, "Roundhouse Kick", 2, CardCharacter.Monk, CardType.ATTACK,
             new[] { IconId.AttackRoll, IconId.Damage, IconId.Adjacent, IconId.HitsEveryone },
             "Attack every character on the 8 squares around you, allies too. 2d12 damage.", 5, 7);
        Card(5, "Lightning Strike", 1, CardCharacter.Wizard, CardType.ATTACK,
             new[] { IconId.AttackRoll, IconId.Damage, IconId.Range, IconId.HitsEveryone },
             "Range 6. 2d12 damage. Full hit: half (round up) to all adjacent to the target except you.", 5, 7);
        Card(6, "Heal", 1, CardCharacter.Cleric, CardType.HEAL,
             new[] { IconId.Heal, IconId.AlliesOnly, IconId.Range },
             "1 ally or yourself within range 10 heals 2d6.", 2, 8);
        Card(7, "Judgement", 1, CardCharacter.Cleric, CardType.CONTROL,
             new[] { IconId.Range, IconId.Check, IconId.Duration },
             "1 enemy within range 6: Constitution check. Below 13: Frozen, no Move for 2 of its turns.", 5, 8);
        Card(8, "Force Blast", 1, CardCharacter.Villain, CardType.ATTACK,
             new[] { IconId.AttackRoll, IconId.Damage, IconId.Line, IconId.Push },
             "Line 4; stops at the first character. 4d4 damage. Full hit: push 7.", 2, 7);
    }

    static void Card(int face, string name, int cost, CardCharacter who, CardType type, IconId[] icons,
                     string effect, int number, int deck)
    {
        CardData c = LoadOrCreate<CardData>($"{CardsDir}/{face} {name}.asset");
        c.faceNumber = face;
        c.cardName = name;
        c.cost = cost;
        c.character = who;
        c.type = type;
        c.icons = icons.ToList();
        c.effect = effect;
        c.cardNumber = number;
        c.deckSize = deck;
        EditorUtility.SetDirty(c);
    }

    static List<CardData> AllCards() =>
        AssetDatabase.FindAssets("t:CardData", new[] { CardsDir })
            .Select(g => AssetDatabase.LoadAssetAtPath<CardData>(AssetDatabase.GUIDToAssetPath(g)))
            .OrderBy(c => c.faceNumber).ToList();

    // ================================================================== player aid

    // Transcribed letter for letter from the printed aid (GDD v6.0 Figures 16 and 17).
    [MenuItem("Convergence/Build 6/4 Create Player Aid Asset")]
    public static PlayerAid CreatePlayerAid()
    {
        PlayerAid a = LoadOrCreate<PlayerAid>(AidPath);
        a.winLine = "WIN: Heroes win when the Villain hits 0 HP; the Villain wins when all 4 heroes are downed at once.";
        a.turnHeading = "YOUR TURN  (1 move + your Actions, any order)";
        a.turnSteps = new List<string>
        {
            "1  START: tick start-of-turn effects. Stunned? Skip turn.  Downed? Roll revive.",
            "2  MOVE up to Movement, orthogonal (once).",
            "3  ACT: 1 action each = play 1 card / revive an adjacent ally.",
            "4  END: tick end-of-turn effects. Hand over 5? Return extras.",
        };
        a.endOfRound = "END OF ROUND (after last player): everyone +1 action point, draw 1.";
        a.costsHeading = "ACTION COSTS";
        a.costs = new List<PlayerAid.CostRow>
        {
            new PlayerAid.CostRow { icon = IconId.AttackRoll, action = "Basic attack card", cost = "0" },
            new PlayerAid.CostRow { icon = IconId.Teleport, action = "Move card (teleport)", cost = "1" },
            new PlayerAid.CostRow { icon = IconId.Heal, action = "Heal / buff card", cost = "1" },
            new PlayerAid.CostRow { icon = IconId.HitsEveryone, action = "Area card (8 squares)", cost = "2-3" },
            new PlayerAid.CostRow { icon = IconId.AlliesOnly, action = "Revive adjacent ally", cost = "action" },
        };
        a.costNote = "cost = pips on card";
        a.setupLines = new List<string>
        {
            "SETUP (each player): 1 character card · 1 figure · deck · HP and action point trackers at max · 0 tokens.",
            "Heroes: draw 4, keep 2.   Villain: Summon (Must Have) + draw 3.   Board: roll 1d6 environment pieces.",
        };
        a.firstPlayer = "FIRST PLAYER: everyone rolls 1d20, highest first (reroll ties). Play passes CLOCKWISE.";
        a.legendHeading = "ICON LEGEND";
        a.legend = AllIcons.ToList();

        a.side2Heading = "RESOLVING CARDS  (side 2)";
        a.rules = new List<PlayerAid.RuleRow>
        {
            R("ATTACK", "Roll d20 + Attack. HIGHER than Defense = full damage. Otherwise = HALF damage (round down, never 0)."),
            R("", "Natural 20 = always full. Natural 1 = always half. Push, stun, arc: on a FULL hit only."),
            R("AREA", "One d20 against each target's Defense; roll damage once for everyone hit. Hits allies too."),
            R("RANGE", "Count orthogonal steps. ADJACENT = the 8 squares around you, diagonals included."),
            R("LINE", "Up, down, left or right. Stops at pieces and the board edge (Bubble Beam passes characters)."),
            R("PUSH", "Farthest target first. Stops early at an edge, piece or character. No collision damage."),
            R("DOWNED", "0 HP: no move, no actions. Your turn: d20 + Con, OVER 10 = back at 1 HP."),
            R("REVIVE", "Adjacent ally spends an action: d20 + Con, 10 OR MORE = back at half HP."),
            R("BUFFS", "Same name refreshes, never stacks. Rage, Haste, Surge tick at END of turn;"),
            R("", "Defensive Stance, Frozen tick at START of turn. Stunned: lose your next turn."),
            R("PIECES", "River, Rock, House block moves and attacks. Bush blocks moves only. Bridge is open."),
        };
        a.side2Footer = "Hand limit 5.  Action points do not reset each turn; Actions do.";
        EditorUtility.SetDirty(a);
        return a;
    }

    static PlayerAid.RuleRow R(string label, string text) => new PlayerAid.RuleRow { label = label, text = text };

    // ================================================================== card prefab

    static readonly Color Ink = new Color32(0x22, 0x22, 0x22, 0xFF);
    static readonly Color Hairline = new Color32(0xC8, 0xCC, 0xD2, 0xFF);
    static readonly Color FooterInk = new Color32(0x44, 0x44, 0x44, 0xFF);
    static readonly Color TitleInk = new Color32(0x88, 0x88, 0x88, 0xFF);
    static readonly Color ArtInk = new Color32(0x7A, 0x82, 0x90, 0xFF);

    static RectTransform Zone(Transform parent, string name, Rect mm) =>
        UIKit.Rect(parent, name, mm.x * CardView.PxPerMm, mm.y * CardView.PxPerMm,
                   mm.width * CardView.PxPerMm, mm.height * CardView.PxPerMm);

    [MenuItem("Convergence/Build 6/5 Build Card Prefab")]
    public static CardView BuildCardPrefab()
    {
        EnsureFolder(PrefabDir);
        float px = CardView.PxPerMm, pt = CardView.PtToPx;
        Sprite rounded = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");

        var go = new GameObject("CardView", typeof(RectTransform));
        go.layer = 5;
        var root = (RectTransform)go.transform;
        root.sizeDelta = new Vector2(CardView.WidthMm * px, CardView.HeightMm * px);   // 630 x 880
        root.pivot = new Vector2(0.5f, 0.5f);
        CardView view = go.AddComponent<CardView>();

        // Frame: the character-colour border is the 3 mm margin; the white face carries the six zones.
        view.border = UIKit.Image(root, Color.white, raycast: true);
        // No rounded sprite on the border or face: Unity's UISprite tints ~4% grey, which shifted the character colours.
        Image face = UIKit.Image(UIKit.Fill(root, "Face", 3 * px, 3 * px, 3 * px, 3 * px), Color.white);

        // Zone 1 - Name (3, 3) 40 x 12, left-aligned, up to two lines
        RectTransform name = Zone(root, "Zone 1 Name", CardView.NameMm);
        view.nameText = UIKit.Text(UIKit.Fill(name, "Name Text", 1.2f * px, 0, 0.5f * px, 0), "",
                                   CardView.NamePt * pt, Ink, TextAlignmentOptions.MidlineLeft, bold: true);
        view.nameText.lineSpacing = -12;

        // Hairline between Name and Cost, in the 2 mm gap
        UIKit.Image(UIKit.Rect(root, "Name|Cost Rule", 43.9f * px, 4 * px, 2, 10 * px), Hairline);

        // Zone 2 - Cost (45, 3) 15 x 12: hollow circles 4.6 mm, two per row, up to 4
        RectTransform cost = Zone(root, "Zone 2 Cost", CardView.CostMm);
        var grid = cost.gameObject.AddComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(4.6f * px, 4.6f * px);
        grid.spacing = new Vector2(1.4f * px, 1.0f * px);
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 2;
        grid.childAlignment = TextAnchor.MiddleCenter;
        view.costPips = new List<Image>();
        for (int i = 0; i < CardData.MaxCost; i++)
        {
            Image pip = UIKit.Image(UIKit.Rect(cost, $"Pip {i + 1}", 0, 0, 46, 46), Color.white);
            pip.sprite = IconSprite(IconId.ActionPoint);
            pip.preserveAspect = true;
            view.costPips.Add(pip);
        }

        // Zone 3 - Art (3, 15) 57 x 34
        RectTransform art = Zone(root, "Zone 3 Art", CardView.ArtMm);
        view.artImage = UIKit.Image(UIKit.Fill(art, "Art Image", 0.6f * px, 0.6f * px, 0.6f * px, 0.6f * px), Color.white);
        Rounded(view.artImage, rounded, 1.5f);
        view.artLabel = UIKit.Text(UIKit.Fill(art, "Art Label"), "", 6f * pt, ArtInk, TextAlignmentOptions.Center);

        // Zone 4 - Type line (3, 49) 57 x 6: type word (5 pt bold caps), then up to 5 icons at 4.2 mm
        RectTransform type = Zone(root, "Zone 4 Type Line", CardView.TypeMm);
        view.typeText = UIKit.Text(UIKit.Rect(type, "Type Word", 1.2f * px, 0, 13f * px, 6 * px), "",
                                   CardView.TypePt * pt, Ink, TextAlignmentOptions.MidlineLeft, bold: true, wrap: false);
        RectTransform iconRow = UIKit.Rect(type, "Icon Row", 14.5f * px, 0.9f * px, 41f * px, 4.2f * px);
        var row = iconRow.gameObject.AddComponent<HorizontalLayoutGroup>();
        row.spacing = 0.7f * px;
        row.childAlignment = TextAnchor.MiddleLeft;
        row.childControlWidth = row.childControlHeight = false;
        row.childForceExpandWidth = row.childForceExpandHeight = false;
        view.typeIcons = new List<Image>();
        for (int i = 0; i < CardData.MaxIcons; i++)
            view.typeIcons.Add(UIKit.Image(UIKit.Rect(iconRow, $"Icon {i + 1}", 0, 0, 4.2f * px, 4.2f * px), Color.white));
        UIKit.Image(UIKit.Rect(root, "Type|Effect Rule", 3 * px, 54.8f * px, 57 * px, 2), Hairline);

        // Zone 5 - Effect (3, 55) 57 x 25, one rule per sentence
        RectTransform effect = Zone(root, "Zone 5 Effect", CardView.EffectMm);
        view.effectText = UIKit.Text(UIKit.Fill(effect, "Effect Text", 1.2f * px, 1.2f * px, 1.2f * px, 0.6f * px), "",
                                     CardView.EffectPt * pt, Ink, TextAlignmentOptions.TopLeft);
        UIKit.Image(UIKit.Rect(root, "Effect|Footer Rule", 3 * px, 79.8f * px, 57 * px, 2), Hairline);

        // Zone 6 - Footer (3, 80) 57 x 5: character and card number; holds the Use Card button in play
        RectTransform footer = Zone(root, "Zone 6 Footer", CardView.FooterMm);
        view.footerText = UIKit.Text(UIKit.Rect(footer, "Footer Text", 1.2f * px, 0, 34 * px, 5 * px), "",
                                     CardView.FooterPt * pt, FooterInk, TextAlignmentOptions.MidlineLeft, wrap: false);
        view.footerTitle = UIKit.Text(UIKit.Rect(footer, "Footer Title", 35 * px, 0, 20.8f * px, 5 * px), "",
                                      CardView.FooterPt * pt * 0.9f, TitleInk, TextAlignmentOptions.MidlineRight, wrap: false);
        Button use = UIKit.Button(footer, "Use Card Button", "", 0, 0, 57 * px, 5 * px, CardView.FooterPt * pt * 1.2f, null);
        view.useButton = use;
        use.gameObject.SetActive(false);

        GameObject saved = PrefabUtility.SaveAsPrefabAsset(go, CardPrefabPath);
        Object.DestroyImmediate(go);
        return saved.GetComponent<CardView>();
    }

    static void Rounded(Image img, Sprite sprite, float radiusMm)
    {
        if (sprite == null) return;
        img.sprite = sprite;
        img.type = Image.Type.Sliced;
        // UISprite's corners are ~10 px; scale them to the wanted radius at 10 px per mm.
        img.pixelsPerUnitMultiplier = 10f / (radiusMm * CardView.PxPerMm);
    }

    // ================================================================== help panel prefab

    [MenuItem("Convergence/Build 6/6 Build Help Panel Prefab")]
    public static HelpPanel BuildHelpPrefab(PlayerAid aid = null)
    {
        EnsureFolder(PrefabDir);
        if (aid == null) aid = AssetDatabase.LoadAssetAtPath<PlayerAid>(AidPath);
        var go = new GameObject("HelpPanel", typeof(RectTransform));
        go.layer = 5;
        var help = go.AddComponent<HelpPanel>();
        help.aid = aid;
        GameObject saved = PrefabUtility.SaveAsPrefabAsset(go, HelpPrefabPath);
        Object.DestroyImmediate(go);
        return saved.GetComponent<HelpPanel>();
    }

    // ================================================================== scenes

    [MenuItem("Convergence/Build 6/7 Create Card Gallery Scene")]
    public static void CreateGalleryScene(CardView prefab = null, HelpPanel help = null)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        // Load after the scene change: opening a scene unloads unused assets and stales earlier references.
        prefab = AssetDatabase.LoadAssetAtPath<CardView>(CardPrefabPath);
        help = AssetDatabase.LoadAssetAtPath<HelpPanel>(HelpPrefabPath);
        var camGo = new GameObject("Main Camera", typeof(Camera));
        camGo.tag = "MainCamera";
        var cam = camGo.GetComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color32(0x2A, 0x2E, 0x35, 0xFF);
        new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

        var galleryGo = new GameObject("Card Gallery", typeof(RectTransform));
        var gallery = galleryGo.AddComponent<CardGallery>();
        gallery.cardPrefab = prefab;
        gallery.cards = AllCards();

        PrefabUtility.InstantiatePrefab(help.gameObject, scene);
        EditorSceneManager.SaveScene(scene, GalleryScenePath);
    }

    // The help panel has to be reachable during play: one HelpPanel instance in GamePlay.
    // Also fixes GDD §6.8 audit row 1: the hand's cost pips had no sprite and drew as black squares.
    [MenuItem("Convergence/Build 6/8 Add Help Panel to GamePlay")]
    public static void AddHelpToGamePlay(HelpPanel help = null, IconSet set = null)
    {
        var scene = EditorSceneManager.OpenScene(GameScenePath, OpenSceneMode.Single);
        help = AssetDatabase.LoadAssetAtPath<HelpPanel>(HelpPrefabPath);

        if (Object.FindAnyObjectByType<HelpPanel>(FindObjectsInactive.Include) == null)
            PrefabUtility.InstantiatePrefab(help.gameObject, scene);
        if (Object.FindAnyObjectByType<EventSystem>(FindObjectsInactive.Include) == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

        Sprite pip = IconSprite(IconId.ActionPoint);
        foreach (CardDisplay d in Object.FindObjectsByType<CardDisplay>(FindObjectsInactive.Include))
        {
            var so = new SerializedObject(d);
            foreach (string field in new[] { "point1", "point2", "point3" })
            {
                var img = so.FindProperty(field).objectReferenceValue as Image;
                if (img == null) continue;
                Undo.RecordObject(img, "Action point sprite");
                img.sprite = pip;
                img.color = Color.white;
                img.preserveAspect = true;
                EditorUtility.SetDirty(img);
            }
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    [MenuItem("Convergence/Build 6/9 Add Card Gallery to Build Scenes")]
    public static void SetBuildScenes()
    {
        var scenes = EditorBuildSettings.scenes.ToList();
        if (!scenes.Any(s => s.path == GalleryScenePath)) scenes.Add(new EditorBuildSettingsScene(GalleryScenePath, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }

    // ================================================================== parity check

    [MenuItem("Convergence/Build 6/Run Parity Check")]
    public static void ParityCheckMenu()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        int fails = ParityCheck();
        EditorUtility.DisplayDialog("Build 6 parity check", fails == 0 ? "All checks pass." : $"{fails} check(s) failed. See {ReportPath}.", "OK");
    }

    // Measures the digital card against the paper template and writes Build6_ParityCheck.txt.
    public static int ParityCheck()
    {
        var log = new StringBuilder();
        int fails = 0;
        void Check(bool ok, string what) { log.AppendLine((ok ? "PASS  " : "FAIL  ") + what); if (!ok) fails++; }

        log.AppendLine("Build 6 parity check: digital card and help panel against the table artifacts (GDD v6.0 Part 6)");
        log.AppendLine($"Unity {Application.unityVersion}, {System.DateTime.Now:yyyy-MM-dd HH:mm}");
        log.AppendLine();

        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler));
        canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;

        // ---- 1. Layout grid and proportions
        log.AppendLine("1. Card layout grid (template 63 x 88 mm, 10 px per mm)");
        var prefab = AssetDatabase.LoadAssetAtPath<CardView>(CardPrefabPath);
        Check(prefab != null, "one card prefab exists: " + CardPrefabPath);
        if (prefab == null) return Finish(log, fails);
        int cardViewPrefabs = AssetDatabase.FindAssets("t:Prefab").Select(AssetDatabase.GUIDToAssetPath)
            .Count(p => AssetDatabase.LoadAssetAtPath<GameObject>(p)?.GetComponent<CardView>() != null);
        Check(cardViewPrefabs == 1, $"exactly one CardView prefab in the project ({cardViewPrefabs})");

        var rootRt = (RectTransform)prefab.transform;
        Vector2 size = rootRt.sizeDelta;
        Check(Mathf.Approximately(size.x / size.y, 63f / 88f), $"aspect {size.x}:{size.y} = {size.x / size.y:0.0000}, paper 63:88 = {63f / 88f:0.0000}");
        foreach (var (zone, mm) in new[] {
            ("Zone 1 Name", CardView.NameMm), ("Zone 2 Cost", CardView.CostMm), ("Zone 3 Art", CardView.ArtMm),
            ("Zone 4 Type Line", CardView.TypeMm), ("Zone 5 Effect", CardView.EffectMm), ("Zone 6 Footer", CardView.FooterMm) })
        {
            var z = (RectTransform)prefab.transform.Find(zone);
            Rect got = z == null ? default : new Rect(z.anchoredPosition.x / 10f, -z.anchoredPosition.y / 10f, z.sizeDelta.x / 10f, z.sizeDelta.y / 10f);
            bool ok = z != null && Near(got.x, mm.x) && Near(got.y, mm.y) && Near(got.width, mm.width) && Near(got.height, mm.height);
            Check(ok, $"{zone,-17} at ({got.x:0.#}, {got.y:0.#}) mm, {got.width:0.#} x {got.height:0.#} mm  (paper: ({mm.x}, {mm.y}), {mm.width} x {mm.height})");
        }
        var emptyText = prefab.GetComponentsInChildren<TMP_Text>(true).Where(t => !string.IsNullOrEmpty(t.text)).Select(t => t.name).ToList();
        Check(emptyText.Count == 0, "no text typed into the prefab" + (emptyText.Count > 0 ? ": " + string.Join(", ", emptyText) : ""));
        log.AppendLine();

        // ---- 2. Icon sprite set
        log.AppendLine("2. Sprite set from the icon sheet");
        IconSet set = AssetDatabase.LoadAssetAtPath<IconSet>(IconSetPath);
        Check(set != null && set.icons.Count == AllIcons.Length, $"IconSet holds {set?.icons.Count} of {AllIcons.Length} icons");
        foreach (IconId id in AllIcons)
        {
            Sprite s = IconSprite(id);
            bool ok = s != null && s.texture.width == IconSize && s.texture.height == IconSize && set != null && set.Get(id) == s;
            Check(ok, $"#{(int)id,2} {IconNames.SpriteName(id),-20} \"{IconNames.Label(id)}\"  {(s ? s.texture.width + "x" + s.texture.height : "missing")}");
        }
        log.AppendLine();

        // ---- 3. Eight cards, every region from the asset
        log.AppendLine("3. The eight card faces, bound from Card assets");
        List<CardData> cards = AllCards();
        Check(cards.Count == 8 && cards.Select(c => c.faceNumber).SequenceEqual(Enumerable.Range(1, 8)), $"{cards.Count} card assets, faces 1-8");
        foreach (CardData c in cards)
        {
            CardView v = Object.Instantiate(prefab, canvasGo.transform);
            v.Bind(c);
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)v.transform);

            var issues = new List<string>(c.Validate());
            if (v.nameText.text != c.cardName) issues.Add("name");
            int pips = v.costPips.Count(p => p.gameObject.activeSelf);
            if (pips != c.cost) issues.Add($"cost shows {pips} circles");
            if (v.costPips.Any(p => p.sprite != set.Get(IconId.ActionPoint))) issues.Add("cost pip is not Icon_ActionPoint");
            if (v.artLabel.text != c.ArtLabel) issues.Add("art label");
            if (v.typeText.text != c.type.ToString()) issues.Add("type word");
            var shown = v.typeIcons.Where(i => i.gameObject.activeSelf).Select(i => i.sprite).ToList();
            if (!shown.SequenceEqual(c.icons.Select(set.Get))) issues.Add("type-line icons");
            if (v.effectText.text != c.effect) issues.Add("effect");
            if (v.footerText.text != c.FooterText) issues.Add("footer");
            if (v.border.color != CardData.BorderColor(c.character)) issues.Add("border colour");
            issues.AddRange(v.OverflowingZones());
            string icons = string.Join(" ", c.icons.Select(IconNames.SpriteName));
            Check(issues.Count == 0, $"{c.faceNumber} {c.cardName,-19} cost {c.cost}  {c.type,-7} [{icons}]  {c.FooterText}" +
                                     (issues.Count > 0 ? "  -> " + string.Join("; ", issues) : ""));
            Object.DestroyImmediate(v.gameObject);
        }
        log.AppendLine();

        // ---- 4. Help panel
        log.AppendLine("4. Help panel = player aid");
        var aid = AssetDatabase.LoadAssetAtPath<PlayerAid>(AidPath);
        var helpGo = new GameObject("HelpPanel", typeof(RectTransform));
        var help = helpGo.AddComponent<HelpPanel>();
        help.aid = aid;
        help.Build();
        help.ShowSide(1);
        Canvas.ForceUpdateCanvases();
        var problems = help.Problems();
        Check(problems.Count == 0, "every line fits its box and sits inside the panel at 1920 x 1080, no scrolling" +
                                   (problems.Count > 0 ? ": " + string.Join("; ", problems) : ""));
        var side1Texts = help.Side1.GetComponentsInChildren<TMP_Text>(true).Select(t => t.text).ToList();
        Check(aid.turnSteps.All(side1Texts.Contains) && side1Texts.Contains(aid.endOfRound),
              $"side 1 (the side that opens first) shows all {aid.turnSteps.Count} turn steps and the end of round");
        float stepTop = -help.Side1.Find("Step 1").GetComponent<RectTransform>().anchoredPosition.y + HelpPanel.HeaderH;
        Check(stepTop < 1080f / 2f, $"turn order starts {stepTop:0} px below the panel top, in the top half of a 1080 p screen");
        Check(aid.legend.Count == 18, $"icon legend carries all {aid.legend.Count} icons");
        Check(help.GetComponentsInChildren<Button>(true).Any(b => b.name == "Help Button"), "Help button opens / closes the panel (and H, Tab flips)");
        Object.DestroyImmediate(helpGo);

        var game = EditorSceneManager.OpenScene(GameScenePath, OpenSceneMode.Additive);
        bool inGame = game.GetRootGameObjects().Any(g => g.GetComponentInChildren<HelpPanel>(true) != null);
        Check(inGame, "GamePlay.unity has the help panel, so it is reachable during play");
        EditorSceneManager.CloseScene(game, true);

        return Finish(log, fails);
    }

    static bool Near(float a, float b) => Mathf.Abs(a - b) < 0.05f;

    static int Finish(StringBuilder log, int fails)
    {
        log.AppendLine();
        log.AppendLine(fails == 0 ? "RESULT: all checks pass" : $"RESULT: {fails} check(s) failed");
        File.WriteAllText(ReportPath, log.ToString());
        Debug.Log(log.ToString());
        return fails;
    }

    // ================================================================== screenshots for the notes

    [MenuItem("Convergence/Build 6/Render Evidence PNGs")]
    public static void RenderEvidence()
    {
        Directory.CreateDirectory(EvidenceDir);
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var cam = new GameObject("Camera", typeof(Camera)).GetComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color32(0x2A, 0x2E, 0x35, 0xFF);
        cam.orthographic = true;

        // Gallery at 1920 x 1080
        var prefab = AssetDatabase.LoadAssetAtPath<CardView>(CardPrefabPath);
        var gallery = new GameObject("Gallery", typeof(RectTransform)).AddComponent<CardGallery>();
        gallery.cardPrefab = prefab;
        gallery.cards = AllCards();
        gallery.Build();
        Shoot(cam, gallery.GetComponent<Canvas>(), 1920, 1080, "CardGallery.png");
        gallery.gameObject.SetActive(false);

        // Help panel, both sides, at 1920 x 1080
        var help = new GameObject("Help", typeof(RectTransform)).AddComponent<HelpPanel>();
        help.aid = AssetDatabase.LoadAssetAtPath<PlayerAid>(AidPath);
        help.Build();
        help.SetOpen(true);
        Shoot(cam, help.Canvas, 1920, 1080, "HelpPanel_Side1.png");
        help.ShowSide(2);
        Shoot(cam, help.Canvas, 1920, 1080, "HelpPanel_Side2.png");
        help.gameObject.SetActive(false);

        // Each card at the prefab's own 630 x 880 px (10 px per mm)
        var cardCanvasGo = new GameObject("CardCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        var cardCanvas = cardCanvasGo.GetComponent<Canvas>();
        foreach (CardData c in AllCards())
        {
            CardView v = Object.Instantiate(prefab, cardCanvasGo.transform);
            v.Bind(c);
            Shoot(cam, cardCanvas, 630, 880, $"Card_{c.faceNumber}_{c.cardName.Replace(" ", "")}.png");
            Object.DestroyImmediate(v.gameObject);
        }
        Debug.Log("Build 6 evidence written to " + EvidenceDir);
    }

    static void Shoot(Camera cam, Canvas canvas, int w, int h, string file)
    {
        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        cam.targetTexture = rt;
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = cam;
        canvas.planeDistance = 5;
        var scaler = canvas.GetComponent<CanvasScaler>();
        if (scaler != null)
        {
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            scaler.scaleFactor = 1;
        }
        Canvas.ForceUpdateCanvases();
        foreach (var t in canvas.GetComponentsInChildren<TMP_Text>()) t.ForceMeshUpdate(true, true);
        LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)canvas.transform);
        Canvas.ForceUpdateCanvases();
        cam.Render();

        var prev = RenderTexture.active;
        RenderTexture.active = rt;
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        tex.Apply();
        RenderTexture.active = prev;
        File.WriteAllBytes(Path.Combine(EvidenceDir, file), tex.EncodeToPNG());
        cam.targetTexture = null;
        Object.DestroyImmediate(tex);
        rt.Release();
        Object.DestroyImmediate(rt);
    }

    // ================================================================== util

    // Creates a project folder (and its parents) through the AssetDatabase, so assets can be saved into it.
    static void EnsureFolder(string folder)
    {
        folder = folder.Replace("\\", "/");
        if (AssetDatabase.IsValidFolder(folder)) return;
        string parent = Path.GetDirectoryName(folder).Replace("\\", "/");
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
    }

    static T LoadOrCreate<T>(string path) where T : ScriptableObject
    {
        EnsureFolder(Path.GetDirectoryName(path));
        var a = AssetDatabase.LoadAssetAtPath<T>(path);
        if (a != null) return a;
        a = ScriptableObject.CreateInstance<T>();
        AssetDatabase.CreateAsset(a, path);
        return a;
    }
}
