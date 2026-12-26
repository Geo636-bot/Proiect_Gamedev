using System;
using System.Collections;
using UnityEngine;

// big monster, comes every few nights
public class Boss : Monster
{
    private enum Attack
    {
        Jump,
        Charge,
        Roar
    }

    private static readonly Collider[] Nearby = new Collider[32];
    private static readonly RaycastHit[] Ahead = new RaycastHit[16];

    [Header("Boss")]
    [SerializeField, Range(0f, 1f)] private float hideFactor = 0.35f; // share of normal damage taken
    [SerializeField, Min(1)] private int downMultiplier = 3;
    [SerializeField, Min(1)] private int parriesToFall = 3;
    [SerializeField] private float reelTime = 0.95f; // seconds stunned after a parry
    [SerializeField] private float downTime = 4.6f;
    [SerializeField] private float bumpTime = 3.4f; // seconds down after a crash
    [SerializeField] private float wallDamageFactor = 2.5f;
    [SerializeField] private float smashRadius = 1.6f; // how far a jump breaks walls
    [SerializeField, Range(0f, 1f)] private float fuelShare = 0.35f; // share of full fuel it takes
    [SerializeField] private float throwSpeed = 13f; // speed of the thrown player
    [SerializeField] private float throwPause = 3f; // seconds between explosions that count
    [SerializeField, Range(1f, 2f)] private float maxRage = 1.3f; // faster when almost dead
    [SerializeField] private float runSpeed = 8.5f; // when the player is far away
    [SerializeField] private float runDistance = 11f;

    [Header("Jump")]
    [SerializeField] private float jumpHeight = 0.55f;

    [Header("Charge")]
    [SerializeField] private float chargeWindup = 1.15f;
    [SerializeField] private float chargeSpeed = 14f;
    [SerializeField] private float chargeTime = 1.5f;
    [SerializeField] private float chargeTurnSpeed = 18f; // degrees per second
    [SerializeField] private float chargeReach = 2f;
    [SerializeField] private float chargeFactor = 1.06f; // times its normal damage
    [SerializeField] private float minRunUp = 5.5f; // jumps if the player is closer
    [SerializeField] private float stepBackSpeed = 5f; // before a charge
    [SerializeField, Range(0f, 1f)] private float chargeChance = 0.5f;

    [Header("Roar")]
    [SerializeField] private float roarTime = 2f;
    [SerializeField] private float roarInterval = 16f;

    [Header("Trampling")]
    [SerializeField] private float trampleRadius = 1.5f;

    [Header("End")]
    [SerializeField] private float fallTime = 1.1f;
    [SerializeField] private float lieTime = 1.6f;

    public int Stagger { get; private set; } // parries since the last fall
    public bool IsDown { get; private set; }

    public static event Action<Boss> Appeared;
    public static event Action<Boss> Roared;
    public static event Action<Boss> Charged;
    public static event Action<Boss> Slammed; // landed or ran into something
    public static event Action<Boss> Stepped;
    public static event Action<Boss> Fell;

    private Camera mainCamera;
    private Attack attack;
    private bool wantsCharge;
    private bool hasRoared;
    private float nextRoarTime;
    private float nextThrowTime;
    private float chaseStartTime;
    private int stepCount;

    private Vector3 ToPlayer => Flat(player.transform.position - rb.position);
    private float Rage => Mathf.Lerp(maxRage, 1f, (float)Health / MaxHealth);

    public override void Initialize(PlayerHealth target)
    {
        base.Initialize(target);
        mainCamera = Camera.main;
        Appeared?.Invoke(this);
        StartWindup(Attack.Roar, roarTime * 1.5f); // gives the camera time to arrive
    }

    protected override Vector3 Act()
    {
        Vector3 toPlayer = ToPlayer;
        switch (state)
        {
            case State.Chase:
                Trample();
                return Chase(toPlayer);

            case State.Windup:
                return Prepare(toPlayer);

            case State.Lunge:
                Trample();
                return attack == Attack.Charge ? Charge(toPlayer) : Jump(toPlayer);

            default: // rests or is stunned
                if (Time.time >= stateEndTime)
                {
                    IsDown = false;
                    stunStars.gameObject.SetActive(false);
                    chaseStartTime = Time.time;
                    SetState(State.Chase, 0f);
                }
                return Vector3.zero;
        }
    }

    private Vector3 Chase(Vector3 toPlayer)
    {
        Turn(toPlayer);
        float distance = toPlayer.magnitude;
        TryFindWall(toPlayer.normalized, Mathf.Min(lookAhead, distance), out wall);
        bool canSee = IsOnScreen();

        if (Time.time >= nextRoarTime && distance > biteRange && canSee)
        {
            StartWindup(Attack.Roar, roarTime);
        }
        else if (canSee && (wantsCharge || Time.time - chaseStartTime > 3f))
        {
            StartWindup(Attack.Charge, chargeWindup / Rage);
            Charged?.Invoke(this);
        }
        else if (distance <= lungeRange || wall != null)
        {
            StartJump();
        }
        else
        {
            return Steer(toPlayer.normalized) * (distance > runDistance ? runSpeed : moveSpeed * Rage);
        }
        return Vector3.zero;
    }

