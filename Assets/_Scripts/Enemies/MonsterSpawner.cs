using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// sends the monsters every night
public class MonsterSpawner : MonoBehaviour
{
    private const string MonstersPath = "Enemies/"; // inside a Resources folder
    private const int MaxDirections = 4;

    [Header("How many")]
    [SerializeField] private float firstNight = 5f;
    [SerializeField] private float morePerNight = 3.4f;
    [SerializeField] private float morePerNightSquared = 0.45f; // extra monsters in late nights
    [SerializeField, Min(1)] private int maxAlive = 40; // the others wait
    [SerializeField, Min(1)] private int firstBigNight = 2;
    [SerializeField, Range(0f, 1f)] private float bigShare = 0.3f;
    [SerializeField, Min(1)] private int nightsToBigShare = 3; // nights until the full share
    [SerializeField, Min(1)] private int firstExploderNight = 2;
    [SerializeField, Range(0f, 1f)] private float exploderShare = 0.12f;

    [Header("When")]
    [SerializeField, Min(1)] private int waves = 3;
    [SerializeField] private float waveTime = 8f;
    [SerializeField] private float packGap = 0.35f; // seconds between monsters
    [SerializeField] private float nightSeconds = 32f; // plus time for every monster
    [SerializeField] private float secondsPerMonster = 1.3f;
    [SerializeField] private float minNightSeconds = 55f;
    [SerializeField] private float maxNightSeconds = 120f;

    [Header("Stronger every night (factor)")]
    [SerializeField] private float healthGrowth = 1.22f;
    [SerializeField] private float damageGrowth = 1.11f;
    [SerializeField] private float comboGrowth = 0.15f; // second attack chance, from night three
    [SerializeField, Range(0f, 1f)] private float maxComboChance = 0.6f;
    [SerializeField] private float speedGrowth = 0.04f; // added, not multiplied
    [SerializeField] private float maxSpeed = 1.6f;
    [SerializeField] private float sizeGrowth = 0.015f;
    [SerializeField] private float maxSize = 1.14f; // big ones must fit through gates

    [Header("Where")]
    [SerializeField] private float darknessDepth = 2.4f;
    [SerializeField] private float minDistance = 8f; // from the player
    [SerializeField] private float sideAngle = 32f; // degrees to each side

    [Header("Boss")]
    [SerializeField] private float bossHealthGrowth = 2.6f; // from one boss to the next
    [SerializeField] private float bossDamageGrowth = 1.75f;
    [SerializeField, Min(0)] private int bossHelpers = 2; // for every roar
    [SerializeField, Min(0)] private int maxHelpers = 4;
    [SerializeField, Range(0f, 1f)] private float bossCrowd = 0.5f; // share of a normal night's monsters
    [SerializeField] private float bossDepth = 4f;
    [SerializeField] private float bossLookTime = 1.8f;
    [SerializeField] private float lootDelay = 1.4f;
    [SerializeField] private float lootLookDistance = 7f; // camera shows loot further than this

    // strength of monsters, walls and spikes
    public static float HealthFactor { get; private set; } = 1f;
    public static float DamageFactor { get; private set; } = 1f;

    public event Action NightCleared;

    private readonly List<float> directions = new List<float>(); // angles for this night
    private DayNightCycle cycle;
    private PlayerHealth player;
    private SurvivalGoal goal;
    private Monster smallPrefab;
    private Monster bigPrefab;
    private Monster exploderPrefab;
    private Boss bossPrefab;
    private int night;
    private bool isSending;
    private bool isNightOpen;
    private Vector3? waitingLoot; // drops after the boss falls over

    public static bool IsBossAlive => Monster.Alive.Exists(monster => monster is Boss);

    public void Initialize(DayNightCycle targetCycle, PlayerHealth targetPlayer, SurvivalGoal targetGoal)
    {
        cycle = targetCycle;
        player = targetPlayer;
        goal = targetGoal;
        smallPrefab = Resources.Load<Monster>(MonstersPath + "Monster");
        bigPrefab = Resources.Load<Monster>(MonstersPath + "Monster_Big");
        exploderPrefab = Resources.Load<Monster>(MonstersPath + "Exploder");
        bossPrefab = Resources.Load<Boss>(MonstersPath + "Boss");
        cycle.PhaseChanged += OnPhaseChanged;
        cycle.DayStarted += OnDayStarted;
        Boss.Roared += OnBossRoared;
        Monster.Killed += OnMonsterKilled;
        SetStrength(1);
    }

