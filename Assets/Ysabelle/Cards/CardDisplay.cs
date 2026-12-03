// literal-audit: presentation only - draws a card in the hand. Its numbers are layout, colour, timing or ids, not balance (Build 8 audit).
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class CardDisplay : MonoBehaviour
{
    [Header("Card Information")]
    public TMP_Text CardName;
    public TMP_Text CardDescription;

    [Header("Points")]
    [SerializeField] Image point1;
    [SerializeField] Image point2;
    [SerializeField] Image point3;

    [Header("Button")]
    public Button myButton;

    // Build 6: a card with a Card asset (ActionCard.face) is drawn with the same CardView prefab as the
    // Card Gallery, so the hand shows the type-line icons and the six-zone layout of the paper card.
    // Its footer Use Card button presses this slot's myButton, so playing the card works as before.
    // A card without an asset falls back to the old text layout.
    public const string CardViewResource = "Build6/CardView";
    static CardView cardViewPrefab;
    CardView view;
    Image ownImage;

    // ---------------- Build 7: legal-or-not, shown on the card ----------------
    // A card that cannot be played right now (wrong turn, no action left, too few points, Meditation at full HP...)
    // is dimmed and badged with the rule id. It stays clickable on purpose: a click is a direct attempt,
    // and ActionCard.Play refuses it with the same rule on screen.
    ActionCard shown;
    System.Func<PlayerManager> owner;
    CanvasGroup group;
    TextMeshProUGUI badge;
    float nextCheck;

    public void SetOwner(System.Func<PlayerManager> who) => owner = who;

    void Update()
    {
        if (shown == null || owner == null || Time.unscaledTime < nextCheck) return;
        nextCheck = Time.unscaledTime + 0.2f;
        PlayerManager p = owner();
        var refusal = p != null ? shown.WhyNot(p) : null;
        if (group == null) { group = GetComponent<CanvasGroup>(); if (group == null) group = gameObject.AddComponent<CanvasGroup>(); }
        group.alpha = refusal == null ? 1f : 0.45f;
        if (badge == null)
        {
            var go = new GameObject("Rule badge (Build 7)", typeof(RectTransform));
            go.transform.SetParent(transform, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = new Vector2(0f, 1f); rt.anchorMax = new Vector2(1f, 1f); rt.pivot = new Vector2(0.5f, 0f);
            rt.sizeDelta = new Vector2(0f, 26f); rt.anchoredPosition = new Vector2(0f, 2f);
            badge = go.AddComponent<TextMeshProUGUI>();
            badge.fontSize = 18; badge.fontStyle = FontStyles.Bold; badge.alignment = TextAlignmentOptions.Center;
            badge.color = new Color(1f, 0.35f, 0.3f); badge.raycastTarget = false;
        }
        badge.text = refusal == null ? "" : $"not legal: {refusal.ruleId} {refusal.Rule?.title}";
    }

    public void Show(ActionCard card)
    {
        shown = card;
        nextCheck = 0f;
        CardData face = card != null ? card.face : null;
        if (face == null || !EnsureView())
        {
            SetLegacyVisible(true);
            if (view != null) view.gameObject.SetActive(false);
            ChangeDisplay(card.cardName, card.cardDescription, card.Cost);
            return;
        }

        SetLegacyVisible(false);
        view.gameObject.SetActive(true);
        view.Bind(face);
        view.ShowUseButton(true);
    }

    bool EnsureView()
    {
        if (view != null) return true;
        if (cardViewPrefab == null) cardViewPrefab = Resources.Load<CardView>(CardViewResource);
        if (cardViewPrefab == null) return false;

        var slot = (RectTransform)transform;
        view = Instantiate(cardViewPrefab, slot);
        var rt = (RectTransform)view.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        Vector2 size = rt.sizeDelta;   // 630 x 880
        float scale = Mathf.Min(slot.rect.width / size.x, slot.rect.height / size.y);
        rt.localScale = Vector3.one * scale;
        if (view.useButton != null && myButton != null)
            view.useButton.onClick.AddListener(() => myButton.onClick.Invoke());
        ownImage = GetComponent<Image>();
        return true;
    }

    // The old card art (this slot's own Image and its children); the CardView child is left alone.
    void SetLegacyVisible(bool on)
    {
        if (ownImage != null) ownImage.enabled = on;
        foreach (Transform child in transform)
            if (view == null || child != view.transform) child.gameObject.SetActive(on);
    }

    public void ChangeDisplay(string name, string description, int numOfPoints)
    {
        CardName.text = name;
        CardDescription.text = description;

        point1.gameObject.SetActive(false);
        point2.gameObject.SetActive(false);
        point3.gameObject.SetActive(false);

        if (numOfPoints >= 1)
        {
            point1.gameObject.SetActive(true);
            if (numOfPoints >= 2)
            {
                point2.gameObject.SetActive(true);
                if (numOfPoints >= 3)
                {
                    point3.gameObject.SetActive(true);
                }
            }
        }
    }
}