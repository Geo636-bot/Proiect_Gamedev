using System;
using System.Collections.Generic;
using UnityEngine;

// stakes that hurt monsters
public class SpikesPiece : Structure
{
    [SerializeField, Min(1)] private int damage = 3; // grows in later nights
    [SerializeField] private float interval = 1f;
    [SerializeField, Min(1)] private int uses = 6;

    public static event Action<SpikesPiece> Stabbed;

    public override bool Blocks => false;

    private readonly Dictionary<Monster, float> nextHits = new Dictionary<Monster, float>();

    void OnTriggerStay(Collider other)
    {
        if (!other.TryGetComponent(out Monster monster) || monster.Health <= 0)
        {
            return;
        }
        if (nextHits.TryGetValue(monster, out float time) && Time.time < time)
        {
            return;
        }

        nextHits[monster] = Time.time + interval;
        monster.TakeQuietDamage(Mathf.RoundToInt(damage * MonsterSpawner.HealthFactor));
        Stabbed?.Invoke(this);
        TakeDamage(MaxHealth / uses + 0.01f);
    }

    protected override void ShowModel()
    {
        // shorter when almost used up
        model.localScale = new Vector3(1f, 1f - 0.3f * DamageState, 1f);
    }
}
