using UnityEngine;

// player stamina on the HUD
// only shows up when stamina is not full so it doesnt clutter the screen
public class StaminaBarUI : MonoBehaviour
{
    [SerializeField] private StatBarUI bar;

    [Header("Colors")]
    [SerializeField] private Color normalColor = new Color(0.30f, 0.65f, 0.95f, 1f);
    [SerializeField] private Color exhaustedColor = new Color(0.55f, 0.55f, 0.6f, 1f);

    private PlayerMovement movement;

    public void Initialize(PlayerMovement target)
    {
        movement = target;
        movement.StaminaChanged += OnStaminaChanged;
        OnStaminaChanged(movement.Stamina, movement.MaxStamina);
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
        float normalized = current / max;
        bar.gameObject.SetActive(normalized < 0.999f);
        bar.Show(normalized, movement.IsExhausted ? exhaustedColor : normalColor);
    }
}