    // from a saved game
    public void Restore(int day)
    {
        SetStrength(day);
    }

    private void SetStrength(int number)
    {
        HealthFactor = Mathf.Pow(healthGrowth, number - 1);
        DamageFactor = Mathf.Pow(damageGrowth, number - 1);
        Monster.ComboChance = Mathf.Clamp(comboGrowth * (number - 2), 0f, maxComboChance);
        foreach (Structure structure in Structure.All)
        {
            structure.Strengthen(structure.Data.Health * DamageFactor);
        }
    }

    void OnDestroy()
    {
        if (cycle != null)
        {
            cycle.PhaseChanged -= OnPhaseChanged;
            cycle.DayStarted -= OnDayStarted;
        }
        Boss.Roared -= OnBossRoared;
        Monster.Killed -= OnMonsterKilled;
    }

    // how many monsters of each kind
    public void CountNight(int number, out int small, out int big, out int exploding)
    {
        float later = number - 1;
        int total = Mathf.RoundToInt(firstNight + morePerNight * later + morePerNightSquared * later * later);
        if (goal.IsBossNight(number))
        {
            total = number > goal.BossEvery ? Mathf.RoundToInt(total * bossCrowd) : 0;
        }
        big = Mathf.RoundToInt(total * bigShare * Mathf.Clamp01((number - firstBigNight + 1f) / nightsToBigShare));
        exploding = number >= firstExploderNight && total > 0 ? Mathf.Max(1, Mathf.RoundToInt(total * exploderShare)) : 0;
        small = total - big - exploding;
    }

    private void OnPhaseChanged(DayPhase phase)
    {
        if (phase == DayPhase.Dusk)
        {
            ChooseDirections(cycle.CurrentDay);
        }
        else if (phase == DayPhase.Night)
        {
            StopAllCoroutines();
            SendHome(); // monsters left from the day
            night = cycle.CurrentDay;
            if (directions.Count == 0)
            {
                ChooseDirections(night);
            }
            StartCoroutine(SendNight());
        }
    }

    // more directions in later nights
    private void ChooseDirections(int number)
    {
        directions.Clear();
        int count = goal.IsBossNight(number) ? 1 : Mathf.Clamp(1 + (number - 1) / 3, 1, MaxDirections);
        // from the top of the screen
        float first = number == 1 || goal.IsBossNight(number)
            ? Camera.main.transform.eulerAngles.y
            : UnityEngine.Random.Range(0f, 360f);
        for (int i = 0; i < count; i++)
        {
            directions.Add(first + 360f / count * i);
        }
    }

    private IEnumerator SendNight()
    {
        isSending = true;
        isNightOpen = true;
        if (goal.IsBossNight(night))
        {
            SpawnBoss();
        }

        CountNight(night, out int small, out int big, out int exploding);
        cycle.SetNightLength(Mathf.Clamp(nightSeconds + secondsPerMonster * (small + big + exploding), minNightSeconds, maxNightSeconds));
        for (int wave = 0; wave < waves; wave++)
        {
            List<Monster> pack = new List<Monster>();
            AddPart(pack, smallPrefab, small, wave);
            AddPart(pack, exploderPrefab, exploding, wave);
            AddPart(pack, bigPrefab, big, wave);
            float nextWaveTime = Time.time + waveTime;
            for (int i = 0; i < pack.Count; i++)
            {
                while (Monster.Alive.Count >= maxAlive)
                {
                    yield return null;
                }
                Spawn(pack[i], directions[(wave + i) % directions.Count]);
                yield return new WaitForSeconds(Mathf.Min(packGap, waveTime * 0.9f / pack.Count));
            }
            while (wave < waves - 1 && Time.time < nextWaveTime && Monster.Alive.Count > 0)
            {
                yield return null;
            }
        }
        isSending = false;
        CheckCleared();
    }

