using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// HUD bar, icon beats when low
public class StatBarUI : MonoBehaviour
{
    [SerializeField] private RectTransform fill;
    [SerializeField] private Image fillImage;
    [SerializeField] private RectTransform icon;
    [SerializeField] private Color color = Color.white;
    [SerializeField] private Color lowColor = new Color(1f, 0.22f, 0.16f, 1f);
    [SerializeField, Range(0f, 1f)] private float lowThreshold = 0.3f;

    private bool isLow;
    private float speed;
    private Vector2 restPosition;
    private bool hasRestPosition;

    public void Show(float normalized)
    {
        Show(normalized, color);
    }

    public void Show(float normalized, Color fillColor)
    {
        normalized = Mathf.Clamp01(normalized);
        isLow = normalized <= lowThreshold;
        speed = normalized <= lowThreshold * 0.35f ? 9f : 5f;
        // small steps avoid constant HUD rebuilds
        float shown = Mathf.Ceil(normalized * 240f) / 240f;
        if (fill.anchorMax.x != shown)
        {
            fill.anchorMax = new Vector2(shown, 1f);
        }
        fillImage.color = isLow ? lowColor : fillColor;
        if (!isLow)
        {
            icon.localScale = Vector3.one;
        }
    }

    public void Shake()
    {
        if (isActiveAndEnabled)
        {
            StopAllCoroutines();
            StartCoroutine(ShakeRoutine());
        }
    }

    private IEnumerator ShakeRoutine()
    {
        const float Duration = 0.35f;
        RectTransform rect = (RectTransform)transform;
        if (!hasRestPosition)
        {
            restPosition = rect.anchoredPosition;
            hasRestPosition = true;
        }
        for (float time = 0f; time < Duration; time += Time.deltaTime)
        {
            rect.anchoredPosition = restPosition + Vector2.right * (Mathf.Sin(time * 60f) * 8f * (1f - time / Duration));
            yield return null;
        }
        rect.anchoredPosition = restPosition;
    }

    void Update()
    {
        if (!isLow)
        {
            return;
        }

        float beat = Mathf.Abs(Mathf.Sin(Time.time * speed));
        icon.localScale = Vector3.one * (1f + 0.28f * beat);
        fillImage.color = Color.Lerp(lowColor, Color.white, 0.35f * beat);
    }
}
