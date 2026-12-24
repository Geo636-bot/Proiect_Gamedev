using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// lets the player craft a campfire (3 Wood + 2 Stone) or refuel a nearby one (1 Wood) with C
[RequireComponent(typeof(PlayerInventory))]
public class CampfireCrafter : MonoBehaviour
{
    [Header("Recipe")]
    [SerializeField, Min(1)] private int woodCost = 3;
    [SerializeField, Min(1)] private int stoneCost = 2;
    [SerializeField, Min(1)] private int refuelWoodCost = 1;
    [SerializeField, Min(5f)] private float refuelSeconds = 35f;

    [Header("Placement")]
    [SerializeField] private float placeDistance = 1.9f;
    [SerializeField] private float refuelRadius = 2.6f;
    [SerializeField] private float placementCheckRadius = 0.65f;
    [SerializeField] private LayerMask blockingLayers = ~0;
    [SerializeField] private GameObject campfirePrefab;

    [Header("Optional HUD text (auto-built if empty)")]
    [SerializeField] private TMP_Text craftHintText;

    private PlayerInventory inventory;
    private float statusClearTime;
    private string temporaryStatus;
    private Color temporaryColor;
    private float nextNearCheckTime;
    private bool subscribed;

    // fired when a campfire is successfully placed / refueled / an action failed
    public event Action CampfireCrafted;
    public event Action CampfireRefueled;
    public event Action CampfireFailed;

    void Awake()
    {
        inventory = GetComponent<PlayerInventory>();
    }

    void Start()
    {
        EnsureUI();
        Subscribe();
        RefreshHint();
    }

    void OnEnable()
    {
        if (inventory != null)
        {
            Subscribe();
        }
    }

    void OnDisable()
    {
        Unsubscribe();
    }

    void Update()
    {
        if (Time.timeScale <= 0f)
        {
            return;
        }

        bool craftPressed =
            (Keyboard.current != null && Keyboard.current.cKey.wasPressedThisFrame) ||
            (Gamepad.current != null && Gamepad.current.buttonNorth.wasPressedThisFrame);

        if (craftPressed)
        {
            TryCraftOrRefuel();
        }

        if (!string.IsNullOrEmpty(temporaryStatus) && Time.time >= statusClearTime)
        {
            temporaryStatus = null;
            RefreshHint();
        }
        else if (Time.time >= nextNearCheckTime)
        {
            nextNearCheckTime = Time.time + 0.25f;
            if (string.IsNullOrEmpty(temporaryStatus))
            {
                RefreshHint();
            }
        }
    }

    public bool TryCraftOrRefuel()
    {
        if (inventory == null)
        {
            return false;
        }

        // if standing right next to an existing campfire that can take fuel, refuel it instead
        Campfire nearby = Campfire.FindClosest(transform.position, refuelRadius);
        if (nearby != null && nearby.FuelRatio < 0.85f)
        {
            if (inventory.GetCount(ResourceType.Wood) >= refuelWoodCost)
            {
                inventory.Add(ResourceType.Wood, -refuelWoodCost);
                nearby.AddFuel(refuelSeconds);
                ShowTemporaryStatus("Campfire refueled!", new Color(1f, 0.80f, 0.35f, 1f));
                CampfireRefueled?.Invoke();
                return true;
            }

            ShowTemporaryStatus($"Need {refuelWoodCost} Wood to refuel", new Color(0.95f, 0.72f, 0.25f, 1f));
            CampfireFailed?.Invoke();
            return false;
        }

        if (!HasCraftResources())
        {
            ShowTemporaryStatus($"Need {woodCost} Wood & {stoneCost} Stone", new Color(0.95f, 0.72f, 0.25f, 1f));
            CampfireFailed?.Invoke();
            return false;
        }

        Vector3 forward = transform.forward;
        forward.y = 0f;
        if (forward.sqrMagnitude < 0.001f)
        {
            forward = Vector3.forward;
        }
        forward.Normalize();

        Vector3 targetPos = transform.position + forward * placeDistance;
        targetPos.y = 0f;

        if (Physics.CheckSphere(targetPos + Vector3.up * 0.8f, placementCheckRadius, blockingLayers, QueryTriggerInteraction.Ignore))
        {
            ShowTemporaryStatus("Spot blocked - move to open ground", new Color(0.95f, 0.45f, 0.35f, 1f));
            CampfireFailed?.Invoke();
            return false;
        }

        inventory.Add(ResourceType.Wood, -woodCost);
        inventory.Add(ResourceType.Stone, -stoneCost);

        if (campfirePrefab != null)
        {
            Instantiate(campfirePrefab, targetPos, Quaternion.identity);
        }
        else
        {
            Campfire.CreateDefault(targetPos);
        }

        ShowTemporaryStatus("Campfire placed!", new Color(0.55f, 0.95f, 0.58f, 1f));
        CampfireCrafted?.Invoke();
        return true;
    }

