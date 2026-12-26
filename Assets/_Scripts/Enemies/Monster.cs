using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// night monster, attacks fire or player
[RequireComponent(typeof(Rigidbody))]
public class Monster : MonoBehaviour
{
    protected enum State
    {
        Chase,
        Windup,
        Lunge,
        Recover,
        Stunned,
        Leave
    }

    private const string FlamePath = "Effects/Flame"; // inside a Resources folder
    private const int TargetMargin = 8; // tenths of a cell
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly float[] SteerAngles = { 0f, 35f, -35f, 70f, -70f, 105f, -105f, 140f, -140f };
    private static readonly RaycastHit[] Hits = new RaycastHit[16];

    [Header("Stats")]
    [SerializeField, Min(1)] private int maxHealth = 4;
    [SerializeField] protected float damage = 12f;
    [SerializeField] protected float moveSpeed = 4.6f;
    [SerializeField] private float turnSpeed = 10f;

    [Header("What it wants")]
    [SerializeField, Range(0f, 1f)] private float fireShare = 0.6f; // part that only wants the fire
    [SerializeField] private bool breaksThrough; // goes through walls
    [SerializeField] private float angerTime = 5f; // seconds it hunts after a hit
    [SerializeField] private float boredTime = 6f; // seconds until it loses interest
    [SerializeField, Range(0f, 1f)] private float fireBite = 0.5f; // share of damage taken as fuel
    [SerializeField] private float fireReach = 0.5f; // reach over the fire stones

    [Header("When the way is blocked: through the walls for a while")]
    [SerializeField] private float stuckTime = 1.5f;
    [SerializeField] private float maxWait = 14f; // seconds without a bite
    [SerializeField] private float pushTime = 6f;

    [Header("Attack")]
    [SerializeField] protected float lungeRange = 3.2f;
    [SerializeField] protected float windupTime = 0.75f;
    [SerializeField, Range(0f, 0.5f)] private float windupRandom = 0.2f;
    [SerializeField] protected float glintTime = 0.35f; // seconds before the jump
    [SerializeField] protected float lungeSpeed = 11f;
    [SerializeField] protected float lungeTime = 0.28f;
    [SerializeField] protected float recoverTime = 0.9f;
    [SerializeField] protected float biteRange = 1.35f;
    [SerializeField, Min(0)] private int combo; // extra attacks after the first
    [SerializeField] private float comboWindup = 0.5f;
    [SerializeField] private bool isElite; // has a health bar

    [Header("Drop")]
    [SerializeField] private ItemData drop;
    [SerializeField, Min(0)] private int dropCount = 1;

    [Header("When hit")]
    [SerializeField] private float knockbackSpeed = 7f;
    [SerializeField] private float knockbackTime = 0.15f;
    [SerializeField] private bool staggers = true;

    [Header("When parried")]
    [SerializeField] private float stunTime = 1.7f;
    [SerializeField] protected float parryKnockbackSpeed = 6f;
    [SerializeField, Min(1)] private int stunnedDamageMultiplier = 3;

    [Header("Burning")]
    [SerializeField] private float burnInterval = 0.6f;
    [SerializeField, Range(0f, 1f)] private float burnShare = 0.08f; // part of health per burn
    [SerializeField] private float burnFlameSize = 0.7f;

    [Header("Moving around")]
    [SerializeField] protected float bodyRadius = 0.45f;
    [SerializeField] protected float lookAhead = 1.5f;
    [SerializeField] private float straightDistance = 5f; // walks straight when this close
    [SerializeField] private float lookInterval = 0.1f; // seconds between path checks
    [SerializeField] private float heavyFactor = 4f; // mass factor while standing still
    [SerializeField] private float stepRate = 3f; // swing speed of the legs

    [Header("Visuals")]
    [SerializeField] protected Transform body;
    [SerializeField] private Transform[] legs;
    [SerializeField] private Renderer[] flashRenderers;
    [SerializeField] private Color flashColor = Color.white;
    [SerializeField] private Color skinColor = new Color(0.34f, 0.29f, 0.48f);
    [SerializeField] private SpriteRenderer glint;
    [SerializeField] private float glintSize = 0.8f;
    [SerializeField] protected Transform stunStars;

