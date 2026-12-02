using TMPro;
using UnityEngine;
using UnityEngine.UI;

// small stamina bar under the hunger bar
// same style as HungerBarUI (copied the building part from there)
// only shows up when stamina is not full so it doesnt clutter the screen
public class StaminaBarUI : MonoBehaviour
{
    [SerializeField] private PlayerMovement movement;

    [Header("Colors")]
    [SerializeField] private Color normalColor = new Color(0.30f, 0.65f, 0.95f, 1f);
    [SerializeField] private Color exhaustedColor = new Color(0.55f, 0.55f, 0.6f, 1f);

    private GameObject panel;
    private RectTransform fillRect;
    private Image fillImage;

    public void Initialize(PlayerMovement target)
    {
        if (movement != null)
        {
            movement.StaminaChanged -= OnStaminaChanged;
        }
        movement = target;
        BuildUI();
        if (movement != null)
        {
            movement.StaminaChanged += OnStaminaChanged;
            OnStaminaChanged(movement.Stamina, movement.MaxStamina);
        }
    }

    void OnDestroy()
    {
        if (movement != null)
        {
            movement.StaminaChanged -= OnStaminaChanged;
        }
    }

    private void OnStaminaChanged(float current, float max)
    {
        if (panel == null)
        {
            return;
        }

        float normalized = max > 0f ? Mathf.Clamp01(current / max) : 0f;
        panel.SetActive(normalized < 0.999f);
        fillRect.anchorMax = new Vector2(normalized, 1f);
        fillImage.color = movement.IsExhausted ? exhaustedColor : normalColor;
    }

    private void BuildUI()
    {
        if (panel != null)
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

        // under the campfire panel (CraftPanel is at y -322, 46 tall)
        // was overlapping it before oops
        panel = new GameObject("StaminaPanel", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(canvas.transform, false);
        RectTransform panelRect = panel.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0f, 1f);
        panelRect.anchorMax = new Vector2(0f, 1f);
        panelRect.pivot = new Vector2(0f, 1f);
        panelRect.anchoredPosition = new Vector2(24f, -380f);
        panelRect.sizeDelta = new Vector2(300f, 52f);

        Image bg = panel.GetComponent<Image>();
        bg.color = new Color(0f, 0f, 0f, 0.45f);
        bg.raycastTarget = false;

        // label
        GameObject labelObj = new GameObject("StaminaLabel", typeof(RectTransform), typeof(TextMeshProUGUI));
        labelObj.transform.SetParent(panelRect, false);
        TextMeshProUGUI label = labelObj.GetComponent<TextMeshProUGUI>();
        TMP_Text existing = canvas.GetComponentInChildren<TMP_Text>(true);
        if (existing != null)
        {
            label.font = existing.font;
        }
        label.text = "Stamina";
        label.fontSize = 18f;
        label.color = Color.white;
        label.alignment = TextAlignmentOptions.MidlineLeft;
        label.raycastTarget = false;
        RectTransform labelRect = label.rectTransform;
        labelRect.anchorMin = new Vector2(0f, 1f);
        labelRect.anchorMax = new Vector2(1f, 1f);
        labelRect.pivot = new Vector2(0f, 1f);
        labelRect.anchoredPosition = new Vector2(14f, -4f);
        labelRect.sizeDelta = new Vector2(-28f, 22f);

        // bar background
        GameObject trackObj = new GameObject("BarTrack", typeof(RectTransform), typeof(Image));
        trackObj.transform.SetParent(panelRect, false);
        RectTransform trackRect = trackObj.GetComponent<RectTransform>();
        trackRect.anchorMin = new Vector2(0f, 1f);
        trackRect.anchorMax = new Vector2(1f, 1f);
        trackRect.pivot = new Vector2(0.5f, 1f);
        trackRect.anchoredPosition = new Vector2(0f, -30f);
        trackRect.sizeDelta = new Vector2(-28f, 12f);
        Image trackImg = trackObj.GetComponent<Image>();
        trackImg.color = new Color(1f, 1f, 1f, 0.16f);
        trackImg.raycastTarget = false;

        // fill
        GameObject fillObj = new GameObject("BarFill", typeof(RectTransform), typeof(Image));
        fillObj.transform.SetParent(trackRect, false);
        fillRect = fillObj.GetComponent<RectTransform>();
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = Vector2.zero;
        fillRect.offsetMax = Vector2.zero;
        fillImage = fillObj.GetComponent<Image>();
        fillImage.color = normalColor;
        fillImage.raycastTarget = false;
    }
}
