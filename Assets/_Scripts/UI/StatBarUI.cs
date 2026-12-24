using UnityEngine;
using UnityEngine.UI;

// one bar on the HUD, pulses when it is low
public class StatBarUI : MonoBehaviour
{
    [SerializeField] private RectTransform fill;
    [SerializeField] private Image fillImage;
    [SerializeField] private Color color = Color.white;
    [SerializeField, Range(0f, 1f)] private float lowThreshold = 0.25f;

    private bool isLow;

    public void Show(float normalized)
    {
        Show(normalized, color);
    }

    public void Show(float normalized, Color fillColor)
    {
        normalized = Mathf.Clamp01(normalized);
        fill.anchorMax = new Vector2(normalized, 1f);
        fillImage.color = fillColor;
        isLow = normalized <= lowThreshold;
    }

    void Update()
    {
        if (isLow)
        {
            Color current = fillImage.color;
            current.a = 0.65f + 0.35f * Mathf.Sin(Time.time * 6f);
            fillImage.color = current;
        }
    }
}