    public static readonly List<Monster> Alive = new List<Monster>();
    public static float ComboChance { get; set; } // chance to attack twice

    public int Health { get; private set; }
    public int MaxHealth => maxHealth;
    public bool IsStunned => state == State.Stunned;
    public bool IsLeaving => state == State.Leave;
    public bool IsAttackingPlayer => attacksPlayer && (state == State.Windup || state == State.Lunge);
    public bool WasStunnedWhenHit { get; protected set; }
    public bool DiedQuietly { get; private set; } // killed without a player hit
    public Color SkinColor => skinColor;
    public float BodyRadius => bodyRadius;
    public Bounds BodyBounds => flashRenderers[0].bounds;
    public bool IsElite => isElite;

    public static event Action<Monster> EliteAppeared;
    public static event Action<Monster> Growled;
    public static event Action<Monster, int, bool> LostHealth; // amount lost, true if quiet damage
    public static event Action<Monster> Hurt;
    public static event Action<Monster> Killed;
    public static event Action<Monster> Ignited;
    public static event Action<Monster> AttackStarted; // attack on the player

    protected Rigidbody rb;
    protected PlayerHealth player;
    protected State state = State.Chase;
    protected float stateEndTime;
    protected float stateDuration;
    protected Vector3 lungeDirection;
    protected Structure wall; // wall to break now
    protected bool attacksPlayer;
    protected bool hasBitten;
    protected float walkPhase;
    private PlayerParry parry;
    private Transform cameraTransform;
    private float knockbackEndTime;
    private Vector3 knockback;
    private bool onlyWantsFire;
    private bool huntsPlayer;
    private float huntStartTime;
    private float angryEndTime;
    private float boredEndTime;
    private float nextChoiceTime;
    private float nextLookTime;
    private Vector3 wayDirection;
    private Vector3 walkDirection; // way around obstacles
    private Structure wallAhead;
    private Vector3 lastPlace;
    private float lastMoveTime;
    private float lastBiteTime;
    private float pushEndTime;
    private float normalMass;
    private Vector3 home; // place of the den
    private float homeRange; // zero means no home
    private int comboLeft;
    private int preferredSide = 1;
    private int burnLeft;
    private float nextBurnTime;
    private FlameEffect burnFlame;
    private Vector3 bodyScale;
    private Vector3 bodyPosition;
    private Vector3 glintPosition;
    private Vector3 fullScale;
    private MaterialPropertyBlock flashBlock;

    protected virtual void Awake()
    {
        rb = GetComponent<Rigidbody>();
        normalMass = rb.mass;
        Health = maxHealth;
        bodyScale = body.localScale;
        bodyPosition = body.localPosition;
        glintPosition = glint.transform.localPosition;
        glint.enabled = false;
        stunStars.gameObject.SetActive(false);
        fullScale = transform.localScale;
        flashBlock = new MaterialPropertyBlock();
        flashBlock.SetColor(BaseColorId, flashColor);
        preferredSide = UnityEngine.Random.value < 0.5f ? 1 : -1;
        onlyWantsFire = UnityEngine.Random.value < fireShare;
    }

    void OnEnable()
    {
        Alive.Add(this);
    }

    void OnDisable()
    {
        Alive.Remove(this);
    }

    // for later nights, call before Initialize
    public void Strengthen(float healthFactor, float damageFactor, float speedFactor, float sizeFactor)
    {
        maxHealth = Mathf.Max(1, Mathf.RoundToInt(maxHealth * healthFactor));
        Health = maxHealth;
        damage *= damageFactor;
        moveSpeed *= speedFactor;
        fullScale *= sizeFactor;
        bodyRadius *= sizeFactor;
    }

    public virtual void Initialize(PlayerHealth target)
    {
        player = target;
        parry = target.GetComponent<PlayerParry>();
        cameraTransform = Camera.main.transform;
        lastBiteTime = Time.time;
        StartCoroutine(Scale(0.1f, 1f, 0.5f));
        Growl();
        if (isElite)
        {
            EliteAppeared?.Invoke(this);
        }
    }

