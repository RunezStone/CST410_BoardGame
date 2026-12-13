// literal-audit: presentation only - the GamePlay screen. Its numbers are layout and ids, not balance; timings are on FeelTimings.asset.
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Sprint 3: the GamePlay screen, in the palette, the one font and the player aid's words.
//   left   whose turn, that character's trackers, then YOUR TURN: the aid's four steps in the aid's order
//   right  everybody's hit points, the message board, the card in play
//   over   the hand, the refusal banner, the result
// It only reads the game and calls the methods the old buttons called (card play, EndTurn). No rule lives here.
// Every commitment shows a moment (Feel + FeelTimings.asset): card moves, points leave, HP ticks, turn passes.
public class GameHud : MonoBehaviour
{
    public static GameHud Instance { get; private set; }

    GameManager gm;
    FeelTimings feel;
    Canvas canvas;
    RectTransform root;

    public static GameHud Ensure(GameManager gm)
    {
        if (Instance != null) return Instance;
        var hud = new GameObject("Game HUD (Sprint 3)", typeof(RectTransform)).AddComponent<GameHud>();
        hud.gm = gm;
        hud.Build();
        return hud;
    }

    void Awake() => Instance = this;
    void OnDestroy() { if (Instance == this) Instance = null; }

    // ---------------- names: the aid's words ----------------

    public static string Who(PlayerManager p) =>
        p == null ? "" : p.isMinion || p.Role == CharacterRole.None ? p.name : p.Role.ToString();
    static string Plain(string s) => s.Replace("Player_Warlock", "Villain").Replace("Player_", "");
    static bool Villainous(PlayerManager p) => p != null && p.team == Team.VILLAIN;

    // ================================================================== building

    const float LeftX = 24, ColW = 584, RightX = 1312;

    RectTransform turnBanner, turnFill, hpBar, pointRow, actionRow;
    RectTransform rosterBox, logBox, inPlayBox, inPlayPanel, handPanel, flyLayer, labelLayer;
    TextMeshProUGUI turnTitle, turnSub, hpText, moveText, moveStep, pointsText, actionsText, logText, handTitle, aimText;
    readonly List<Image> pointPips = new List<Image>();
    readonly List<Image> actionPips = new List<Image>();
    Button playButton, reviveButton, endButton;
    GameObject turnPanel;

    void Build()
    {
        feel = FeelTimings.Current;
        dice = FindAnyObjectByType<DiceScript>();
        HideOldScreen();
        canvas = UIKit.OverlayCanvas(gameObject, 100);
        root = (RectTransform)transform;

        labelLayer = UIKit.Fill(root, "Figure Labels");
        BuildTurnBanner();
        BuildTrackers();
        BuildYourTurn();
        BuildSetupSteps();
        BuildKey();
        rosterBox = HudKit.Box(root, "Hit Points", RightX, 24, ColW, 382, PaletteRole.Paper);
        HudKit.Text(rosterBox, "Heading", "HIT POINTS", 18, 8, 400, 40, HudKit.Body, bold: true);
        BuildLog();
        BuildInPlay();
        BuildDice();
        BuildHand();
        flyLayer = UIKit.Fill(root, "Moving Pieces");
        BuildRefusal();
        turnPanel.SetActive(false);
        DressScene();
    }

    void BuildTurnBanner()
    {
        turnFill = HudKit.Box(root, "Turn Banner", LeftX, 24, ColW, 128, PaletteRole.Dominant);
        turnBanner = (RectTransform)turnFill.parent;
        turnTitle = HudKit.Text(turnFill, "Turn", "SETTING UP", 18, 12, ColW - 40, 58, HudKit.Title, PaletteRole.Paper, true);
        turnSub = HudKit.Text(turnFill, "Round", "", 18, 76, ColW - 40, 34, HudKit.Small, PaletteRole.Paper);
    }

    void BuildTrackers()
    {
        RectTransform box = HudKit.Box(root, "Trackers", LeftX, 166, ColW, 218, PaletteRole.Paper);
        TextMeshProUGUI Row(IconId icon, string label, float y)
        {
            HudKit.Icon(box, icon, 18, y, 38);
            HudKit.Text(box, label, label, 70, y, 190, 38, HudKit.Body);
            return Pulses(HudKit.Text(box, label + " Value", "", 440, y, 125, 38, HudKit.Body, bold: true, align: TextAlignmentOptions.MidlineRight));
        }
        hpText = Row(IconId.HitPoints, "Hit points", 10);
        pointsText = Row(IconId.ActionPoint, "Action points", 61);
        actionsText = Row(IconId.Actions, "Actions", 112);
        moveText = Row(IconId.Movement, "Movement", 163);

        RectTransform frame = HudKit.Box(box, "HP Bar", 255, 14, 190, 30, PaletteRole.Paper, false);
        hpBar = UIKit.Rect(frame, "Left", 0, 0, 0, 24);
        UIKit.Image(hpBar, Palette.Dominant);
        pointRow = UIKit.Rect(box, "Point Pips", 255, 61, 200, 38);
        actionRow = UIKit.Rect(box, "Action Pips", 255, 112, 200, 38);
    }

