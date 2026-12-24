using System;
using System.Collections;
using UnityEngine;

// night monster: chases the player and jumps at them, stays out of the campfire light
[RequireComponent(typeof(Rigidbody))]
public class Monster : MonoBehaviour
{
    private enum State
    {
        Chase,
        Windup,
        Lunge,
        Recover,
        Leave
    }

    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly float[] SteerAngles = { 0f, 35f, -35f, 70f, -70f, 105f, -105f, 140f, -140f };
    private static readonly RaycastHit[] Hits = new RaycastHit[8];

    [Header("Stats")]
    [SerializeField, Min(1)] private int maxHealth = 4;
    [SerializeField] private float damage = 12f;
    [SerializeField] private float moveSpeed = 4.6f;
    [SerializeField] private float turnSpeed = 10f;
    [SerializeField] private bool fearsFire = true;

    [Header("Attack")]
    [SerializeField] private float lungeRange = 3.2f;
    [SerializeField] private float windupTime = 0.45f;
    [SerializeField] private float lungeSpeed = 11f;
    [SerializeField] private float lungeTime = 0.28f;
    [SerializeField] private float recoverTime = 0.9f;
    [SerializeField] private float biteRange = 1.35f;

    [Header("When hit")]
    [SerializeField] private float knockbackSpeed = 7f;
    [SerializeField] private float knockbackTime = 0.15f;
    [SerializeField] private bool staggers = true;

    [Header("Moving around")]
    [SerializeField] private float bodyRadius = 0.45f;
    [SerializeField] private float lookAhead = 1.5f;
    [SerializeField] private float fireMargin = 0.8f;

    [Header("Visuals")]
    [SerializeField] private Transform body;
    [SerializeField] private Transform[] legs;
    [SerializeField] private Renderer[] flashRenderers;

    public bool FearsFire => fearsFire;
    public int Health { get; private set; }

    public static event Action<Monster> Growled;
    public static event Action<Monster> Hurt;
    public static event Action<Monster> Killed;

