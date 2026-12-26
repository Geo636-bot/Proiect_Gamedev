using UnityEngine;

// arrow to the great fire
public class FireArrowUI : MonoBehaviour
{
    [SerializeField] private RectTransform sign;
    [SerializeField] private RectTransform arrow; // turns around the sign
    [SerializeField] private float arrowDistance = 44f;
    [SerializeField] private Vector2 border = new Vector2(110f, 235f);
    [SerializeField] private float pulseSpeed = 7f; // when it gets dark
    [SerializeField] private float pulseSize = 0.16f;

    private DayNightCycle cycle;
    private Transform player;
    private Camera view;
    private RectTransform area;

    public void Initialize(Transform targetPlayer, DayNightCycle targetCycle)
    {
        player = targetPlayer;
        cycle = targetCycle;
        view = Camera.main;
        area = (RectTransform)transform;
    }

    void LateUpdate()
    {
        Vector3 fire = GreatFire.Current.transform.position;
        Vector3 onScreen = view.WorldToViewportPoint(fire);
        bool isVisible = onScreen.z > 0f && onScreen.x > 0f && onScreen.x < 1f && onScreen.y > 0f && onScreen.y < 1f;
        if (sign.gameObject.activeSelf == isVisible)
        {
            sign.gameObject.SetActive(!isVisible);
        }
        if (isVisible)
        {
            return;
        }

        // world direction to screen direction
        Vector3 way = Quaternion.Euler(0f, -view.transform.eulerAngles.y, 0f) * (fire - player.position);
        Vector2 direction = new Vector2(way.x, way.z).normalized;
        Vector2 half = area.rect.size * 0.5f - border;
        float scale = Mathf.Min(half.x / Mathf.Max(Mathf.Abs(direction.x), 0.001f), half.y / Mathf.Max(Mathf.Abs(direction.y), 0.001f));
        sign.anchoredPosition = direction * scale;
        arrow.anchoredPosition = direction * arrowDistance;
        arrow.localRotation = Quaternion.Euler(0f, 0f, Vector2.SignedAngle(Vector2.up, direction));
        float pulse = cycle.IsDark ? 1f + pulseSize * (1f + Mathf.Sin(Time.time * pulseSpeed)) : 1f;
        sign.localScale = Vector3.one * pulse;
    }
}
