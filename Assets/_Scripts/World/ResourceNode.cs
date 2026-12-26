using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// something the player can gather
public class ResourceNode : MonoBehaviour
{
    private static readonly Color LeafColor = new Color(0.25f, 0.48f, 0.2f);
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static MaterialPropertyBlock flashBlock;

    [Header("Resource")]
    [SerializeField] private ResourceType resourceType = ResourceType.Wood;
    [SerializeField, Min(1)] private int amount = 3;
    [SerializeField] private bool needsAxe;
    [SerializeField] private bool needsPickaxe;
    [SerializeField] private bool isHeavy; // stops the boss

    [Header("Gather feedback")]
    [SerializeField] private float punchScale = 0.15f;
    [SerializeField] private float shakeAngle = 10f;
    [SerializeField] private float shakeSeconds = 0.35f;
    [SerializeField] private float flashSeconds = 0.09f;
    [SerializeField, Range(0f, 1f)] private float flashStrength = 0.45f;

    [SerializeField] private Color chipColor = new Color(0.45f, 0.29f, 0.17f);
    [SerializeField] private int chipCount = 7;

    [Tooltip("children with this name disappear one by one")]
    [SerializeField] private string fruitName = "Berry";

    [Header("When it is empty")]
    [SerializeField] private float fallTime = 0.75f; // only for trees
    [SerializeField] private float shrinkTime = 0.3f;

    [Header("Regrow")]
    [Tooltip("seconds for one unit to grow back. 0 = gets destroyed when empty (trees, rocks)")]
    [SerializeField, Min(0f)] private float regrowTime = 0f;

    private Vector3 initialScale;
    private Quaternion initialRotation;
    private Vector3 shakeAxis = Vector3.right;
    private Coroutine punchRoutine;
    private MeshRenderer[] parts;
    private int startAmount;
    private float growth; // next unit, from 0 to 1
    // berries show how much is left
    private readonly List<Transform> fruits = new List<Transform>();
    private readonly List<Vector3> fruitScales = new List<Vector3>();

    public ResourceType Type => resourceType;
    public int Amount => amount;
    public float Left => (float)amount / startAmount; // 1 means full
    public bool IsEmpty => amount <= 0;
    public bool NeedsAxe => needsAxe;
    public bool NeedsPickaxe => needsPickaxe;
    public bool IsHeavy => isHeavy;
    public bool GrowsBack => regrowTime > 0f;

    // when it is empty and disappears
    public static event Action<ResourceNode> Depleted;
    // when an empty bush grows back
    public static event Action<ResourceNode> Regrew;

    void Awake()
    {
        initialScale = transform.localScale;
        initialRotation = transform.rotation;
        startAmount = amount;
        parts = GetComponentsInChildren<MeshRenderer>(true);

        foreach (Transform child in GetComponentsInChildren<Transform>(true))
        {
            if (child != transform && child.name.StartsWith(fruitName))
            {
                fruits.Add(child);
                fruitScales.Add(child.localScale);
            }
        }
        enabled = regrowTime > 0f; // only the bushes need Update
    }

    void Update()
    {
        if (amount >= startAmount)
        {
            return;
        }

        growth += Time.deltaTime / regrowTime;
        if (growth >= 1f)
        {
            growth = 0f;
            amount++;
            PlayPunch(); // shows that a unit grew
            if (amount == 1)
            {
                Regrew?.Invoke(this);
            }
        }
        ShowFruits();
    }

    // hides picked berries, grows new ones
    private void ShowFruits()
    {
        for (int i = 0; i < fruits.Count; i++)
        {
            int unit = i * startAmount / fruits.Count;
            float size = unit < amount ? 1f : Mathf.Clamp01(amount + growth - unit) * 0.6f; // small until it is ripe
            fruits[i].gameObject.SetActive(size > 0.05f);
            fruits[i].localScale = fruitScales[i] * size;
        }
    }

    // from a saved game
    public void Restore(int savedAmount)
    {
        amount = Mathf.Clamp(savedAmount, 0, startAmount);
        ShowFruits();
    }

