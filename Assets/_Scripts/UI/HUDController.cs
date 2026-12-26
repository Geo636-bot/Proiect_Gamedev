using System.Collections;
using TMPro;
using UnityEngine;

// shows the action near the player
public class HUDController : MonoBehaviour
{
    [Header("Data sources")]
    [SerializeField] private PlayerInventory inventory;
    [SerializeField] private PlayerGatherer gatherer;

    [Header("Interact hint")]
    [SerializeField] private GameObject interactHint;
    [SerializeField] private TMP_Text interactHintText;
    [SerializeField] private float noticeTime = 1.2f; // seconds a message stays

    private RectTransform hintRect;
    private Vector2 hintPosition;
    private Vector2 hintOffset;
    private Coroutine shakeRoutine;
    private string notice; // null means no message
    private float noticeEndTime;
    private bool isBuilding; // a click builds

    void Awake()
    {
        hintRect = interactHint.GetComponent<RectTransform>();
        hintPosition = hintRect.anchoredPosition;
    }

    void OnEnable()
    {
        if (inventory != null)
        {
            inventory.Changed += OnInventoryChanged;
        }
        if (gatherer != null)
        {
            gatherer.TargetChanged += OnTargetChanged;
            gatherer.PlaceChanged += Refresh;
            gatherer.Refused += OnRefused;
            gatherer.TooTired += OnTooTired;
        }
        PlayerParry.ShieldMissing += OnShieldMissing;
    }

    void OnDisable()
    {
        if (inventory != null)
        {
            inventory.Changed -= OnInventoryChanged;
        }
        if (gatherer != null)
        {
            gatherer.TargetChanged -= OnTargetChanged;
            gatherer.PlaceChanged -= Refresh;
            gatherer.Refused -= OnRefused;
            gatherer.TooTired -= OnTooTired;
        }
        PlayerParry.ShieldMissing -= OnShieldMissing;
    }

    void Update()
    {
        if (notice != null && Time.time >= noticeEndTime)
        {
            notice = null;
            Refresh();
        }
    }

    private void OnShieldMissing()
    {
        ShowNotice("Need shield");
    }

    private void OnTooTired()
    {
        ShowNotice("Too tired");
    }

    private void ShowNotice(string text)
    {
        notice = text;
        noticeEndTime = Time.time + noticeTime;
        Refresh();
        OnRefused();
    }

    private void Refresh()
    {
        OnTargetChanged(gatherer != null ? gatherer.CurrentTarget : null);
    }

    void Start()
    {
        Refresh();
    }

    // hint depends on free space
    private void OnInventoryChanged(ResourceType type, int count)
    {
        Refresh();
    }

    public void SetBuilding(bool value)
    {
        isBuilding = value;
        Refresh();
    }

    // makes room for the inventory panel
    public void SetHintOffset(float offset)
    {
        hintOffset = Vector2.up * offset;
        hintRect.anchoredPosition = hintPosition + hintOffset;
    }

    private void OnRefused()
    {
        if (shakeRoutine != null)
        {
            StopCoroutine(shakeRoutine);
        }
        shakeRoutine = StartCoroutine(ShakeHint());
    }

    private IEnumerator ShakeHint()
    {
        const float Duration = 0.35f;
        for (float time = 0f; time < Duration; time += Time.deltaTime)
        {
            float shake = Mathf.Sin(time * 60f) * 9f * (1f - time / Duration);
            hintRect.anchoredPosition = hintPosition + hintOffset + Vector2.right * shake;
            yield return null;
        }
        hintRect.anchoredPosition = hintPosition + hintOffset;
        shakeRoutine = null;
    }

    private void OnTargetChanged(ResourceNode target)
    {
        bool isAtFire = gatherer != null && gatherer.IsAtFire;
        bool isAtLoot = gatherer != null && gatherer.Loot != null;
        bool showsTarget = target != null && !(isBuilding && PlayerGatherer.IsHard(target.Type));
        interactHint.SetActive(notice != null || isAtLoot || showsTarget || isAtFire);
        if (notice != null)
        {
            interactHintText.text = notice;
        }
        else if (isAtLoot)
        {
            interactHintText.text = "[F] Take";
        }
        else if (showsTarget)
        {
            interactHintText.text = HintFor(target);
        }
        else if (isAtFire)
        {
            interactHintText.text = gatherer.HasWood ? "[F] Add wood" : "Needs wood";
        }
    }

    private string HintFor(ResourceNode target)
    {
        if (gatherer != null && !gatherer.HasToolFor(target))
        {
            return target.NeedsAxe ? "Need axe" : "Need pickaxe";
        }
        if (inventory != null && !inventory.CanAdd(target.Type))
        {
            return "Inventory full";
        }
        return $"[{(PlayerGatherer.IsHard(target.Type) ? "LMB" : "F")}] {ActionFor(target.Type)}";
    }

    private static string ActionFor(ResourceType type)
    {
        switch (type)
        {
            case ResourceType.Wood:
                return "Chop";
            case ResourceType.Stone:
            case ResourceType.Iron:
                return "Break";
            default:
                return "Pick";
        }
    }
}