    private void StartJump()
    {
        StartWindup(Attack.Jump, windupTime / Rage);
        Growl();
    }

    private void StartWindup(Attack next, float seconds)
    {
        attack = next;
        attacksPlayer = next == Attack.Charge || (next == Attack.Jump && wall == null);
        hasRoared = false;
        hasBitten = false;
        SetState(State.Windup, seconds);
        if (attacksPlayer)
        {
            AnnounceAttack();
        }
    }

    private Vector3 Prepare(Vector3 toPlayer)
    {
        if (attack == Attack.Roar)
        {
            if (!hasRoared && StateProgress > 0.3f)
            {
                hasRoared = true;
                nextRoarTime = Time.time + roarInterval;
                Roared?.Invoke(this);
            }
            if (Time.time >= stateEndTime)
            {
                Rest(0.1f);
            }
            return Vector3.zero;
        }

        Turn(toPlayer);
        Vector3 back = -toPlayer.normalized;
        if (Time.time >= stateEndTime)
        {
            wantsCharge = false;
            if (attack == Attack.Charge && toPlayer.magnitude < minRunUp)
            {
                StartJump();
                return Vector3.zero;
            }
            lungeDirection = toPlayer.normalized;
            SetState(State.Lunge, attack == Attack.Charge ? chargeTime : lungeTime);
        }
        else if (attack == Attack.Charge && StateProgress < 0.75f && IsFree(back))
        {
            return back * stepBackSpeed;
        }
        return Vector3.zero;
    }

    private Vector3 Jump(Vector3 toPlayer)
    {
        if (!hasBitten && TryFindWall(toPlayer.normalized, bodyRadius + 0.7f, out Structure piece))
        {
            hasBitten = true;
            SmashWalls(piece.transform.position);
        }
        if (!hasBitten && attacksPlayer && toPlayer.magnitude <= biteRange)
        {
            hasBitten = true;
            if (!TryHitPlayer(damage))
            {
                return Vector3.zero;
            }
            ThrowPlayer(toPlayer);
        }
        if (Time.time >= stateEndTime)
        {
            Slammed?.Invoke(this);
            Rest(recoverTime / Rage);
        }
        return hasBitten ? Vector3.zero : lungeDirection * lungeSpeed;
    }

    // also hits the nearby pieces
    private void SmashWalls(Vector3 middle)
    {
        foreach (Structure piece in Structure.All.ToArray())
        {
            if (Flat(piece.transform.position - middle).magnitude < smashRadius)
            {
                piece.TakeDamage(damage * wallDamageFactor);
            }
        }
    }

    private Vector3 Charge(Vector3 toPlayer)
    {
        float maxTurn = chargeTurnSpeed * Mathf.Deg2Rad * Time.fixedDeltaTime;
        lungeDirection = Vector3.RotateTowards(lungeDirection, toPlayer.normalized, maxTurn, 0f);
        Turn(lungeDirection);

        bool isInFront = Vector3.Dot(toPlayer.normalized, lungeDirection) > 0.3f;
        if (!hasBitten && isInFront && toPlayer.magnitude <= chargeReach)
        {
            hasBitten = true;
            if (!TryHitPlayer(damage * chargeFactor))
            {
                return Vector3.zero;
            }
            ThrowPlayer(toPlayer);
        }
        if (Time.time >= stateEndTime)
        {
            Rest(recoverTime / Rage);
            return Vector3.zero;
        }
        return RunsIntoSomething() ? Vector3.zero : lungeDirection * chargeSpeed;
    }

    // wood breaks, hard things stop it
    private bool RunsIntoSomething()
    {
        Vector3 origin = rb.position + Vector3.up * (bodyRadius + 0.2f);
        int count = Physics.SphereCastNonAlloc(origin, bodyRadius, lungeDirection, Ahead, bodyRadius * 0.7f, ~0,
            QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            Collider hit = Ahead[i].collider;
            Structure piece = hit.GetComponentInParent<Structure>();
            bool isHard = hit.attachedRigidbody == null && Mathf.Abs(Ahead[i].normal.y) < 0.7f && Blocks(hit);
            if (piece != null && !piece.IsStone)
            {
                piece.TakeDamage(float.MaxValue);
            }
            else if (isHard)
            {
                if (piece != null)
                {
                    piece.TakeDamage(float.MaxValue);
                }
                if (hit.GetComponentInParent<GreatFire>() != null)
                {
                    GreatFire.Current.TakeBite(fuelShare * GreatFire.Current.Fire.MaxFuel, this);
                }
                Slammed?.Invoke(this);
                Fall(bumpTime);
                return true;
            }
        }
        return false;
    }

