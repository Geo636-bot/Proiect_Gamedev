using UnityEngine;
using UnityEngine.UI;

// red screen edges when in danger
public class DamageOverlayUI : MonoBehaviour
{
    [SerializeField] private Image image;
    [SerializeField, Range(0f, 1f)] private float hitAlpha = 0.3f;
    [SerializeField, Range(0f, 1f)] private float lowHealthAlpha = 0.18f;
    [SerializeField, Range(0f, 1f)] private float lowHealth = 0.3f;
    [SerializeField, Range(0f, 1f)] private float starvingAlpha = 0.24f;
    [SerializeField] private float fadeSpeed = 1.8f;

    private PlayerHealth health;
    private PlayerHunger hunger;
    private float hit;

    public void Initialize(PlayerHealth targetHealth, PlayerHunger targetHunger)
    {
        health = targetHealth;
        hunger = targetHunger;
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
        float warning = 0f;
        if (!health.IsDead)
        {
            bool isLow = health.Current / health.Max <= lowHealth;
            warning = Mathf.Max(isLow ? lowHealthAlpha : 0f, hunger.IsStarving ? starvingAlpha : 0f);
            warning *= 0.65f + 0.35f * Mathf.Sin(Time.time * 4f);
        }

        Color color = image.color;
        color.a = Mathf.Max(hit, warning);
        image.color = color;
    }

    private void OnDamaged()
    {
        hit = hitAlpha;
    }
}