    // takes one unit
    public bool TryGather(Vector3 from, out ResourceType gatheredType)
    {
        gatheredType = resourceType;
        if (amount <= 0)
        {
            return false;
        }

        amount--;
        Vector3 toPlayer = (from - transform.position).normalized;
        shakeAxis = Vector3.Cross(Vector3.up, new Vector3(-toPlayer.x, 0f, -toPlayer.z)); // away from the hit first
        BurstEffect.Spawn(transform.position + toPlayer * 0.6f + Vector3.up * 0.5f, chipColor, chipCount, 0.14f);
        StartCoroutine(Flash());
        if (amount > 0 || regrowTime > 0f)
        {
            PlayPunch();
            ShowFruits();
        }
        else
        {
            Depleted?.Invoke(this);
            StartCoroutine(Collapse(from));
        }
        return true;
    }

    // the boss breaks trees and rocks
    public void Trample(Vector3 from, Collider body)
    {
        bool isTreeOrRock = resourceType == ResourceType.Wood || resourceType == ResourceType.Stone;
        if (!isTreeOrRock)
        {
            Physics.IgnoreCollision(GetComponent<Collider>(), body);
        }
        else if (amount > 0)
        {
            amount = 0;
            Depleted?.Invoke(this);
            StartCoroutine(Collapse(from));
        }
    }

    // trees fall, then everything shrinks
    private IEnumerator Collapse(Vector3 from)
    {
        foreach (Collider part in GetComponentsInChildren<Collider>())
        {
            part.enabled = false;
        }
        if (punchRoutine != null)
        {
            StopCoroutine(punchRoutine);
        }
        transform.rotation = initialRotation;

        if (resourceType == ResourceType.Wood)
        {
            Vector3 away = transform.position - from;
            away.y = 0f;
            Quaternion start = transform.rotation;
            Vector3 axis = Vector3.Cross(Vector3.up, away.normalized);
            for (float time = 0f; time < fallTime; time += Time.deltaTime)
            {
                float t = time / fallTime;
                transform.rotation = Quaternion.AngleAxis(84f * t * t, axis) * start;
                yield return null;
            }
            BurstEffect.Spawn(transform.position + away.normalized * 2.4f + Vector3.up * 0.3f, LeafColor, 22, 0.2f);
            yield return new WaitForSeconds(0.25f);
        }
        else
        {
            BurstEffect.Spawn(transform.position + Vector3.up * 0.4f, chipColor, 18, 0.22f);
        }

        for (float time = 0f; time < shrinkTime; time += Time.deltaTime)
        {
            transform.localScale = initialScale * (1f - time / shrinkTime);
            yield return null;
        }
        Destroy(gameObject);
    }

    private IEnumerator Flash()
    {
        if (flashBlock == null)
        {
            flashBlock = new MaterialPropertyBlock();
        }
        List<MeshRenderer> flashing = new List<MeshRenderer>();
        foreach (MeshRenderer part in parts)
        {
            // skip see-through leaves
            if (part == null || part.HasPropertyBlock())
            {
                continue;
            }
            flashing.Add(part);
            Material[] materials = part.sharedMaterials;
            for (int i = 0; i < materials.Length; i++)
            {
                flashBlock.SetColor(BaseColorId, Color.Lerp(materials[i].GetColor(BaseColorId), Color.white, flashStrength));
                part.SetPropertyBlock(flashBlock, i);
            }
        }
        yield return new WaitForSeconds(flashSeconds);
        foreach (MeshRenderer part in flashing)
        {
            for (int i = 0; part != null && i < part.sharedMaterials.Length; i++)
            {
                part.SetPropertyBlock(null, i);
            }
        }
    }

    // small shake effect
    private void PlayPunch()
    {
        if (punchRoutine != null)
        {
            StopCoroutine(punchRoutine);
        }
        punchRoutine = StartCoroutine(Punch());
    }

    private IEnumerator Punch()
    {
        for (float time = 0f; time < shakeSeconds; time += Time.deltaTime)
        {
            float t = time / shakeSeconds;
            float angle = Mathf.Sin(t * Mathf.PI * 4f) * shakeAngle * (1f - t);
            transform.rotation = Quaternion.AngleAxis(angle, shakeAxis) * initialRotation;
            transform.localScale = initialScale * (1f + Mathf.Sin(Mathf.Min(1f, t * 2f) * Mathf.PI) * punchScale);
            yield return null;
        }
        transform.rotation = initialRotation;
        transform.localScale = initialScale;
        punchRoutine = null;
    }
}
