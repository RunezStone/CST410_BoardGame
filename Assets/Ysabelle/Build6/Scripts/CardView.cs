using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The one card prefab (Assets/Ysabelle/Build6/Prefabs/CardView.prefab).
// The 63 x 88 mm master template at 10 px per mm = 630 x 880 px, with the six zones at the same
// mm positions as the paper template (GDD v6.0 §6.3, Figure 13). Every region is filled from a CardData asset.
public class CardView : MonoBehaviour
{
    public const float PxPerMm = 10f;
    public const float WidthMm = 63f, HeightMm = 88f;

    // Zone rectangles in mm from the card's top-left corner: x, y, width, height (GDD §6.3 zone table).
    public static readonly Rect NameMm = new Rect(3, 3, 40, 12);
    public static readonly Rect CostMm = new Rect(45, 3, 15, 12);
    public static readonly Rect ArtMm = new Rect(3, 15, 57, 34);
    public static readonly Rect TypeMm = new Rect(3, 49, 57, 6);
    public static readonly Rect EffectMm = new Rect(3, 55, 57, 25);
    public static readonly Rect FooterMm = new Rect(3, 80, 57, 5);

    // Minimum text sizes from the zone table, converted at 1 pt = 0.3528 mm, 10 px per mm.
    public const float PtToPx = 0.3528f * PxPerMm;
    // The zone table gives 7 pt / 5.5 pt as minimums; the finished faces (Figure 14) print names at about 10 pt / 7 pt.
    // Sprint 3: two text sizes on the whole card. In the hand the card is drawn at HandScale, where they come out as
    // exactly the palette's body and small sizes. Both are above every minimum in the zone table.
    public const float HandScale = 0.7f, LongNameLetters = 16;
    public static float NamePt => Palette.Current.bodySize / HandScale / PtToPx;
    public static float LongNamePt => EffectPt;
    public static float TypePt => EffectPt;
    public static float FooterPt => EffectPt;
    public static float EffectPt => Palette.Current.smallSize / HandScale / PtToPx;

    public const string GameTitle = "CONVERGENCE";

    [Header("Zone 1 - Name")] public TMP_Text nameText;
    [Header("Zone 2 - Cost")] public List<Image> costPips = new List<Image>();
    [Header("Zone 3 - Art")] public Image artImage; public Image artIcon; public TMP_Text artLabel;
    [Header("Zone 4 - Type line")] public TMP_Text typeText; public List<Image> typeIcons = new List<Image>();
    [Header("Zone 5 - Effect")] public TMP_Text effectText;
    [Header("Zone 6 - Footer")] public TMP_Text footerText; public TMP_Text footerTitle;
    [Tooltip("In Unity the footer zone holds the Use Card button (GDD §6.3). Hidden unless the card is in a hand.")]
    public Button useButton;

    [Header("Frame")] public Image border;

    [Tooltip("Optional: bound on Awake, so a card dropped into a scene shows its asset straight away.")]
    public CardData card;

    public CardData Card => card;

    // Every colour and the font on the card, from Palette.asset, whatever was saved in the prefab.
    void Dress(PaletteRole side)
    {
        foreach (Image img in GetComponentsInChildren<Image>(true)) img.color = Palette.Ink;       // rules, pips, icons
        foreach (TMP_Text t in GetComponentsInChildren<TMP_Text>(true)) { t.color = Palette.Ink; t.font = Palette.Current.regular; }
        border.color = Palette.Current[side].color;
        border.transform.Find("Face").GetComponent<Image>().color = Palette.Paper;
        if (useButton == null) return;
        useButton.image.color = Palette.Dominant;
        useButton.GetComponentInChildren<TMP_Text>(true).color = Palette.Paper;
    }

    void Awake()
    {
        if (card != null) Bind(card);
    }

    public void Bind(CardData data)
    {
        card = data;
        if (data == null) { gameObject.SetActive(false); return; }

        IconSet icons = IconSet.Main;

        PaletteRole side = CardData.Side(data.character);
        Dress(side);

        // 1 Name: left-aligned, up to two lines; 5.5 pt for names over 16 letters.
        nameText.text = data.cardName;
        nameText.fontSize = (data.cardName.Length > LongNameLetters ? LongNamePt : NamePt) * PtToPx;

        // 2 Cost: one hollow circle per action point, two per row; no circles = free.
        Sprite pip = icons != null ? icons.Get(IconId.ActionPoint) : null;
        for (int i = 0; i < costPips.Count; i++)
        {
            costPips[i].sprite = pip;
            costPips[i].preserveAspect = true;
            costPips[i].gameObject.SetActive(i < data.cost);
        }

        // 3 Art: the illustration, or a panel in the side's colour with the card's main icon and whose art goes there.
        bool hasArt = data.art != null;
        artImage.sprite = data.art;
        artImage.color = hasArt ? Color.white : Palette.Current[side].color;
        artIcon.gameObject.SetActive(!hasArt && icons != null && data.icons.Count > 0);
        if (artIcon.gameObject.activeSelf) artIcon.sprite = icons.Get(data.icons[0]);
        artIcon.color = artLabel.color = Palette.TextOn(side);
        artImage.preserveAspect = hasArt;
        artLabel.gameObject.SetActive(!hasArt);
        artLabel.text = data.ArtLabel;

        // 4 Type line: type word, then the icons in the card's order.
        typeText.text = data.character == CardCharacter.Template ? "TYPE" : data.type.ToString();
        for (int i = 0; i < typeIcons.Count; i++)
        {
            bool on = i < data.icons.Count;
            typeIcons[i].gameObject.SetActive(on);
            if (on && icons != null)
            {
                typeIcons[i].sprite = icons.Get(data.icons[i]);
                typeIcons[i].preserveAspect = true;
                typeIcons[i].name = IconNames.SpriteName(data.icons[i]);
            }
        }

        // 5 Effect
        effectText.text = data.EffectText;   // Build 8: {tokens} filled from the card's numbers

        // 6 Footer: character name and card number of total.
        footerText.text = data.FooterText;
        footerTitle.text = GameTitle;

        name = "Card - " + data.cardName;
    }

    public void ShowUseButton(bool show)
    {
        if (useButton == null) return;
        useButton.gameObject.SetActive(show);
        TMP_Text label = useButton.GetComponentInChildren<TMP_Text>(true);
        if (label != null) label.text = "PLAY THIS CARD";   // the player aid's verb
    }

    // Zones whose text does not fit inside them: the same defect it would be on cardboard.
    public List<string> OverflowingZones()
    {
        var bad = new List<string>();
        Check(nameText, "Name", 2, bad);
        Check(typeText, "Type line", 1, bad);
        Check(effectText, "Effect", 0, bad);
        Check(footerText, "Footer", 1, bad);
        return bad;
    }

    static void Check(TMP_Text t, string zone, int maxLines, List<string> bad)
    {
        if (t == null || string.IsNullOrEmpty(t.text)) return;
        Rect r = t.rectTransform.rect;
        t.ForceMeshUpdate(true, true);
        Vector2 pref = t.GetPreferredValues(t.text, r.width, 0f);
        if (pref.y > r.height + 0.5f) bad.Add($"{zone} needs {pref.y:0} px, zone is {r.height:0} px");
        if (maxLines > 0 && t.textInfo.lineCount > maxLines) bad.Add($"{zone} runs to {t.textInfo.lineCount} lines (max {maxLines})");
    }
}
