using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// sends more monsters every night and removes them at dawn
public class MonsterSpawner : MonoBehaviour
{
    private const string MonsterPath = "Enemies/Monster"; // inside a Resources folder
    private const string BigMonsterPath = "Enemies/Monster_Big";
    private const int MaxAttempts = 40;

    [Header("Prefabs")]
    [SerializeField] private Monster monsterPrefab;
    [SerializeField] private Monster bigMonsterPrefab;

    [Header("Night size")]
    [SerializeField, Min(0)] private int firstNightCount = 2;
    [SerializeField, Min(0)] private int extraPerNight = 1;
    [SerializeField, Min(1)] private int firstBigNight = 3;
    [SerializeField, Min(0f)] private float spawnInterval = 3f;

    [Header("Where")]
    [SerializeField] private float minDistance = 12f;
    [SerializeField] private float maxDistance = 17f;
    [SerializeField] private float mapLimit = 28f;

    private readonly List<Monster> alive = new List<Monster>();
    private DayNightCycle cycle;
    private PlayerHealth player;

    public void Initialize(DayNightCycle targetCycle, PlayerHealth targetPlayer)
    {
        cycle = targetCycle;
        player = targetPlayer;
        if (monsterPrefab == null)
        {
            monsterPrefab = Resources.Load<Monster>(MonsterPath);
        }
        if (bigMonsterPrefab == null)
        {
            bigMonsterPrefab = Resources.Load<Monster>(BigMonsterPath);
        }
        cycle.NightStarted += OnNightStarted;
        cycle.DayStarted += OnDayStarted;
    }

    void OnDestroy()
    {
        if (cycle != null)
        {
            cycle.NightStarted -= OnNightStarted;
            cycle.DayStarted -= OnDayStarted;
        }
    }

    private void OnNightStarted()
    {
        StopAllCoroutines();
        StartCoroutine(SpawnNight(cycle.CurrentDay));
    }

    private void OnDayStarted()
    {
        StopAllCoroutines();
        foreach (Monster monster in alive)
        {
            if (monster != null)
            {
                monster.Leave();
            }
        }
        alive.Clear();
    }

    private IEnumerator SpawnNight(int night)
    {
        int total = firstNightCount + extraPerNight * (night - 1);
        int big = Mathf.Clamp(night - firstBigNight + 1, 0, total);
        for (int i = 0; i < total; i++)
        {
            Spawn(i < total - big ? monsterPrefab : bigMonsterPrefab);
            yield return new WaitForSeconds(spawnInterval);
        }
    }

    private void Spawn(Monster prefab)
    {
        if (prefab == null || !TryFindPosition(out Vector3 position))
        {
            return;
        }
        Monster monster = Instantiate(prefab, position, Quaternion.identity, transform);
        monster.Initialize(player);
        alive.Add(monster);
    }

    private bool TryFindPosition(out Vector3 position)
    {
        for (int i = 0; i < MaxAttempts; i++)
        {
            float angle = Random.Range(0f, Mathf.PI * 2f);
            float distance = Random.Range(minDistance, maxDistance);
            position = player.transform.position + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * distance;
            position.y = 0f;

            bool inside = Mathf.Abs(position.x) < mapLimit && Mathf.Abs(position.z) < mapLimit;
            if (inside
                && !Campfire.TryGetCovering(position, 1.5f, out _)
                && !Physics.CheckSphere(position + Vector3.up * 1.2f, 0.9f, ~0, QueryTriggerInteraction.Ignore))
            {
                return true;
            }
        }
        position = Vector3.zero;
        return false;
    }
}