    // The player aid's YOUR TURN block: the same four steps, in the same order, with the same verbs.
    void BuildYourTurn()
    {
        RectTransform box = HudKit.Box(root, "Your Turn", LeftX, 398, ColW, 560, PaletteRole.Paper);
        turnPanel = box.parent.gameObject;
        HudKit.Text(box, "Heading", "YOUR TURN", 18, 8, 200, 40, HudKit.Body, bold: true);
        HudKit.Text(box, "Note", "1 move + your Actions, any order", 200, 8, 360, 40, HudKit.Small, align: TextAlignmentOptions.MidlineRight);

        HudKit.Text(box, "Step 1", "<b>1  START</b>   start-of-turn effects ticked", 18, 58, 540, 34, HudKit.Small);
        moveStep = HudKit.Text(box, "Step 2", "", 18, 100, 540, 34, HudKit.Small);
        HudKit.Text(box, "Step 3", "<b>3  ACT</b>   1 action each", 18, 146, 540, 34, HudKit.Small);
        playButton = HudKit.Button(box, "Play 1 card", IconId.Actions, 18, 186, 542, 68, PaletteRole.Dominant, ToggleHand);
        reviveButton = HudKit.Button(box, "Revive an adjacent ally", IconId.AlliesOnly, 18, 266, 542, 68, PaletteRole.Dominant, Revive);
        HudKit.Text(box, "Step 4", "<b>4  END</b>   end-of-turn effects tick", 18, 352, 540, 34, HudKit.Small);
        endButton = HudKit.Button(box, "End turn", IconId.Duration, 18, 392, 542, 68, PaletteRole.Paper, EndTurn);
        aimText = HudKit.Text(box, "Aim", "", 18, 472, 540, 74, HudKit.Small, bold: true, wrap: true);
    }

    // While the board is set up: the rule sheet's steps as they are done, where YOUR TURN will be.
    GameObject setupPanel;
    TextMeshProUGUI setupText;

    void BuildSetupSteps()
    {
        RectTransform box = HudKit.Box(root, "Setup Steps", LeftX, 398, ColW, 560, PaletteRole.Paper);
        setupPanel = box.parent.gameObject;
        HudKit.Text(box, "Heading", "THE SETUP", 18, 8, 400, 40, HudKit.Body, bold: true);
        setupText = HudKit.Text(box, "Steps", "", 18, 56, 545, 490, HudKit.Small, align: TextAlignmentOptions.TopLeft, wrap: true);
    }

    // What the pieces on the board are. Beside the Help button, under the turn steps.
    void BuildKey()
    {
        var key = new (string word, PaletteRole tile, PaletteRole piece)[] {
            ("Rock", PaletteRole.Ink, PaletteRole.Paper), ("House", PaletteRole.Ink, PaletteRole.Secondary), ("Tree", PaletteRole.Ink, PaletteRole.Dominant),
            ("River", PaletteRole.Dominant, PaletteRole.Dominant), ("Bridge", PaletteRole.Dominant, PaletteRole.Secondary) };
        for (int i = 0; i < key.Length; i++)
        {
            float x = 250 + i % 3 * 122, y = 986 + i / 3 * 38;
            UIKit.Image(UIKit.Rect(root, "Key " + key[i].word, x, y, 28, 28), Palette.Current[key[i].tile].color);
            UIKit.Image(UIKit.Rect(root, "Key Piece", x + 6, y + (key[i].word == "Bridge" ? 0 : 6), 16, key[i].word == "Bridge" ? 28 : 16), Palette.Current[key[i].piece].color);
            HudKit.Text(root, "Key Word", key[i].word, x + 36, y, 84, 28, HudKit.Small);
        }
    }

    void BuildLog()
    {
        logBox = HudKit.Box(root, "Message Board", RightX, 420, ColW, 370, PaletteRole.Paper);
        HudKit.Text(logBox, "Heading", "WHAT HAPPENED", 18, 8, 400, 40, HudKit.Body, bold: true);
        RectTransform window = UIKit.Rect(logBox, "Window", 18, 56, ColW - 42, 292);
        window.gameObject.AddComponent<RectMask2D>();
        logText = UIKit.Text(UIKit.Fill(window, "Lines"), "", HudKit.Small, Palette.Ink, TextAlignmentOptions.BottomLeft);
    }

    RectTransform inPlayContent;
    TextMeshProUGUI inPlayName, inPlayEffect;
    readonly List<Image> inPlayPips = new List<Image>();

