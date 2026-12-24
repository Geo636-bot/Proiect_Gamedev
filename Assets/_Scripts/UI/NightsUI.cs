using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// one dot for each night of the run and a short title when the night starts
public class NightsUI : MonoBehaviour
{
    [SerializeField] private Image dotTemplate;
    [SerializeField] private Color waitingColor = new Color(1f, 1f, 1f, 0.22f);
    [SerializeField] private Color currentColor = new Color(0.45f, 0.60f, 0.95f, 1f);
    [SerializeField] private Color survivedColor = new Color(1f, 0.74f, 0.28f, 1f);

    [Header("Night title")]
    [SerializeField] private TMP_Text title;
    [SerializeField] private float titleSeconds = 2.4f;

    private SurvivalGoal goal;
    private DayNightCycle cycle;
    private Image[] dots;

    public void Initialize(SurvivalGoal targetGoal, DayNightCycle targetCycle)
    {
        goal = targetGoal;
        cycle = targetCycle;

        dots = new Image[goal.TargetNights];
        for (int i = 0; i < dots.Length; i++)
        {
            dots[i] = Instantiate(dotTemplate, dotTemplate.transform.parent);
            dots[i].gameObject.SetActive(true);
        }
        dotTemplate.gameObject.SetActive(false);
        title.alpha = 0f;

        goal.NightSurvived += OnNightSurvived;
        cycle.NightStarted += OnNightStarted;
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
            cycle.NightStarted -= OnNightStarted;
        }
    }

    private void OnNightSurvived(int nights)
    {
        Refresh();
    }

    private void OnNightStarted()
    {
        Refresh();
        StartCoroutine(ShowTitle($"Night {goal.NightsSurvived + 1}"));
    }

    private void Refresh()
    {
        for (int i = 0; i < dots.Length; i++)
        {
            bool isCurrent = i == goal.NightsSurvived && cycle.IsNight;
            dots[i].color = i < goal.NightsSurvived ? survivedColor : isCurrent ? currentColor : waitingColor;
        }
    }

    private IEnumerator ShowTitle(string text)
    {
        title.text = text;
        for (float time = 0f; time < titleSeconds; time += Time.deltaTime)
        {
            title.alpha = Mathf.Clamp01(Mathf.Sin(time / titleSeconds * Mathf.PI) * 1.6f);
            yield return null;
        }
        title.alpha = 0f;
    }
}