    protected void Growl()
    {
        Growled?.Invoke(this);
    }

    void FixedUpdate()
    {
        if (player == null || Health <= 0)
        {
            return;
        }

        Vector3 velocity = Time.time < knockbackEndTime ? knockback : Act();
        if (Health > 0)
        {
            rb.linearVelocity = new Vector3(velocity.x, rb.linearVelocity.y, velocity.z);
        }
    }

    protected virtual Vector3 Act()
    {
        switch (state)
        {
            case State.Chase:
                if (homeRange > 0f && Vector3.Distance(player.transform.position, home) > homeRange)
                {
                    Leave();
                    return Vector3.zero;
                }
                LosePatience();
                ChooseTarget();
                return Chase();

            case State.Windup:
                return Prepare();

            case State.Lunge:
                return Lunge();

            case State.Recover:
                if (Time.time >= stateEndTime)
                {
                    SetState(State.Chase, 0f);
                }
                return Vector3.zero;

            case State.Stunned:
                if (Time.time >= stateEndTime)
                {
                    stunStars.gameObject.SetActive(false);
                    SetState(State.Chase, 0f);
                }
                return Vector3.zero;

            default:
                return Vector3.zero;
        }
    }

    private Vector3 ToTarget => Flat((huntsPlayer ? player.transform : GreatFire.Current.transform).position - rb.position);
    private float TargetRadius => huntsPlayer ? 0f : GreatFire.Current.Radius - fireReach;
    private bool GoesThrough => breaksThrough || Time.time < pushEndTime;

    // pushes through walls when stuck
    private void LosePatience()
    {
        if (Flat(rb.position - lastPlace).sqrMagnitude > 0.5f)
        {
            lastPlace = rb.position;
            lastMoveTime = Time.time;
        }
        if (Time.time > lastMoveTime + stuckTime || Time.time > lastBiteTime + maxWait)
        {
            pushEndTime = Time.time + pushTime;
            lastMoveTime = Time.time;
            lastBiteTime = Time.time;
        }
    }

    private void ChooseTarget()
    {
        if (Time.time < nextChoiceTime)
        {
            return;
        }
        nextChoiceTime = Time.time + 0.25f;

        GreatFire fire = GreatFire.Current;
        if (fire == null || !fire.Fire.IsLit || Time.time < angryEndTime)
        {
            Hunt(true);
            return;
        }
        if (onlyWantsFire || Time.time < boredEndTime)
        {
            Hunt(false);
            return;
        }

        int toPlayer = MonsterPaths.Current.CostTo(true, GoesThrough, rb.position);
        int toFire = MonsterPaths.Current.CostTo(false, GoesThrough, rb.position);
        Hunt(huntsPlayer ? toPlayer <= toFire + TargetMargin : toPlayer + TargetMargin < toFire);
        // gives up a long hunt
        if (huntsPlayer && Time.time - huntStartTime > boredTime)
        {
            boredEndTime = Time.time + boredTime;
        }
    }

    private void Hunt(bool wantsPlayer)
    {
        if (wantsPlayer != huntsPlayer)
        {
            huntsPlayer = wantsPlayer;
            huntStartTime = Time.time;
            nextLookTime = 0f;
        }
    }

    // hunts the player near its home
    public void Provoke(Vector3 place, float range)
    {
        home = place;
        homeRange = range;
        angryEndTime = float.MaxValue;
    }

    private void GetAngry()
    {
        angryEndTime = Mathf.Max(angryEndTime, Time.time + angerTime);
        boredEndTime = 0f;
        huntStartTime = Time.time;
    }

