using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

// hits, tool swings and stone throws
[RequireComponent(typeof(PlayerGear), typeof(PlayerModes))]
public class PlayerAttack : MonoBehaviour
{
    private const string SlashPath = "Player/Slash"; // inside a Resources folder

    [Header("Attack (hands, spear, claw spear, iron spear, hammer)")]
    [SerializeField] private int[] damages = { 1, 2, 4, 6, 16 };
    [SerializeField] private float[] ranges = { 1.9f, 2.6f, 3f, 3.3f, 3.9f };
    [SerializeField] private float[] cooldowns = { 0.45f, 0.45f, 0.45f, 0.45f, 0.8f };
    [SerializeField, Range(10f, 360f)] private float arc = 130f;
    [SerializeField] private float clickMemory = 0.3f; // seconds an early click still counts
    [SerializeField, Min(1)] private int torchBurns = 3; // burn ticks after a hit
    [SerializeField] private float coreBonus = 0.35f; // extra damage per boss core
    [SerializeField] private float edgeBonus = 0.2f; // extra damage per sharpening

    [Header("Hammer")]
    [SerializeField] private float shockThrow = 9f;
    [SerializeField] private float shockStun = 0.4f;

    [Header("Stones")]
    [SerializeField, Min(1)] private int stoneDamage = 2; // plus one per weapon level
    [SerializeField] private float minThrow = 4f; // closer only over a wall
    [SerializeField] private float maxThrow = 11f;
    [SerializeField] private float throwCooldown = 0.8f;
    [SerializeField, Range(0f, 1f)] private float pointDistance = 0.12f; // part of the screen height

    [Header("Spear")]
    [SerializeField] private float thrustDistance = 0.7f;
    [SerializeField] private float thrustTime = 0.18f;

    public event Action Swung;
    public event Action Shocked; // hammer hits the ground
    public event Action Threw;

    private PlayerInventory inventory;
    private PlayerGear gear;
    private PlayerModes modes;
    private PlayerMovement movement;
    private PlayerGatherer gatherer;
    private Camera mainCamera;
    private SlashEffect slashPrefab;
    private float nextAttackTime;
    private float clickEndTime;
    private Coroutine thrustRoutine;
    private Transform thrustWeapon;
    private Vector3 thrustRest;

    public int Damage => DamageWith(gear.WeaponLevel);

    private bool HasHammer => gear.WeaponLevel == PlayerGear.HammerLevel;
    private float Strength => 1f + coreBonus * gear.Cores + edgeBonus * gear.Edges;

    void Awake()
    {
        inventory = GetComponent<PlayerInventory>();
        gear = GetComponent<PlayerGear>();
        gatherer = GetComponent<PlayerGatherer>();
        modes = GetComponent<PlayerModes>();
        movement = GetComponent<PlayerMovement>();
        mainCamera = Camera.main;
        slashPrefab = Resources.Load<SlashEffect>(SlashPath);
    }

    void Update()
    {
        if (Time.timeScale <= 0f || modes.UsesMouse)
        {
            return;
        }

        bool overUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        bool clicked = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame && !overUI;
        bool pressed = Gamepad.current != null && Gamepad.current.rightTrigger.wasPressedThisFrame;
        if (clicked || pressed)
        {
            clickEndTime = Time.time + clickMemory;
        }
        if (Time.time < clickEndTime && TryAttack())
        {
            clickEndTime = 0f;
        }
    }

    // level 0 is bare hands
    public int DamageWith(int level)
    {
        // at least one per upgrade
        return Mathf.Max(Mathf.RoundToInt(damages[level] * Strength), damages[level] + gear.Cores + gear.Edges);
    }

    public void ResetCooldown()
    {
        nextAttackTime = 0f;
    }

    public bool TryAttack()
    {
        if (Time.time < nextAttackTime)
        {
            return false;
        }

        float range = ranges[gear.WeaponLevel];
        Monster closest = FindClosest(range);
        if (closest == null && TryThrow())
        {
            return true;
        }
        if (closest == null && gatherer.CanSwing)
        {
            return gatherer.TrySwing();
        }
        if (closest == null && gatherer.IsWorking)
        {
            return true; // tree just fell, click is used
        }

        gatherer.StopWorking();
        nextAttackTime = Time.time + cooldowns[gear.WeaponLevel];
        Vector3 forward = closest != null ? DirectionTo(closest) : transform.forward;
        if (closest != null)
        {
            movement.Face(forward);
        }
        Swung?.Invoke();
        ShowSwing(forward, range);
        Hit(forward, range);
        return true;
    }

    private void Hit(Vector3 forward, float range)
    {
        int damage = Damage;
        float width = HasHammer ? 360f : arc;
        foreach (Monster monster in Monster.Alive.ToArray())
        {
            bool isReached = DistanceTo(monster) <= range && Vector3.Angle(forward, DirectionTo(monster)) <= width * 0.5f;
            if (!isReached || IsStoppedByWall(monster, true))
            {
                continue;
            }
            monster.TakeHit(damage, transform.position);
            if (gear.HasTorch)
            {
                monster.Ignite(torchBurns);
            }
            if (HasHammer && !(monster is Boss) && !monster.IsElite)
            {
                monster.Throw(transform.position, shockThrow, shockStun);
            }
        }
        if (HasHammer)
        {
            Shocked?.Invoke();
        }
    }

