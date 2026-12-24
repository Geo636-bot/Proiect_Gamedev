using System;
using System.Collections.Generic;
using UnityEngine;

// craftable campfire that lights up the night and slows hunger drain nearby
public class Campfire : MonoBehaviour
{
    private static readonly List<Campfire> ActiveCampfires = new List<Campfire>();
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

    [Header("Fire")]
    [SerializeField, Min(5f)] private float maxFuelSeconds = 60f;
    [SerializeField, Min(1f)] private float warmthRadius = 5.5f;
    [SerializeField] private float maxLightIntensity = 6.5f;
    [SerializeField] private float maxLightRange = 13f;

    public float CurrentFuel { get; private set; }
    public float MaxFuel => maxFuelSeconds;
    public float FuelRatio => maxFuelSeconds > 0f ? Mathf.Clamp01(CurrentFuel / maxFuelSeconds) : 0f;
    public bool IsLit => CurrentFuel > 0f;
    public float WarmthRadius => warmthRadius;
    // gets smaller together with the light
    public float SafeRadius => IsLit ? warmthRadius * Mathf.Lerp(0.45f, 1f, LightStrength) : 0f;

    // keep strong light until the last 25% of fuel so it stays useful
    private float LightStrength => Mathf.Lerp(0.35f, 1f, Mathf.Clamp01(FuelRatio * 1.4f));

    // fired when the fire ignites (fuel from 0 to >0) or burns out (fuel reaches 0)
    public event Action<Campfire> Lit;
    public event Action<Campfire> Extinguished;

    private Light fireLight;
    private Transform flameOuter;
    private Transform flameInner;
    private readonly List<Material> runtimeMaterials = new List<Material>();
    private float flickerSeed;
    private bool wasLit;

    public static Campfire CreateDefault(Vector3 position)
    {
        GameObject root = new GameObject("Campfire");
        root.transform.position = new Vector3(position.x, 0f, position.z);
        return root.AddComponent<Campfire>();
    }

    public static bool IsNearLitCampfire(Vector3 position)
    {
        for (int i = ActiveCampfires.Count - 1; i >= 0; i--)
        {
            Campfire fire = ActiveCampfires[i];
            if (fire == null)
            {
                ActiveCampfires.RemoveAt(i);
                continue;
            }

            if (!fire.IsLit)
            {
                continue;
            }

            float radiusSqr = fire.warmthRadius * fire.warmthRadius;
            if ((fire.transform.position - position).sqrMagnitude <= radiusSqr)
            {
                return true;
            }
        }
        return false;
    }

    // the lit fire that keeps this position safe from monsters
    public static bool TryGetCovering(Vector3 position, float margin, out Campfire covering)
    {
        foreach (Campfire fire in ActiveCampfires)
        {
            if (fire == null || !fire.IsLit)
            {
                continue;
            }

            Vector3 offset = position - fire.transform.position;
            offset.y = 0f;
            float radius = fire.SafeRadius + margin;
            if (offset.sqrMagnitude < radius * radius)
            {
                covering = fire;
                return true;
            }
        }
        covering = null;
        return false;
    }

    public static Campfire FindClosest(Vector3 position, float maxDistance)
    {
        Campfire closest = null;
        float bestSqr = maxDistance * maxDistance;

        for (int i = ActiveCampfires.Count - 1; i >= 0; i--)
        {
            Campfire fire = ActiveCampfires[i];
            if (fire == null)
            {
                ActiveCampfires.RemoveAt(i);
                continue;
            }

            float distSqr = (fire.transform.position - position).sqrMagnitude;
            if (distSqr <= bestSqr)
            {
                bestSqr = distSqr;
                closest = fire;
            }
        }
        return closest;
    }

    void Awake()
    {
        CurrentFuel = maxFuelSeconds;
        wasLit = CurrentFuel > 0f;
        flickerSeed = UnityEngine.Random.Range(0f, 100f);

        if (transform.childCount == 0)
        {
            BuildProceduralVisuals();
        }
        else
        {
            fireLight = GetComponentInChildren<Light>();
        }
    }