    private Vector3 Chase()
    {
        Vector3 toTarget = ToTarget;
        float distance = toTarget.magnitude - TargetRadius;
        bool canSee = distance <= Mathf.Max(straightDistance, lungeRange) && HasClearLine(toTarget);
        if (canSee && distance <= lungeRange)
        {
            StartWindup(null);
            return Vector3.zero;
        }

        if (Time.time >= nextLookTime)
        {
            nextLookTime = Time.time + lookInterval;
            LookForWay(toTarget, canSee);
        }
        if (wallAhead != null && Flat(wallAhead.transform.position - rb.position).magnitude <= bodyRadius + 1.8f)
        {
            StartWindup(wallAhead);
            return Vector3.zero;
        }
        Turn(wayDirection);
        return walkDirection * moveSpeed;
    }

    private void LookForWay(Vector3 toTarget, bool canSee)
    {
        wallAhead = null;
        wayDirection = toTarget;
        if (!canSee)
        {
            Vector3 point = MonsterPaths.Current.NextPoint(huntsPlayer, GoesThrough, rb.position, rb.position + toTarget, out wallAhead);
            wayDirection = Flat(point - rb.position);
        }
        walkDirection = Steer(wayDirection.normalized);
    }

    private void StartWindup(Structure piece)
    {
        wall = piece;
        attacksPlayer = huntsPlayer && piece == null;
        comboLeft = !attacksPlayer ? 0 : combo > 0 ? combo : UnityEngine.Random.value < ComboChance ? 1 : 0;
        SetState(State.Windup, windupTime * UnityEngine.Random.Range(1f - windupRandom, 1f + windupRandom));
        Growl();
        if (attacksPlayer)
        {
            AnnounceAttack();
        }
    }

    protected void AnnounceAttack()
    {
        AttackStarted?.Invoke(this);
    }

    private Vector3 Prepare()
    {
        bool isWallGone = !attacksPlayer && ReferenceEquals(wall, null) == false && wall == null;
        if (isWallGone)
        {
            SetState(State.Chase, 0f); // wall is already broken
            return Vector3.zero;
        }

        Vector3 aim = wall != null ? Flat(wall.transform.position - rb.position) : ToTarget;
        Turn(aim);
        if (Time.time >= stateEndTime)
        {
            lungeDirection = aim.normalized;
            hasBitten = false;
            SetState(State.Lunge, lungeTime);
        }
        return Vector3.zero;
    }

    private Vector3 Lunge()
    {
        if (Time.time >= stateEndTime)
        {
            EndLunge();
            return Vector3.zero;
        }

        Vector3 toTarget = ToTarget;
        Structure piece = wall;
        bool hitsWall = piece != null && Flat(piece.transform.position - rb.position).magnitude <= bodyRadius + 1f;
        // walls are hit first
        if (hitsWall || TryFindWall(lungeDirection, bodyRadius + 0.4f, out piece))
        {
            lastBiteTime = Time.time;
            SetState(State.Recover, recoverTime);
            BiteWall(piece);
            return Vector3.zero;
        }
        if (wall == null && toTarget.magnitude - TargetRadius <= biteRange && HasClearLine(toTarget))
        {
            lastBiteTime = Time.time;
            EndLunge();
            if (attacksPlayer)
            {
                TryHitPlayer(damage);
            }
            else if (!huntsPlayer)
            {
                BiteFire();
            }
            return Vector3.zero;
        }
        return lungeDirection * lungeSpeed;
    }

    // rests or attacks again
    private void EndLunge()
    {
        if (comboLeft <= 0)
        {
            SetState(State.Recover, recoverTime);
            return;
        }
        comboLeft--;
        SetState(State.Windup, comboWindup);
        AnnounceAttack();
    }

    protected virtual void BiteWall(Structure piece)
    {
        piece.TakeDamage(damage);
    }

    protected virtual void BiteFire()
    {
        GreatFire.Current.TakeBite(damage * fireBite, this);
    }

    // false when the player parried
    protected virtual bool TryHitPlayer(float amount)
    {
        GetAngry();
        if (parry != null && parry.TryParry(this))
        {
            StartCoroutine(Flash());
            OnParried();
            return false;
        }
        player.TakeDamage(amount);
        return true;
    }

    protected virtual void OnParried()
    {
        Throw(player.transform.position, parryKnockbackSpeed, stunTime);
    }