    void BuildInPlay()
    {
        inPlayBox = HudKit.Box(root, "Card In Play", RightX, 804, ColW, 252, PaletteRole.Paper);
        inPlayPanel = (RectTransform)inPlayBox.parent;
        HudKit.Text(inPlayBox, "Heading", "CARD IN PLAY", 18, 8, 400, 40, HudKit.Body, bold: true);
        inPlayContent = UIKit.Rect(inPlayBox, "Card", 18, 54, ColW - 42, 180);
        inPlayName = HudKit.Text(inPlayContent, "Name", "", 0, 0, 400, 40, HudKit.Body, bold: true);
        inPlayEffect = HudKit.Text(inPlayContent, "Effect", "", 0, 46, ColW - 42, 130, HudKit.Small, wrap: true, align: TextAlignmentOptions.TopLeft);
        for (int i = 0; i < CardData.MaxCost; i++) inPlayPips.Add(HudKit.Icon(inPlayContent, IconId.ActionPoint, 506 - i * 40, 4, 34));
        inPlayContent.gameObject.SetActive(false);
    }

    // The dice: they can land out of view, so the roll is always written out here too.
    RectTransform diceBox;
    TextMeshProUGUI diceText;

    void BuildDice()
    {
        RectTransform box = HudKit.Box(root, "Dice", 1440, 990, 456, 66, PaletteRole.Ink, false);
        diceBox = (RectTransform)box.parent;
        HudKit.Icon(box, IconId.AttackRoll, 14, 11, 38, PaletteRole.Paper);
        diceText = HudKit.Text(box, "Roll", "", 66, 0, 374, 60, HudKit.Title, PaletteRole.Paper, true);
        diceBox.gameObject.SetActive(false);
    }

    // From DiceScript: thrown (no faces yet), landed (the faces), or put away (null).
    public void ShowDice(string what)
    {
        diceBox.gameObject.SetActive(what != null);
        diceText.text = what ?? "";
    }

    const float CardScale = CardView.HandScale;
    const int HandSlots = 3;
    CardView cardPrefab;
    readonly List<CardView> handViews = new List<CardView>();
    readonly List<TextMeshProUGUI> handNotes = new List<TextMeshProUGUI>();
    Button moreButton;
    int handPage;

    void BuildHand()
    {
        cardPrefab = Resources.Load<CardView>(CardDisplay.CardViewResource);
        float cw = 630 * CardScale, ch = 880 * CardScale, gap = 24, w = HandSlots * cw + 4 * gap, h = ch + 140;
        RectTransform box = HudKit.Box(root, "Hand", (1920 - w) / 2f, (1080 - h) / 2f, w, h, PaletteRole.Paper);
        handPanel = (RectTransform)box.parent;
        handTitle = HudKit.Text(box, "Heading", "", gap, 12, 800, 56, HudKit.Title, bold: true);
        HudKit.Button(box, "Close", null, w - gap - 170, 12, 160, 56, PaletteRole.Paper, CloseHand);
        moreButton = HudKit.Button(box, "More cards", null, w - gap - 400, 12, 214, 56, PaletteRole.Paper, () => { handPage++; FillHand(); });
        for (int i = 0; i < HandSlots; i++)
        {
            int slot = i;
            CardView v = Instantiate(cardPrefab, box);
            var rt = (RectTransform)v.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.localScale = Vector3.one * CardScale;
            rt.anchoredPosition = new Vector2(gap + cw / 2f + i * (cw + gap), -(84 + ch / 2f));
            v.useButton.onClick.AddListener(() => Use(slot));
            handViews.Add(v);
            handNotes.Add(HudKit.Text(box, "Why Not " + i, "", gap + i * (cw + gap), 84 + ch + 4, cw, 32, HudKit.Small, bold: true,
                                      align: TextAlignmentOptions.Center));
        }
        handPanel.gameObject.SetActive(false);
    }