    private Rigidbody rb;
    private PlayerHealth player;
    private State state = State.Chase;
    private float stateEndTime;
    private float knockbackEndTime;
    private Vector3 knockback;
    private Vector3 lungeDirection;
    private bool hasBitten;
    private int preferredSide = 1;
    private float walkPhase;
    private Vector3 bodyScale;
    private Vector3 fullScale;
    private MaterialPropertyBlock flashBlock;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        Health = maxHealth;
        bodyScale = body.localScale;
        fullScale = transform.localScale;
        flashBlock = new MaterialPropertyBlock();
        flashBlock.SetColor(BaseColorId, Color.white);
        preferredSide = UnityEngine.Random.value < 0.5f ? 1 : -1;
    }

    public void Initialize(PlayerHealth target)
    {
        player = target;
        StartCoroutine(Scale(0.1f, 1f, 0.5f));
    }

    void FixedUpdate()
    {
        if (player == null || Health <= 0)
        {
            return;
        }

        Vector3 toPlayer = Flat(player.transform.position - rb.position);
        Vector3 velocity = Time.time < knockbackEndTime ? knockback : Act(toPlayer);
        if (fearsFire && state != State.Leave)
        {
            velocity = StayOutOfFire(velocity);
        }
        rb.linearVelocity = new Vector3(velocity.x, rb.linearVelocity.y, velocity.z);
    }

    private Vector3 Act(Vector3 toPlayer)
    {
        switch (state)
        {
            case State.Chase:
                Turn(toPlayer);
                if (toPlayer.magnitude <= lungeRange && !IsPlayerSafe())
                {
                    SetState(State.Windup, windupTime);
                    Growled?.Invoke(this);
                    return Vector3.zero;
                }
                return Steer(toPlayer.normalized) * moveSpeed;

            case State.Windup:
                Turn(toPlayer);
                if (Time.time >= stateEndTime)
                {
                    lungeDirection = toPlayer.normalized;
                    hasBitten = false;
                    SetState(State.Lunge, lungeTime);
                }
                return Vector3.zero;

            case State.Lunge:
                if (!hasBitten && toPlayer.magnitude <= biteRange)
                {
                    hasBitten = true;
                    player.TakeDamage(damage);
                    SetState(State.Recover, recoverTime);
                    return Vector3.zero;
                }
                if (Time.time >= stateEndTime)
                {
                    SetState(State.Recover, recoverTime);
                }
                return lungeDirection * lungeSpeed;

            case State.Recover:
                if (Time.time >= stateEndTime)
                {
                    SetState(State.Chase, 0f);
                }
                return Vector3.zero;

            default:
                Turn(-toPlayer);
                return Steer(-toPlayer.normalized) * moveSpeed;
        }
    }

    public void TakeHit(int amount, Vector3 from)
    {
        if (Health <= 0 || state == State.Leave)
        {
            return;
        }

        Health -= amount;
        knockback = Flat(rb.position - from).normalized * knockbackSpeed;
        knockbackEndTime = Time.time + knockbackTime;
        if (staggers && state != State.Recover)
        {
            SetState(State.Recover, recoverTime * 0.5f);
        }

        if (Health > 0)
        {
            Hurt?.Invoke(this);
            StartCoroutine(Flash());
        }
        else
        {
            Killed?.Invoke(this);
            Disappear(0.25f);
        }
    }

    // at dawn
    public void Leave()
    {
        if (Health <= 0 || state == State.Leave)
        {
            return;
        }
        state = State.Leave;
        StartCoroutine(LeaveRoutine());
    }

    private IEnumerator LeaveRoutine()
    {
        yield return new WaitForSeconds(UnityEngine.Random.Range(0.8f, 1.6f));
        Disappear(0.5f);
    }

    private void Disappear(float seconds)
    {
        foreach (Collider part in GetComponentsInChildren<Collider>())
        {
            part.enabled = false;
        }
        rb.isKinematic = true;
        enabled = false;
        StopAllCoroutines();
        StartCoroutine(Scale(1f, 0f, seconds));
        Destroy(gameObject, seconds);
    }

    private void SetState(State next, float seconds)
    {
        state = next;
        stateEndTime = Time.time + seconds;
    }

    private bool IsPlayerSafe()
    {
        return fearsFire && Campfire.TryGetCovering(player.transform.position, 0f, out _);
    }

    // slides along the edge of the light instead of going in
    private Vector3 StayOutOfFire(Vector3 velocity)
    {
        if (!Campfire.TryGetCovering(rb.position, fireMargin, out Campfire fire))
        {
            return velocity;
        }

        Vector3 fromFire = Flat(rb.position - fire.transform.position);
        Vector3 outward = fromFire.sqrMagnitude > 0.01f ? fromFire.normalized : -transform.forward;
        float inward = Mathf.Min(0f, Vector3.Dot(velocity, outward));
        Vector3 slide = velocity - outward * inward;

        bool blocked = inward < -1f && slide.magnitude < 0.5f;
        if (blocked && state == State.Chase && !IsPlayerSafe())
        {
            slide = Vector3.Cross(Vector3.up, outward) * (preferredSide * moveSpeed);
        }

        float depth = fire.SafeRadius + fireMargin - fromFire.magnitude;
        return slide + outward * Mathf.Min(depth * 3f, moveSpeed);
    }

    // first free direction, starting with the wanted one
    private Vector3 Steer(Vector3 wanted)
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

    private bool IsFree(Vector3 direction)
    {
        Vector3 origin = rb.position + Vector3.up * (bodyRadius + 0.2f);
        int count = Physics.SphereCastNonAlloc(origin, bodyRadius * 0.9f, direction, Hits, lookAhead, ~0,
            QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            Collider hit = Hits[i].collider;
            bool isObstacle = hit.attachedRigidbody == null && Mathf.Abs(Hits[i].normal.y) < 0.7f;
            if (isObstacle)
            {
                return false;
            }
        }
        return true;
    }

    private void Turn(Vector3 direction)
    {
        if (direction.sqrMagnitude > 0.001f)
        {
            Quaternion target = Quaternion.LookRotation(direction);
            rb.MoveRotation(Quaternion.Slerp(rb.rotation, target, turnSpeed * Time.fixedDeltaTime));
        }
    }

    void Update()
    {
        float speed = Flat(rb.linearVelocity).magnitude;
        walkPhase += speed * 3f * Time.deltaTime;
        float swing = Mathf.Clamp01(speed) * 35f;
        for (int i = 0; i < legs.Length; i++)
        {
            float side = i % 2 == 0 ? 1f : -1f;
            legs[i].localRotation = Quaternion.Euler(Mathf.Sin(walkPhase) * swing * side, 0f, 0f);
        }

        float crouch = state == State.Windup ? 0.7f : 1f;
        Vector3 targetScale = new Vector3(bodyScale.x, bodyScale.y * crouch, bodyScale.z);
        body.localScale = Vector3.Lerp(body.localScale, targetScale, 14f * Time.deltaTime);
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

    private static Vector3 Flat(Vector3 vector)
    {
        vector.y = 0f;
        return vector;
    }
}