    void OnEnable()
    {
        if (!ActiveCampfires.Contains(this))
        {
            ActiveCampfires.Add(this);
        }
    }

    void OnDisable()
    {
        ActiveCampfires.Remove(this);
    }

    void OnDestroy()
    {
        ActiveCampfires.Remove(this);
        for (int i = 0; i < runtimeMaterials.Count; i++)
        {
            if (runtimeMaterials[i] != null)
            {
                Destroy(runtimeMaterials[i]);
            }
        }
        runtimeMaterials.Clear();
    }

    void Update()
    {
        if (Time.timeScale <= 0f)
        {
            return;
        }

        if (CurrentFuel > 0f)
        {
            CurrentFuel = Mathf.Max(0f, CurrentFuel - Time.deltaTime);
        }

        bool litNow = CurrentFuel > 0f;
        if (litNow != wasLit)
        {
            if (litNow)
            {
                Lit?.Invoke(this);
            }
            else
            {
                Extinguished?.Invoke(this);
            }
            wasLit = litNow;
        }

        UpdateFireVisuals();
    }

    public void AddFuel(float seconds)
    {
        if (seconds <= 0f)
        {
            return;
        }

        CurrentFuel = Mathf.Min(maxFuelSeconds, CurrentFuel + seconds);
        UpdateFireVisuals();
    }

    private void UpdateFireVisuals()
    {
        float ratio = FuelRatio;
        bool lit = ratio > 0f;

        if (flameOuter != null)
        {
            flameOuter.gameObject.SetActive(lit);
        }
        if (flameInner != null)
        {
            flameInner.gameObject.SetActive(lit);
        }

        if (!lit)
        {
            if (fireLight != null)
            {
                fireLight.intensity = 0f;
                fireLight.enabled = false;
            }
            return;
        }

        float flicker = 0.88f + 0.12f * Mathf.Sin((Time.time + flickerSeed) * 11f)
            + 0.06f * Mathf.Sin((Time.time + flickerSeed) * 23f);

        float strength = LightStrength;

        if (fireLight != null)
        {
            fireLight.enabled = true;
            fireLight.intensity = maxLightIntensity * strength * flicker;
            fireLight.range = maxLightRange * Mathf.Lerp(0.55f, 1f, strength);
        }

        if (flameOuter != null)
        {
            float s = Mathf.Lerp(0.35f, 1f, strength);
            flameOuter.localScale = new Vector3(0.34f * s, 0.52f * s * flicker, 0.34f * s);
        }

        if (flameInner != null)
        {
            float s = Mathf.Lerp(0.3f, 1f, strength);
            flameInner.localScale = new Vector3(0.18f * s, 0.34f * s * flicker, 0.18f * s);
        }
    }

