using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// resource on the map (tree, rock, bush)
public class ResourceNode : MonoBehaviour
{
    [Header("Resource")]
    [SerializeField] private ResourceType resourceType = ResourceType.Wood;
    [SerializeField] private string displayName = "Tree";
    [SerializeField, Min(1)] private int amount = 3;

    [Header("Gather feedback")]
    [SerializeField] private float punchScale = 0.15f;
    [SerializeField] private float punchDuration = 0.15f;

    [Header("Regrow")]
    [Tooltip("seconds until it fills up again. 0 = gets destroyed when empty (trees, rocks)")]
    [SerializeField, Min(0f)] private float regrowTime = 0f;

    private Vector3 initialScale;
    private Coroutine punchRoutine;
    private int startAmount;
    // the berries on the bush, we hide them when its empty
    private readonly List<GameObject> fruitVisuals = new List<GameObject>();

    public ResourceType Type => resourceType;
    public string DisplayName => displayName;
    public int Amount => amount;
    public bool IsEmpty => amount <= 0;

    // fired when the last unit is taken and the node disappears (tree falls, rock breaks)
    public static event Action<ResourceNode> Depleted;
    // fired when an empty bush regrows its fruit
    public static event Action<ResourceNode> Regrew;

    void Awake()
    {
        initialScale = transform.localScale;
        startAmount = amount;

        // children called "Berry_..." are the fruits (see BerryBush prefab)
        foreach (Transform child in GetComponentsInChildren<Transform>(true))
        {
            if (child != transform && child.name.StartsWith("Berry"))
            {
                fruitVisuals.Add(child.gameObject);
            }
        }
    }

    // takes one unit, disappears when empty (or waits to regrow)
    public bool TryGather(out ResourceType gatheredType)
    {
        gatheredType = resourceType;
        if (amount <= 0)
        {
            return false;
        }

        amount--;
        if (amount > 0)
        {
            PlayPunch();
        }
        else if (regrowTime > 0f)
        {
            PlayPunch();
            SetFruitsVisible(false);
            StartCoroutine(Regrow());
        }
        else
        {
            Depleted?.Invoke(this);
            Destroy(gameObject);
        }
        return true;
    }

    private IEnumerator Regrow()
    {
        // scaled time so it doesnt regrow while paused
        yield return new WaitForSeconds(regrowTime);
        amount = startAmount;
        SetFruitsVisible(true);
        PlayPunch(); // little pop so you notice
        Regrew?.Invoke(this);
    }

    private void SetFruitsVisible(bool visible)
    {
        foreach (GameObject fruit in fruitVisuals)
        {
            if (fruit != null)
            {
                fruit.SetActive(visible);
            }
        }
    }

    // small effect when hit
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
        float elapsed = 0f;
        while (elapsed < punchDuration)
        {
            elapsed += Time.deltaTime;
            float factor = 1f + Mathf.Sin(elapsed / punchDuration * Mathf.PI) * punchScale;
            transform.localScale = initialScale * factor;
            yield return null;
        }
        transform.localScale = initialScale;
        punchRoutine = null;
    }
}
