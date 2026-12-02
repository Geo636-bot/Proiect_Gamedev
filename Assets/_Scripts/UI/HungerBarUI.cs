using TMPro;
using UnityEngine;
using UnityEngine.UI;

// displays the player's hunger bar and eat hint on the HUD
public class HungerBarUI : MonoBehaviour
{
    [Header("Data sources")]
    [SerializeField] private PlayerHunger hunger;
    [SerializeField] private PlayerInventory inventory;

    [Header("UI elements (optional - auto-built if empty)")]
    [SerializeField] private RectTransform fillRect;
    [SerializeField] private Image fillImage;
    [SerializeField] private TMP_Text valueText;
    [SerializeField] private TMP_Text hintText;

    [Header("Colors")]
    [SerializeField] private Color highColor = new Color(0.32f, 0.78f, 0.36f, 1f);
    [SerializeField] private Color midColor = new Color(0.95f, 0.72f, 0.20f, 1f);
    [SerializeField] private Color lowColor = new Color(0.90f, 0.26f, 0.22f, 1f);
    [SerializeField, Range(0f, 1f)] private float lowThreshold = 0.25f;

    private bool isLowHunger;
    private bool subscribed;

    public void Initialize(PlayerHunger targetHunger, PlayerInventory targetInventory)
    {
        Unsubscribe();
        hunger = targetHunger;
        inventory = targetInventory;
        EnsureUI();
        Subscribe();
        RefreshAll();
    }

    void Start()
    {
        if (hunger == null)
        {
            hunger = FindAnyObjectByType<PlayerHunger>();
        }
        if (inventory == null)
        {
            inventory = FindAnyObjectByType<PlayerInventory>();
        }

        EnsureUI();
        Subscribe();
        RefreshAll();
    }

    void OnEnable()
    {
        if (hunger != null || inventory != null)
        {
            Subscribe();
        }
    }

    void OnDisable()
    {
        Unsubscribe();
    }

    void Update()
    {
        // subtle pulse only when hunger is critically low
        if (!isLowHunger || fillImage == null || Time.timeScale <= 0f)
        {
            return;
        }

        float pulse = 0.65f + 0.35f * Mathf.Sin(Time.time * 6f);
        Color c = lowColor;
        c.a = pulse;
        fillImage.color = c;
    }

    private void Subscribe()
    {
        if (subscribed)
        {
            return;
        }

        if (hunger != null)
        {
            hunger.Changed += OnHungerChanged;
        }
        if (inventory != null)
        {
            inventory.Changed += OnInventoryChanged;
        }
        subscribed = true;
    }

    private void Unsubscribe()
    {
        if (!subscribed)
        {
            return;
        }

        if (hunger != null)
        {
            hunger.Changed -= OnHungerChanged;
        }
        if (inventory != null)
        {
            inventory.Changed -= OnInventoryChanged;
        }
        subscribed = false;
    }

    private void RefreshAll()
    {
        if (hunger != null)
        {
            OnHungerChanged(hunger.CurrentHunger, hunger.MaxHunger);
        }
    }

    private void OnHungerChanged(float current, float max)
    {
        float normalized = max > 0f ? Mathf.Clamp01(current / max) : 0f;

        if (fillRect != null)
        {
            fillRect.anchorMax = new Vector2(normalized, 1f);
        }

        if (valueText != null)
        {
            valueText.text = $"{Mathf.CeilToInt(normalized * 100f)}%";
        }

        isLowHunger = normalized > 0f && normalized <= lowThreshold;
        if (fillImage != null)
        {
            fillImage.color = EvaluateBarColor(normalized);
        }

        UpdateHint(normalized);
    }

    private void OnInventoryChanged(ResourceType type, int count)
    {
        if (type == ResourceType.Berries && hunger != null)
        {
            UpdateHint(hunger.NormalizedHunger);
        }
    }

    private void UpdateHint(float normalized)
    {
        if (hintText == null)
        {
            return;
        }

        if (hunger != null && hunger.IsStarved)
        {
            hintText.text = "Starved!";
            hintText.color = lowColor;
            return;
        }

        int berries = inventory != null ? inventory.GetCount(ResourceType.Berries) : 0;
        if (normalized < 0.95f && berries > 0)
        {
            hintText.text = "[F] Eat Berry";
            hintText.color = new Color(0.85f, 0.96f, 0.85f, 1f);
        }
        else if (normalized <= lowThreshold && berries == 0)
        {
            hintText.text = "Low hunger - find berries!";
            hintText.color = midColor;
        }
        else
        {
            hintText.text = string.Empty;
        }
    }

    private Color EvaluateBarColor(float normalized)
    {
        if (normalized <= lowThreshold)
        {
            return lowColor;
        }
        if (normalized < 0.55f)
        {
            float t = (normalized - lowThreshold) / (0.55f - lowThreshold);
            return Color.Lerp(lowColor, midColor, t);
        }

        float upperT = (normalized - 0.55f) / 0.45f;
        return Color.Lerp(midColor, highColor, upperT);
    }

