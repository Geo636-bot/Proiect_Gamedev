using System;
using UnityEngine;

// counts the nights and ends the run (won or lost)
public class SurvivalGoal : MonoBehaviour
{
    private const string BestKey = "BestNights";

    [SerializeField, Min(1)] private int targetNights = 5;

    public int TargetNights => targetNights;
    public int NightsSurvived { get; private set; }
    public int BestNights => PlayerPrefs.GetInt(BestKey, 0);
    public bool HasEnded { get; private set; }

    public event Action<int> NightSurvived;
    // true = won
    public event Action<bool> Ended;

    private DayNightCycle cycle;
    private PlayerHunger hunger;
    private PlayerHealth health;

    public void Initialize(DayNightCycle targetCycle, PlayerHunger targetHunger, PlayerHealth targetHealth)
    {
        cycle = targetCycle;
        hunger = targetHunger;
        health = targetHealth;
        cycle.DayStarted += OnDayStarted;
        hunger.Starved += Lose;
        health.Died += Lose;
    }

    void OnDestroy()
    {
        if (cycle != null)
        {
            cycle.DayStarted -= OnDayStarted;
        }
        if (hunger != null)
        {
            hunger.Starved -= Lose;
        }
        if (health != null)
        {
            health.Died -= Lose;
        }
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
            PlayerPrefs.SetInt(BestKey, NightsSurvived);
            PlayerPrefs.Save();
        }
        NightSurvived?.Invoke(NightsSurvived);
        if (NightsSurvived >= targetNights)
        {
            End(true);
        }
    }

    private void Lose()
    {
        End(false);
    }

    private void End(bool won)
    {
        if (HasEnded)
        {
            return;
        }
        HasEnded = true;
        Ended?.Invoke(won);
    }
}
