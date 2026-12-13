using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Help panel (GDD v6.0 §6.8 Figure 24, §6.9 controls): the player aid, the same lines in the same order.
//   H or the Help button  -> open / close
//   Tab or the Side button -> flip to the other side
// Side 1 is laid out like the 160 x 95 mm paper aid (Figure 16) so the turn order is at the top-left
// and never needs scrolling. The text comes from the PlayerAid asset in Resources/Build6.
public class HelpPanel : MonoBehaviour
{
    public PlayerAid aid;
    public KeyCode toggleKey = KeyCode.H;
    public KeyCode flipKey = KeyCode.Tab;
    public bool startOpen = false;

    // Panel size on the 1920 x 1080 reference canvas, and the aid area inside it.
    public const float PanelW = 1700, PanelH = 940, HeaderH = 64;
    const float PanelLift = 34;   // keeps the bottom edge clear of the Help button
    public const float AidW = PanelW, AidH = PanelH - HeaderH;

    static Color Paper => Palette.Paper;
    static Color Ink => Palette.Ink;
    static float BodySize => Palette.Current.bodySize;
    static float SmallSize => Palette.Current.smallSize;

    Canvas canvas;
    RectTransform panel;
    RectTransform side1, side2;
    TMP_Text sideLabel, flipLabel;
    int side = 1;
    bool built;

    public bool IsOpen => panel != null && panel.gameObject.activeSelf;
    public int Side => side;
    public RectTransform PanelRect => panel;
    public RectTransform Side1 => side1;
    public RectTransform Side2 => side2;
    public Canvas Canvas => canvas;

    void Awake()
    {
        Build();
        SetOpen(startOpen);
    }

    void Update()
    {
        if (Input.GetKeyDown(toggleKey)) Toggle();
        else if (IsOpen && Input.GetKeyDown(flipKey)) Flip();
    }

    public void Toggle() => SetOpen(!IsOpen);
    public void Open() => SetOpen(true);
    public void Close() => SetOpen(false);

    public void SetOpen(bool open)
    {
        Build();
        panel.gameObject.SetActive(open);
        if (open) ShowSide(1);   // always opens on side 1: the turn order
    }

    public void Flip() => ShowSide(side == 1 ? 2 : 1);

    public void ShowSide(int s)
    {
        Build();
        side = s;
        side1.gameObject.SetActive(s == 1);
        side2.gameObject.SetActive(s == 2);
        sideLabel.text = $"PLAYER AID  ·  SIDE {s} OF 2";
        flipLabel.text = s == 1 ? "Side 2  (Tab)" : "Side 1  (Tab)";
    }

    // ------------------------------------------------------------------ building

    public void Build()
    {
        if (built) return;
        built = true;
        if (aid == null) aid = PlayerAid.Load();
        if (aid == null) { Debug.LogError("HelpPanel: no PlayerAid asset in Resources/Build6.", this); return; }

        canvas = UIKit.OverlayCanvas(gameObject, 500);

        // The button that opens and closes the panel: bottom-left, clear of End Turn / Use Deck (bottom-right).
        Button helpButton = UIKit.Button(transform, "Help Button", "Help  (H)", 0, 0, 200, 60, BodySize, Toggle);
        helpButton.GetComponent<RectTransform>().SetAnchorBottomLeft(24, 24);

        // A sheet of paper over the screen behind the panel; clicking outside the aid closes it.
        panel = UIKit.Fill(transform, "Help Panel");
        var dim = UIKit.Image(panel, Paper, raycast: true);
        dim.gameObject.AddComponent<Button>().onClick.AddListener(Close);

        RectTransform frame = UIKit.Rect(panel, "Aid Frame", 0, 0, PanelW, PanelH);
        frame.anchorMin = frame.anchorMax = frame.pivot = new Vector2(0.5f, 0.5f);
        frame.anchoredPosition = new Vector2(0, PanelLift);
        UIKit.Image(frame, Ink, raycast: true);   // 3 px black border, like the printed aid
        RectTransform inner = UIKit.Fill(frame, "Paper", 3, 3, 3, 3);
        UIKit.Image(inner, Paper);

        // Header: not part of the aid, just the panel's own controls.
        RectTransform header = UIKit.Rect(inner, "Header", 0, 0, PanelW - 6, HeaderH);
        UIKit.Image(header, Paper);
        Rule(header, 0, HeaderH - 3, PanelW - 6);
        sideLabel = UIKit.Text(UIKit.Rect(header, "Side Label", 24, 0, 700, HeaderH), "", BodySize, Ink,
                               TextAlignmentOptions.MidlineLeft, bold: true, wrap: false);
        Button flip = UIKit.Button(header, "Flip Button", "", PanelW - 6 - 24 - 180 - 16 - 220, 6, 220, 48, BodySize, Flip);
        flipLabel = flip.GetComponentInChildren<TMP_Text>();
        UIKit.Button(header, "Close Button", "Close  (H)", PanelW - 6 - 24 - 180, 6, 180, 48, BodySize, Close);

        side1 = UIKit.Rect(inner, "Side 1", 0, HeaderH, AidW - 6, AidH - 6);
        side2 = UIKit.Rect(inner, "Side 2", 0, HeaderH, AidW - 6, AidH - 6);
        BuildSide1(side1);
        BuildSide2(side2);
        helpButton.transform.SetAsLastSibling();   // stays clickable above the dimmer
        ShowSide(1);
    }