    private void EnsureUI()
    {
        if (fillRect != null && valueText != null)
        {
            return;
        }

        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null)
        {
            canvas = FindAnyObjectByType<Canvas>();
        }
        if (canvas == null)
        {
            return;
        }

        TMP_FontAsset sharedFont = FindSharedFont(canvas);

        // panel placed right below ResourcePanel (top-left, 300px wide)
        GameObject panelObj = new GameObject("HungerPanel", typeof(RectTransform), typeof(Image));
        panelObj.transform.SetParent(canvas.transform, false);

        RectTransform panelRect = panelObj.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0f, 1f);
        panelRect.anchorMax = new Vector2(0f, 1f);
        panelRect.pivot = new Vector2(0f, 1f);
        panelRect.anchoredPosition = new Vector2(24f, -214f);
        panelRect.sizeDelta = new Vector2(300f, 96f);

        Image panelBg = panelObj.GetComponent<Image>();
        panelBg.color = new Color(0f, 0f, 0f, 0.45f);
        panelBg.raycastTarget = false;

        // "Hunger" label
        TMP_Text title = CreateText("HungerLabel", panelRect, sharedFont, 24f, TextAlignmentOptions.MidlineLeft);
        title.text = "Hunger";
        RectTransform titleRect = title.rectTransform;
        titleRect.anchorMin = new Vector2(0f, 1f);
        titleRect.anchorMax = new Vector2(0.6f, 1f);
        titleRect.pivot = new Vector2(0f, 1f);
        titleRect.anchoredPosition = new Vector2(14f, -10f);
        titleRect.sizeDelta = new Vector2(0f, 28f);

        // percentage text
        valueText = CreateText("HungerValue", panelRect, sharedFont, 24f, TextAlignmentOptions.MidlineRight);
        valueText.text = "100%";
        RectTransform valRect = valueText.rectTransform;
        valRect.anchorMin = new Vector2(0.55f, 1f);
        valRect.anchorMax = new Vector2(1f, 1f);
        valRect.pivot = new Vector2(1f, 1f);
        valRect.anchoredPosition = new Vector2(-14f, -10f);
        valRect.sizeDelta = new Vector2(0f, 28f);

        // bar track
        GameObject trackObj = new GameObject("BarTrack", typeof(RectTransform), typeof(Image));
        trackObj.transform.SetParent(panelRect, false);
        RectTransform trackRect = trackObj.GetComponent<RectTransform>();
        trackRect.anchorMin = new Vector2(0f, 1f);
        trackRect.anchorMax = new Vector2(1f, 1f);
        trackRect.pivot = new Vector2(0.5f, 1f);
        trackRect.anchoredPosition = new Vector2(0f, -44f);
        trackRect.sizeDelta = new Vector2(-28f, 18f);

        Image trackImg = trackObj.GetComponent<Image>();
        trackImg.color = new Color(1f, 1f, 1f, 0.16f);
        trackImg.raycastTarget = false;

        // bar fill (resized via anchorMax.x so no sprite asset is required)
        GameObject fillObj = new GameObject("BarFill", typeof(RectTransform), typeof(Image));
        fillObj.transform.SetParent(trackRect, false);
        fillRect = fillObj.GetComponent<RectTransform>();
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = Vector2.zero;
        fillRect.offsetMax = Vector2.zero;

        fillImage = fillObj.GetComponent<Image>();
        fillImage.color = highColor;
        fillImage.raycastTarget = false;

        // eat hint text
        hintText = CreateText("EatHint", panelRect, sharedFont, 18f, TextAlignmentOptions.MidlineLeft);
        hintText.text = string.Empty;
        RectTransform hintRect = hintText.rectTransform;
        hintRect.anchorMin = new Vector2(0f, 0f);
        hintRect.anchorMax = new Vector2(1f, 0f);
        hintRect.pivot = new Vector2(0.5f, 0f);
        hintRect.anchoredPosition = new Vector2(0f, 6f);
        hintRect.sizeDelta = new Vector2(-28f, 24f);
    }

    private static TMP_Text CreateText(string name, Transform parent, TMP_FontAsset font, float size, TextAlignmentOptions alignment)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        obj.transform.SetParent(parent, false);
        TextMeshProUGUI tmp = obj.GetComponent<TextMeshProUGUI>();
        if (font != null)
        {
            tmp.font = font;
        }
        tmp.fontSize = size;
        tmp.alignment = alignment;
        tmp.color = Color.white;
        tmp.raycastTarget = false;
        return tmp;
    }

    private static TMP_FontAsset FindSharedFont(Canvas canvas)
    {
        TMP_Text existing = canvas.GetComponentInChildren<TMP_Text>(true);
        return existing != null ? existing.font : null;
    }
}
