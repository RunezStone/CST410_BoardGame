using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Small helpers for building uGUI in code, shared by the card prefab builder, the help panel and the gallery.
// Positions are given from the parent's top-left corner, y downward, the way the paper template is measured.
public static class UIKit
{
    public static RectTransform Rect(Transform parent, string name, float x, float y, float w, float h)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = 5;   // UI
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
        rt.pivot = new Vector2(0, 1);
        rt.anchoredPosition = new Vector2(x, -y);
        rt.sizeDelta = new Vector2(w, h);
        return rt;
    }

    // Stretches to fill the parent, inset by the given margins.
    public static RectTransform Fill(Transform parent, string name, float left = 0, float top = 0, float right = 0, float bottom = 0)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = 5;
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = new Vector2(left, bottom);
        rt.offsetMax = new Vector2(-right, -top);
        return rt;
    }

    public static Image Image(RectTransform rt, Color color, bool raycast = false)
    {
        var img = rt.gameObject.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = raycast;
        return img;
    }

    public static TextMeshProUGUI Text(RectTransform rt, string text, float size, Color color,
                                       TextAlignmentOptions align = TextAlignmentOptions.TopLeft,
                                       bool bold = false, bool wrap = true)
    {
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        t.font = Palette.Current.regular;   // Sprint 3: the one font family; bold is its second weight
        t.text = text;
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
        t.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
        t.overflowMode = TextOverflowModes.Overflow;
        t.raycastTarget = false;
        t.margin = Vector4.zero;
        return t;
    }

    public static Button Button(Transform parent, string name, string label, float x, float y, float w, float h,
                                float fontSize, UnityEngine.Events.UnityAction onClick)
    {
        RectTransform rt = Rect(parent, name, x, y, w, h);
        Image bg = Image(rt, Palette.Dominant, raycast: true);
        var b = rt.gameObject.AddComponent<Button>();
        b.targetGraphic = bg;
        b.transition = Selectable.Transition.None;        // a tint would be a sixth colour
        rt.gameObject.AddComponent<PressFeedback>();      // presses answer by size instead
        Text(Fill(rt, "Label"), label, fontSize, Palette.Paper, TextAlignmentOptions.Center, bold: true, wrap: false);
        if (onClick != null) b.onClick.AddListener(onClick);
        return b;
    }

    // A ScreenSpaceOverlay canvas scaled from a 1920 x 1080 reference: the resolution the team builds for.
    public static Canvas OverlayCanvas(GameObject go, int sortingOrder)
    {
        go.layer = 5;
        // Explicit null checks: in the Editor GetComponent returns a fake-null object, which ?? does not catch.
        var canvas = go.GetComponent<Canvas>();
        if (canvas == null) canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = sortingOrder;
        canvas.vertexColorAlwaysGammaSpace = true;   // otherwise dark colours are rounded and ink is drawn as #160D16
        var scaler = go.GetComponent<CanvasScaler>();
        if (scaler == null) scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        if (go.GetComponent<GraphicRaycaster>() == null) go.AddComponent<GraphicRaycaster>();
        return canvas;
    }
}
