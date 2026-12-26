using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

// slow motion, shake and spark effects
public class GameFeel : MonoBehaviour
{
    private const string ImpactPath = "Effects/Impact"; // inside a Resources folder
    private const float FreezeScale = 0.03f;
    private static readonly Color DustColor = new Color(0.42f, 0.38f, 0.3f);
    private static readonly Color FireColor = new Color(1f, 0.55f, 0.18f);

    [Header("Parry")]
    [SerializeField] private float parryFreeze = 0.11f;
    [SerializeField] private float parrySlow = 0.35f;
    [SerializeField, Range(0.05f, 1f)] private float slowScale = 0.25f;

    [Header("Hits")]
    [SerializeField] private float hitFreeze = 0.035f;
    [SerializeField] private float killFreeze = 0.06f;
    [SerializeField] private float stunnedHitFreeze = 0.1f;
    [SerializeField] private float afterParry = 2.5f; // seconds with bigger hit effects
    [SerializeField] private float biteShakeGap = 0.7f; // seconds between shakes

    [Header("Boss")]
    [SerializeField, Range(0f, 1f)] private float bossZoom = 0.6f; // camera moves back in the fight
    [SerializeField] private float bossDeathSlow = 1.1f;
    [SerializeField] private float feelDistance = 9f; // shakes reach this far

    [Header("Big moments")]
    [SerializeField] private float lastKillSlow = 0.9f; // seconds when the night is won
    [SerializeField] private float savedSlow = 1.1f; // seconds when fire saves the player

    [Header("Damage numbers")]
    [SerializeField] private Color hitColor = Color.white;
    [SerializeField] private Color stunnedColor = new Color(1f, 0.8f, 0.2f);
    [SerializeField] private Color quietColor = new Color(1f, 0.58f, 0.25f); // damage without a player hit
    [SerializeField] private Color playerColor = new Color(1f, 0.28f, 0.24f);

    [SerializeField] private float hitSize = 0.42f;
    [SerializeField] private float stunnedSize = 0.56f;
    [SerializeField] private float quietSize = 0.32f;

    private ImpactEffect impactPrefab;
    private CameraFollow cameraFollow;
    private PlayerHealth health;
    private PlayerParry parry;
    private PlayerAttack attack;
    private BossPowers powers;
    private MonsterSpawner spawner;
    private GreatFire fire;
    private PlayerGatherer gatherer;
    private Coroutine timeRoutine;
    private Coroutine rumbleRoutine;
    private float normalScale = 1f;
    private float effectEndTime;
    private float parryTime = -100f;
    private float dashEndTime;
    private float nextBiteShake;

    public void Initialize(GameObject player, MonsterSpawner targetSpawner, GreatFire targetFire)
    {
        health = player.GetComponent<PlayerHealth>();
        parry = player.GetComponent<PlayerParry>();
        attack = player.GetComponent<PlayerAttack>();
        powers = player.GetComponent<BossPowers>();
        gatherer = player.GetComponent<PlayerGatherer>();
        TargetRing.Create(gatherer);
        spawner = targetSpawner;
        fire = targetFire;
        cameraFollow = FindAnyObjectByType<CameraFollow>();
        impactPrefab = Resources.Load<ImpactEffect>(ImpactPath);

        health.Damaged += OnPlayerDamaged;
        health.Hit += OnPlayerHit;
        Monster.LostHealth += OnMonsterLostHealth;
        parry.Parried += OnParried;
        attack.Shocked += OnShocked;
        powers.Blasted += OnBlasted;
        powers.Dashed += OnDashed;
        gatherer.Gathered += OnGathered;
        spawner.NightCleared += OnNightCleared;
        fire.Bitten += OnFireBitten;
        fire.SavedPlayer += OnPlayerSaved;
        Exploder.Exploded += OnExploded;
        BossLoot.Taken += OnLootTaken;
        Monster.Hurt += OnMonsterHurt;
        Monster.Killed += OnMonsterKilled;
        Boss.Appeared += OnBossAppeared;
        Boss.Roared += OnBossRoared;
        Boss.Stepped += OnBossStepped;
        Boss.Slammed += OnBossSlammed;
        Boss.Fell += OnBossFell;
    }

    void OnDestroy()
    {
        if (health != null)
        {
            health.Damaged -= OnPlayerDamaged;
            health.Hit -= OnPlayerHit;
        }
        Monster.LostHealth -= OnMonsterLostHealth;
        if (parry != null)
        {
            parry.Parried -= OnParried;
        }
        if (attack != null)
        {
            attack.Shocked -= OnShocked;
        }
        if (powers != null)
        {
            powers.Blasted -= OnBlasted;
            powers.Dashed -= OnDashed;
        }
        if (gatherer != null)
        {
            gatherer.Gathered -= OnGathered;
        }
        if (spawner != null)
        {
            spawner.NightCleared -= OnNightCleared;
        }
        if (fire != null)
        {
            fire.Bitten -= OnFireBitten;
            fire.SavedPlayer -= OnPlayerSaved;
        }
        Exploder.Exploded -= OnExploded;
        BossLoot.Taken -= OnLootTaken;
        Monster.Hurt -= OnMonsterHurt;
        Monster.Killed -= OnMonsterKilled;
        Boss.Appeared -= OnBossAppeared;
        Boss.Roared -= OnBossRoared;
        Boss.Stepped -= OnBossStepped;
        Boss.Slammed -= OnBossSlammed;
        Boss.Fell -= OnBossFell;
        StopRumble();
    }

