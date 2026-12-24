using UnityEngine;

// player health on the HUD
public class HealthBarUI : MonoBehaviour
{
    [SerializeField] private StatBarUI bar;

    private PlayerHealth health;

    public void Initialize(PlayerHealth target)
    {
        health = target;
        health.Changed += OnHealthChanged;
        OnHealthChanged(health.Current, health.Max);
    }

    void OnDestroy()
    {
        if (health != null)
        {
            health.Changed -= OnHealthChanged;
        }
    }

    private void OnHealthChanged(float current, float max)
    {
        bar.Show(current / max);
    }
}
