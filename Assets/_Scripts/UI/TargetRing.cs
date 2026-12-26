using UnityEngine;
using UnityEngine.UI;

// ring around the gather target
public class TargetRing : MonoBehaviour
{
    private const string ResourcePath = "Effects/TargetRing"; // inside a Resources folder

    [SerializeField] private CanvasGroup group;
    [SerializeField] private Image fill;
    [SerializeField] private float margin = 0.6f; // space around the target
    [SerializeField] private float fadeSpeed = 9f;
    [SerializeField] private float pulseSize = 0.3f; // with every hit
    [SerializeField] private float pulseSpeed = 5f;

    [Header("Colors")]
    [SerializeField] private Color normalColor = new Color(1f, 0.95f, 0.8f, 0.75f);
    [SerializeField] private Color workColor = new Color(1f, 0.7f, 0.2f, 1f);
    [SerializeField] private Color noToolColor = new Color(1f, 0.35f, 0.28f, 0.8f);

    private PlayerGatherer gatherer;
    private float radius = 1f;
    private float pulse;

    public static void Create(PlayerGatherer target)
    {
        TargetRing ring = Instantiate(Resources.Load<TargetRing>(ResourcePath));
        ring.gatherer = target;
        ring.group.alpha = 0f;
        target.TargetChanged += ring.OnTargetChanged;
        target.Gathered += ring.OnGathered;
    }

    void OnDestroy()
    {
        if (gatherer != null)
        {
            gatherer.TargetChanged -= OnTargetChanged;
            gatherer.Gathered -= OnGathered;
        }
    }

    private void OnTargetChanged(ResourceNode node)
    {
        if (node == null)
        {
            return;
        }
        Vector3 size = node.GetComponent<Collider>().bounds.extents;
        radius = Mathf.Max(size.x, size.z) + margin;
        transform.position = new Vector3(node.transform.position.x, 0.07f, node.transform.position.z);
        fill.fillAmount = node.Left;
    }

    private void OnGathered(ResourceType type)
    {
        pulse = 1f;
    }

    void LateUpdate()
    {
        ResourceNode node = gatherer != null ? gatherer.CurrentTarget : null;
        bool isThere = node != null && !node.IsEmpty;
        group.alpha = Mathf.MoveTowards(group.alpha, isThere ? 1f : 0f, fadeSpeed * Time.deltaTime);
        pulse = Mathf.MoveTowards(pulse, 0f, pulseSpeed * Time.deltaTime);
        transform.localScale = Vector3.one * (2f * radius * (1f + pulseSize * pulse));
        if (isThere)
        {
            fill.fillAmount = Mathf.MoveTowards(fill.fillAmount, node.Left, 4f * Time.deltaTime);
            fill.color = !gatherer.HasToolFor(node) ? noToolColor : gatherer.IsWorking ? workColor : normalColor;
        }
    }
}