    private bool HasCraftResources()
    {
        return inventory != null
            && inventory.GetCount(ResourceType.Wood) >= woodCost
            && inventory.GetCount(ResourceType.Stone) >= stoneCost;
    }

    private void Subscribe()
    {
        if (subscribed || inventory == null)
        {
            return;
        }

        inventory.Changed += OnInventoryChanged;
        subscribed = true;
    }

    private void Unsubscribe()
    {
        if (!subscribed || inventory == null)
        {
            return;
        }

        inventory.Changed -= OnInventoryChanged;
        subscribed = false;
    }

    private void OnInventoryChanged(ResourceType type, int count)
    {
        if (string.IsNullOrEmpty(temporaryStatus))
        {
            RefreshHint();
        }
    }

    private void ShowTemporaryStatus(string message, Color color)
    {
        temporaryStatus = message;
        temporaryColor = color;
        statusClearTime = Time.time + 1.6f;

        if (craftHintText != null)
        {
            craftHintText.text = temporaryStatus;
            craftHintText.color = temporaryColor;
        }
    }

    private void RefreshHint()
    {
        if (craftHintText == null || inventory == null)
        {
            return;
        }

        Campfire nearby = Campfire.FindClosest(transform.position, refuelRadius);
        if (nearby != null && nearby.FuelRatio < 0.85f && inventory.GetCount(ResourceType.Wood) >= refuelWoodCost)
        {
            craftHintText.text = $"[C] Refuel Fire ({refuelWoodCost}W)";
            craftHintText.color = new Color(1f, 0.82f, 0.36f, 1f);
            return;
        }

        if (Campfire.IsNearLitCampfire(transform.position))
        {
            craftHintText.text = "Warm by fire (slow hunger)";
            craftHintText.color = new Color(1f, 0.84f, 0.45f, 1f);
            return;
        }

        if (HasCraftResources())
        {
            craftHintText.text = $"[C] Campfire ({woodCost}W, {stoneCost}S)";
            craftHintText.color = new Color(0.65f, 0.96f, 0.68f, 1f);
        }
        else
        {
            craftHintText.text = $"Campfire: {woodCost}W, {stoneCost}S";
            craftHintText.color = new Color(0.78f, 0.78f, 0.78f, 0.9f);
        }
    }

    private void EnsureUI()
    {
        if (craftHintText != null)
        {
            return;
        }

        Canvas canvas = FindAnyObjectByType<Canvas>();
        if (canvas == null)
        {
            return;
        }

        TMP_Text existingTmp = canvas.GetComponentInChildren<TMP_Text>(true);
        TMP_FontAsset sharedFont = existingTmp != null ? existingTmp.font : null;

        // compact panel directly below HungerPanel (top-left, 300px wide)
        GameObject panelObj = new GameObject("CraftPanel", typeof(RectTransform), typeof(Image));
        panelObj.transform.SetParent(canvas.transform, false);

        RectTransform panelRect = panelObj.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0f, 1f);
        panelRect.anchorMax = new Vector2(0f, 1f);
        panelRect.pivot = new Vector2(0f, 1f);
        panelRect.anchoredPosition = new Vector2(24f, -322f);
        panelRect.sizeDelta = new Vector2(300f, 46f);

        Image panelBg = panelObj.GetComponent<Image>();
        panelBg.color = new Color(0f, 0f, 0f, 0.45f);
        panelBg.raycastTarget = false;

        GameObject textObj = new GameObject("CraftHintText", typeof(RectTransform), typeof(TextMeshProUGUI));
        textObj.transform.SetParent(panelRect, false);
        RectTransform textRect = textObj.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(14f, 4f);
        textRect.offsetMax = new Vector2(-14f, -4f);

        TextMeshProUGUI tmp = textObj.GetComponent<TextMeshProUGUI>();
        if (sharedFont != null)
        {
            tmp.font = sharedFont;
        }
        tmp.fontSize = 20f;
        tmp.alignment = TextAlignmentOptions.MidlineLeft;
        tmp.color = Color.white;
        tmp.raycastTarget = false;
        craftHintText = tmp;
    }
}
