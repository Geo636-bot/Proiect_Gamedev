using System;
using System.Collections;
using UnityEngine;

// a monster that explodes
public class Exploder : Monster
{
    [Header("Explosion")]
    [SerializeField] private float blastRadius = 2.6f;
    [SerializeField] private float wallFactor = 5f; // times more damage to walls
    [SerializeField] private float monsterDamage = 8f; // more in the later nights
    [SerializeField, Range(0f, 1f)] private float fuelShare = 0.2f; // share of full fuel it takes
    [SerializeField] private float fuseTime = 0.45f; // after a hit
    [SerializeField] private float throwSpeed = 13f;
    [SerializeField] private float throwTime = 0.6f;
    [SerializeField] private float aimDistance = 9f; // how far it finds a target
    [SerializeField, Range(0f, 180f)] private float aimAngle = 50f;
    [SerializeField] private float blastStunTime = 1.2f; // stuns the monsters around it
    [SerializeField] private float pulse = 0.12f;

    public static event Action<Exploder> Exploded;

    private bool isLit; // the fuse is burning
    private bool hasExploded;

    public bool HasExploded => hasExploded;
    private Vector3 flyDirection;

    // every death is an explosion
    protected override void Die()
    {
        Explode();
        Disappear(0.1f);
    }

    protected override Vector3 Act()
    {
        return isLit ? flyDirection * throwSpeed : base.Act();
    }

    protected override void BiteWall(Structure piece)
    {
        Explode();
    }

    protected override void BiteFire()
    {
        Explode();
    }

    protected override bool TryHitPlayer(float amount)
    {
        bool isParried = !base.TryHitPlayer(0f);
        if (!isParried)
        {
            Explode();
        }
        return !isParried;
    }

    protected override void OnParried()
    {
        flyDirection = FindFlyDirection();
        StartCoroutine(Fuse(throwTime));
    }

    private Vector3 FindFlyDirection()
    {
        Vector3 away = Flat(rb.position - player.transform.position).normalized;
        Vector3 best = away;
        float closest = aimDistance;
        foreach (Monster other in Alive)
        {
            Vector3 way = Flat(other.transform.position - rb.position);
            if (other != this && way.magnitude < closest && Vector3.Angle(away, way) < aimAngle)
            {
                closest = way.magnitude;
                best = way.normalized;
            }
        }
        return best;
    }

    public override void TakeHit(int amount, Vector3 from)
    {
        if (!isLit && Health > 0)
        {
            StartCoroutine(Fuse(fuseTime));
        }
    }

    public override void TakeThrow(int amount)
    {
        TakeHit(amount, rb.position);
    }

    public override void Throw(Vector3 from, float speed, float seconds)
    {
        TakeHit(1, from);
    }

    private IEnumerator Fuse(float seconds)
    {
        isLit = true;
        attacksPlayer = false; // no glint anymore
        float startTime = Time.time;
        while (Time.time - startTime < seconds && !HitsSomething())
        {
            yield return new WaitForFixedUpdate();
        }
        Explode();
    }

    private bool HitsSomething()
    {
        if (flyDirection.sqrMagnitude < 0.1f)
        {
            return false;
        }
        bool hitsFriend = Alive.Exists(other => other != this
            && Flat(other.transform.position - rb.position).magnitude < bodyRadius + other.BodyRadius + 0.3f);
        return hitsFriend || !IsFree(flyDirection);
    }

    private void Explode()
    {
        if (hasExploded)
        {
            return;
        }
        hasExploded = true;

        Vector3 middle = rb.position;
        // not a shared list, explosions chain
        foreach (Collider hit in Physics.OverlapSphere(middle + Vector3.up * 0.7f, blastRadius, ~0, QueryTriggerInteraction.Ignore))
        {
            if (hit.TryGetComponent(out Monster monster))
            {
                if (monster != this)
                {
                    monster.TakeQuietDamage(Mathf.RoundToInt(monsterDamage * MonsterSpawner.HealthFactor));
                    monster.Throw(middle, 7f, blastStunTime);
                }
            }
            else if (hit.GetComponentInParent<Structure>() is Structure piece)
            {
                piece.TakeDamage(damage * wallFactor);
            }
        }
        if (!isLit && Flat(player.transform.position - middle).magnitude < blastRadius)
        {
            player.TakeDamage(damage);
        }
        GreatFire fire = GreatFire.Current;
        if (fire != null && Flat(fire.transform.position - middle).magnitude < blastRadius + fire.Radius)
        {
            fire.TakeBite(fuelShare * fire.Fire.MaxFuel, this);
        }
        Exploded?.Invoke(this);
        TakeQuietDamage(Health); // drops its claw
    }

    protected override void Update()
    {
        base.Update();
        float speed = isLit ? 30f : 7f;
        body.localScale *= 1f + pulse * Mathf.Max(0f, Mathf.Sin(Time.time * speed)) * Time.deltaTime * 8f;
    }
}
