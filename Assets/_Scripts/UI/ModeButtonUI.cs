using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// button that opens crafting or building
public class ModeButtonUI : MonoBehaviour, IPointerClickHandler
{
    [SerializeField] private PlayerMode mode;
    [SerializeField] private Image background;
    [SerializeField] private Color normalColor = new Color(0.04f, 0.05f, 0.07f, 0.68f);
    [SerializeField] private Color openColor = new Color(0.55f, 0.42f, 0.12f, 0.85f);
    [SerializeField] private Color newColor = new Color(0.95f, 0.70f, 0.22f, 0.9f);
    [SerializeField] private float checkInterval = 0.25f;

    private PlayerModes modes;
    private PlayerCrafting crafting;
    private float nextCheckTime;
    private int seenRecipes; // craftable recipes when last open
    private bool hasNew;

    public void Initialize(PlayerModes targetModes, PlayerCrafting targetCrafting)
    {
        modes = targetModes;
        crafting = targetCrafting;
    }

    void Update()
    {
        if (modes == null)
        {
            return;
        }

        bool isOpen = modes.Current == mode;
        if (mode == PlayerMode.Craft && Time.time >= nextCheckTime)
        {
            nextCheckTime = Time.time + checkInterval;
            int possible = crafting.GetAvailable().FindAll(crafting.CanAfford).Count;
            seenRecipes = isOpen ? possible : Mathf.Min(seenRecipes, possible);
            hasNew = possible > seenRecipes;
        }

        Color rest = isOpen ? openColor : normalColor;
        float glow = hasNew && !isOpen ? 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 5f) : 0f;
        background.color = Color.Lerp(rest, newColor, glow);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left && Time.timeScale > 0f)
        {
            modes.Toggle(mode);
        }
    }
}