    // The old per-character canvases and the old message board stay in the scene for their wiring, but are not drawn.
    void HideOldScreen()
    {
        foreach (Canvas c in FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (c.GetComponentInParent<HelpPanel>(true) == null) c.enabled = false;
    }

    // Paper behind the board, ink under it (the ruled lines), no lighting, fog or post effects: each would mix new colours.
    void DressScene()
    {
        Camera cam = Camera.main;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Palette.Paper;
        cam.allowHDR = false;   // the HDR buffer rounds paper to a second grey
        var extra = cam.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
        if (extra != null) { extra.renderPostProcessing = false; extra.renderShadows = false; }
        RenderSettings.fog = false;
        foreach (Renderer r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            if (r.GetComponentInParent<PlayerManager>() == null && r.GetComponentInParent<Space>() == null)
                r.enabled = false;   // the arena walls keep their colliders for the dice
        foreach (PlayerManager p in gm.players)
            foreach (Renderer r in p.GetComponentsInChildren<Renderer>(true)) r.sharedMaterial = Palette.Flat(Palette.Side(Villainous(p)));
    }

    // ================================================================== every frame

    class Row
    {
        public PlayerManager p;
        public RectTransform rt, bar, marker;
        public TextMeshProUGUI hp;
        public Image back;
        public int shown;
        public Coroutine tick;
    }

    class Tag
    {
        public PlayerManager p;
        public RectTransform rt, bar;
        public Image back;
        public Renderer[] body;
    }

    readonly Dictionary<PlayerManager, Row> rows = new Dictionary<PlayerManager, Row>();
    readonly Dictionary<PlayerManager, Tag> tags = new Dictionary<PlayerManager, Tag>();
    float nextScan;
    PlayerManager shownPlayer;
    int shownPoints = -1;
    Coroutine pointsMoment;

    void LateUpdate()
    {
        if (gm == null) return;
        if (!gm.GameReady)
        {
            foreach (PlayerManager f in gm.players)      // a figure appears when setup step 3 puts it on its square
                foreach (Renderer r in f.GetComponentsInChildren<Renderer>(true)) r.enabled = f.currSpace != null;
            SetupProcedure s = gm.Setup;
            if (s == null) return;
            turnSub.text = s.Done ? "Setup complete" : "The rule sheet's steps, in order";
            bool doing = !s.Done && !s.StepsDone.Contains(s.CurrentStep);
            setupText.text = string.Join("\n", s.StepsDone) + (doing ? $"\n<b>{s.CurrentStep}</b>" : "");
            return;
        }
        setupPanel.SetActive(false);
        if (Time.unscaledTime >= nextScan) { nextScan = Time.unscaledTime + 0.2f; Scan(); }

        PlayerManager p = gm.CurrentPlayer;
        turnPanel.SetActive(p != null && p.IsTurn && !gm.IsOver);
        if (p != null) ShowTrackers(p);
        foreach (Row r in rows.Values) Tick(r, p);
        foreach (Tag t in tags.Values) Place(t);
        WatchCardInPlay(p);
        bool rolling = dice != null && dice.IsBusy;
        Enable(playButton, !rolling);
        Enable(reviveButton, !rolling);
        Enable(endButton, !rolling);
    }

    // A button that cannot be used now is only an outline's worth of itself: its words and icon go.
    static void Enable(Button b, bool on)
    {
        if (b.interactable == on) return;
        b.interactable = on;
        foreach (Transform child in b.transform.Find("Fill")) child.gameObject.SetActive(on);
    }

    void Scan()
    {
        var all = new List<PlayerManager>(gm.players.Where(x => x != null));
        all.AddRange(FindObjectsByType<PlayerManager>(FindObjectsSortMode.InstanceID).Where(x => x.isMinion));
        foreach (var gone in rows.Keys.Where(k => k == null || !all.Contains(k)).ToList())
        {
            if (rows[gone].tick != null) StopCoroutine(rows[gone].tick);
            Destroy(rows[gone].rt.gameObject); rows.Remove(gone);
            Destroy(tags[gone].rt.gameObject); tags.Remove(gone);
        }
        float rowH = Mathf.Min(62, 324f / Mathf.Max(1, all.Count));   // minions squeeze the list, never push it off the box
        for (int i = 0; i < all.Count; i++)
        {
            if (!rows.TryGetValue(all[i], out Row r)) { r = rows[all[i]] = MakeRow(all[i]); tags[all[i]] = MakeTag(all[i]); }
            r.rt.anchoredPosition = new Vector2(12, -(50 + i * rowH));
        }
    }

    Row MakeRow(PlayerManager p)
    {
        var r = new Row { p = p, shown = p.playerData.hitPoints };
        r.rt = UIKit.Rect(rosterBox, Who(p), 0, 0, ColW - 30, 34);
        r.back = UIKit.Image(r.rt, Palette.Paper);
        r.marker = UIKit.Rect(r.rt, "Turn Marker", 0, 3, 10, 28);
        UIKit.Image(r.marker, Palette.Accent);
        HudKit.Text(r.rt, "Name", Who(p), 20, 0, 180, 34, HudKit.Body, bold: true);
        RectTransform frame = HudKit.Box(r.rt, "Bar", 200, 4, 230, 26, PaletteRole.Paper, false);
        r.bar = UIKit.Rect(frame, "Left", 0, 0, 224, 20);
        UIKit.Image(r.bar, Palette.Current[Palette.Side(Villainous(p))].color);
        r.hp = Pulses(HudKit.Text(r.rt, "HP", "", 434, 0, 112, 34, HudKit.Body, bold: true, align: TextAlignmentOptions.MidlineRight));
        DrawHp(r, r.shown);
        return r;
    }

    // A right-aligned number that swells from its right edge, so it never grows out of its box.
    static TextMeshProUGUI Pulses(TextMeshProUGUI t)
    {
        RectTransform rt = t.rectTransform;
        Vector2 size = rt.sizeDelta;
        rt.pivot = new Vector2(1, 0.5f);
        rt.anchoredPosition += new Vector2(size.x, -size.y / 2f);
        return t;
    }

    static void DrawHp(Row r, float hp)
    {
        if (r.p == null) return;
        int max = Mathf.Max(1, r.p.playerData.maxHitPoints);
        r.bar.sizeDelta = new Vector2(224f * Mathf.Clamp01(hp / max), 20);
        r.hp.text = hp <= 0 ? "DOWN" : $"{Mathf.RoundToInt(hp)}/{max}";
    }

    // Moment: hit points tick. Fires for whoever lost or regained HP, whatever caused it.
    void Tick(Row r, PlayerManager current)
    {
        if (r.p == null) return;
        r.marker.gameObject.SetActive(r.p == current);
        int now = r.p.playerData.hitPoints;
        if (now == r.shown) { if (r.tick == null) DrawHp(r, now); return; }
        int from = r.shown;
        r.shown = now;
        if (r.tick != null) StopCoroutine(r.tick);
        r.tick = StartCoroutine(Feel.Play(feel.hitPointsTick, (phase, t) =>
        {
            if (r.rt == null) return;
            bool lit = phase == FeelPhase.Anticipation || phase == FeelPhase.Impact;
            r.back.color = lit ? Palette.Accent : Palette.Paper;
            DrawHp(r, phase < FeelPhase.Impact ? from : phase == FeelPhase.Impact ? Mathf.Lerp(from, now, Feel.Out(t)) : now);
            r.hp.rectTransform.localScale = Vector3.one * (phase == FeelPhase.Settle ? 1.15f - 0.15f * Feel.Out(t) : phase == FeelPhase.Impact ? 1.15f : 1f);
        }, () => r.tick = null));
    }

    Tag MakeTag(PlayerManager p)
    {
        var t = new Tag { p = p };
        t.rt = UIKit.Rect(labelLayer, "Label " + Who(p), 0, 0, 104, 34);
        t.rt.anchorMin = t.rt.anchorMax = new Vector2(0.5f, 0.5f);
        t.rt.pivot = new Vector2(0.5f, 1f);
        UIKit.Image(t.rt, Palette.Ink);
        t.back = UIKit.Image(UIKit.Fill(t.rt, "Fill", 2, 2, 2, 2), Palette.Paper);
        HudKit.Text(t.rt, "Name", Who(p), 2, 1, 100, 24, HudKit.Small, bold: true, align: TextAlignmentOptions.Center);
        t.bar = UIKit.Rect(t.rt, "HP", 2, 26, 100, 6);
        UIKit.Image(t.bar, Palette.Current[Palette.Side(Villainous(p))].color);
        t.body = p.GetComponentsInChildren<Renderer>(true);
        return t;
    }

    // The label hangs under the figure on screen; the figure is its side's colour, ink when downed.
    void Place(Tag t)
    {
        if (t.p == null) return;
        Camera cam = Camera.main;
        Vector3 screen = cam.WorldToScreenPoint(t.p.transform.position - cam.transform.up * 0.38f);
        t.rt.gameObject.SetActive(screen.z > 0 && t.p.currSpace != null);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(labelLayer, screen, null, out Vector2 local);
        t.rt.anchoredPosition = local;
        t.back.color = t.p == gm.CurrentPlayer ? Palette.Accent : Palette.Paper;   // find yourself on the board
        float hp = Mathf.Clamp01((float)t.p.playerData.hitPoints / Mathf.Max(1, t.p.playerData.maxHitPoints));
        t.bar.sizeDelta = new Vector2(100 * hp, 6);
        Material body = Palette.Flat(t.p.playerData.IsDead ? PaletteRole.Ink : Palette.Side(Villainous(t.p)));
        foreach (Renderer r in t.body) if (r != null && r.sharedMaterial != body) r.sharedMaterial = body;
    }

    // ---------------- trackers ----------------

    void ShowTrackers(PlayerManager p)
    {
        PlayerData d = p.playerData;
        hpText.text = $"{d.hitPoints}/{d.maxHitPoints}";
        hpBar.sizeDelta = new Vector2(184f * Mathf.Clamp01((float)d.hitPoints / Mathf.Max(1, d.maxHitPoints)), 24);
        hpBar.GetComponent<Image>().color = Palette.Current[Palette.Side(Villainous(p))].color;
        moveText.text = p.IsFrozen ? "Frozen" : $"{d.movement} squares";
        moveStep.text = p.IsFrozen ? "<b>2  MOVE</b>   frozen: no move this turn"
                      : p.HasMoved ? "<b>2  MOVE</b>   done" : $"<b>2  MOVE</b>   up to {d.movement}, free: click a dotted square";
        reviveButton.gameObject.SetActive(!Villainous(p));

        Pips(actionPips, actionRow, IconId.Actions, p.ActionsLeft);
        actionsText.text = $"{p.ActionsLeft}/{p.ActionsPerTurn}";

        if (p != shownPlayer)
        {
            shownPlayer = p;
            shownPoints = d.actionPoints;
            StopPoints();
            Pips(pointPips, pointRow, IconId.ActionPoint, shownPoints);
        }
        else if (d.actionPoints != shownPoints) SpendPoints(shownPoints, d.actionPoints);
        pointsText.text = $"{d.actionPoints}/{d.maxActionPoints}";
    }

    static void Pips(List<Image> pips, RectTransform row, IconId icon, int count)
    {
        while (pips.Count < count)
        {
            Image pip = HudKit.Icon(row, icon, 0, 0, 34);
            pip.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            pips.Add(pip);
        }
        for (int i = 0; i < pips.Count; i++)
        {
            pips[i].gameObject.SetActive(i < count);
            pips[i].rectTransform.anchoredPosition = new Vector2(17 + i * 37, -19);
            pips[i].rectTransform.localScale = Vector3.one;
            pips[i].color = Palette.Ink;
        }
    }

    void StopPoints()
    {
        if (pointsMoment != null) StopCoroutine(pointsMoment);
        pointsMoment = null;
    }

    // Moment: points spent. The spent circles turn accent, swell, then drop off the row.
    void SpendPoints(int from, int to)
    {
        StopPoints();
        shownPoints = to;
        Pips(pointPips, pointRow, IconId.ActionPoint, Mathf.Max(from, to));
        bool gain = to > from;
        pointsMoment = StartCoroutine(Feel.Play(feel.pointsSpent, (phase, t) =>
        {
            for (int i = Mathf.Min(from, to); i < Mathf.Max(from, to) && i < pointPips.Count; i++)
            {
                RectTransform rt = pointPips[i].rectTransform;
                pointPips[i].color = Palette.Accent;
                float scale = phase == FeelPhase.Before ? 1f : phase == FeelPhase.Anticipation ? 1f + 0.35f * Feel.Out(t)
                            : phase == FeelPhase.Impact ? 1.35f : gain ? 1f : 0f;
                float drop = phase == FeelPhase.Impact && !gain ? 70f * Feel.In(t) : 0f;
                rt.localScale = Vector3.one * scale;
                rt.anchoredPosition = new Vector2(17 + i * 37, -19 - drop);
            }
            pointsText.rectTransform.localScale = Vector3.one * (phase == FeelPhase.Settle ? 1.25f - 0.25f * Feel.Out(t) : phase == FeelPhase.Impact ? 1.25f : 1f);
        }, () => { pointsMoment = null; Pips(pointPips, pointRow, IconId.ActionPoint, shownPoints); }));
    }

    // ================================================================== the player's actions

    List<ActionCard> Hand()
    {
        PlayerManager p = gm.CurrentPlayer;
        if (p == null) return new List<ActionCard>();
        if (p.isMinion) return new List<ActionCard>(p.GetComponents<ActionCard>());
        return p.Inventory != null ? p.Inventory.cards.Where(c => c != null).ToList() : new List<ActionCard>();
    }

    public void ToggleHand()
    {
        if (handPanel.gameObject.activeSelf) { CloseHand(); return; }
        if (gm.CurrentPlayer == null || Busy) return;
        handPage = 0;
        handPanel.gameObject.SetActive(true);
        FillHand();
    }

    public void CloseHand() => handPanel.gameObject.SetActive(false);

    void FillHand()
    {
        PlayerManager p = gm.CurrentPlayer;
        List<ActionCard> hand = Hand();
        int pages = Mathf.Max(1, Mathf.CeilToInt(hand.Count / (float)HandSlots));
        handPage %= pages;
        moreButton.gameObject.SetActive(pages > 1);
        handTitle.text = $"{Who(p)}: play 1 card";
        for (int i = 0; i < HandSlots; i++)
        {
            int at = handPage * HandSlots + i;
            bool has = at < hand.Count;      // a 2-card hand shows 2 cards and nothing else
            handViews[i].gameObject.SetActive(has);
            handNotes[i].text = "";
            if (!has) continue;
            ActionCard card = hand[at];
            handViews[i].gameObject.SetActive(true);
            handViews[i].Bind(card.face);
            handViews[i].ShowUseButton(true);
            var why = card.WhyNot(p);
            handViews[i].useButton.image.color = why == null ? Palette.Dominant : Palette.Ink;
            handViews[i].useButton.GetComponentInChildren<TMP_Text>(true).text = why == null ? "PLAY THIS CARD" : "CAN'T PLAY NOW";
            handNotes[i].text = why == null ? "" : $"{why.ruleId}: {why.Rule?.title}";
        }
    }

    // Plays the card in this slot: the click itself moves the card, before any dice or targets.
    public void Use(int slot)
    {
        PlayerManager p = gm.CurrentPlayer;
        List<ActionCard> hand = Hand();
        int at = handPage * HandSlots + slot;
        if (p == null || Busy || at >= hand.Count) return;
        ActionCard card = hand[at];
        if (RuleRefusals.Show(card.WhyNot(p))) return;
        Vector3 from = handViews[slot].transform.position;
        CloseHand();
        CardMoves(card, from);
        card.InitiateAction(p);
    }

    public void Revive()
    {
        PlayerManager p = gm.CurrentPlayer;
        if (p != null && !Busy) HelpDownedAllyButton.GiveTo(p).Play(p);
    }

    public void EndTurn() => gm.OnEndTurnPressed();

    // ---------------- card in play ----------------

    ActionCard inPlay;
    bool inPlayPaid;
    CardView flying;
    Coroutine cardMoment;

    // Moment: card played. It lifts off the hand, flies to Card In Play, lands, and settles.
    void CardMoves(ActionCard card, Vector3 from)
    {
        ClearCardInPlay();
        inPlay = card;
        inPlayPaid = false;
        inPlayName.text = card.DisplayName;
        inPlayEffect.text = card.face != null ? card.face.EffectText : card.cardDescription;
        for (int i = 0; i < inPlayPips.Count; i++) inPlayPips[i].gameObject.SetActive(i < card.Cost);

        flying = Instantiate(cardPrefab, flyLayer);
        flying.Bind(card.face);
        flying.ShowUseButton(false);
        var rt = (RectTransform)flying.transform;
        rt.position = from;
        Vector3 to = inPlayPanel.TransformPoint(inPlayPanel.rect.center);
        var outline = inPlayPanel.GetComponent<Image>();
        cardMoment = StartCoroutine(Feel.Play(feel.cardPlayed, (phase, t) =>
        {
            if (flying == null) return;
            float s = CardScale;
            if (phase == FeelPhase.Anticipation) s *= 1f + 0.08f * Feel.Out(t);
            if (phase == FeelPhase.Impact) { rt.position = Vector3.Lerp(from, to, Feel.In(t)); s = Mathf.Lerp(CardScale * 1.08f, 0.28f, t); }
            rt.localScale = Vector3.one * s;
            if (phase != FeelPhase.Settle) return;
            flying.gameObject.SetActive(false);
            inPlayContent.gameObject.SetActive(true);
            outline.color = t < 0.7f ? Palette.Accent : Palette.Ink;
            inPlayContent.localScale = Vector3.one * (1.06f - 0.06f * Feel.Out(t));
        }, () => { cardMoment = null; if (flying != null) Destroy(flying.gameObject); flying = null; }));
    }

    void ClearCardInPlay()
    {
        if (cardMoment != null) StopCoroutine(cardMoment);
        cardMoment = null;
        if (flying != null) Destroy(flying.gameObject);
        flying = null;
        inPlay = null;
        inPlayPanel.GetComponent<Image>().color = Palette.Ink;
        inPlayContent.localScale = Vector3.one;
        inPlayContent.gameObject.SetActive(false);
    }

    // ActionCard.TrySpend calls this the moment a card's cost is paid.
    public void Paid(ActionCard card) { if (card == inPlay) inPlayPaid = true; }

    // Aiming text while a target is wanted; a cancelled card goes back to the hand and cost nothing.
    void WatchCardInPlay(PlayerManager p)
    {
        bool aiming = p != null && p.IsTargeting;
        aimText.text = dice != null && dice.IsBusy ? "The dice are rolling. Your buttons come back when the result is in." : aiming ? "Click a marked square to choose the target.  Esc takes the card back, free." : "";
        if (inPlay != null && !inPlayPaid && !aiming && cardMoment == null) ClearCardInPlay();
    }

    // ================================================================== messages from the game

    readonly Queue<string> lines = new Queue<string>();

    public void Log(string message)
    {
        lines.Enqueue(Plain(message.Trim()));
        while (lines.Count > 14) lines.Dequeue();
        logText.text = string.Join("\n", lines);
    }

    // Moment: turn passes. The old banner leaves to the left, the next one lands in its side's colour.
    public void TurnPasses(string round)
    {
        PlayerManager p = gm.CurrentPlayer;
        if (p == null) return;
        CloseHand();
        ClearCardInPlay();
        bool written = false;
        void Write()
        {
            if (written) return;
            written = true;
            PaletteRole side = Palette.Side(Villainous(p));
            turnFill.GetComponent<Image>().color = Palette.Current[side].color;
            turnTitle.color = turnSub.color = Palette.Current[Palette.TextRoleOn(side)].color;
            turnTitle.text = $"{Who(p).ToUpperInvariant()}'S TURN";
            turnSub.text = round;
        }
        const float off = -ColW - 20;
        StartCoroutine(Feel.Play(feel.turnPassed, (phase, t) =>
        {
            float x = LeftX;
            if (phase == FeelPhase.Anticipation) x = Mathf.Lerp(LeftX, off, Feel.In(t));
            if (phase == FeelPhase.Impact) { Write(); x = Mathf.Lerp(off, LeftX + 22, Feel.Out(t)); }
            if (phase == FeelPhase.Settle) { Write(); x = Mathf.Lerp(LeftX + 22, LeftX, Feel.Out(t)); }
            turnBanner.anchoredPosition = new Vector2(x, -24);
        }));
    }

    RectTransform refusalBox;
    TextMeshProUGUI refusalTitle, refusalBody;
    Coroutine refusal;

    void BuildRefusal()
    {
        RectTransform box = HudKit.Box(root, "Refusal", 621, 18, 680, 138, PaletteRole.Accent, false);
        refusalBox = (RectTransform)box.parent;
        refusalTitle = HudKit.Text(box, "Title", "", 12, 8, 650, 40, HudKit.Body, bold: true, align: TextAlignmentOptions.Center);
        refusalBody = HudKit.Text(box, "Why", "", 12, 50, 650, 78, HudKit.Small, wrap: true, align: TextAlignmentOptions.Top);
        refusalBox.gameObject.SetActive(false);
    }

    // Shown on the same frame as the click it refuses.
    public void Refuse(Convergence.Rules.Refusal r, float seconds)
    {
        refusalBox.SetAsLastSibling();
        refusalTitle.text = $"REFUSED  ·  {r.ruleId}  {r.Rule?.title}";
        refusalBody.text = $"{Plain(r.detail)} Rulesheet section {r.Rule?.section}.";
        if (refusal != null) StopCoroutine(refusal);
        refusal = StartCoroutine(ShowRefusal(seconds));
    }

    IEnumerator ShowRefusal(float seconds)
    {
        refusalBox.gameObject.SetActive(true);
        yield return new WaitForSecondsRealtime(seconds);
        refusalBox.gameObject.SetActive(false);
    }

    // Moment: the game is won. Says who won and why.
    public void GameWon(string result, string why)
    {
        CloseHand();
        turnPanel.SetActive(false);
        PaletteRole side = Palette.Side(!result.Contains("Heroes"));
        // Over the board only, so everybody's final hit points stay in view beside it.
        RectTransform box = HudKit.Box(root, "Result", 621, 240, 680, 600, side);
        var panel = (RectTransform)box.parent;
        panel.pivot = new Vector2(0.5f, 0.5f);
        panel.anchoredPosition = new Vector2(961, -540);
        PaletteRole words = Palette.TextRoleOn(side);
        HudKit.Text(box, "Who", result, 30, 50, 614, 70, HudKit.Title, words, true, TextAlignmentOptions.Center);
        HudKit.Text(box, "Why", (why.Length == 0 ? "" : char.ToUpper(why[0]) + Plain(why).Substring(1) + ".") + $"\nRounds played: {gm.Round}",
                    30, 130, 614, 110, HudKit.Body, words, false, TextAlignmentOptions.Center, true);
        HudKit.Button(box, "Play again", null, 177, 290, 320, 68, PaletteRole.Paper, () => SceneManager.LoadScene(ScenarioSession.GameSceneName));
        HudKit.Button(box, "Choose a scenario", null, 177, 376, 320, 68, PaletteRole.Paper, () => SceneManager.LoadScene(ScenarioSession.SelectSceneName));
        HudKit.Button(box, "Start screen", null, 177, 462, 320, 68, PaletteRole.Paper, () => SceneManager.LoadScene("Start Screen"));
        StartCoroutine(Feel.Play(feel.gameWon, (phase, t) =>
        {
            float s = phase == FeelPhase.Before ? 0f : phase == FeelPhase.Anticipation ? 0.12f * t
                    : phase == FeelPhase.Impact ? Mathf.Lerp(0.12f, 1.08f, Feel.Out(t)) : Mathf.Lerp(1.08f, 1f, Feel.Out(t));
            panel.localScale = Vector3.one * s;
        }));
    }

    // ---------------- figures ----------------

    // Moment: a figure moves. The rules already put it on its new square; this shows it getting there.
    public static void FigureMoved(GameObject figure, Vector3 from)
    {
        if (Instance == null || Instance.gm == null || !Instance.gm.GameReady || figure.transform.position == from) return;
        Instance.StartCoroutine(Instance.Slide(figure.transform, from, figure.transform.position));
    }

    readonly Dictionary<Transform, int> slides = new Dictionary<Transform, int>();

    // The squares a walk passes through, set by PlayerManager just before the move. A push or teleport sets none.
    public static List<Space> Path;
    int moving;
    DiceScript dice;

    // Dice in the air or a figure on its way: the turn cannot end and no card can be played until it is done.
    public bool Busy => moving > 0 || (dice != null && dice.IsBusy);

    IEnumerator Slide(Transform f, Vector3 from, Vector3 to)
    {
        slides.TryGetValue(f, out int n);
        int mine = slides[f] = n + 1;   // a newer move takes over from an older one
        var stops = new List<Vector3> { from };
        if (Path != null)
            for (int i = 1; i + 1 < Path.Count; i++)
            {
                Vector3 p = Path[i].transform.position;
                stops.Add(new Vector3(p.x, from.y, p.z));
            }
        Path = null;
        stops.Add(to);
        Vector3 back = (from - stops[1]).normalized * 0.12f, over = (to - stops[stops.Count - 2]).normalized * 0.07f;
        moving++;
        yield return Feel.Play(feel.figureMoved, (phase, t) =>
        {
            if (f == null || slides[f] != mine) return;
            if (phase == FeelPhase.Before) f.position = from;
            if (phase == FeelPhase.Anticipation) f.position = from + back * Feel.Out(t);
            if (phase == FeelPhase.Impact) 
            {
                float along = Feel.Out(t) * (stops.Count - 1);
                int leg = Mathf.Min((int)along, stops.Count - 2);
                f.position = Vector3.Lerp(stops[leg], stops[leg + 1], along - leg);
            }
            if (phase == FeelPhase.Settle) f.position = Vector3.Lerp(to + over, to, Feel.Out(t));
        });
        moving--;
        if (f != null && slides[f] == mine) f.position = to;
    }
}
