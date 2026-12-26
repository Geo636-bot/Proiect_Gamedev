using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// powers from the boss drops
[RequireComponent(typeof(PlayerGear), typeof(PlayerParry), typeof(PlayerMovement))]
public class BossPowers : MonoBehaviour
{
    [Header("Ember heart: every parry explodes")]
    [SerializeField] private float blastRadius = 4.5f;
    [SerializeField] private int blastDamage = 8; // grows in later nights
    [SerializeField, Min(0)] private int blastBurns = 3;
    [SerializeField] private float blastThrow = 11f;
    [SerializeField] private float blastStun = 1f;

    [Header("Boots: dash")]
    [SerializeField] private float dashSpeed = 26f;
    [SerializeField] private float dashTime = 0.26f;
    [SerializeField] private float dashCooldown = 1.1f;
    [SerializeField] private float dashWidth = 1.3f;
    [SerializeField] private int dashDamage = 5;

    [Header("Guardian: the great fire shoots")]
    [SerializeField] private float shotInterval = 1f;
    [SerializeField] private float shotRange = 12f;
    [SerializeField] private int shotDamage = 6;
    [SerializeField, Min(0)] private int shotBurns = 2;

    [Header("Core")]
    [SerializeField] private float coreHealth = 25f;

    public event Action<Vector3, float> Blasted;
    public event Action Dashed;
    public event Action Shot;

    // zero just used, one ready
    public float DashReady => Mathf.Clamp01(1f - (nextDashTime - Time.time) / dashCooldown);

    private PlayerGear gear;
    private PlayerParry parry;
    private PlayerMovement movement;
    private PlayerHealth health;
    private PlayerInventory inventory;
    private PlayerGatherer gatherer;
    private float nextDashTime;
    private float nextShotTime;
    private int knownCores;

    void Awake()
    {
        gear = GetComponent<PlayerGear>();
        parry = GetComponent<PlayerParry>();
        movement = GetComponent<PlayerMovement>();
        health = GetComponent<PlayerHealth>();
        inventory = GetComponent<PlayerInventory>();
        gatherer = GetComponent<PlayerGatherer>();
        parry.Parried += OnParried;
        inventory.SlotsChanged += OnInventoryChanged;
    }

    void OnDestroy()
    {
        parry.Parried -= OnParried;
        inventory.SlotsChanged -= OnInventoryChanged;
    }

    void Update()
    {
        if (Time.timeScale <= 0f || health.IsDead)
        {
            return;
        }

        bool pressed = (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
            || (Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame);
        if (pressed && gear.HasBoots && Time.time >= nextDashTime)
        {
            StartCoroutine(Dash());
        }
        if (gear.HasGuardian && Time.time >= nextShotTime)
        {
            Shoot();
        }
    }

    private static int Stronger(int damage)
    {
        return Mathf.RoundToInt(damage * MonsterSpawner.HealthFactor);
    }

    private void OnParried(Monster parried)
    {
        if (!gear.HasEmberHeart)
        {
            return;
        }

        health.Protect(0.1f); // from exploders that die nearby
        foreach (Monster monster in Monster.Alive.ToArray())
        {
            if (monster != parried && Distance(monster.transform.position, transform.position) < blastRadius + monster.BodyRadius)
            {
                monster.TakeQuietDamage(Stronger(blastDamage));
                monster.Ignite(blastBurns);
                monster.Throw(transform.position, blastThrow, blastStun);
            }
        }
        parried.Ignite(blastBurns);
        Blasted?.Invoke(transform.position, blastRadius);
    }

    // goes through monsters, takes no damage
    private IEnumerator Dash()
    {
        gatherer.StopWorking();
        nextDashTime = Time.time + dashCooldown;
        Vector3 direction = movement.MoveDirection.sqrMagnitude > 0.01f ? movement.MoveDirection.normalized : transform.forward;
        movement.Dash(direction * dashSpeed, dashTime);
        health.Protect(dashTime + 0.1f);
        Dashed?.Invoke();

        HashSet<Monster> hit = new HashSet<Monster>();
        for (float time = 0f; time < dashTime; time += Time.deltaTime)
        {
            foreach (Monster monster in Monster.Alive.ToArray())
            {
                bool isClose = Distance(monster.transform.position, transform.position) < dashWidth + monster.BodyRadius;
                if (isClose && hit.Add(monster))
                {
                    monster.TakeHit(Stronger(dashDamage), transform.position);
                    if (!monster.IsElite)
                    {
                        monster.Throw(transform.position, 8f, 0.6f);
                    }
                }
            }
            yield return null;
        }
    }

    private void Shoot()
    {
        GreatFire fire = GreatFire.Current;
        if (fire == null || !fire.Fire.IsLit)
        {
            return;
        }

        Monster target = null;
        float closest = shotRange;
        foreach (Monster monster in Monster.Alive)
        {
            float distance = Distance(monster.transform.position, fire.transform.position);
            if (distance < closest && monster.Health > 0)
            {
                closest = distance;
                target = monster;
            }
        }
        if (target != null)
        {
            nextShotTime = Time.time + shotInterval;
            ThrownThing.Throw(ThrownThing.FirePath, fire.transform.position + Vector3.up * 1.6f, target, Stronger(shotDamage), shotBurns);
            Shot?.Invoke();
        }
    }

    private void OnInventoryChanged()
    {
        int cores = gear.Cores;
        if (cores > knownCores)
        {
            health.AddMaxHealth(coreHealth * (cores - knownCores));
        }
        knownCores = cores;
    }

    private static float Distance(Vector3 a, Vector3 b)
    {
        a.y = b.y;
        return Vector3.Distance(a, b);
    }
}
