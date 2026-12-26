using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// shows night dots and short titles
public class NightsUI : MonoBehaviour
{
    [SerializeField] private Image dotTemplate;
    [SerializeField] private Sprite bossSprite; // the last dot
    [SerializeField] private float bossDotSize = 30f;
    [SerializeField] private Color waitingColor = new Color(1f, 1f, 1f, 0.22f);
    [SerializeField] private Color currentColor = new Color(0.45f, 0.60f, 0.95f, 1f);
    [SerializeField] private Color survivedColor = new Color(1f, 0.74f, 0.28f, 1f);

    [SerializeField] private float popScale = 2.2f;
    [SerializeField] private float popSeconds = 0.5f;

    [Header("Title")]
    [SerializeField] private TMP_Text title;
    [SerializeField] private float titleSeconds = 2.4f;
    [SerializeField] private float powerSeconds = 4f; // title time for a new power

    [Header("After saving")]
    [SerializeField] private TMP_Text savedText;
    [SerializeField] private float savedSeconds = 2f;

    [Header("New shield")]
    [SerializeField] private Image mouseIcon; // right button

    private PlayerCrafting crafting;
    private SurvivalGoal goal;
    private DayNightCycle cycle;
    private Image[] dots;
    private Coroutine titleRoutine;

    public void Initialize(SurvivalGoal targetGoal, DayNightCycle targetCycle, PlayerCrafting targetCrafting)
    {
        goal = targetGoal;
        cycle = targetCycle;
        crafting = targetCrafting;
        crafting.Crafted += OnCrafted;
        mouseIcon.enabled = false;

        dots = new Image[goal.BossEvery];
        for (int i = 0; i < dots.Length; i++)
        {
            dots[i] = Instantiate(dotTemplate, dotTemplate.transform.parent);
            dots[i].gameObject.SetActive(true);
        }
        Image bossDot = dots[dots.Length - 1];
        if (bossSprite != null)
        {
            bossDot.sprite = bossSprite;
            bossDot.rectTransform.sizeDelta = Vector2.one * bossDotSize;
        }
        dotTemplate.gameObject.SetActive(false);
        title.alpha = 0f;

        goal.NightSurvived += OnNightSurvived;
        cycle.PhaseChanged += OnPhaseChanged;
        BossLoot.Taken += OnPowerTaken;
        ItemPickup.ToolCollected += OnPowerTaken;
        RunSaver.Saved += OnSaved;
        savedText.alpha = 0f;
        Refresh();
    }

    void OnDestroy()
    {
        if (goal != null)
        {
            goal.NightSurvived -= OnNightSurvived;
        }
        if (cycle != null)
        {
            cycle.PhaseChanged -= OnPhaseChanged;
        }
        if (crafting != null)
        {
            crafting.Crafted -= OnCrafted;
        }
        BossLoot.Taken -= OnPowerTaken;
        ItemPickup.ToolCollected -= OnPowerTaken;
        RunSaver.Saved -= OnSaved;
    }

    private void OnSaved()
    {
        StartCoroutine(ShowSaved());
    }

    private IEnumerator ShowSaved()
    {
        for (float time = 0f; time < savedSeconds; time += Time.deltaTime)
        {
            savedText.alpha = Mathf.Clamp01((savedSeconds - time) * 2f);
            yield return null;
        }
        savedText.alpha = 0f;
    }

    private void OnPowerTaken(ItemData item)
    {
        ShowTitle($"{item.DisplayName}\n<size=45%>{item.Description}</size>", powerSeconds);
    }

    private void OnCrafted(RecipeData recipe)
    {
        if (recipe.Result.Type == ResourceType.Shield)
        {
            OnPowerTaken(recipe.Result);
            mouseIcon.enabled = true;
        }
    }

    private void OnNightSurvived(int nights)
    {
        Refresh();
        StartCoroutine(Pop(dots[(nights - 1) % dots.Length].transform));
        ShowTitle($"Day {cycle.CurrentDay}", titleSeconds);
    }

    // warns about the night at dusk
    private void OnPhaseChanged(DayPhase phase)
    {
        Refresh();
        if (phase == DayPhase.Dusk)
        {
            ShowTitle($"Night {cycle.CurrentDay}", titleSeconds);
        }
    }

    private IEnumerator Pop(Transform dot)
    {
        for (float time = 0f; time < popSeconds; time += Time.deltaTime)
        {
            dot.localScale = Vector3.one * Mathf.Lerp(popScale, 1f, time / popSeconds);
            yield return null;
        }
        dot.localScale = Vector3.one;
    }

    // dots start again after a boss
    private void Refresh()
    {
        int survived = goal.NightsSurvived % dots.Length;
        bool isBossMorning = survived == 0 && goal.NightsSurvived > 0 && cycle.CurrentPhase == DayPhase.Dawn;
        for (int i = 0; i < dots.Length; i++)
        {
            bool isDone = i < survived || isBossMorning;
            bool isCurrent = i == survived && cycle.IsDark;
            dots[i].color = isDone ? survivedColor : isCurrent ? currentColor : waitingColor;
        }
    }

    private void ShowTitle(string text, float seconds)
    {
        if (titleRoutine != null)
        {
            StopCoroutine(titleRoutine);
        }
        mouseIcon.enabled = false;
        titleRoutine = StartCoroutine(FadeTitle(text, seconds));
    }

    private IEnumerator FadeTitle(string text, float seconds)
    {
        title.text = text;
        for (float time = 0f; time < seconds; time += Time.deltaTime)
        {
            title.alpha = Mathf.Clamp01(Mathf.Sin(time / seconds * Mathf.PI) * 1.6f);
            mouseIcon.color = new Color(1f, 1f, 1f, title.alpha);
            yield return null;
        }
        title.alpha = 0f;
        mouseIcon.enabled = false;
    }
}
