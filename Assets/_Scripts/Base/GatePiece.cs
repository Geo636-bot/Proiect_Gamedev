using UnityEngine;

// a gate that opens near the player
public class GatePiece : Structure
{
    private static readonly Collider[] Hits = new Collider[8];

    [SerializeField] private Transform leftWing;
    [SerializeField] private Transform rightWing;
    [SerializeField] private Collider door;
    [SerializeField] private float openDistance = 1.7f;
    [SerializeField] private float openAngle = 95f;
    [SerializeField] private float openTime = 0.12f;
    [SerializeField] private float closeDelay = 0.25f;

    public override bool IsOpen => !door.enabled;

    private Transform player;
    private float open; // 1 is fully open
    private float closeTime;

    void Start()
    {
        player = FindAnyObjectByType<PlayerMovement>().transform;
    }

    protected override void ShowModel()
    {
        transform.rotation = FindRotation(Sides, transform.position);
    }

    // follows the walls next to it
    public static Quaternion FindRotation(int sides, Vector3 position)
    {
        bool isAlongZ = sides == 0
            ? Mathf.Abs(position.x) > Mathf.Abs(position.z)
            : (sides & 5) != 0 && (sides & 10) == 0;
        return Quaternion.Euler(0f, isAlongZ ? 90f : 0f, 0f);
    }

    void Update()
    {
        Vector3 offset = player.position - transform.position;
        offset.y = 0f;
        if (offset.magnitude < openDistance || (open > 0f && IsSomebodyInside()))
        {
            closeTime = Time.time + closeDelay;
        }

        float wanted = Time.time < closeTime ? 1f : 0f;
        if (!Mathf.Approximately(open, wanted))
        {
            open = Mathf.MoveTowards(open, wanted, Time.deltaTime / openTime);
            leftWing.localRotation = Quaternion.Euler(0f, -openAngle * open, 0f);
            rightWing.localRotation = Quaternion.Euler(0f, openAngle * open, 0f);
            door.enabled = open < 0.5f;
        }
    }

    private bool IsSomebodyInside()
    {
        int count = Physics.OverlapSphereNonAlloc(transform.position + Vector3.up * 0.7f, 0.6f, Hits, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            if (Hits[i].attachedRigidbody != null)
            {
                return true;
            }
        }
        return false;
    }
}
