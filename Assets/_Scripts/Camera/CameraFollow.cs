using UnityEngine;

// top-down camera that follows the player, with zoom and rotation around the player (Q / E)
public class CameraFollow : MonoBehaviour
{
    [Header("Target")]
    [SerializeField] private Transform target;
    [SerializeField] private float lookHeight = 1f;

    [Header("Zoom: offset from player (near, mid, far)")]
    [SerializeField] private Vector3[] zoomOffsets =
    {
        new Vector3(0f, 8f, -6f),
        new Vector3(0f, 12f, -9f),
        new Vector3(0f, 18f, -13f)
    };
    [SerializeField] private int startZoomLevel = 1;
    [SerializeField] private float zoomCooldown = 0.2f;

    [Header("Rotation (Q / E)")]
    [Tooltip("Degrees for one press; a negative value swaps Q and E")]
    [SerializeField] private float rotationStep = 45f;
    [SerializeField] private float rotationSharpness = 10f;

    [Header("Smoothing")]
    [SerializeField] private float followSharpness = 8f;

    private PlayerControls controls;
    private int zoomLevel;
    private Vector3 currentOffset;
    private float nextZoomTime;
    private Vector3 followPosition; // the player position, smoothed
    private float targetYaw;
    private float currentYaw;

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

    // E looks more to the right, Q more to the left
    private void HandleRotation()
    {
        if (controls.Player.RotateRight.WasPressedThisFrame())
        {
            targetYaw += rotationStep;
        }
        if (controls.Player.RotateLeft.WasPressedThisFrame())
        {
            targetYaw -= rotationStep;
        }
    }

    private void HandleZoom()
    {
        float scroll = controls.Player.Zoom.ReadValue<float>();

        // one zoom step per scroll
        if (scroll == 0f || Time.unscaledTime < nextZoomTime)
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
        currentOffset = Vector3.Lerp(currentOffset, zoomOffsets[zoomLevel], k);
        followPosition = Vector3.Lerp(followPosition, target.position, k);
        currentYaw = Mathf.Lerp(currentYaw, targetYaw, 1f - Mathf.Exp(-rotationSharpness * Time.deltaTime));
        ApplyTransform();
    }

    // the offset is turned around the player, so the camera moves on a circle and keeps the player in the middle
    private void ApplyTransform()
    {
        Vector3 offset = Quaternion.Euler(0f, currentYaw, 0f) * currentOffset;
        transform.position = followPosition + offset;

        // depends only on the offset, so it does not turn when moving sideways
        transform.rotation = Quaternion.LookRotation(Vector3.up * lookHeight - offset);
    }
}
