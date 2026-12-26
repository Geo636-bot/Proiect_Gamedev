using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// great fire fuel on the HUD
public class FireBarUI : MonoBehaviour
{
    [SerializeField] private StatBarUI bar;
    [SerializeField] private RectTransform track;
    [SerializeField] private float widthPerFuel = 0.8f; // only above the first maximum
    [SerializeField] private float maxWidth = 460f;

    [Header("The fire will not let the player die, once per night")]
    [SerializeField] private Image saveIcon;
    [SerializeField] private Color usedColor = new Color(0f, 0f, 0f, 0.45f);
    [SerializeField] private RectTransform[] halves; // left half first
    [SerializeField] private float breakSeconds = 1.1f;
    [SerializeField] private float popSeconds = 1f; // when the icon comes back
    [SerializeField] private float popScale = 3f;

    private GreatFire fire;
    private bool wasReady = true;
    private float firstWidth;
    private float firstMaxFuel;

    void Start()
    {
        fire = GreatFire.Current;
        fire.Bitten += bar.Shake;
        fire.SavedPlayer += OnSaved;
        ShowHalves(false);
        firstWidth = track.sizeDelta.x;
        firstMaxFuel = fire.Fire.FirstMaxFuel;
    }

    void OnDestroy()
    {
        if (fire != null)
        {
            fire.Bitten -= bar.Shake;
            fire.SavedPlayer -= OnSaved;
        }
    }

    private void OnSaved()
    {
        StopAllCoroutines();
        StartCoroutine(Break());
    }

    private void ShowHalves(bool isShown)
    {
        foreach (RectTransform half in halves)
        {
            half.gameObject.SetActive(isShown);
        }
    }

    // runs in real time
    private IEnumerator Break()
    {
        saveIcon.transform.localScale = Vector3.one;
        ShowHalves(true);
        for (float time = 0f; time < breakSeconds; time += Time.unscaledDeltaTime)
        {
            float t = time / breakSeconds;
            float fall = Mathf.Clamp01((t - 0.25f) / 0.75f); // grows and shakes before falling
            float size = t < 0.25f ? Mathf.Lerp(1f, popScale, t * 4f) : Mathf.Lerp(popScale, popScale * 0.7f, fall);
            float shake = t < 0.25f ? Mathf.Sin(time * 90f) * 3f : 0f;
            for (int i = 0; i < halves.Length; i++)
            {
                float side = i == 0 ? -1f : 1f;
                halves[i].anchoredPosition = new Vector2(shake + side * 34f * fall, 26f * fall - 120f * fall * fall);
                halves[i].localRotation = Quaternion.Euler(0f, 0f, -side * 55f * fall);
                halves[i].localScale = Vector3.one * size;
                halves[i].GetComponent<Image>().color = new Color(1f, 1f, 1f, 1f - fall * fall);
            }
            yield return null;
        }
        ShowHalves(false);
    }

    private IEnumerator Pop()
    {
        ShowHalves(false);
        for (float time = 0f; time < popSeconds; time += Time.unscaledDeltaTime)
        {
            float t = time / popSeconds;
            float beat = Mathf.Abs(Mathf.Cos(t * Mathf.PI * 1.5f)) * (1f - t); // one big and one small beat
            saveIcon.transform.localScale = Vector3.one * Mathf.Lerp(1f, popScale, beat);
            yield return null;
        }
        saveIcon.transform.localScale = Vector3.one;
    }

    void Update()
    {
        bar.Show(fire.Fire.FuelRatio);
        bool isReady = fire.CanSave;
        saveIcon.color = isReady ? Color.white : usedColor;
        if (isReady && !wasReady)
        {
            StopAllCoroutines();
            StartCoroutine(Pop());
        }
        wasReady = isReady;

        float width = Mathf.Min(firstWidth + (fire.Fire.MaxFuel - firstMaxFuel) * widthPerFuel, maxWidth);
        if (!Mathf.Approximately(track.sizeDelta.x, width))
        {
            track.sizeDelta = new Vector2(Mathf.MoveTowards(track.sizeDelta.x, width, 60f * Time.deltaTime), track.sizeDelta.y);
        }
    }
}
