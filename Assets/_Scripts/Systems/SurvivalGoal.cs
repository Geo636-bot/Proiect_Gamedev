using System;
using UnityEngine;

// counts nights and ends the run
public class SurvivalGoal : MonoBehaviour
{
    private const string BestKey = "BestNights";

    [SerializeField, Min(1)] private int bossEvery = 5;

    public int BossEvery => bossEvery;
    public int NightsSurvived { get; private set; }
    public int BestNights => PlayerPrefs.GetInt(BestKey, 0);
    public bool IsNewBest { get; private set; }
    public bool HasEnded { get; private set; }

    public event Action<int> NightSurvived;
    public event Action<DeathCause> Ended;

    private DayNightCycle cycle;
    private PlayerHealth health;

    public void Initialize(DayNightCycle targetCycle, PlayerHealth targetHealth)
    {
        cycle = targetCycle;
        health = targetHealth;
        cycle.DayStarted += OnDayStarted;
        health.Died += OnDied;
    }

    void OnDestroy()
    {
        if (cycle != null)
        {
            cycle.DayStarted -= OnDayStarted;
        }
        if (health != null)
        {
            health.Died -= OnDied;
        }
    }

    // from a saved game
    public void Restore(int nights, bool isNewBest)
    {
        NightsSurvived = nights;
        IsNewBest = isNewBest;
    }

    public bool IsBossNight(int night)
    {
        return night > 0 && night % bossEvery == 0;
    }

    private void OnDayStarted()
    {
        if (HasEnded)
        {
            return;
        }

        NightsSurvived++;
        if (NightsSurvived > BestNights)
        {
            IsNewBest = true;
            PlayerPrefs.SetInt(BestKey, NightsSurvived);
            PlayerPrefs.Save();
        }
        NightSurvived?.Invoke(NightsSurvived);
    }

    private void OnDied()
    {
        if (!HasEnded)
        {
            HasEnded = true;
            Ended?.Invoke(health.Cause);
        }
    }
}
