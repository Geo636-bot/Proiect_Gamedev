using UnityEngine;
using UnityEngine.UI;

// red screen edges when the player is hit or almost dead
public class DamageOverlayUI : MonoBehaviour
{
    [SerializeField] private Image image;
    [SerializeField, Range(0f, 1f)] private float hitAlpha = 0.3f;
    [SerializeField, Range(0f, 1f)] private float lowHealthAlpha = 0.18f;
    [SerializeField, Range(0f, 1f)] private float lowHealth = 0.3f;
    [SerializeField] private float fadeSpeed = 1.8f;

    private PlayerHealth health;
    private float hit;

    public void Initialize(PlayerHealth target)
    {
        health = target;
        health.Damaged += OnDamaged;
    }

    void OnDestroy()
    {
        if (health != null)
        {
            health.Damaged -= OnDamaged;
        }
    }

    void Update()
    {
        if (health == null)
        {
            return;
        }

        hit = Mathf.MoveTowards(hit, 0f, fadeSpeed * Time.unscaledDeltaTime);
        float low = !health.IsDead && health.Current / health.Max <= lowHealth
            ? lowHealthAlpha * (0.7f + 0.3f * Mathf.Sin(Time.time * 4f))
            : 0f;

        Color color = image.color;
        color.a = Mathf.Max(hit, low);
        image.color = color;
    }

    private void OnDamaged()
    {
        hit = hitAlpha;
    }
}
