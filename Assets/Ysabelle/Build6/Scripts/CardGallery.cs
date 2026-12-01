using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Build 6 proof scene: all eight finished card faces from one CardView prefab, numbered as at the workshop
// (GDD v6.0 Figure 14). Click a card to see it at the prefab's full 630 x 880 size for the parity check
// beside the physical card; click again (or Escape) to put it back.
public class CardGallery : MonoBehaviour
{
    public CardView cardPrefab;
    [Tooltip("Empty = every CardData in Resources/Build6/Cards, in workshop order.")]
    public List<CardData> cards = new List<CardData>();
    public float cardScale = 0.48f;

    public const string CardsResourcePath = "Build6/Cards";

    static readonly Color Background = new Color32(0x2A, 0x2E, 0x35, 0xFF);
    static readonly Color FaceNumber = new Color32(0xE0, 0x2B, 0x2B, 0xFF);

    readonly List<CardView> views = new List<CardView>();
    RectTransform zoomLayer;
    CardView zoomed;
    bool built;

    public IReadOnlyList<CardView> Views => views;

    void Awake() => Build();

    void Update()
    {
        if (zoomed != null && Input.GetKeyDown(KeyCode.Escape)) Unzoom();
    }

    public List<CardData> Ordered()
    {
        IEnumerable<CardData> src = cards.Count > 0 ? cards : Resources.LoadAll<CardData>(CardsResourcePath);
        return src.Where(c => c != null && c.character != CardCharacter.Template).OrderBy(c => c.faceNumber).ToList();
    }

    public void Build()
    {
        if (built) return;
        built = true;

        Canvas canvas = UIKit.OverlayCanvas(gameObject, 0);
        RectTransform root = (RectTransform)canvas.transform;
        UIKit.Image(UIKit.Fill(root, "Background"), Background);

        UIKit.Text(UIKit.Rect(root, "Title", 40, 18, 1840, 44),
                   "The eight card faces  ·  one CardView prefab, filled from eight Card assets  ·  click a card for full size",
                   24, new Color(0.85f, 0.87f, 0.9f), TextAlignmentOptions.Center, wrap: false);

        List<CardData> list = Ordered();
        float w = 630 * cardScale, h = 880 * cardScale;
        const int perRow = 4;
        const float gapX = 56, gapY = 40, numberH = 34;
        float gridW = perRow * w + (perRow - 1) * gapX;
        float left = (1920 - gridW) / 2f, top = 80;

        for (int i = 0; i < list.Count; i++)
        {
            int row = i / perRow, col = i % perRow;
            float x = left + col * (w + gapX), y = top + row * (h + numberH + gapY);

            UIKit.Text(UIKit.Rect(root, $"Face {list[i].faceNumber}", x, y, 60, numberH),
                       list[i].faceNumber.ToString(), 28, FaceNumber, TextAlignmentOptions.BottomLeft, bold: true);

            RectTransform slot = UIKit.Rect(root, $"Slot {list[i].faceNumber}", x, y + numberH, w, h);
            CardView view = Instantiate(cardPrefab, slot);
            var rt = (RectTransform)view.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = Vector2.zero;
            rt.localScale = Vector3.one * cardScale;
            view.Bind(list[i]);
            view.ShowUseButton(false);
            AddClick(view.gameObject, () => Zoom(view.Card));
            views.Add(view);
        }

        zoomLayer = UIKit.Fill(root, "Zoom Layer");
        UIKit.Image(zoomLayer, new Color(0, 0, 0, 0.7f), raycast: true);
        AddClick(zoomLayer.gameObject, Unzoom);
        zoomLayer.gameObject.SetActive(false);

        if (FindAnyObjectByType<EventSystem>() == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
    }

    public void Zoom(CardData data)
    {
        if (zoomed != null) Destroy(zoomed.gameObject);
        zoomed = Instantiate(cardPrefab, zoomLayer);
        var rt = (RectTransform)zoomed.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        rt.localScale = Vector3.one * 1.1f;   // 968 px tall at 1080p
        zoomed.Bind(data);
        zoomed.ShowUseButton(true);           // the footer zone holds Use Card in play (GDD §6.3)
        AddClick(zoomed.gameObject, Unzoom);
        zoomLayer.gameObject.SetActive(true);
    }

    public void Unzoom()
    {
        if (zoomed != null) Destroy(zoomed.gameObject);
        zoomed = null;
        zoomLayer.gameObject.SetActive(false);
    }

    static void AddClick(GameObject go, UnityEngine.Events.UnityAction action)
    {
        var img = go.GetComponent<Image>();
        if (img != null) img.raycastTarget = true;
        var b = go.GetComponent<Button>();
        if (b == null) b = go.AddComponent<Button>();
        b.transition = Selectable.Transition.None;
        b.onClick.AddListener(action);
    }
}