    // Positions follow the paper aid (Figure 16): x scaled 0.9 and y scaled 0.8 from the 1890 x 1120 px figure.
    void BuildSide1(RectTransform root)
    {
        float W = root.sizeDelta.x;
        float body = BodySize, head = BodySize, small = SmallSize;
        IconSet icons = IconSet.Main;

        Line(root, "Win", aid.winLine, 30, 22, W - 60, 46, head, TextAlignmentOptions.Center, bold: true);
        Rule(root, 30, 82, W - 60);

        // YOUR TURN (left column)
        Line(root, "Turn Heading", aid.turnHeading, 42, 106, 1000, 40, head, bold: true);
        float y = 160;
        for (int i = 0; i < aid.turnSteps.Count; i++, y += 47)
            Line(root, $"Step {i + 1}", aid.turnSteps[i], 54, y, 1010, 40, body);
        Line(root, "End of Round", aid.endOfRound, 54, y, 1010, 40, body, bold: true);

        // ACTION COSTS (right column), costs aligned on the right edge
        Line(root, "Costs Heading", aid.costsHeading, 1085, 106, 560, 40, head, bold: true);
        y = 160;
        for (int i = 0; i < aid.costs.Count; i++, y += 47)
        {
            PlayerAid.CostRow c = aid.costs[i];
            Icon(root, icons, c.icon, 1105, y - 2, 40);
            Line(root, $"Cost {i + 1} Action", c.action, 1160, y, 380, 40, body);
            Line(root, $"Cost {i + 1} Value", c.cost, 1500, y, 150, 40, body, TextAlignmentOptions.TopRight, bold: true);
        }
        Line(root, "Cost Note", aid.costNote, 1300, y + 2, 350, 30, small, TextAlignmentOptions.TopRight);
        Rule(root, 30, 446, W - 60);

        // Setup and first player
        y = 466;
        foreach (string s in aid.setupLines) { Line(root, "Setup", s, 42, y, W - 84, 38, small); y += 46; }
        Line(root, "First Player", aid.firstPlayer, 42, y + 8, W - 84, 38, small, bold: true);
        Rule(root, 30, 624, W - 60);

        // Icon legend along the bottom edge: two rows of nine, as on the aid.
        Line(root, "Legend Heading", aid.legendHeading, 42, 640, 400, 40, head, bold: true);
        for (int i = 0; i < aid.legend.Count; i++)
        {
            int row = i / 9, col = i % 9;
            float x = 24 + col * 184, iy = 694 + row * 96;
            Icon(root, icons, aid.legend[i], x, iy, 40);
            Line(root, "Legend " + aid.legend[i], IconNames.Label(aid.legend[i]), x + 46, iy + 6, 142, 30, small);
        }
    }

    void BuildSide2(RectTransform root)
    {
        float W = root.sizeDelta.x;
        Line(root, "Side 2 Heading", aid.side2Heading, 30, 22, W - 60, 46, BodySize, TextAlignmentOptions.Center, bold: true);
        Rule(root, 30, 82, W - 60);
        float y = 112;
        for (int i = 0; i < aid.rules.Count; i++, y += 62)
        {
            PlayerAid.RuleRow r = aid.rules[i];
            if (!string.IsNullOrEmpty(r.label)) Line(root, "Rule " + r.label, r.label, 54, y, 200, 40, BodySize, bold: true);
            Line(root, $"Rule {i + 1} Text", r.text, 255, y + 5, W - 255 - 40, 40, SmallSize);
        }
        Line(root, "Side 2 Footer", aid.side2Footer, 30, y + 14, W - 60, 40, BodySize, TextAlignmentOptions.Center, bold: true);
    }

    static TMP_Text Line(RectTransform parent, string name, string text, float x, float y, float w, float h, float size,
                         TextAlignmentOptions align = TextAlignmentOptions.TopLeft, bool bold = false, Color? color = null)
    {
        return UIKit.Text(UIKit.Rect(parent, name, x, y, w, h), text, size, color ?? Ink, align, bold);
    }

    static void Rule(RectTransform parent, float x, float y, float w)
    {
        UIKit.Image(UIKit.Rect(parent, "Rule", x, y, w, 2), Ink);
    }

    static void Icon(RectTransform parent, IconSet icons, IconId id, float x, float y, float size)
    {
        Image img = UIKit.Image(UIKit.Rect(parent, IconNames.SpriteName(id), x, y, size, size), Ink);
        if (icons != null) img.sprite = icons.Get(id);
        img.preserveAspect = true;
    }

    // Every text on both sides that does not fit its box, or sits outside the panel (for the parity check).
    public List<string> Problems()
    {
        Build();
        var problems = new List<string>();
        Rect bounds = new Rect(0, -(AidH - 6), AidW - 6, AidH - 6);
        foreach (RectTransform s in new[] { side1, side2 })
        {
            bool was = s.gameObject.activeSelf;
            s.gameObject.SetActive(true);
            foreach (TMP_Text t in s.GetComponentsInChildren<TMP_Text>(true))
            {
                RectTransform rt = t.rectTransform;
                Vector2 pref = t.GetPreferredValues(t.text, rt.rect.width, 0);
                if (pref.y > rt.rect.height + 1) problems.Add($"{s.name}/{t.name}: needs {pref.y:0} px, box is {rt.rect.height:0}");
                Vector2 tl = rt.anchoredPosition;
                if (tl.x < 0 || tl.y > 0 || tl.x + rt.rect.width > bounds.width + 1 || -tl.y + rt.rect.height > bounds.height + 1)
                    problems.Add($"{s.name}/{t.name}: outside the panel");
            }
            s.gameObject.SetActive(was);
        }
        if (GetComponentInChildren<ScrollRect>(true) != null) problems.Add("panel uses a ScrollRect");
        return problems;
    }
}

static class RectTransformExtensions
{
    public static void SetAnchorBottomLeft(this RectTransform rt, float x, float y)
    {
        rt.anchorMin = rt.anchorMax = rt.pivot = Vector2.zero;
        rt.anchoredPosition = new Vector2(x, y);
    }
}
