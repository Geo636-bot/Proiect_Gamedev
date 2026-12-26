using System;
using UnityEngine;

// moves the player
[RequireComponent(typeof(Rigidbody))]
public class PlayerMovement : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private float sprintMultiplier = 1.6f;
    [SerializeField] private float turnSpeed = 12f;
    [SerializeField] private float faceTime = 0.25f; // seconds facing the target
    [SerializeField] private float pushFriction = 38f;

    [Header("Stamina (for sprint)")]
    [SerializeField] private float maxStamina = 100f;
    [SerializeField] private float staminaDrainPerSecond = 25f;
    [SerializeField] private float staminaRegenPerSecond = 20f;
    [SerializeField] private float regenDelay = 1f; // seconds before stamina returns
    [Range(0f, 1f)]
    [SerializeField] private float exhaustedRecover = 0.3f; // share needed to sprint again

    public float Stamina { get; private set; }
    public float MaxStamina => maxStamina;
    public bool IsExhausted { get; private set; }
    public bool IsSprinting => isSprinting;
    public float MoveAmount => enabled ? moveDirection.magnitude : 0f; // 0 standing, 1 full speed
    public Vector3 MoveDirection => moveDirection;

    // current and max
    public event Action<float, float> StaminaChanged;
    public event Action<bool> TakingStep;   // every footstep, true when sprinting
    public event Action Exhausted;          // stamina just reached 0

    private Rigidbody rb;
    private Transform cameraTransform;
    private PlayerControls controls;
    private Vector3 moveDirection;
    private Vector3 faceDirection;
    private Vector3 push;
    private Vector3 dashVelocity;
    private float dashEndTime;
    private CapsuleCollider capsule;
    private static readonly RaycastHit[] Hits = new RaycastHit[8];
    private float faceEndTime;
    private bool isSprinting;
    private float slowFactor = 1f;
    private float slowEndTime;
    private float regenStartTime;
    private float nextStepTime;
    private bool wasExhausted;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        capsule = GetComponent<CapsuleCollider>();
        controls = new PlayerControls();
        Stamina = maxStamina;
        if (Camera.main != null)
        {
            cameraTransform = Camera.main.transform;
        }
    }

    void OnEnable()
    {
        controls.Player.Enable();
    }

    void OnDisable()
    {
        controls.Player.Disable();
    }

    void OnDestroy()
    {
        controls.Dispose();
    }

    void Update()
    {
        Vector2 input = controls.Player.Move.ReadValue<Vector2>();

        // camera direction on the ground
        Vector3 forward = cameraTransform != null ? cameraTransform.forward : Vector3.forward;
        Vector3 right = cameraTransform != null ? cameraTransform.right : Vector3.right;
        forward.y = 0f;
        right.y = 0f;
        forward.Normalize();
        right.Normalize();

        // not faster on diagonals
        moveDirection = Vector3.ClampMagnitude(forward * input.y + right * input.x, 1f);

        // sprint needs movement and stamina
        bool wantsSprint = controls.Player.Sprint.IsPressed() && moveDirection.sqrMagnitude > 0.01f && Time.time >= slowEndTime;
        isSprinting = wantsSprint && !IsExhausted && Stamina > 0f;
        UpdateStamina();
        HandleFootsteps();
    }

    public void Face(Vector3 direction, float seconds = 0f)
    {
        direction.y = 0f;
        faceDirection = direction;
        faceEndTime = Time.time + Mathf.Max(faceTime, seconds);
    }

    // looks where he walks again
    public void StopFacing()
    {
        faceEndTime = 0f;
    }

    // walks slower for a while
    public void Slow(float factor, float seconds)
    {
        slowFactor = factor;
        slowEndTime = Time.time + seconds;
    }

    // false when too tired
    public bool UseStamina(float amount)
    {
        if (IsExhausted)
        {
            return false;
        }
        LoseStamina(amount);
        StaminaChanged?.Invoke(Stamina, maxStamina);
        return true;
    }

    // thrown away by something heavy
    public void Push(Vector3 velocity)
    {
        push = velocity;
    }

    // goes through monsters, not walls
    public void Dash(Vector3 velocity, float seconds)
    {
        dashVelocity = velocity;
        dashEndTime = Time.time + seconds;
    }

    private void HandleFootsteps()
    {
        bool moving = moveDirection.sqrMagnitude > 0.001f && Time.timeScale > 0f;
        if (!moving)
        {
            nextStepTime = 0f;
            return;
        }

        float interval = isSprinting ? 0.3f : 0.45f;
        if (Time.time >= nextStepTime)
        {
            nextStepTime = Time.time + interval;
            TakingStep?.Invoke(isSprinting);
        }
    }

    private Vector3 StopAtWalls(Vector3 step)
    {
        float free = step.magnitude;
        int count = Physics.SphereCastNonAlloc(rb.position, capsule.radius * 0.8f, step.normalized, Hits, free + 0.2f, ~0,
            QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            if (Hits[i].collider.attachedRigidbody == null)
            {
                free = Mathf.Min(free, Mathf.Max(0f, Hits[i].distance - 0.15f));
            }
        }
        return step.normalized * free;
    }

    private void UpdateStamina()
    {
        float before = Stamina;

        if (isSprinting)
        {
            LoseStamina(staminaDrainPerSecond * Time.deltaTime);
        }
        else if (Time.time >= regenStartTime)
        {
            Stamina = Mathf.Min(maxStamina, Stamina + staminaRegenPerSecond * Time.deltaTime);
        }

        if (IsExhausted && Stamina >= maxStamina * exhaustedRecover)
        {
            IsExhausted = false;
            wasExhausted = false;
        }

        if (Stamina != before)
        {
            StaminaChanged?.Invoke(Stamina, maxStamina);
        }
    }

    private void LoseStamina(float amount)
    {
        Stamina = Mathf.Max(0f, Stamina - amount);
        regenStartTime = Time.time + regenDelay;
        if (Stamina <= 0f)
        {
            IsExhausted = true;
            isSprinting = false;
            if (!wasExhausted)
            {
                Exhausted?.Invoke();
                wasExhausted = true;
            }
        }
    }

    void FixedUpdate()
    {
        // stop sliding after hits
        rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);

        float speed = isSprinting ? moveSpeed * sprintMultiplier : moveSpeed;
        speed *= Time.time < slowEndTime ? slowFactor : 1f;
        Vector3 step = (moveDirection * speed + push) * Time.fixedDeltaTime;
        push = Vector3.MoveTowards(push, Vector3.zero, pushFriction * Time.fixedDeltaTime);
        if (Time.time < dashEndTime)
        {
            step = StopAtWalls(dashVelocity * Time.fixedDeltaTime);
        }
        if (Darkness.Current != null)
        {
            step = Darkness.Current.Hold(rb.position, step, Time.fixedDeltaTime);
        }
        rb.MovePosition(rb.position + step);

        bool isFacing = Time.time < faceEndTime;
        Vector3 lookDirection = isFacing ? faceDirection : moveDirection;
        if (lookDirection.sqrMagnitude > 0.0001f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(lookDirection, Vector3.up);
            float speedFactor = isFacing ? 2f : 1f;
            rb.MoveRotation(Quaternion.Slerp(rb.rotation, targetRotation, turnSpeed * speedFactor * Time.fixedDeltaTime));
        }
    }
}