    // stunned first, null if none
    private Monster FindClosest(float range)
    {
        Monster best = null;
        float bestDistance = range;
        foreach (Monster monster in Monster.Alive)
        {
            float distance = DistanceTo(monster);
            if (distance > range || IsStoppedByWall(monster, false))
            {
                continue;
            }
            if (monster.IsStunned)
            {
                distance -= range;
            }
            if (distance <= bestDistance)
            {
                bestDistance = distance;
                best = monster;
            }
        }
        return best;
    }

    // at the monster nearest the mouse
    private bool TryThrow()
    {
        if (inventory.GetCount(ResourceType.Stone) <= 0)
        {
            return false;
        }

        bool usesMouse = Mouse.current != null
            && (Gamepad.current == null || Mouse.current.lastUpdateTime >= Gamepad.current.lastUpdateTime);
        Vector2 pointer = usesMouse
            ? Mouse.current.position.ReadValue()
            : (Vector2)mainCamera.WorldToScreenPoint(transform.position + transform.forward * minThrow);
        Monster target = null;
        float closest = float.MaxValue;
        foreach (Monster monster in Monster.Alive)
        {
            float distance = DistanceTo(monster);
            bool isTooClose = distance < minThrow && !IsStoppedByWall(monster, false);
            if (distance > maxThrow || isTooClose || Darkness.Current.DepthAt(monster.transform.position) > 0.5f)
            {
                continue;
            }
            Vector2 point = mainCamera.WorldToScreenPoint(monster.transform.position + Vector3.up * 0.7f);
            float pixels = (point - pointer).sqrMagnitude;
            if (pixels < closest)
            {
                closest = pixels;
                target = monster;
            }
        }
        bool isPointed = closest < Mathf.Pow(Screen.height * pointDistance, 2f);
        if (target == null || ((gatherer.CanSwing || gatherer.IsWorking) && !isPointed))
        {
            return false;
        }

        gatherer.StopWorking();
        nextAttackTime = Time.time + throwCooldown;
        inventory.Add(ResourceType.Stone, -1);
        movement.Face(DirectionTo(target));
        int damage = Mathf.RoundToInt((stoneDamage + gear.WeaponLevel) * Strength);
        ThrownThing.Throw(ThrownThing.StonePath, transform.position + Vector3.up * 0.6f, target, damage, 0);
        Threw?.Invoke();
        return true;
    }

    // walls protect both sides
    private bool IsStoppedByWall(Monster monster, bool scratches)
    {
        Vector3 chest = monster.transform.position + Vector3.up * 0.7f;
        if (!Physics.Linecast(transform.position, chest, out RaycastHit hit, ~0, QueryTriggerInteraction.Ignore))
        {
            return false;
        }
        Structure wall = hit.collider.GetComponentInParent<Structure>();
        if (wall == null)
        {
            return false;
        }
        if (scratches)
        {
            wall.Scratch(hit.point);
        }
        return true;
    }

    private float DistanceTo(Monster monster)
    {
        Vector3 offset = monster.transform.position - transform.position;
        offset.y = 0f;
        return offset.magnitude - monster.BodyRadius;
    }

    private Vector3 DirectionTo(Monster monster)
    {
        Vector3 direction = monster.transform.position - transform.position;
        direction.y = 0f;
        return direction.normalized;
    }

    private void ShowSwing(Vector3 forward, float range)
    {
        if (slashPrefab != null)
        {
            Instantiate(slashPrefab, transform.position, Quaternion.LookRotation(forward)).Play(range, HasHammer ? 360f : arc);
        }
        if (gear.Weapon != null)
        {
            // last swing may still be running
            if (thrustRoutine != null)
            {
                StopCoroutine(thrustRoutine);
                RestWeapon();
            }
            thrustWeapon = gear.Weapon;
            thrustRest = thrustWeapon.localPosition;
            thrustRoutine = StartCoroutine(HasHammer ? Smash() : Thrust());
        }
    }

    private void RestWeapon()
    {
        thrustWeapon.localPosition = thrustRest;
        thrustWeapon.localRotation = Quaternion.identity;
        thrustRoutine = null;
    }

    private IEnumerator Thrust()
    {
        for (float time = 0f; time < thrustTime; time += Time.deltaTime)
        {
            float push = Mathf.Sin(Mathf.Clamp01(time / thrustTime) * Mathf.PI) * thrustDistance;
            thrustWeapon.localPosition = thrustRest + Vector3.forward * push;
            yield return null;
        }
        RestWeapon();
    }

    // from above to the ground
    private IEnumerator Smash()
    {
        const float Duration = 0.3f;
        for (float time = 0f; time < Duration; time += Time.deltaTime)
        {
            float t = time / Duration;
            float angle = t < 0.3f ? Mathf.Lerp(-70f, 60f, t / 0.3f) : Mathf.Lerp(60f, 0f, (t - 0.3f) / 0.7f);
            thrustWeapon.localRotation = Quaternion.Euler(angle, 0f, 0f);
            yield return null;
        }
        RestWeapon();
    }
}
