using System;
using UnityEngine;

// player movement (Input System + Rigidbody)
[RequireComponent(typeof(Rigidbody))]
public class PlayerMovement : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private float sprintMultiplier = 1.6f;
    [SerializeField] private float turnSpeed = 12f;

    [Header("Stamina (for sprint)")]
    [SerializeField] private float maxStamina = 100f;
    [SerializeField] private float staminaDrainPerSecond = 25f; // ~4 sec of sprint
    [SerializeField] private float staminaRegenPerSecond = 20f;
    [SerializeField] private float regenDelay = 1f; // wait a bit after sprinting
    [Range(0f, 1f)]
    [SerializeField] private float exhaustedRecover = 0.3f; // if you hit 0, need 30% back to sprint again

    public float Stamina { get; private set; }
    public float MaxStamina => maxStamina;
    public bool IsExhausted { get; private set; }
    public bool IsSprinting => isSprinting;

    // (current, max)
    public event Action<float, float> StaminaChanged;
    public event Action<bool> TakingStep;   // fired each footstep, bool = sprinting
    public event Action Exhausted;          // fired once when stamina hits 0

    private Rigidbody rb;
    private Transform cameraTransform;
    private PlayerControls controls;
    private Vector3 moveDirection;
    private bool isSprinting;
    private float regenStartTime;
    private float nextStepTime;
    private bool wasExhausted;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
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

        // camera direction, flat on the ground
        Vector3 forward = cameraTransform != null ? cameraTransform.forward : Vector3.forward;
        Vector3 right = cameraTransform != null ? cameraTransform.right : Vector3.right;
        forward.y = 0f;
        right.y = 0f;
        forward.Normalize();
        right.Normalize();

        // not faster on diagonals
        moveDirection = Vector3.ClampMagnitude(forward * input.y + right * input.x, 1f);

        // only sprint if we actually move and have stamina
        bool wantsSprint = controls.Player.Sprint.IsPressed() && moveDirection.sqrMagnitude > 0.01f;
        isSprinting = wantsSprint && !IsExhausted && Stamina > 0f;
        UpdateStamina();
        HandleFootsteps();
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

    private void UpdateStamina()
    {
        float before = Stamina;

        if (isSprinting)
        {
            Stamina = Mathf.Max(0f, Stamina - staminaDrainPerSecond * Time.deltaTime);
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

    void FixedUpdate()
    {
        // stop leftover speed after hits, or it slides
        rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);

        float speed = isSprinting ? moveSpeed * sprintMultiplier : moveSpeed;
        rb.MovePosition(rb.position + moveDirection * (speed * Time.fixedDeltaTime));

        // turn towards the move direction
        if (moveDirection.sqrMagnitude > 0.0001f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(moveDirection, Vector3.up);
            rb.MoveRotation(Quaternion.Slerp(rb.rotation, targetRotation, turnSpeed * Time.fixedDeltaTime));
        }
    }
}
