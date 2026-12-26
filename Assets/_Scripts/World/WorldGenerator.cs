using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// fills the map with things
public class WorldGenerator : MonoBehaviour
{
    private const string AreasPath = "Areas"; // inside a Resources folder

    [Header("Free space")]
    [SerializeField] private float minDistance = 2.5f;
    [SerializeField] private float minGap = 1.5f; // so big monsters fit through
    [SerializeField] private float safeRadius = 6.5f; // free space around the fire
    [SerializeField] private float edgeDistance = 2f; // to the map border
    [SerializeField] private LayerMask blockingLayers = ~0;
    [SerializeField] private int maxAttempts = 400;

    [Header("Groups, with open ground between them")]
    [SerializeField] private float groupSize = 16f;
    [SerializeField, Range(0f, 1f)] private float openShare = 0.5f;
    [SerializeField, Range(0f, 1f)] private float aloneChance = 0.08f;

    [Header("Growing back every morning")]
    [SerializeField, Range(0f, 1f)] private float growChance = 0.2f;
    [SerializeField] private float playerDistance = 12f; // grows only out of sight
    [SerializeField] private float growTime = 0.6f;

    [Header("Random")]
    [Tooltip("0 = new map every run")]
    [SerializeField] private int seed = 0;

    private class Place
    {
        public GameObject Prefab;
        public GameObject Thing; // null when used up
        public Vector3 Position;
        public float Turn;
        public float Reach;
    }

    public RunSave.Thing[] Saved { get; set; } // null means a new map

    private readonly List<Place> places = new List<Place>();

    void Start()
    {
        if (seed != 0)
        {
            Random.InitState(seed);
        }
        AreaData[] areas = Resources.LoadAll<AreaData>(AreasPath);
        if (Saved != null)
        {
            Rebuild(areas);
            return;
        }
        foreach (AreaData area in areas)
        {
            if (area.Landmark != null)
            {
                Add(area.Landmark, area.LandmarkPosition, ReachOf(area.Landmark));
            }
        }
        foreach (AreaData area in areas)
        {
            foreach (AreaData.Entry entry in area.Entries)
            {
                Fill(area, entry);
            }
        }
    }

    private void Fill(AreaData area, AreaData.Entry entry)
    {
        float reach = ReachOf(entry.prefab);
        float groups = Random.Range(0f, 1000f); // each kind has its own groups
        for (int i = 0; i < entry.count; i++)
        {
            if (!TryFindPosition(area, entry, reach, groups, out Vector3 position))
            {
                break; // no more room
            }
            Add(entry.prefab, position, reach);
        }
    }

    private void Add(GameObject prefab, Vector3 position, float reach)
    {
        Place place = new Place { Prefab = prefab, Position = position, Reach = reach, Turn = Random.Range(0f, 360f) };
        place.Thing = Create(place);
        places.Add(place);
    }

    // builds the saved map again
    private void Rebuild(AreaData[] areas)
    {
        Dictionary<string, GameObject> prefabs = new Dictionary<string, GameObject>();
        foreach (AreaData area in areas)
        {
            if (area.Landmark != null)
            {
                prefabs[area.Landmark.name] = area.Landmark;
            }
            foreach (AreaData.Entry entry in area.Entries)
            {
                prefabs[entry.prefab.name] = entry.prefab;
            }
        }
        foreach (RunSave.Thing thing in Saved)
        {
            if (!prefabs.TryGetValue(thing.prefab, out GameObject prefab))
            {
                continue; // from an older version
            }
            Place place = new Place
            {
                Prefab = prefab, Position = new Vector3(thing.x, 0f, thing.z), Turn = thing.turn, Reach = ReachOf(prefab)
            };
            places.Add(place);
            if (thing.isGone)
            {
                continue;
            }
            place.Thing = Create(place);
            if (place.Thing.TryGetComponent(out ResourceNode node))
            {
                node.Restore(thing.amount);
            }
            if (place.Thing.TryGetComponent(out Den den))
            {
                den.Restore(thing.guards, thing.wasSeen);
            }
        }
    }

    // for a saved game
    public RunSave.Thing[] Export()
    {
        return places.ConvertAll(place =>
        {
            RunSave.Thing thing = new RunSave.Thing
            {
                prefab = place.Prefab.name, x = place.Position.x, z = place.Position.z, turn = place.Turn, isGone = place.Thing == null
            };
            if (!thing.isGone && place.Thing.TryGetComponent(out ResourceNode node))
            {
                thing.amount = node.Amount;
                thing.isGone = node.IsEmpty && !node.GrowsBack; // a tree that is falling
            }
            if (!thing.isGone && place.Thing.TryGetComponent(out Den den))
            {
                thing.guards = den.Guards;
                thing.wasSeen = den.WasSeen;
            }
            return thing;
        }).ToArray();
    }

