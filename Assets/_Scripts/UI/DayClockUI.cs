using TMPro;
using UnityEngine;
using UnityEngine.UI;

// shows the day and the clock
public class DayClockUI : MonoBehaviour
{
    [Header("Data source")]
    [SerializeField] private DayNightCycle cycle;

    [Header("UI elements (optional - auto-built if empty)")]
    [SerializeField] private TMP_Text clockText;
    [SerializeField] private RectTransform progressFill;
    [SerializeField] private Image progressImage;

    [Header("Phase colors")]
    [SerializeField] private Color dawnColor = new Color(0.95f, 0.66f, 0.42f, 1f);
    [SerializeField] private Color dayColor = new Color(0.96f, 0.82f, 0.30f, 1f);
    [SerializeField] private Color duskColor = new Color(0.90f, 0.46f, 0.28f, 1f);
    [SerializeField] private Color nightColor = new Color(0.38f, 0.54f, 0.88f, 1f);

    private int lastDisplayedTime = -1;
    private int lastDisplayedDay = -1;
    private DayPhase lastDisplayedPhase;
    private bool initializedDisplay;

    public void Initialize(DayNightCycle targetCycle)
    {
        cycle = targetCycle;
        EnsureUI();
        Refresh(force: true);
    }

    void Start()
    {
        if (cycle == null)
        {
            cycle = FindAnyObjectByType<DayNightCycle>();
        }

        EnsureUI();
        Refresh(force: true);
    }

    void Update()
    {
        if (cycle == null || Time.timeScale <= 0f)
        {
            return;
        }

        Refresh(force: false);
    }

    private void Refresh(bool force)
    {
        if (cycle == null)
        {
            return;
        }

        if (progressFill != null)
        {
            // small steps avoid constant HUD rebuilds
            float shown = Mathf.Floor(Mathf.Clamp01(cycle.Progress) * 220f) / 220f;
            if (progressFill.anchorMax.x != shown)
            {
                progressFill.anchorMax = new Vector2(shown, 1f);
            }
        }

        int tenMinutes = Mathf.FloorToInt(cycle.TimeOfDay * 144f);
        bool textChanged = force || !initializedDisplay
            || tenMinutes != lastDisplayedTime
            || cycle.CurrentDay != lastDisplayedDay
            || cycle.CurrentPhase != lastDisplayedPhase;

        if (!textChanged)
        {
            return;
        }

        initializedDisplay = true;
        lastDisplayedTime = tenMinutes;
        lastDisplayedDay = cycle.CurrentDay;
        lastDisplayedPhase = cycle.CurrentPhase;

        if (clockText != null)
        {
            clockText.text = $"{(cycle.IsNight ? "Night" : "Day")} {cycle.CurrentDay}   {cycle.FormattedClock}";
        }

        if (progressImage != null)
        {
            progressImage.color = ColorForPhase(cycle.CurrentPhase);
        }
    }

    private Color ColorForPhase(DayPhase phase)
    {
        switch (phase)
        {
            case DayPhase.Dawn:
                return dawnColor;
            case DayPhase.Day:
                return dayColor;
            case DayPhase.Dusk:
                return duskColor;
            default:
                return nightColor;
        }
    }

    private void EnsureUI()
    {
        if (clockText != null)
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

        GameObject panelObj = new GameObject("DayClockPanel", typeof(RectTransform), typeof(Image));
        panelObj.transform.SetParent(canvas.transform, false);

        RectTransform panelRect = panelObj.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.5f, 1f);
        panelRect.anchorMax = new Vector2(0.5f, 1f);
        panelRect.pivot = new Vector2(0.5f, 1f);
        panelRect.anchoredPosition = new Vector2(0f, -24f);
        panelRect.sizeDelta = new Vector2(220f, 50f);

        Image panelBg = panelObj.GetComponent<Image>();
        panelBg.color = new Color(0.04f, 0.05f, 0.07f, 0.68f);
        panelBg.raycastTarget = false;

        GameObject textObj = new GameObject("ClockText", typeof(RectTransform), typeof(TextMeshProUGUI));
        textObj.transform.SetParent(panelRect, false);
        RectTransform textRect = textObj.GetComponent<RectTransform>();
        textRect.anchorMin = new Vector2(0f, 0f);
        textRect.anchorMax = new Vector2(1f, 1f);
        textRect.offsetMin = new Vector2(12f, 8f);
        textRect.offsetMax = new Vector2(-12f, -4f);

        TextMeshProUGUI tmp = textObj.GetComponent<TextMeshProUGUI>();
        if (sharedFont != null)
        {
            tmp.font = sharedFont;
        }
        tmp.fontSize = 23f;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.white;
        tmp.raycastTarget = false;
        clockText = tmp;

        // thin progress bar at the bottom
        GameObject trackObj = new GameObject("DayProgressTrack", typeof(RectTransform), typeof(Image));
        trackObj.transform.SetParent(panelRect, false);
        RectTransform trackRect = trackObj.GetComponent<RectTransform>();
        trackRect.anchorMin = new Vector2(0f, 0f);
        trackRect.anchorMax = new Vector2(1f, 0f);
        trackRect.pivot = new Vector2(0.5f, 0f);
        trackRect.anchoredPosition = Vector2.zero;
        trackRect.sizeDelta = new Vector2(0f, 5f);

        Image trackImg = trackObj.GetComponent<Image>();
        trackImg.color = new Color(1f, 1f, 1f, 0.14f);
        trackImg.raycastTarget = false;

        GameObject fillObj = new GameObject("DayProgressFill", typeof(RectTransform), typeof(Image));
        fillObj.transform.SetParent(trackRect, false);
        progressFill = fillObj.GetComponent<RectTransform>();
        progressFill.anchorMin = Vector2.zero;
        progressFill.anchorMax = Vector2.one;
        progressFill.offsetMin = Vector2.zero;
        progressFill.offsetMax = Vector2.zero;

        progressImage = fillObj.GetComponent<Image>();
        progressImage.color = dayColor;
        progressImage.raycastTarget = false;
    }

    private static TMP_FontAsset FindSharedFont(Canvas canvas)
    {
        TMP_Text existing = canvas.GetComponentInChildren<TMP_Text>(true);
        return existing != null ? existing.font : null;
    }
}
