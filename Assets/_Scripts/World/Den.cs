using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

// a monster nest with loot
[RequireComponent(typeof(ResourceNode), typeof(SphereCollider))]
public class Den : MonoBehaviour
{
    [Header("Who lives here")]
    [SerializeField] private Monster[] guards = { }; // always here
    [SerializeField] private Monster smallPrefab; // a random number of these
    [SerializeField, Min(0)] private int minCount = 2;
    [SerializeField, Min(0)] private int maxCount = 4;
    [SerializeField] private Monster bigPrefab; // replaces one monster
    [SerializeField, Min(1)] private int firstBigDay = 2;

    [Header("When they come")]
    [SerializeField] private float wakeDistance = 8.5f;
    [SerializeField] private float giveUpDistance = 40f;
    [SerializeField] private float gap = 0.3f; // seconds between monsters
    [SerializeField] private GameObject eyes; // visible while monsters are inside

    [Header("Chopping and mining nearby")]
    [SerializeField, Min(0)] private int hitsToWake = 6; // 0 means noise never wakes them
    [SerializeField] private float quietTime = 6f; // seconds until they forget noise

    public static event Action<Den> Stirred; // monsters heard a noise

    public string[] Guards => home.ConvertAll(monster => monster.name).ToArray();
    public bool WasSeen => wasSeen;

    private List<Monster> home; // prefabs of living monsters
    private readonly List<Monster> outside = new List<Monster>(); // same order as home
    private PlayerHealth player;
    private DayNightCycle cycle;
    private bool wasSeen;
    private bool isAwake;
    private int heardHits;
    private float lastNoiseTime;

    void Start()
    {
        player = FindAnyObjectByType<PlayerHealth>();
        cycle = FindAnyObjectByType<DayNightCycle>();
        if (home == null)
        {
            home = new List<Monster>(guards);
            for (int count = Random.Range(minCount, maxCount + 1); count > 0; count--)
            {
                home.Add(smallPrefab);
            }
        }
        eyes.SetActive(home.Count > 0);
        Monster.Killed += OnKilled;
        PlayerGatherer.MadeNoise += OnNoise;
    }

    // loads a save, call before Start
    public void Restore(string[] names, bool hasBeenSeen)
    {
        home = new List<string>(names).ConvertAll(guard => Resources.Load<Monster>($"Enemies/{guard}"));
        wasSeen = hasBeenSeen;
    }

    void OnDestroy()
    {
        Monster.Killed -= OnKilled;
        PlayerGatherer.MadeNoise -= OnNoise;
    }

    private bool CanWakeUp => !isAwake && home.Count > 0 && !cycle.IsNight && !player.IsDead;

    private void OnNoise(Vector3 position, float range)
    {
        if (hitsToWake <= 0 || !CanWakeUp || Vector3.Distance(position, transform.position) > range)
        {
            return;
        }

        heardHits = Time.time > lastNoiseTime + quietTime ? 1 : heardHits + 1;
        lastNoiseTime = Time.time;
        NoiseRing.Spawn(position);
        Stirred?.Invoke(this);
        if (heardHits >= hitsToWake)
        {
            WakeUp();
        }
    }

    private void WakeUp()
    {
        isAwake = true;
        heardHits = 0;
        StartCoroutine(ComeOut());
    }

    // dead monsters do not come back
    private void OnKilled(Monster monster)
    {
        int index = outside.IndexOf(monster);
        if (index >= 0)
        {
            outside.RemoveAt(index);
            home.RemoveAt(index);
            eyes.SetActive(!isAwake && home.Count > 0);
        }
    }

    void Update()
    {
        float distance = Vector3.Distance(player.transform.position, transform.position);
        if (CanWakeUp && distance < wakeDistance)
        {
            WakeUp();
        }
        else if (isAwake && (distance > giveUpDistance || cycle.IsNight))
        {
            GoBack();
        }
    }

    private IEnumerator ComeOut()
    {
        if (!wasSeen && bigPrefab != null && cycle.CurrentDay >= firstBigDay)
        {
            home[0] = bigPrefab;
        }
        wasSeen = true;
        eyes.SetActive(false);
        outside.Clear();
        float exitDistance = GetComponent<SphereCollider>().radius * transform.lossyScale.x + 0.5f;
        while (outside.Count < home.Count)
        {
            int i = outside.Count;
            Vector3 way = (player.transform.position - transform.position).normalized;
            way = Quaternion.Euler(0f, (i - (home.Count - 1) * 0.5f) * 55f, 0f) * new Vector3(way.x, 0f, way.z);
            Vector3 place = transform.position + way * (exitDistance + home[i].BodyRadius);
            Monster monster = Instantiate(home[i], place, Quaternion.LookRotation(way));
            monster.Strengthen(MonsterSpawner.HealthFactor, MonsterSpawner.DamageFactor, 1f, 1f);
            monster.Initialize(player);
            monster.Provoke(transform.position, giveUpDistance);
            outside.Add(monster);
            yield return new WaitForSeconds(gap);
        }
    }

    private void GoBack()
    {
        StopAllCoroutines();
        isAwake = false;
        foreach (Monster monster in outside)
        {
            if (monster != null)
            {
                monster.Leave();
            }
        }
        eyes.SetActive(home.Count > 0);
    }
}
