using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

// left click attack, stronger with a spear in the inventory
[RequireComponent(typeof(PlayerInventory))]
public class PlayerAttack : MonoBehaviour
{
    private const string SpearPath = "Player/Spear"; // inside a Resources folder
    private const string SlashPath = "Player/Slash";

    [Header("Attack")]
    [SerializeField] private int handDamage = 1;
    [SerializeField] private int spearDamage = 2;
    [SerializeField] private float handRange = 1.9f;
    [SerializeField] private float spearRange = 2.6f;
    [SerializeField, Range(10f, 360f)] private float arc = 130f;
    [SerializeField] private float cooldown = 0.45f;

    [Header("Spear")]
    [SerializeField] private float thrustDistance = 0.7f;
    [SerializeField] private float thrustTime = 0.18f;

    public bool HasSpear => inventory.GetCount(ResourceType.Spear) > 0;

    public event Action Swung;

    private static readonly Collider[] Hits = new Collider[32];

    private PlayerInventory inventory;
    private PlayerMovement movement;
    private Transform spear;
    private Vector3 spearRestPosition;
    private SlashEffect slashPrefab;
    private float nextAttackTime;

    void Awake()
    {
        inventory = GetComponent<PlayerInventory>();
        movement = GetComponent<PlayerMovement>();
        slashPrefab = Resources.Load<SlashEffect>(SlashPath);

        GameObject spearPrefab = Resources.Load<GameObject>(SpearPath);
        if (spearPrefab != null)
        {
            spear = Instantiate(spearPrefab, transform, false).transform;
            spearRestPosition = spear.localPosition;
            spear.gameObject.SetActive(false);
        }
    }

    void OnEnable()
    {
        inventory.SlotsChanged += RefreshSpear;
        RefreshSpear();
    }

    void OnDisable()
    {
        inventory.SlotsChanged -= RefreshSpear;
    }

    void Update()
    {
        if (Time.timeScale <= 0f)
        {
            return;
        }

        bool clicked = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame && !IsMouseOverUI();
        bool pressed = Gamepad.current != null && Gamepad.current.rightTrigger.wasPressedThisFrame;
        if (clicked || pressed)
        {
            TryAttack();
        }
    }

    public bool TryAttack()
    {
        if (Time.time < nextAttackTime)
        {
            return false;
        }
        nextAttackTime = Time.time + cooldown;

        float range = HasSpear ? spearRange : handRange;
        int count = Physics.OverlapSphereNonAlloc(transform.position, range + 1f, Hits);
        Vector3 forward = AimDirection(count);

        Swung?.Invoke();
        ShowSwing(forward, range);

        int damage = HasSpear ? spearDamage : handDamage;
        for (int i = 0; i < count; i++)
        {
            if (!Hits[i].TryGetComponent(out Monster monster))
            {
                continue;
            }
            Vector3 toMonster = FlatDirectionTo(Hits[i], out float distance);
            if (distance <= range && Vector3.Angle(forward, toMonster) <= arc * 0.5f)
            {
                monster.TakeHit(damage, transform.position);
            }
        }
        return true;
    }

    // turns to the closest monster, or stays the way the player looks
    private Vector3 AimDirection(int count)
    {
        Vector3 direction = transform.forward;
        float closest = float.MaxValue;
        for (int i = 0; i < count; i++)
        {
            if (!Hits[i].TryGetComponent(out Monster _))
            {
                continue;
            }
            Vector3 toMonster = FlatDirectionTo(Hits[i], out float distance);
            if (distance < closest)
            {
                closest = distance;
                direction = toMonster;
            }
        }

        if (closest < float.MaxValue && movement != null)
        {
            movement.Face(direction);
        }
        return direction;
    }

    private Vector3 FlatDirectionTo(Collider other, out float distance)
    {
        Vector3 closestPoint = other.ClosestPoint(transform.position) - transform.position;
        closestPoint.y = 0f;
        distance = closestPoint.magnitude;

        Vector3 direction = other.transform.position - transform.position;
        direction.y = 0f;
        return direction.normalized;
    }

    private void ShowSwing(Vector3 forward, float range)
    {
        if (slashPrefab != null)
        {
            Instantiate(slashPrefab, transform.position, Quaternion.LookRotation(forward)).Play(range, arc);
        }
        if (spear != null && spear.gameObject.activeSelf)
        {
            StopAllCoroutines();
            StartCoroutine(Thrust());
        }
    }

    private IEnumerator Thrust()
    {
        float elapsed = 0f;
        while (elapsed < thrustTime)
        {
            elapsed += Time.deltaTime;
            float push = Mathf.Sin(Mathf.Clamp01(elapsed / thrustTime) * Mathf.PI) * thrustDistance;
            spear.localPosition = spearRestPosition + Vector3.forward * push;
            yield return null;
        }
        spear.localPosition = spearRestPosition;
    }

    private void RefreshSpear()
    {
        if (spear != null)
        {
            spear.gameObject.SetActive(HasSpear);
        }
    }

    private static bool IsMouseOverUI()
    {
        return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
    }
}