    // push and stun without damage
    public virtual void Throw(Vector3 from, float speed, float seconds)
    {
        if (Health <= 0)
        {
            return;
        }
        GetAngry();
        Knock(from, speed);
        SetState(State.Stunned, seconds);
        stunStars.gameObject.SetActive(true);
    }

    private void Knock(Vector3 from, float speed)
    {
        knockback = Flat(rb.position - from).normalized * speed;
        knockbackEndTime = Time.time + knockbackTime;
    }

    public virtual void TakeHit(int amount, Vector3 from)
    {
        if (Health <= 0)
        {
            return;
        }

        GetAngry();
        WasStunnedWhenHit = state == State.Stunned;
        Knock(from, WasStunnedWhenHit ? parryKnockbackSpeed : knockbackSpeed);
        if (WasStunnedWhenHit)
        {
            stateEndTime = Time.time;
        }
        else if (staggers && (state == State.Chase || (state == State.Windup && !attacksPlayer)))
        {
            SetState(State.Recover, recoverTime * 0.5f);
        }
        TakeDamage(WasStunnedWhenHit ? amount * stunnedDamageMultiplier : amount);
    }

    // hit by a thrown stone
    public virtual void TakeThrow(int amount)
    {
        if (Health > 0)
        {
            GetAngry();
            WasStunnedWhenHit = IsStunned;
            TakeDamage(IsStunned ? amount * stunnedDamageMultiplier : amount);
        }
    }

    // damage without a player hit
    public void TakeQuietDamage(int amount)
    {
        if (Health > 0)
        {
            WasStunnedWhenHit = false;
            DiedQuietly = Health <= amount;
            LoseHealth(amount, true);
        }
    }

    protected void TakeDamage(int amount)
    {
        LoseHealth(amount, false);
        if (Health > 0)
        {
            Hurt?.Invoke(this);
        }
    }

    // takes burn damage several times
    public void Ignite(int times)
    {
        if (Health <= 0)
        {
            return;
        }

        if (burnLeft <= 0)
        {
            nextBurnTime = Time.time + burnInterval;
            Ignited?.Invoke(this);
        }
        burnLeft = Mathf.Max(burnLeft, times);
        ShowFlame(1f);
    }

    private void ShowFlame(float strength)
    {
        if (burnFlame == null)
        {
            burnFlame = Instantiate(Resources.Load<FlameEffect>(FlamePath), body, false);
            burnFlame.transform.localPosition = Vector3.up; // on the back
        }
        burnFlame.Show(strength, burnFlameSize);
    }

    private void Burn()
    {
        if (burnLeft <= 0 || Time.time < nextBurnTime)
        {
            return;
        }

        burnLeft--;
        nextBurnTime = Time.time + burnInterval;
        if (burnLeft == 0)
        {
            ShowFlame(0f);
        }
        TakeQuietDamage(Mathf.Max(1, Mathf.RoundToInt(maxHealth * burnShare)));
    }

    private void LoseHealth(int amount, bool isQuiet)
    {
        Health = Mathf.Max(0, Health - amount);
        LostHealth?.Invoke(this, amount, isQuiet);
        if (Health > 0)
        {
            StartCoroutine(Flash());
            return;
        }

        Killed?.Invoke(this);
        if (drop != null && dropCount > 0)
        {
            ItemPickup.Spawn(new ItemStack(drop, dropCount), rb.position, player.transform);
        }
        Die();
    }

    protected virtual void Die()
    {
        Disappear(0.25f);
    }

    // burns up and disappears
    public virtual void Leave()
    {
        if (Health <= 0 || state == State.Leave)
        {
            return;
        }
        state = State.Leave;
        stunStars.gameObject.SetActive(false);
        StartCoroutine(LeaveRoutine());
    }

    private IEnumerator LeaveRoutine()
    {
        yield return new WaitForSeconds(UnityEngine.Random.Range(0f, 0.6f)); // not all at once
        ShowFlame(1f);
        yield return new WaitForSeconds(UnityEngine.Random.Range(0.5f, 1f));
        BurstEffect.Spawn(rb.position + Vector3.up * 0.6f, new Color(0.2f, 0.18f, 0.17f), 14, 0.18f);
        Disappear(0.3f);
    }