    private bool TryFindPosition(AreaData area, AreaData.Entry entry, float reach, float groups, out Vector3 position)
    {
        float nearest = Mathf.Max(area.Nearest, entry.nearest);
        for (int attempt = 0; attempt < maxAttempts; attempt++)
        {
            float direction = area.Direction + Random.Range(-0.5f, 0.5f) * area.Angle;
            float distance = Mathf.Sqrt(Random.Range(nearest * nearest, area.Furthest * area.Furthest)); // spread evenly over the area
            Vector3 point = Quaternion.Euler(0f, direction, 0f) * Vector3.forward * distance;

            // in the middle of a cell
            position = BaseGrid.CenterOf(BaseGrid.CellAt(point));
            float group = Mathf.PerlinNoise(groups + position.x / groupSize, groups + position.z / groupSize);
            if ((group > openShare || Random.value < aloneChance) && IsFree(position, reach))
            {
                return true;
            }
        }
        position = Vector3.zero;
        return false;
    }

    private bool IsFree(Vector3 candidate, float reach)
    {
        if (candidate.magnitude < safeRadius || Darkness.Current.DepthOutside(candidate) > -edgeDistance)
        {
            return false;
        }
        foreach (Place place in places)
        {
            float distance = Mathf.Max(minDistance, place.Reach + reach + minGap);
            if ((place.Position - candidate).sqrMagnitude < distance * distance)
            {
                return false;
            }
        }
        return IsEmpty(candidate);
    }

    // not inside walls or people
    private bool IsEmpty(Vector3 candidate)
    {
        return BaseGrid.Current.Get(BaseGrid.CellAt(candidate)) == null
            && !Physics.CheckSphere(candidate + Vector3.up * 1.2f, 0.9f, blockingLayers, QueryTriggerInteraction.Ignore);
    }

    private GameObject Create(Place place)
    {
        return Instantiate(place.Prefab, place.Position, Quaternion.Euler(0f, place.Turn, 0f), transform);
    }

    // radius of a thing
    private static float ReachOf(GameObject prefab)
    {
        float reach = 0f;
        foreach (Collider part in prefab.GetComponentsInChildren<Collider>())
        {
            Vector3 center = part is SphereCollider ball ? ball.center : part is CapsuleCollider body ? body.center : Vector3.zero;
            float size = part is SphereCollider sphere ? sphere.radius
                : part is CapsuleCollider capsule ? (capsule.direction == 1 ? capsule.radius : capsule.height * 0.5f) : 0.5f;
            center.y = 0f;
            reach = Mathf.Max(reach, (center.magnitude + size) * part.transform.lossyScale.x);
        }
        return reach;
    }

    // some used up things grow back
    public void GrowBack()
    {
        Vector3 player = FindAnyObjectByType<PlayerMovement>().transform.position;
        foreach (Place place in places)
        {
            if (place.Thing != null || Random.value > growChance || Vector3.Distance(place.Position, player) < playerDistance)
            {
                continue;
            }
            if (IsEmpty(place.Position) && HasGap(place) && !IsAtBase(place.Position))
            {
                place.Thing = Create(place);
                StartCoroutine(Grow(place.Thing.transform));
            }
        }
    }

    // inside the walls or near them
    private static bool IsAtBase(Vector3 position)
    {
        return Structure.All.Exists(piece => piece.transform.position.magnitude > position.magnitude - 2f
            && Vector3.Angle(piece.transform.position, position) < 14f);
    }

    private bool HasGap(Place place)
    {
        foreach (Collider other in Physics.OverlapSphere(place.Position + Vector3.up * 0.7f, place.Reach + minGap, blockingLayers,
            QueryTriggerInteraction.Ignore))
        {
            // ignores ground, monsters and player
            if (!(other is MeshCollider) && other.attachedRigidbody == null)
            {
                return false;
            }
        }
        return true;
    }

    // comes out of the ground
    private IEnumerator Grow(Transform root)
    {
        Vector3 fullScale = root.localScale;
        for (float time = 0f; time < growTime && root != null; time += Time.deltaTime)
        {
            float t = time / growTime;
            root.localScale = fullScale * (Mathf.Sin(t * Mathf.PI * 0.75f) / Mathf.Sin(Mathf.PI * 0.75f)); // too big just before the end
            yield return null;
        }
        if (root != null)
        {
            root.localScale = fullScale;
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(Vector3.zero, safeRadius);
    }
}