    private void BuildProceduralVisuals()
    {
        Shader shader = FindCompatibleShader();
        Material stoneMat = CreateMaterial(shader, new Color(0.46f, 0.45f, 0.44f, 1f), Color.black);
        Material logMat = CreateMaterial(shader, new Color(0.34f, 0.21f, 0.11f, 1f), Color.black);
        Material outerFlameMat = CreateMaterial(shader, new Color(1.0f, 0.44f, 0.08f, 1f), new Color(2.0f, 0.65f, 0.10f, 1f));
        Material innerFlameMat = CreateMaterial(shader, new Color(1.0f, 0.86f, 0.30f, 1f), new Color(2.4f, 1.8f, 0.45f, 1f));

        // small central collider so the player walks around the fire
        SphereCollider col = gameObject.AddComponent<SphereCollider>();
        col.center = new Vector3(0f, 0.3f, 0f);
        col.radius = 0.65f;

        // ring of 6 stones
        const int stoneCount = 6;
        for (int i = 0; i < stoneCount; i++)
        {
            float angle = i * (Mathf.PI * 2f / stoneCount);
            Vector3 offset = new Vector3(Mathf.Cos(angle) * 0.58f, 0.11f, Mathf.Sin(angle) * 0.58f);
            GameObject stone = CreateNoColliderPrimitive(PrimitiveType.Sphere, $"Stone_{i}", offset,
                new Vector3(0.26f, 0.18f, 0.24f), Quaternion.Euler(0f, angle * Mathf.Rad2Deg, 0f), stoneMat);
            stone.transform.SetParent(transform, false);
        }

        // 3 crossed wood logs
        for (int i = 0; i < 3; i++)
        {
            float yaw = i * 60f + 15f;
            GameObject log = CreateNoColliderPrimitive(PrimitiveType.Cylinder, $"Log_{i}",
                new Vector3(0f, 0.14f, 0f), new Vector3(0.11f, 0.46f, 0.11f),
                Quaternion.Euler(72f, yaw, 0f), logMat);
            log.transform.SetParent(transform, false);
        }

        // animated flame core
        GameObject outerObj = CreateNoColliderPrimitive(PrimitiveType.Sphere, "FlameOuter",
            new Vector3(0f, 0.36f, 0f), new Vector3(0.34f, 0.52f, 0.34f), Quaternion.identity, outerFlameMat);
        outerObj.transform.SetParent(transform, false);
        flameOuter = outerObj.transform;

        GameObject innerObj = CreateNoColliderPrimitive(PrimitiveType.Sphere, "FlameInner",
            new Vector3(0f, 0.30f, 0f), new Vector3(0.18f, 0.34f, 0.18f), Quaternion.identity, innerFlameMat);
        innerObj.transform.SetParent(transform, false);
        flameInner = innerObj.transform;

        // warm point light
        GameObject lightObj = new GameObject("FireLight");
        lightObj.transform.SetParent(transform, false);
        lightObj.transform.localPosition = new Vector3(0f, 0.95f, 0f);
        fireLight = lightObj.AddComponent<Light>();
        fireLight.type = LightType.Point;
        fireLight.color = new Color(1.0f, 0.58f, 0.22f, 1f);
        fireLight.intensity = maxLightIntensity;
        fireLight.range = maxLightRange;
        fireLight.shadows = LightShadows.None;
    }

    private static GameObject CreateNoColliderPrimitive(PrimitiveType primitive, string name,
        Vector3 localPos, Vector3 localScale, Quaternion localRot, Material mat)
    {
        GameObject obj = GameObject.CreatePrimitive(primitive);
        obj.name = name;
        obj.transform.localPosition = localPos;
        obj.transform.localRotation = localRot;
        obj.transform.localScale = localScale;

        Collider col = obj.GetComponent<Collider>();
        if (col != null)
        {
            Destroy(col);
        }

        MeshRenderer renderer = obj.GetComponent<MeshRenderer>();
        if (renderer != null && mat != null)
        {
            renderer.sharedMaterial = mat;
        }
        return obj;
    }

    private Material CreateMaterial(Shader shader, Color baseColor, Color emissionColor)
    {
        Material mat = new Material(shader);
        mat.color = baseColor;
        if (mat.HasProperty(BaseColorId))
        {
            mat.SetColor(BaseColorId, baseColor);
        }
        if (emissionColor != Color.black && mat.HasProperty(EmissionColorId))
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor(EmissionColorId, emissionColor);
        }
        runtimeMaterials.Add(mat);
        return mat;
    }

    private static Shader FindCompatibleShader()
    {
        Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
        if (urpLit != null)
        {
            return urpLit;
        }

        MeshRenderer existing = FindAnyObjectByType<MeshRenderer>();
        if (existing != null && existing.sharedMaterial != null)
        {
            return existing.sharedMaterial.shader;
        }

        return Shader.Find("Standard");
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.55f, 0.15f, 0.8f);
        Gizmos.DrawWireSphere(transform.position, warmthRadius);
    }
}