    private void Rest(float seconds)
    {
        wantsCharge = UnityEngine.Random.value < chargeChance;
        SetState(State.Recover, seconds);
    }

    protected override void OnParried()
    {
        Stagger++;
        if (Stagger >= parriesToFall)
        {
            Fall(downTime);
        }
        else
        {
            SetState(State.Stunned, reelTime);
        }
    }

    // an explosion counts as a parry
    public override void Throw(Vector3 from, float speed, float seconds)
    {
        if (!IsDown && Health > 0 && Time.time >= nextThrowTime)
        {
            nextThrowTime = Time.time + throwPause;
            OnParried();
        }
    }

    public override void TakeThrow(int amount)
    {
        TakeHit(amount, rb.position);
    }

    private void Fall(float seconds)
    {
        Stagger = 0;
        IsDown = true;
        wantsCharge = false;
        stunStars.gameObject.SetActive(true);
        SetState(State.Stunned, seconds);
        Fell?.Invoke(this);
    }

    public override void TakeHit(int amount, Vector3 from)
    {
        if (Health <= 0)
        {
            return;
        }

        WasStunnedWhenHit = IsDown;
        float factor = IsDown ? downMultiplier : IsStunned ? 1f : hideFactor;
        TakeDamage(Mathf.Max(1, Mathf.RoundToInt(amount * factor)));
    }

    // stays until somebody is dead
    public override void Leave()
    {
    }

    protected override void Die()
    {
        StopMoving();
        StartCoroutine(FallOver());
    }

    private IEnumerator FallOver()
    {
        Quaternion start = body.localRotation;
        Vector3 position = body.localPosition;
        for (float time = 0f; time < fallTime; time += Time.deltaTime)
        {
            float t = time / fallTime;
            body.localRotation = start * Quaternion.Euler(0f, 0f, 88f * t * t);
            body.localPosition = position + Vector3.up * (0.35f * t);
            yield return null;
        }
        Slammed?.Invoke(this);
        yield return new WaitForSeconds(lieTime);
        Disappear(1.2f);
    }

    private void ThrowPlayer(Vector3 direction)
    {
        if (player.TryGetComponent(out PlayerMovement movement))
        {
            movement.Push(direction.normalized * throwSpeed);
        }
    }

    // runs over trees and small rocks
    private void Trample()
    {
        int count = Physics.OverlapSphereNonAlloc(rb.position + Vector3.up, trampleRadius, Nearby, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            if (Nearby[i].TryGetComponent(out ResourceNode node) && !node.IsHeavy)
            {
                node.Trample(rb.position, GetComponent<Collider>());
            }
        }
    }

    protected override bool Blocks(Collider obstacle)
    {
        return !obstacle.TryGetComponent(out ResourceNode node) || node.IsHeavy;
    }

    // visible, not behind the clock
    private bool IsOnScreen()
    {
        Vector3 point = mainCamera.WorldToViewportPoint(rb.position + Vector3.up);
        return point.x > 0.04f && point.x < 0.96f && point.y > 0.04f && point.y < 0.88f;
    }

    protected override void Update()
    {
        base.Update();
        int steps = Mathf.FloorToInt(walkPhase / Mathf.PI);
        if (steps != stepCount)
        {
            stepCount = steps;
            Stepped?.Invoke(this);
        }
    }

    protected override float TimeToHit()
    {
        if (state == State.Windup && attack == Attack.Jump)
        {
            return base.TimeToHit();
        }
        if (state == State.Lunge && attack == Attack.Charge && !hasBitten)
        {
            float distance = ToPlayer.magnitude - chargeReach;
            return distance / chargeSpeed - 0.12f; // glint ends just before the hit
        }
        return 0f;
    }

    protected override Pose GetPose()
    {
        Pose pose = base.GetPose();
        if (state == State.Windup && attack == Attack.Charge)
        {
            // head down, scrapes the ground
            pose.Pitch = 16f * StateProgress + Mathf.Sin(Time.time * 18f) * 3f;
            pose.Offset = new Vector3(0f, -0.06f, -0.25f * StateProgress);
            pose.Stretch = 1f;
            pose.Roll = 0f;
        }
        else if (state == State.Windup && attack == Attack.Roar)
        {
            float strength = Mathf.Sin(StateProgress * Mathf.PI);
            pose.Pitch = -26f * strength;
            pose.Roll = hasRoared ? Mathf.Sin(Time.time * 55f) * 2.5f * strength : 0f;
            pose.Offset = new Vector3(0f, 0.1f * strength, 0f);
            pose.Stretch = 1f;
        }
        else if (state == State.Lunge && attack == Attack.Jump)
        {
            pose.Offset = Vector3.up * (jumpHeight * Mathf.Sin(StateProgress * Mathf.PI));
        }
        else if (IsDown)
        {
            pose.Pitch = 6f;
            pose.Roll = 24f + Mathf.Sin(Time.time * 4f) * 4f;
            pose.Offset = new Vector3(0f, -0.3f, 0f);
        }
        return pose;
    }
}