    protected void Disappear(float seconds)
    {
        StopMoving();
        StartCoroutine(Scale(1f, 0f, seconds));
        Destroy(gameObject, seconds);
    }

    protected void StopMoving()
    {
        foreach (Collider part in GetComponentsInChildren<Collider>())
        {
            part.enabled = false;
        }
        glint.enabled = false;
        stunStars.gameObject.SetActive(false);
        rb.isKinematic = true;
        enabled = false;
        StopAllCoroutines();
        SetFlash(null);
    }

    protected void SetState(State next, float seconds)
    {
        state = next;
        stateDuration = seconds;
        stateEndTime = Time.time + seconds;
        lastMoveTime = Time.time;
        nextLookTime = 0f;
        rb.mass = next == State.Chase || next == State.Lunge ? normalMass : normalMass * heavyFactor;
    }

    // first free direction
    protected Vector3 Steer(Vector3 wanted)
    {
        foreach (float angle in SteerAngles)
        {
            Vector3 direction = Quaternion.Euler(0f, angle * preferredSide, 0f) * wanted;
            if (IsFree(direction))
            {
                if (angle < 0f)
                {
                    preferredSide = -preferredSide;
                }
                return direction;
            }
        }
        return wanted;
    }

    protected bool IsFree(Vector3 direction)
    {
        Vector3 origin = rb.position + Vector3.up * (bodyRadius + 0.2f);
        int count = Physics.SphereCastNonAlloc(origin, bodyRadius * 0.9f, direction, Hits, lookAhead, ~0,
            QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            Collider hit = Hits[i].collider;
            if (hit.attachedRigidbody == null && Mathf.Abs(Hits[i].normal.y) < 0.7f && Blocks(hit))
            {
                return false;
            }
        }
        return true;
    }

    protected virtual bool Blocks(Collider obstacle)
    {
        return true;
    }

    // nothing solid before the target
    protected bool HasClearLine(Vector3 toTarget)
    {
        Collider first = FirstSolid(toTarget.normalized, toTarget.magnitude);
        return first == null || (!huntsPlayer && first.GetComponentInParent<GreatFire>() != null);
    }

    protected bool TryFindWall(Vector3 direction, float distance, out Structure found)
    {
        Collider first = FirstSolid(direction, distance);
        found = first != null ? first.GetComponentInParent<Structure>() : null;
        return found != null;
    }

    // ignores monsters and the player
    private Collider FirstSolid(Vector3 direction, float distance)
    {
        Vector3 origin = rb.position + Vector3.up * (bodyRadius + 0.2f);
        int count = Physics.RaycastNonAlloc(origin, direction, Hits, distance, ~0, QueryTriggerInteraction.Ignore);
        Collider first = null;
        float closest = float.MaxValue;
        for (int i = 0; i < count; i++)
        {
            if (Hits[i].collider.attachedRigidbody == null && Hits[i].distance < closest)
            {
                closest = Hits[i].distance;
                first = Hits[i].collider;
            }
        }
        return first;
    }

    protected void Turn(Vector3 direction)
    {
        if (direction.sqrMagnitude > 0.001f)
        {
            Quaternion target = Quaternion.LookRotation(direction);
            rb.MoveRotation(Quaternion.Slerp(rb.rotation, target, turnSpeed * Time.fixedDeltaTime));
        }
    }

    protected virtual void Update()
    {
        float speed = Flat(rb.linearVelocity).magnitude;
        walkPhase += speed * stepRate * Time.deltaTime;
        float swing = Mathf.Clamp01(speed) * 35f;
        for (int i = 0; i < legs.Length; i++)
        {
            float side = i % 2 == 0 ? 1f : -1f;
            legs[i].localRotation = Quaternion.Euler(Mathf.Sin(walkPhase) * swing * side, 0f, 0f);
        }

        AnimateBody();
        AnimateGlint();
        Burn();
        if (state == State.Stunned)
        {
            stunStars.Rotate(0f, 320f * Time.deltaTime, 0f);
            foreach (Transform star in stunStars)
            {
                star.rotation = cameraTransform.rotation;
            }
        }
    }