    private void OnGathered(ResourceType type)
    {
        if (PlayerGatherer.IsHard(type))
        {
            Shake(0.13f, 0.14f, 0f);
        }
    }

    private void OnBossAppeared(Boss boss)
    {
        cameraFollow.ExtraZoom = bossZoom;
    }

    private void OnBossRoared(Boss boss)
    {
        Shake(0.3f, 1.3f, 0f);
        Rumble(0.6f, 0.3f, 0.9f);
    }

    private void OnBossStepped(Boss boss)
    {
        Shake(0.09f * Nearness(boss.transform.position), 0.15f, 0f);
        BurstEffect.Spawn(boss.transform.position + Vector3.up * 0.1f, DustColor, 4, 0.2f);
    }

    private void OnBossSlammed(Boss boss)
    {
        Shake(0.45f, 0.35f, 0f);
        Rumble(0.9f, 0.4f, 0.25f);
        SpawnRing(boss.transform.position, 1.6f, DustColor, 0.32f);
    }

    // 1 is close, 0 is far
    private float Nearness(Vector3 position)
    {
        return Mathf.Clamp01(1f - Vector3.Distance(position, health.transform.position) / feelDistance);
    }

    private static void SpawnRing(Vector3 middle, float radius, Color color, float size)
    {
        for (int i = 0; i < 8; i++)
        {
            Vector3 side = Quaternion.Euler(0f, i * 45f, 0f) * Vector3.forward * radius;
            BurstEffect.Spawn(middle + side + Vector3.up * 0.2f, color, 5, size);
        }
    }

    private void OnExploded(Exploder exploder)
    {
        Vector3 middle = exploder.transform.position;
        ShowImpact(middle + Vector3.up * 0.7f, 1f);
        SpawnRing(middle, 1.3f, FireColor, 0.3f);
        Shake(0.5f * Mathf.Max(0.25f, Nearness(middle)), 0.35f, 0f);
        Rumble(0.7f, 0.5f, 0.2f);
    }

    private void OnShocked()
    {
        SpawnRing(health.transform.position + Vector3.down * 0.9f, 2.6f, DustColor, 0.3f);
        Shake(0.3f, 0.25f, 0.04f);
        Rumble(0.7f, 0.3f, 0.15f);
    }

    private void OnBlasted(Vector3 middle, float radius)
    {
        SpawnRing(middle + Vector3.down * 0.9f, radius * 0.6f, FireColor, 0.34f);
        Shake(0.6f, 0.4f, 0.1f);
    }

    private void OnDashed()
    {
        dashEndTime = Time.time + 0.35f;
        BurstEffect.Spawn(health.transform.position + Vector3.down * 0.7f, DustColor, 14, 0.24f);
        Shake(0.12f, 0.15f, 0.04f);
    }

    private void OnFireBitten()
    {
        if (Time.time >= nextBiteShake)
        {
            nextBiteShake = Time.time + biteShakeGap;
            Shake(0.25f * Mathf.Max(0.3f, Nearness(fire.transform.position)), 0.2f, 0f);
        }
    }

    private void OnPlayerSaved()
    {
        ShowImpact(health.transform.position, 1f);
        SpawnRing(health.transform.position + Vector3.down * 0.9f, 2f, FireColor, 0.36f);
        Slow(0.2f, savedSlow);
        Shake(0.7f, 0.6f, 0.12f);
        Rumble(1f, 1f, 0.5f);
    }

    private void OnLootTaken(ItemData item)
    {
        ShowImpact(health.transform.position, 1f);
        Slow(0.05f, 0.6f);
        Shake(0.4f, 0.5f, 0.1f);
        Rumble(0.6f, 0.8f, 0.4f);
    }

    private void OnNightCleared()
    {
        Slow(0.05f, lastKillSlow);
    }

    private void OnBossFell(Boss boss)
    {
        Slow(0.12f, 0.5f);
        Shake(0.55f, 0.5f, 0.08f);
    }

    private void OnParried(Monster monster)
    {
        parryTime = Time.time;
        Vector3 middle = Vector3.Lerp(health.transform.position, monster.transform.position + Vector3.up, 0.5f);
        ShowImpact(middle, 1f);
        Slow(parryFreeze, parrySlow);
        Shake(0.45f, 0.35f, 0.1f);
        Rumble(0.5f, 1f, 0.2f);
    }

    private void OnMonsterLostHealth(Monster monster, int amount, bool isQuiet)
    {
        if (monster is Exploder exploder && exploder.HasExploded)
        {
            return; // nobody has hit it
        }
        bool isBig = !isQuiet && monster.WasStunnedWhenHit;
        Color color = isQuiet ? quietColor : isBig ? stunnedColor : hitColor;
        DamageNumber.Spawn(monster.BodyBounds, amount, color, isQuiet ? quietSize : isBig ? stunnedSize : hitSize);
    }

