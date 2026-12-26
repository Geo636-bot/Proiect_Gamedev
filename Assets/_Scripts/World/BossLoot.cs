using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

// boss drop, player picks only one
public class BossLoot : MonoBehaviour
{
    private const string ResourcePath = "World/BossLoot"; // inside a Resources folder
    private const float ArmLength = 2.3f;

    // each drops once, then only cores
    private static readonly ResourceType[] Powers =
    {
        ResourceType.Hammer, ResourceType.EmberHeart, ResourceType.Boots, ResourceType.Guardian
    };

    [SerializeField] private SpriteRenderer icon;
    [SerializeField] private Transform beam;
    [SerializeField] private TMP_Text label; // name and description
    [SerializeField] private float reach = 2f;
    [SerializeField] private float bobHeight = 0.15f;

    public static event Action<ItemData> Taken;

    private static readonly List<BossLoot> Lying = new List<BossLoot>();

    public ResourceType Type => item.Type;

    private ItemData item;
    private PlayerInventory inventory;
    private Transform cameraTransform;
    private Vector3 iconPosition;
    private float startTime;

    public static void Drop(Vector3 position, PlayerInventory inventory)
    {
        List<ResourceType> choices = new List<ResourceType>();
        foreach (ResourceType power in Powers)
        {
            if (inventory.GetCount(power) == 0)
            {
                choices.Add(power);
            }
        }
        while (choices.Count > 2)
        {
            choices.RemoveAt(UnityEngine.Random.Range(0, choices.Count));
        }
        if (choices.Count < 2)
        {
            choices.Add(ResourceType.Core);
        }

        Vector3 middle = FreePlace(position);
        Vector3 side = Vector3.ProjectOnPlane(Camera.main.transform.right, Vector3.up).normalized;
        for (int i = 0; i < choices.Count; i++)
        {
            float shift = choices.Count == 1 ? 0f : (i == 0 ? -ArmLength : ArmLength);
            Put(choices[i], middle + side * shift, inventory);
        }
    }

    public static void Put(ResourceType type, Vector3 position, PlayerInventory inventory)
    {
        BossLoot loot = Instantiate(Resources.Load<BossLoot>(ResourcePath), position, Quaternion.identity);
        loot.item = inventory.GetItem(type);
        loot.inventory = inventory;
        loot.icon.sprite = loot.item.Icon;
        loot.label.text = $"{loot.item.DisplayName}\n<size=60%>{loot.item.Description}</size>";
    }

    // null when too far away
    public static BossLoot FindNear(Vector3 position)
    {
        BossLoot closest = null;
        float distance = float.MaxValue;
        foreach (BossLoot loot in Lying)
        {
            Vector3 offset = loot.transform.position - position;
            offset.y = 0f;
            if (offset.magnitude < Mathf.Min(distance, loot.reach))
            {
                distance = offset.magnitude;
                closest = loot;
            }
        }
        return closest;
    }

    // not in the dark or fire
    private static Vector3 FreePlace(Vector3 position)
    {
        position.y = 0f;
        float tooDeep = Darkness.Current.DepthOutside(position) + 1.5f + ArmLength;
        position = Vector3.MoveTowards(position, Vector3.zero, Mathf.Max(0f, tooDeep));
        float minDistance = 3f + ArmLength;
        if (position.magnitude < minDistance)
        {
            position = (position.sqrMagnitude > 0.01f ? position.normalized : Vector3.back) * minDistance;
        }
        return position;
    }

    void Awake()
    {
        Lying.Add(this);
        cameraTransform = Camera.main.transform;
        iconPosition = icon.transform.localPosition;
        startTime = Time.time;
    }

    void OnDestroy()
    {
        Lying.Remove(this);
    }

    void LateUpdate()
    {
        float age = Time.time - startTime;
        float grow = Mathf.Clamp01(age / 0.4f);
        icon.transform.rotation = cameraTransform.rotation;
        icon.transform.localPosition = iconPosition + Vector3.up * (Mathf.Sin(age * 2.5f) * bobHeight);
        icon.transform.localScale = Vector3.one * (grow * (1f + 0.06f * Mathf.Sin(age * 4f)));
        beam.localScale = new Vector3(grow, 1f, grow);
        label.transform.rotation = cameraTransform.rotation;
    }

    public void Take()
    {
        inventory.Add(item.Type, 1);
        BurstEffect.Spawn(transform.position + Vector3.up, new Color(1f, 0.75f, 0.3f), 40, 0.25f);
        Taken?.Invoke(item);
        foreach (BossLoot loot in Lying.ToArray())
        {
            if (loot != this)
            {
                BurstEffect.Spawn(loot.transform.position + Vector3.up, new Color(0.3f, 0.3f, 0.33f), 20, 0.18f);
            }
            loot.gameObject.SetActive(false); // blocks taking both in one frame
            Destroy(loot.gameObject);
        }
    }
}
