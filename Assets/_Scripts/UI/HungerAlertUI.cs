using UnityEngine;
using UnityEngine.UI;

// food icon above a hungry player
[DefaultExecutionOrder(10)] // runs after the camera
public class HungerAlertUI : MonoBehaviour
{
    [SerializeField] private RectTransform bubble;
    [SerializeField] private CanvasGroup group;
    [SerializeField] private Image background;
    [SerializeField] private Image icon;
    [SerializeField] private Sprite foodSprite;
    [SerializeField] private Sprite berriesSprite; // shown when there is no food
    [SerializeField] private GameObject eatKey;
    [SerializeField] private Color lowColor = new Color(0f, 0f, 0f, 0.6f);
    [SerializeField] private Color starvingColor = new Color(0.75f, 0.1f, 0.08f, 0.85f);
    [SerializeField] private float headHeight = 1.7f;
    [SerializeField] private float showSeconds = 4f;
    [SerializeField] private float fadeSpeed = 5f;

    private PlayerHunger hunger;
    private SurvivalGoal goal;
    private Camera mainCamera;
    private Canvas canvas;
    private RectTransform area;
    private float hideTime;

    public void Initialize(PlayerHunger targetHunger, SurvivalGoal targetGoal)
    {
        hunger = targetHunger;
        goal = targetGoal;
        hunger.StomachGrowled += OnGrowled;
        mainCamera = Camera.main;
        canvas = GetComponentInParent<Canvas>().rootCanvas;
        area = (RectTransform)transform;
        group.alpha = 0f;
    }

    void OnDestroy()
    {
        if (hunger != null)
        {
            hunger.StomachGrowled -= OnGrowled;
        }
    }

    void LateUpdate()
    {
        if (hunger == null)
        {
            return;
        }

        bool starving = hunger.IsStarving;
        bool visible = !goal.HasEnded && (starving || (hunger.IsLow && Time.time < hideTime));
        group.alpha = Mathf.MoveTowards(group.alpha, visible ? 1f : 0f, fadeSpeed * Time.unscaledDeltaTime);
        if (group.alpha <= 0f)
        {
            return;
        }

        eatKey.SetActive(hunger.HasFood);
        icon.sprite = hunger.HasFood ? foodSprite : berriesSprite;
        background.color = starving ? starvingColor : lowColor;
        bubble.localScale = Vector3.one * (1f + 0.1f * Mathf.Sin(Time.time * (starving ? 12f : 6f)));

        Vector3 screenPoint = mainCamera.WorldToScreenPoint(hunger.transform.position + Vector3.up * headHeight);
        Camera uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(area, screenPoint, uiCamera, out Vector2 position);
        if (starving)
        {
            position.x += Mathf.Sin(Time.time * 45f) * 3f;
        }
        bubble.anchoredPosition = position;
    }

    private void OnGrowled()
    {
        hideTime = Time.time + showSeconds;
    }
}