    private void OnPlayerHit(int amount)
    {
        DamageNumber.Spawn(health.GetComponent<Collider>().bounds, amount, playerColor, stunnedSize);
    }

    private void OnMonsterHurt(Monster monster)
    {
        if (monster is Boss)
        {
            // too many hits for a freeze
            ShowImpact(monster.transform.position + Vector3.up * 1.6f, monster.WasStunnedWhenHit ? 0.8f : 0.3f);
            Shake(monster.WasStunnedWhenHit ? 0.2f : 0.08f, 0.12f, 0f);
            Rumble(0.3f, 0.4f, 0.08f);
            return;
        }
        OnMonsterHit(monster, hitFreeze, 0.1f);
    }

    private void OnMonsterKilled(Monster monster)
    {
        if (monster is Boss)
        {
            cameraFollow.ExtraZoom = 0f;
            ShowImpact(monster.transform.position + Vector3.up * 1.5f, 1f);
            BurstEffect.Spawn(monster.transform.position + Vector3.up * 1.5f, monster.SkinColor, 60, 0.45f);
            Slow(0.18f, bossDeathSlow);
            Shake(0.7f, 0.9f, 0.1f);
            Rumble(1f, 1f, 0.6f);
            return;
        }
        BurstEffect.Spawn(monster.transform.position + Vector3.up * 0.7f, monster.SkinColor, 18, 0.2f);
        if (!monster.DiedQuietly)
        {
            OnMonsterHit(monster, killFreeze, 0.2f);
        }
    }

    private void OnMonsterHit(Monster monster, float freeze, float shake)
    {
        bool isBig = monster.WasStunnedWhenHit && Time.time < parryTime + afterParry;
        ShowImpact(monster.transform.position + Vector3.up * 0.8f, isBig ? 0.8f : 0.35f);
        if (Time.time < dashEndTime)
        {
            return; // no freeze during a dash
        }
        Slow(isBig ? stunnedHitFreeze : freeze, isBig ? 0.12f : 0f);
        Shake(isBig ? 0.4f : shake, 0.2f, isBig ? 0.05f : 0f);
        Rumble(0.3f, isBig ? 0.9f : 0.3f, 0.1f);
    }

    private void OnPlayerDamaged()
    {
        Slow(0.06f, 0f);
        Shake(0.35f, 0.3f, 0f);
        Rumble(1f, 0.4f, 0.25f);
    }

    private void ShowImpact(Vector3 position, float size)
    {
        Instantiate(impactPrefab, position, Quaternion.identity).Play(size);
    }

    private void Shake(float strength, float seconds, float zoomPunch)
    {
        if (cameraFollow != null)
        {
            cameraFollow.Shake(strength, seconds, zoomPunch);
        }
    }

    private void Slow(float freeze, float slow)
    {
        // never cut a longer effect
        if (Time.timeScale <= 0f || Time.unscaledTime + freeze + slow < effectEndTime)
        {
            return;
        }

        if (timeRoutine != null)
        {
            StopCoroutine(timeRoutine);
        }
        else
        {
            normalScale = Time.timeScale;
        }
        effectEndTime = Time.unscaledTime + freeze + slow;
        timeRoutine = StartCoroutine(SlowRoutine(freeze, slow));
    }

    private IEnumerator SlowRoutine(float freeze, float slow)
    {
        for (float time = 0f; time < freeze + slow; time += Time.unscaledDeltaTime)
        {
            // paused or game over
            if (Time.timeScale <= 0f)
            {
                timeRoutine = null;
                yield break;
            }

            float t = slow > 0f ? Mathf.Clamp01((time - freeze) / slow) : 0f;
            Time.timeScale = normalScale * (time < freeze ? FreezeScale : Mathf.Lerp(slowScale, 1f, t * t));
            yield return null;
        }

        if (Time.timeScale > 0f)
        {
            Time.timeScale = normalScale;
        }
        timeRoutine = null;
    }

    private void Rumble(float low, float high, float seconds)
    {
        // not while the mouse is used
        bool usesMouse = Gamepad.current != null && Mouse.current != null
            && Mouse.current.lastUpdateTime > Gamepad.current.lastUpdateTime;
        if (Gamepad.current == null || usesMouse)
        {
            return;
        }
        if (rumbleRoutine != null)
        {
            StopCoroutine(rumbleRoutine);
        }
        rumbleRoutine = StartCoroutine(RumbleRoutine(low, high, seconds));
    }

    private IEnumerator RumbleRoutine(float low, float high, float seconds)
    {
        Gamepad.current.SetMotorSpeeds(low, high);
        yield return new WaitForSecondsRealtime(seconds);
        StopRumble();
    }

    private static void StopRumble()
    {
        if (Gamepad.current != null)
        {
            Gamepad.current.SetMotorSpeeds(0f, 0f);
        }
    }
}
