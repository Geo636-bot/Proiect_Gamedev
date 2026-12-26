using UnityEngine;

// camera that follows the player
public class CameraFollow : MonoBehaviour
{
    [Header("Target")]
    [SerializeField] private Transform target;
    [SerializeField] private float lookHeight = 1f;

    [Header("Zoom: offset from player (near, mid, far)")]
    [SerializeField] private Vector3[] zoomOffsets =
    {
        new Vector3(0f, 10f, -7.5f),
        new Vector3(0f, 12f, -9f),
        new Vector3(0f, 18f, -13f)
    };
    [SerializeField] private Vector3 buildOffset = new Vector3(0f, 21f, -8f); // higher and steeper view
    [SerializeField] private int startZoomLevel = 1;
    [SerializeField] private float zoomCooldown = 0.2f;

    [Header("Rotation (Q / E)")]
    [Tooltip("Degrees per second while the key is held; a negative value swaps Q and E")]
    [SerializeField] private float rotationSpeed = 140f;
    [SerializeField] private float rotationSharpness = 10f;

    [Header("Smoothing")]
    [SerializeField] private float followSharpness = 8f;
    [SerializeField] private float showMoveTime = 0.9f; // seconds for each way

    public bool IsBuilding { get; set; } // looks from above, no zoom
    public bool IsAway => showWeight > 0f; // shows another place
    // 0 = player zoom, 1 = furthest
    public float ExtraZoom { get; set; }

    private PlayerControls controls;
    private int zoomLevel;
    private Vector3 currentOffset;
    private float nextZoomTime;
    private Vector3 followPosition; // smoothed player position
    private float targetYaw;
    private float currentYaw;
    private float shakeStrength;
    private float shakeDuration;
    private float shakeEndTime;
    private float zoomPunch;
    private Vector3 shownPlace;
    private float showEndTime;
    private float showWeight; // 0 = player, 1 = other place

    void Awake()
    {
        controls = new PlayerControls();
        zoomLevel = Mathf.Clamp(startZoomLevel, 0, zoomOffsets.Length - 1);
        currentOffset = zoomOffsets[zoomLevel];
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

    void Start()
    {
        // right position from the first frame
        if (target != null)
        {
            followPosition = target.position;
            ApplyTransform();
        }
    }

    void Update()
    {
        HandleRotation();
        HandleZoom();
    }

    // E turns right, Q turns left
    private void HandleRotation()
    {
        if (controls.Player.RotateRight.IsPressed())
        {
            targetYaw += rotationSpeed * Time.deltaTime;
        }
        if (controls.Player.RotateLeft.IsPressed())
        {
            targetYaw -= rotationSpeed * Time.deltaTime;
        }
    }

    private void HandleZoom()
    {
        float scroll = controls.Player.Zoom.ReadValue<float>();

        // one zoom step per scroll
        if (IsBuilding || scroll == 0f || Time.unscaledTime < nextZoomTime)
        {
            return;
        }
        nextZoomTime = Time.unscaledTime + zoomCooldown;
        zoomLevel = scroll > 0f
            ? Mathf.Max(zoomLevel - 1, 0)
            : Mathf.Min(zoomLevel + 1, zoomOffsets.Length - 1);
    }

    // after the player has moved
    void LateUpdate()
    {
        if (target == null)
        {
            return;
        }

        float k = 1f - Mathf.Exp(-followSharpness * Time.deltaTime);
        showWeight = Mathf.MoveTowards(showWeight, Time.time < showEndTime ? 1f : 0f, Time.deltaTime / showMoveTime);
        Vector3 wantedOffset = IsBuilding ? buildOffset
            : Vector3.Lerp(zoomOffsets[zoomLevel], zoomOffsets[zoomOffsets.Length - 1], ExtraZoom);
        currentOffset = Vector3.Lerp(currentOffset, wantedOffset, k);
        followPosition = Vector3.Lerp(followPosition, target.position, k);
        currentYaw = Mathf.Lerp(currentYaw, targetYaw, 1f - Mathf.Exp(-rotationSharpness * Time.deltaTime));
        ApplyTransform();
    }

    // shows another place for a while
    public void ShowPlace(Vector3 place, float seconds)
    {
        shownPlace = place;
        showEndTime = Time.time + seconds;
    }

    public void StopShowing()
    {
        showEndTime = 0f;
    }

    // real time, works in slow motion
    public void Shake(float strength, float seconds, float punch = 0f)
    {
        if (VideoSettings.CameraShake.IsOn && (strength >= shakeStrength || Time.unscaledTime >= shakeEndTime))
        {
            shakeStrength = strength;
            shakeDuration = seconds;
            shakeEndTime = Time.unscaledTime + seconds;
            zoomPunch = punch;
        }
    }

    // turns the offset around the player
    private void ApplyTransform()
    {
        float show = Mathf.SmoothStep(0f, 1f, showWeight);
        Vector3 offset = Vector3.Lerp(currentOffset, zoomOffsets[zoomOffsets.Length - 1], show);
        offset = Quaternion.Euler(0f, currentYaw, 0f) * offset;
        Vector3 place = Vector3.Lerp(followPosition, shownPlace, show);

        float left = shakeDuration > 0f ? Mathf.Clamp01((shakeEndTime - Time.unscaledTime) / shakeDuration) : 0f;
        float time = Time.unscaledTime * 28f;
        Vector3 shake = new Vector3(Mathf.PerlinNoise(time, 0f) - 0.5f, Mathf.PerlinNoise(0f, time) - 0.5f, 0f);
        Vector3 zoomedOffset = offset * (1f - zoomPunch * left);

        // no turning when moving sideways
        transform.rotation = Quaternion.LookRotation(Vector3.up * lookHeight - offset);
        transform.position = place + zoomedOffset + transform.rotation * shake * (2f * shakeStrength * left * left);
    }
}
