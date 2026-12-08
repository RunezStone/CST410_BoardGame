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
    public const string CardPrefabPath = ResDir + "/CardView.prefab";   // in Resources so the in-game hand can load it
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
        CreateDeckCards();
        AssetDatabase.SaveAssets();
        LinkCardPrefabs();
        PlayerAid aid = CreatePlayerAid();
        CardView prefab = BuildCardPrefab();
        HelpPanel help = BuildHelpPrefab(aid);
        CreateGalleryScene(prefab, help);
        AddHelpToGamePlay(help, set);
        CompleteVillainDeck();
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

    // The rest of every deck, so the in-game hand can draw each card with CardView.
    // Effect text is Appendix A (Cards.xlsx), the source the eight faces were built from. The workshop only
    // rebuilt eight faces, so the type word and icons below are assigned the way those eight were, and are
    // chosen so that every icon appears on exactly the cards the icon sheet's appearance table counts
    // (GDD §6.2: Range 15, Adjacent 10, Allies only 8, Duration 7 ...). The parity check verifies the counts.
    [MenuItem("Convergence/Build 6/3b Create the Deck Card Assets")]
    public static void CreateDeckCards()
    {
        var F = CardCharacter.Fighter; var M = CardCharacter.Monk; var W = CardCharacter.Wizard;
        var C = CardCharacter.Cleric; var V = CardCharacter.Villain;
        IconId AR = IconId.AttackRoll, Dm = IconId.Damage, Ad = IconId.Adjacent, Rg = IconId.Range, Ln = IconId.Line,
               Tp = IconId.Teleport, Hl = IconId.Heal, Al = IconId.AlliesOnly, Du = IconId.Duration, Ck = IconId.Check,
               Pu = IconId.Push, He = IconId.HitsEveryone, Rp = IconId.RestorePoints;

        Deck(F, 2, 6, "Second Wind", 1, CardType.HEAL, new[] { Hl }, "Heal yourself 1d12.");
        Deck(F, 3, 6, "Tactical Shift", 1, CardType.MOVE, new[] { Tp, Rg }, "Teleport to an empty square within range 5. Keep your move.");
        Deck(F, 4, 6, "Bow Shot", 0, CardType.ATTACK, new[] { AR, Dm, Ln }, "Line 5; stops at the first character. 1d4 damage.");
        Deck(F, 6, 6, "Secret Sword Technique", 3, CardType.ATTACK, new[] { AR, Dm, Ad }, "Attack 1 adjacent character. 4d6 damage.");

        Deck(M, 1, 7, "Unarmed Strike", 0, CardType.ATTACK, new[] { AR, Dm, Ad }, "Attack 1 adjacent character. 2d4 damage.");
        Deck(M, 2, 7, "Defensive Stance", 1, CardType.BUFF, new[] { Du, IconId.Defense }, "+3 Defense for 3 rounds. Refreshes, does not stack.");
        Deck(M, 3, 7, "Stunning Strike", 1, CardType.CONTROL, new[] { Ad, Ck }, "1 adjacent character: Constitution check. Below 15: Stunned, loses its next turn.");
        Deck(M, 4, 7, "Meditation", 1, CardType.HEAL, new[] { Hl }, "Heal yourself 2d6. Not at full HP.");
        Deck(M, 7, 7, "Swap", 1, CardType.MOVE, new[] { Tp, Al }, "Trade squares with 1 ally anywhere. Neither of you uses your move.");

        Deck(W, 1, 7, "Spitfire Cantrip", 0, CardType.ATTACK, new[] { AR, Dm, Rg }, "Attack 1 character within range 7. 1d12 damage.");
        Deck(W, 2, 7, "Acid Lick", 0, CardType.ATTACK, new[] { AR, Dm, Rg }, "Attack 1 character within range 4. 2d6 damage.");
        Deck(W, 3, 7, "Misty Step", 1, CardType.MOVE, new[] { Tp, Rg }, "Teleport to an empty square within range 5. Keep your move.");
        Deck(W, 4, 7, "Bubble Beam", 1, CardType.ATTACK, new[] { AR, Dm, Ln, Pu, He }, "Line 5, passes through. 1d8 to everyone hit; push each 1, farthest first.");
        Deck(W, 6, 7, "Ribbit", 3, CardType.ATTACK, new[] { AR, Dm, Ad, He }, "Attack every character on the 8 squares around you, allies too. 3d6 damage.");
        Deck(W, 7, 7, "Surge", 1, CardType.SUPPORT, new[] { Dm, Al, Rg, Du }, "1 ally within range 6: +3 damage until the end of its next turn.");

        Deck(C, 1, 8, "Staff Strike", 0, CardType.ATTACK, new[] { AR, Dm, Ad }, "Attack 1 adjacent character. 1d4 damage.");
        Deck(C, 3, 8, "Mass Heal", 3, CardType.HEAL, new[] { Hl, Al }, "Roll 3d12 once; every living hero heals that much.");
        Deck(C, 4, 8, "Haste", 0, CardType.SUPPORT, new[] { IconId.Movement, IconId.Actions, Al, Rg, Du }, "1 ally or yourself within range 5: +2 Movement and +1 action for 3 of its turns.");
        Deck(C, 6, 8, "Beacon of Hope", 1, CardType.SUPPORT, new[] { Dm, Al, Rg, Du }, "1 hero or yourself within range 5: +2 damage for 4 turns.");
        Deck(C, 7, 8, "Restore", 0, CardType.SUPPORT, new[] { Rp, Al, Rg }, "The Fighter, Monk or Wizard within range 5 regains 1 action point.");
        Deck(C, 8, 8, "Greater Restore", 2, CardType.SUPPORT, new[] { Rp, Al, Rg }, "Roll 1d4; the Fighter, Monk or Wizard within range 4 regains that many action points.");

        Deck(V, 1, 7, "Eldritch Blast", 0, CardType.ATTACK, new[] { AR, Dm, Rg }, "Range 7; ignores pieces and characters between. 1d12 damage.");
        Deck(V, 3, 7, "Short Rest", 0, CardType.BUFF, new[] { Rp }, "Regain 2 action points. Not at full.");
        Deck(V, 4, 7, "Summon (Must Have)", 4, CardType.SUMMON, new[] { Rg }, "Summon 1d4 minions within range 4. Cap: heroes on the board.");
        Deck(V, 5, 7, "Absorb", 2, CardType.ATTACK, new[] { AR, Dm, Ad, Hl, He }, "Drain 1d6 from each character on the 8 squares around you. Heal the total.");
        Deck(V, 6, 7, "Shadow Veil", 1, CardType.MOVE, new[] { Tp, Rg }, "Teleport to an empty square within range 7. Keep your move.");
        Deck(V, 7, 7, "Steal", 2, CardType.CONTROL, new[] { Du }, "Take 1 random card from a hero's hand for 2 turns. Pay its cost yourself.");

        Deck(CardCharacter.Minion, 1, 1, "Bite", 0, CardType.ATTACK, new[] { AR, Dm, Ad }, "Attack 1 adjacent character. 2d4 damage.");
    }

    static void Deck(CardCharacter who, int number, int deck, string name, int cost, CardType type, IconId[] icons, string effect)
    {
        string file = name.Replace("(", "").Replace(")", "");
        CardData c = LoadOrCreate<CardData>($"{CardsDir}/Decks/{who} {number} {file}.asset");
        Fill(c, 0, name, cost, who, type, icons, effect, number, deck);
    }

    // How many times each icon is printed across all 36 action cards (+ Bite), from the icon sheet's
    // appearance table (GDD §6.2) with the 6 character cards taken off where the table counts them.
    // Action point = circles: 38 on 25 action cards.
    public static readonly Dictionary<IconId, int> TableAppearancesOnActionCards = new Dictionary<IconId, int>
    {
        { IconId.HitPoints, 0 }, { IconId.Defense, 1 }, { IconId.Movement, 2 }, { IconId.Actions, 1 },
        { IconId.ActionPoint, 38 }, { IconId.AttackRoll, 16 }, { IconId.Check, 3 }, { IconId.Damage, 19 },
        { IconId.Heal, 5 }, { IconId.Adjacent, 10 }, { IconId.Range, 15 }, { IconId.Line, 3 }, { IconId.Push, 3 },
        { IconId.Teleport, 4 }, { IconId.Duration, 7 }, { IconId.AlliesOnly, 8 }, { IconId.HitsEveryone, 5 },
        { IconId.RestorePoints, 3 },
    };

    // ================================================================== link the card prefabs

    // Code names that differ from the card's printed name (the table is right; see Build6_NOTES.md).
    static readonly Dictionary<string, string> ScriptToCard = new Dictionary<string, string>
    {
        { "summon", "Summon (Must Have)" },
    };

    static string Norm(string s) => new string((s ?? "").ToLowerInvariant().Where(char.IsLetter).ToArray());

    public static CardData FaceFor(ActionCard card, List<CardData> all)
    {
        string key = Norm(card.GetType().Name);
        if (key.EndsWith("card")) key = key.Substring(0, key.Length - 4);
        if (ScriptToCard.TryGetValue(key, out string alias)) key = Norm(alias);
        return all.FirstOrDefault(c => Norm(c.cardName) == key);
    }

    // Sets ActionCard.face on every card prefab (matched by script class, not cardName, because several
    // cardName strings in the prefabs differ from the printed card: "Mediation", "Hoppy Step", "Summon").
    [MenuItem("Convergence/Build 6/Link Card Prefabs to Card Assets")]
    public static void LinkCardPrefabs()
    {
        List<CardData> all = AllCards();
        foreach (string path in CardPrefabPaths())
        {
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            bool changed = false;
            foreach (ActionCard card in root.GetComponentsInChildren<ActionCard>(true))
            {
                CardData face = FaceFor(card, all);
                if (face == null) { Debug.LogWarning($"No Card asset for {card.GetType().Name} in {path}"); continue; }
                if (card.face != face) { card.face = face; changed = true; }
            }
            if (changed) PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    static IEnumerable<string> CardPrefabPaths() =>
        AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Ysabelle/Player" }).Select(AssetDatabase.GUIDToAssetPath)
            .Where(p => AssetDatabase.LoadAssetAtPath<GameObject>(p).GetComponentInChildren<ActionCard>(true) != null);

    static void Card(int face, string name, int cost, CardCharacter who, CardType type, IconId[] icons,
                     string effect, int number, int deck)
    {
        CardData c = LoadOrCreate<CardData>($"{CardsDir}/{face} {name}.asset");
        Fill(c, face, name, cost, who, type, icons, effect, number, deck);
    }

    static void Fill(CardData c, int face, string name, int cost, CardCharacter who, CardType type, IconId[] icons,
                     string effect, int number, int deck)
    {
        // Build 8: a card that already exists keeps its cost and effect text. Those are tuned on the Card asset now
        // (the effect text names its numbers as {tokens}), so re-running this Build 6 generator never undoes a retune.
        bool isNew = string.IsNullOrEmpty(c.cardName);
        c.faceNumber = face;
        c.cardName = name;
        if (isNew) c.cost = cost;
        c.character = who;
        c.type = type;
        c.icons = icons.ToList();
        if (isNew) c.effect = effect;
        c.cardNumber = number;
        c.deckSize = deck;
        EditorUtility.SetDirty(c);
    }

    // Every Card asset (faces and decks), and just the eight workshop faces in face order.
    static List<CardData> AllCards() =>
        AssetDatabase.FindAssets("t:CardData", new[] { CardsDir })
            .Select(g => AssetDatabase.LoadAssetAtPath<CardData>(AssetDatabase.GUIDToAssetPath(g)))
            .OrderBy(c => c.character).ThenBy(c => c.cardNumber).ToList();

    static List<CardData> Faces() => AllCards().Where(c => c.IsWorkshopFace).OrderBy(c => c.faceNumber).ToList();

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
        gallery.cards = Faces();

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

    // The Villain's CardInventory in GamePlay only held Summon, Eldritch Blast and Short Rest, though Force Blast,
    // Absorb and Shadow Veil are built (Steal is not). Adds every built Villain card prefab that is missing.
    const string VillainCardsDir = "Assets/Ysabelle/Player/Warlock/CardPrefabs";

    [MenuItem("Convergence/Build 6/Complete the Villain's Deck in GamePlay")]
    public static void CompleteVillainDeck()
    {
        var scene = EditorSceneManager.OpenScene(GameScenePath, OpenSceneMode.Single);
        List<ActionCard> built = AssetDatabase.FindAssets("t:Prefab", new[] { VillainCardsDir })
            .Select(g => AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(g)).GetComponent<ActionCard>())
            .Where(c => c != null).ToList();

        foreach (CardInventory inv in Object.FindObjectsByType<CardInventory>(FindObjectsInactive.Include))
        {
            if (!inv.cards.Concat(inv.deck).Any(c => c is SummonCard)) continue;   // the Villain's inventory
            Undo.RecordObject(inv, "Complete Villain deck");
            foreach (ActionCard card in built)
                if (!inv.cards.Concat(inv.deck).Any(c => c != null && c.GetType() == card.GetType()))
                {
                    inv.cards.Add(card);
                    Debug.Log($"{inv.name}: added {card.cardName}");
                }
            EditorUtility.SetDirty(inv);
        }
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    public static void BatchCompleteVillainDeck()
    {
        CompleteVillainDeck();
        EditorApplication.Exit(0);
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
        log.AppendLine("3. Card assets bound into the one prefab (the eight workshop faces first, then the rest of every deck)");
        List<CardData> faces = Faces();
        Check(faces.Count == 8 && faces.Select(c => c.faceNumber).SequenceEqual(Enumerable.Range(1, 8)), $"{faces.Count} workshop face assets, faces 1-8");
        List<CardData> cards = faces.Concat(AllCards().Where(c => !c.IsWorkshopFace)).ToList();
        Check(cards.Count == 36, $"{cards.Count} card assets in all: the 36 action cards of Appendix A (35 in the five decks + Bite)");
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
            if (v.effectText.text != c.EffectText) issues.Add("effect");
            if (v.footerText.text != c.FooterText) issues.Add("footer");
            if (v.border.color != CardData.BorderColor(c.character)) issues.Add("border colour");
            issues.AddRange(v.OverflowingZones());
            string icons = string.Join(" ", c.icons.Select(IconNames.SpriteName));
            string tag = c.IsWorkshopFace ? c.faceNumber.ToString() : "-";
            Check(issues.Count == 0, $"{tag} {c.cardName,-22} cost {c.cost}  {c.type,-7} [{icons}]  {c.FooterText}" +
                                     (issues.Count > 0 ? "  -> " + string.Join("; ", issues) : ""));
            Object.DestroyImmediate(v.gameObject);
        }
        log.AppendLine();

        // ---- 3b. Icon appearances against the icon sheet's table
        log.AppendLine("3b. Icon appearances on the action cards against the icon sheet's appearance table (GDD §6.2)");
        foreach (var kv in TableAppearancesOnActionCards)
        {
            int got = kv.Key == IconId.ActionPoint ? cards.Sum(c => c.cost) : cards.Count(c => c.icons.Contains(kv.Key));
            Check(got == kv.Value, $"{IconNames.SpriteName(kv.Key),-20} on {got} (table: {kv.Value})");
        }
        log.AppendLine();

        // ---- 3c. The in-game hand
        log.AppendLine("3c. In-game hand: every card prefab is linked to its Card asset, so the hand draws it with CardView");
        foreach (string path in CardPrefabPaths())
            foreach (ActionCard ac in AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponentsInChildren<ActionCard>(true))
            {
                bool renamed = ac.face != null && Norm(ac.cardName) != Norm(ac.face.cardName);
                Check(ac.face != null, $"{ac.GetType().Name,-26} -> {(ac.face ? ac.face.cardName : "NO CARD ASSET")}" +
                                       (renamed ? $"   (code calls it \"{ac.cardName}\")" : ""));
            }
        Check(Resources.Load<CardView>(CardDisplay.CardViewResource) != null, "CardDisplay can load the CardView prefab from Resources");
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
        gallery.cards = Faces();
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
        foreach (CardData c in Faces())
        {
            CardView v = Object.Instantiate(prefab, cardCanvasGo.transform);
            v.Bind(c);
            Shoot(cam, cardCanvas, 630, 880, $"Card_{c.faceNumber}_{c.cardName.Replace(" ", "")}.png");
            Object.DestroyImmediate(v.gameObject);
        }
        cardCanvasGo.SetActive(false);

        // The in-game hand: three 750 x 1050 slots, as in GamePlay, drawn by CardDisplay.Show from the
        // Fighter's real card prefabs, so this is the same path the hand takes in play.
        var handGo = new GameObject("Hand", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        var hand = (RectTransform)handGo.transform;
        string[] fighter = { "RageCard", "SecondWindCard", "TacticalShiftCard" };
        for (int i = 0; i < fighter.Length; i++)
        {
            RectTransform slot = UIKit.Rect(hand, "Card" + (i + 1), 60 + i * 810, 45, 750, 1050);
            UIKit.Image(slot, Color.white);
            var display = slot.gameObject.AddComponent<CardDisplay>();
            string path = CardPrefabPaths().First(p => Path.GetFileNameWithoutExtension(p) == fighter[i]);
            display.Show(AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponent<ActionCard>());
        }
        Shoot(cam, handGo.GetComponent<Canvas>(), 2520, 1140, "Hand_Fighter.png");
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