    protected struct Pose
    {
        public float Pitch;
        public float Roll;
        public float Stretch;
        public Vector3 Offset;
        public float Speed; // how fast the pose changes
    }

    // goes from 0 to 1
    protected float StateProgress => 1f - Mathf.Clamp01((stateEndTime - Time.time) / Mathf.Max(stateDuration, 0.01f));

    // body pose for each state
    protected virtual Pose GetPose()
    {
        Pose pose = new Pose { Stretch = 1f, Speed = 14f };
        if (state == State.Windup)
        {
            float easeOut = 1f - (1f - StateProgress) * (1f - StateProgress);
            pose.Pitch = -34f * easeOut;
            pose.Offset = new Vector3(0f, 0.16f, -0.32f) * easeOut;
            pose.Stretch = 1f - 0.16f * easeOut;
            pose.Roll = StateProgress > 0.6f ? Mathf.Sin(Time.time * 70f) * 2.5f : 0f;
        }
        else if (state == State.Lunge)
        {
            pose.Pitch = 9f;
            pose.Stretch = 1.15f;
            pose.Speed = 40f;
        }
        else if (state == State.Stunned)
        {
            pose.Pitch = 18f;
            pose.Roll = Mathf.Sin(Time.time * 7f) * 11f;
            pose.Offset = new Vector3(0f, -0.12f, 0f);
        }
        return pose;
    }

    private void AnimateBody()
    {
        Pose pose = GetPose();
        float k = 1f - Mathf.Exp(-pose.Speed * Time.deltaTime);
        Vector3 scale = new Vector3(bodyScale.x, bodyScale.y, bodyScale.z * pose.Stretch);
        body.localScale = Vector3.Lerp(body.localScale, scale, k);
        body.localPosition = Vector3.Lerp(body.localPosition, bodyPosition + pose.Offset, k);
        body.localRotation = Quaternion.Slerp(body.localRotation, Quaternion.Euler(pose.Pitch, 0f, pose.Roll), k);
    }

    // seconds to hit, zero hides glint
    protected virtual float TimeToHit()
    {
        return state == State.Windup && attacksPlayer ? stateEndTime - Time.time : 0f;
    }

    public bool IsParryTime(float secondsBefore)
    {
        float left = TimeToHit();
        return left > 0f ? left <= secondsBefore : state == State.Lunge;
    }

    private void AnimateGlint()
    {
        float left = TimeToHit();
        glint.enabled = left > 0f && left <= glintTime;
        if (glint.enabled)
        {
            float t = 1f - left / glintTime;
            // so trees do not hide it
            glint.transform.position = Vector3.MoveTowards(body.TransformPoint(glintPosition), cameraTransform.position, 4.5f);
            glint.transform.rotation = cameraTransform.rotation * Quaternion.Euler(0f, 0f, t * 90f);
            glint.transform.localScale = Vector3.one * (glintSize * Mathf.Sin(t * Mathf.PI));
        }
    }

    private IEnumerator Flash()
    {
        SetFlash(flashBlock);
        yield return new WaitForSeconds(0.08f);
        SetFlash(null);
    }

    private void SetFlash(MaterialPropertyBlock block)
    {
        foreach (Renderer part in flashRenderers)
        {
            part.SetPropertyBlock(block);
        }
    }

    private IEnumerator Scale(float from, float to, float seconds)
    {
        float elapsed = 0f;
        while (elapsed < seconds)
        {
            transform.localScale = fullScale * Mathf.Lerp(from, to, elapsed / seconds);
            elapsed += Time.deltaTime;
            yield return null;
        }
        transform.localScale = fullScale * to;
    }

    protected static Vector3 Flat(Vector3 vector)
    {
        vector.y = 0f;
        return vector;
    }
}