    // splits the total over the waves
    private void AddPart(List<Monster> pack, Monster prefab, int total, int wave)
    {
        int count = total * (wave + 1) / waves - total * wave / waves;
        for (int i = 0; i < count; i++)
        {
            pack.Add(prefab);
        }
    }

    private void SpawnBoss()
    {
        Vector3 position = Darkness.Current.PointAt(directions[0], bossDepth);
        int number = night / goal.BossEvery - 1; // zero is the first boss
        Monster boss = Instantiate(bossPrefab, position, Quaternion.LookRotation(-position), transform);
        boss.Strengthen(Mathf.Pow(bossHealthGrowth, number), Mathf.Pow(bossDamageGrowth, number), 1f + 0.08f * number,
            1f + 0.05f * number);
        boss.Initialize(player);
        FindAnyObjectByType<CameraFollow>().ShowPlace(position, bossLookTime);
    }

    // calls helpers out of the dark
    private void OnBossRoared(Boss boss)
    {
        int extra = night / goal.BossEvery - 1;
        int count = Mathf.Min(bossHelpers + extra, maxHelpers + extra * 2 - (Monster.Alive.Count - 1));
        for (int i = 0; i < count; i++)
        {
            Spawn(i == 1 ? exploderPrefab : smallPrefab, UnityEngine.Random.Range(0f, 360f));
        }
    }

    private void Spawn(Monster prefab, float direction)
    {
        float later = night - 1;
        Vector3 position = FindPosition(direction);
        Monster monster = Instantiate(prefab, position, Quaternion.LookRotation(-position), transform);
        monster.Strengthen(HealthFactor, DamageFactor, Mathf.Min(1f + speedGrowth * later, maxSpeed),
            Mathf.Min(1f + sizeGrowth * later, maxSize));
        monster.Initialize(player);
    }

    private Vector3 FindPosition(float direction)
    {
        Vector3 place = Vector3.zero;
        for (int i = 0; i < 12; i++)
        {
            float angle = direction + UnityEngine.Random.Range(-sideAngle, sideAngle) * (1f + i * 0.25f);
            place = Darkness.Current.PointAt(angle, darknessDepth + UnityEngine.Random.Range(0f, 1f));
            if (Vector3.Distance(place, player.transform.position) > minDistance
                && !Physics.CheckSphere(place + Vector3.up * 1.2f, 0.7f, ~0, QueryTriggerInteraction.Ignore))
            {
                return place;
            }
        }
        return place;
    }

    private void OnMonsterKilled(Monster monster)
    {
        if (monster is Boss)
        {
            StopAllCoroutines();
            isSending = false;
            SendHome();
            Clear();
            waitingLoot = monster.transform.position;
            goal.StartCoroutine(DropLoot(monster.transform.position)); // a new night stops coroutines here
        }
        else
        {
            CheckCleared();
        }
    }

    // after the boss fell over
    private IEnumerator DropLoot(Vector3 position)
    {
        yield return new WaitForSeconds(lootDelay);
        DropWaitingLoot();
        RunSaver.Current.TrySave();
        if (Vector3.Distance(position, player.transform.position) > lootLookDistance)
        {
            FindAnyObjectByType<CameraFollow>().ShowPlace(position, bossLookTime);
        }
    }

    // also runs before a save
    public void DropWaitingLoot()
    {
        if (waitingLoot is Vector3 place)
        {
            waitingLoot = null;
            BossLoot.Drop(place, player.GetComponent<PlayerInventory>());
        }
    }

    // no monsters left, end the night
    private void CheckCleared()
    {
        bool isEmpty = Monster.Alive.TrueForAll(monster => monster.Health <= 0 || monster.IsLeaving);
        if (isNightOpen && !isSending && isEmpty && !goal.IsBossNight(night))
        {
            Clear();
        }
    }

    private void Clear()
    {
        isNightOpen = false;
        NightCleared?.Invoke();
        cycle.EndNight();
    }

    private void OnDayStarted()
    {
        if (isSending)
        {
            StopAllCoroutines();
        }
        isSending = false;
        isNightOpen = false;
        directions.Clear();
        SendHome();
        SetStrength(cycle.CurrentDay);
    }

    private void SendHome()
    {
        foreach (Monster monster in Monster.Alive.ToArray())
        {
            monster.Leave();
        }
    }
}
