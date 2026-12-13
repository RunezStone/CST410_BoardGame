using TMPro;
using UnityEngine;
using UnityEngine.UI;

// UIKit with the palette built in: callers name a role and one of the three sizes, never a colour or a number of points.
public static class HudKit
{
    public static float Title => Palette.Current.titleSize;
    public static float Body => Palette.Current.bodySize;
    public static float Small => Palette.Current.smallSize;

    public const float Line = 3;   // ink outline width, like the marker line on the foam board

    // A filled box with an ink outline. Returns the inside.
    public static RectTransform Box(Transform parent, string name, float x, float y, float w, float h, PaletteRole fill, bool raycast = true)
    {
        RectTransform rt = UIKit.Rect(parent, name, x, y, w, h);
        UIKit.Image(rt, Palette.Ink, raycast);
        RectTransform inside = UIKit.Fill(rt, "Fill", Line, Line, Line, Line);
        UIKit.Image(inside, Palette.Current[fill].color);
        return inside;
    }

    public static TextMeshProUGUI Text(Transform parent, string name, string s, float x, float y, float w, float h, float size,
                                       PaletteRole role = PaletteRole.Ink, bool bold = false,
                                       TextAlignmentOptions align = TextAlignmentOptions.MidlineLeft, bool wrap = false) =>
        UIKit.Text(UIKit.Rect(parent, name, x, y, w, h), s, size, Palette.Current[role].color, align, bold, wrap);

    public static Image Icon(Transform parent, IconId id, float x, float y, float size, PaletteRole role = PaletteRole.Ink)
    {
        Image img = UIKit.Image(UIKit.Rect(parent, IconNames.SpriteName(id), x, y, size, size), Palette.Current[role].color);
        img.sprite = IconSet.Main != null ? IconSet.Main.Get(id) : null;
        img.preserveAspect = true;
        return img;
    }

    public static void Logo(Transform parent, float x, float y, float w, float h, PaletteRole role)
    {
        Image img = UIKit.Image(UIKit.Rect(parent, "Logo", x, y, w, h), Palette.Current[role].color);
        img.sprite = Palette.Current.logo;
        img.preserveAspect = true;
    }

    // Icon on the left, words after it. Outline in ink; the words take the colour that reads on the fill.
    public static Button Button(Transform parent, string label, IconId? icon, float x, float y, float w, float h,
                                PaletteRole fill, UnityEngine.Events.UnityAction onClick)
    {
        RectTransform inside = Box(parent, label, x, y, w, h, fill);
        var root = (RectTransform)inside.parent;
        Vector2 at = root.anchoredPosition;
        root.pivot = new Vector2(0.5f, 0.5f);               // presses shrink toward the middle
        root.anchoredPosition = at + new Vector2(w / 2f, -h / 2f);
        PaletteRole words = Palette.TextRoleOn(fill);
        float left = 14;
        if (icon.HasValue) { Icon(inside, icon.Value, 14, (h - 2 * Line - 34) / 2f, 34, words); left = 60; }
        Text(inside, "Label", label, left, 0, w - left - 14, h - 2 * Line, Body, words, true,
             icon.HasValue ? TextAlignmentOptions.MidlineLeft : TextAlignmentOptions.Center);
        var b = root.gameObject.AddComponent<Button>();
        b.transition = Selectable.Transition.None;
        b.targetGraphic = root.GetComponent<Image>();
        b.onClick.AddListener(onClick);
        root.gameObject.AddComponent<PressFeedback>();
        return b;
    }
}
