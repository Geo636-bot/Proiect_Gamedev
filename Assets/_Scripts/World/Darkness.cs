using UnityEngine;

// fog that closes in at night
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class Darkness : MonoBehaviour
{
    private const string ResourcePath = "World/Darkness";
    private const int Steps = 360; // one per degree, 0 is north
    private static readonly int EdgeId = Shader.PropertyToID("_Edge");
    private static readonly int RadiusId = Shader.PropertyToID("_Radius");
    private static readonly int HoleId = Shader.PropertyToID("_Hole");
    private static readonly int ColorId = Shader.PropertyToID("_Color");
    private static readonly int RimColorId = Shader.PropertyToID("_RimColor");
    private static readonly int SoftnessId = Shader.PropertyToID("_Softness");

    [Header("Size")]
    [SerializeField] private float mapRadius = 180f;
    [SerializeField] private float nightRadius = 22f; // free space around a strong fire
    [SerializeField, Range(0f, 1f)] private float growthShare = 0.6f; // part that grows with the fire
    [SerializeField] private float unevenness = 1.8f;
    [SerializeField] private float closeSpeed = 6f;
    [SerializeField] private float openSpeed = 60f; // at dawn

    [Header("Stops the player at the end of the map")]
    [SerializeField] private float walkDistance = 4.5f; // how deep into the fog
    [SerializeField] private float pushSpeed = 3f;

    [Header("When the great fire gets low at night")]
    [SerializeField, Range(0f, 1f)] private float lowFire = 0.5f; // below this the dark comes closer
    [SerializeField, Range(0f, 1f)] private float lowReach = 0.65f; // free share when fire is lowest

    [Header("In the dark")]
    [SerializeField] private float damagePerSecond = 5f;
    [SerializeField] private float damageGrowth = 1f; // extra damage for each second inside
    [SerializeField, Range(0f, 1f)] private float torchFactor = 0.35f; // less with a torch
    [SerializeField] private float damageDepth = 0.5f;
    [SerializeField] private float sight = 3f; // around the player

    [Header("Fog")]
    [SerializeField, Min(2)] private int layers = 7;
    [SerializeField] private float height = 2.6f;
    [SerializeField] private float size = 260f;
    [SerializeField] private Color dayColor = new Color(0.78f, 0.84f, 0.86f);
    [SerializeField] private Color dayRimColor = new Color(0.8f, 0.86f, 0.86f);
    [SerializeField] private float daySoftness = 6.5f;
    [SerializeField] private Color nightColor = new Color(0.02f, 0.025f, 0.04f);
    [SerializeField] private Color nightRimColor = new Color(0.09f, 0.1f, 0.14f);
    [SerializeField] private float nightSoftness = 2.4f;

    public static Darkness Current { get; private set; }

    public float MapRadius => mapRadius;
    public float Radius { get; private set; } // where the dark starts now
    public float FireStrength { get; set; } = 1f; // 0 means the fire is out
    public float FireGrowth { get; set; } = 1f;
    public bool HurtsPlayer { get; private set; }

    // free space with a strong fire
    private float OpenAtNight => nightRadius * Mathf.Lerp(1f, FireGrowth, growthShare);

    private readonly float[] waves = new float[Steps]; // makes the edge uneven
    private float holeRadius;
    private float darkSeconds;
    private float blackness; // 0 is day, 1 is night
    private Texture2D edgeTexture;
    private MaterialPropertyBlock block;
    private MeshRenderer fog;
    private PlayerHealth player;
    private PlayerGear gear;
    private DayNightCycle cycle;

    public static Darkness CreateFromResources()
    {
        return Instantiate(Resources.Load<Darkness>(ResourcePath));
    }

    void Awake()
    {
        Current = this;
        Radius = mapRadius;
        for (int i = 0; i < Steps; i++)
        {
            float angle = i * Mathf.Deg2Rad;
            float noise = Mathf.PerlinNoise(5f + Mathf.Cos(angle) * 1.7f, 5f + Mathf.Sin(angle) * 1.7f);
            waves[i] = (noise - 0.5f) * 2f * unevenness;
        }

        edgeTexture = new Texture2D(Steps, 1, TextureFormat.RFloat, false, true) { wrapMode = TextureWrapMode.Repeat };
        edgeTexture.SetPixelData(waves, 0);
        edgeTexture.Apply(false);
        block = new MaterialPropertyBlock();
        block.SetTexture(EdgeId, edgeTexture);
        fog = GetComponent<MeshRenderer>();
        GetComponent<MeshFilter>().mesh = BuildFog();
    }

    void OnDestroy()
    {
        Destroy(edgeTexture);
        Destroy(GetComponent<MeshFilter>().sharedMesh);
        if (Current == this)
        {
            Current = null;
        }
    }

    public void Initialize(PlayerHealth target, DayNightCycle targetCycle)
    {
        player = target;
        gear = target.GetComponent<PlayerGear>();
        cycle = targetCycle;
    }

    void Update()
    {
        float atNight = OpenAtNight * Mathf.Lerp(lowReach, 1f, FireStrength / lowFire);
        float wanted = Mathf.Lerp(mapRadius, FireStrength > 0f ? atNight : -2f * unevenness, cycle.DuskProgress);
        Radius = Mathf.MoveTowards(Radius, wanted, (wanted < Radius ? closeSpeed : openSpeed) * Time.deltaTime);
        HurtPlayer();
        ShowFog();
    }

    private void ShowFog()
    {
        // clear spot around the player
        Vector3 position = player.transform.position;
        float wantedRadius = HurtsPlayer || DepthAt(position) > -1.5f ? sight : 0f;
        holeRadius = Mathf.MoveTowards(holeRadius, wantedRadius, 6f * Time.deltaTime);
        blackness = Mathf.MoveTowards(blackness, Mathf.Clamp01(cycle.DuskProgress * 4f), Time.deltaTime / 1.5f);
        block.SetFloat(RadiusId, Mathf.Max(Radius, sight));
        block.SetVector(HoleId, new Vector4(position.x, position.z, holeRadius, 0f));
        block.SetColor(ColorId, Color.Lerp(dayColor, nightColor, blackness));
        block.SetColor(RimColorId, Color.Lerp(dayRimColor, nightRimColor, blackness));
        block.SetFloat(SoftnessId, Mathf.Lerp(daySoftness, nightSoftness, blackness));
        fog.SetPropertyBlock(block);
    }

    private void HurtPlayer()
    {
        HurtsPlayer = !player.IsDead && cycle.IsDark && DepthAt(player.transform.position) > damageDepth;
        darkSeconds = Mathf.Max(0f, darkSeconds + (HurtsPlayer ? Time.deltaTime : -4f * Time.deltaTime));
        if (HurtsPlayer)
        {
            float damage = (damagePerSecond + damageGrowth * darkSeconds) * (gear.HasTorch ? torchFactor : 1f);
            player.Drain(damage * Time.deltaTime, DeathCause.Darkness);
        }
    }

    // resets the damage growth
    public void Forgive()
    {
        darkSeconds = 0f;
    }

    // below 0 is outside the dark
    public float DepthAt(Vector3 position)
    {
        return Measure(position, Radius);
    }

    // depth past the map edge
    public float DepthOutside(Vector3 position)
    {
        return Measure(position, mapRadius);
    }

    // depth on a normal night
    public float DepthAtNight(Vector3 position)
    {
        return Measure(position, OpenAtNight);
    }

    // monster spawn point at the edge
    public Vector3 PointAt(float direction, float depth)
    {
        float edge = Mathf.Clamp(Radius, OpenAtNight * lowReach, OpenAtNight) + WaveAt(direction);
        return Quaternion.Euler(0f, direction, 0f) * Vector3.forward * (edge + depth);
    }

    // nobody can walk off the map
    public Vector3 Hold(Vector3 position, Vector3 step, float seconds)
    {
        float depth = DepthOutside(position + step);
        if (depth <= 0f)
        {
            return step;
        }
        Vector3 outward = new Vector3(position.x, 0f, position.z).normalized;
        step -= outward * (Mathf.Max(0f, Vector3.Dot(step, outward)) * Mathf.Clamp01(depth / walkDistance));
        if (depth > walkDistance)
        {
            step -= outward * Mathf.Min(depth - walkDistance, pushSpeed * seconds);
        }
        return step;
    }

    private float Measure(Vector3 position, float radius)
    {
        position.y = 0f;
        return position.magnitude - radius - WaveAt(Mathf.Atan2(position.x, position.z) * Mathf.Rad2Deg);
    }

    private float WaveAt(float degrees)
    {
        float turn = Mathf.Repeat(degrees, Steps);
        int index = (int)turn % Steps;
        return Mathf.Lerp(waves[index], waves[(index + 1) % Steps], turn - (int)turn);
    }

    // stacked flat layers
    private Mesh BuildFog()
    {
        Vector3[] vertices = new Vector3[layers * 4];
        int[] triangles = new int[layers * 6];
        for (int layer = 0; layer < layers; layer++)
        {
            float y = 0.05f + height * layer / (layers - 1);
            int v = layer * 4;
            vertices[v] = new Vector3(-size, y, -size);
            vertices[v + 1] = new Vector3(-size, y, size);
            vertices[v + 2] = new Vector3(size, y, size);
            vertices[v + 3] = new Vector3(size, y, -size);
            int[] quad = { v, v + 1, v + 2, v, v + 2, v + 3 };
            quad.CopyTo(triangles, layer * 6);
        }
        Mesh mesh = new Mesh { name = "Fog", vertices = vertices, triangles = triangles };
        mesh.RecalculateBounds();
        return mesh;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.black;
        Gizmos.DrawWireSphere(transform.position, nightRadius);
        Gizmos.DrawWireSphere(transform.position, mapRadius);
    }
}
