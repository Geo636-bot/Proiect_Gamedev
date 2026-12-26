using System.Collections;
using UnityEngine;

// animates the body of the player
[RequireComponent(typeof(PlayerMovement))]
public class PlayerVisual : MonoBehaviour
{
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly Color DustColor = new Color(0.45f, 0.42f, 0.32f);

    [Header("Walking")]
    [SerializeField] private float walkRate = 7f; // one bob for every footstep
    [SerializeField] private float sprintRate = 10.5f;
    [SerializeField] private float bobHeight = 0.13f;
    [SerializeField] private float rollAngle = 5f;
    [SerializeField] private float walkLean = 6f;
    [SerializeField] private float sprintLean = 15f;
    [SerializeField] private float workLean = 11f; // while gathering
    [SerializeField] private float workPull = 0.16f; // moves back before a hit
    [SerializeField] private float workPush = 0.42f; // moves forward into the hit
    [SerializeField] private float workSlashRange = 1.7f;
    [SerializeField] private float workSlashArc = 80f;

    [Header("Actions")]
    [SerializeField] private float nodAngle = 20f;
    [SerializeField, Range(0f, 1f)] private float attackNod = 0.3f; // higher pushes spear into the ground
    [SerializeField] private float nodSpeed = 7f;
    [SerializeField] private float flashSeconds = 0.14f;
    [SerializeField] private Color flashColor = new Color(1f, 0.85f, 0.8f);

    public Transform Body { get; private set; }

    private PlayerMovement movement;
    private PlayerGatherer gatherer;
    private PlayerGear gear;
    private PlayerAttack attack;
    private PlayerHealth health;
    private Renderer bodyRenderer;
    private MaterialPropertyBlock flashBlock;
    private float phase;
    private float nod;
    private float nodSize;
    private float flashEndTime;
    private float blend;
    private float lean;
    private float breathPhase;
    private float breathSize = 0.012f;
    private SlashEffect slashPrefab;
    private float workStart;
    private float workSeconds = 1f;

    void Awake()
    {
        movement = GetComponent<PlayerMovement>();
        CreateBody();
        flashBlock = new MaterialPropertyBlock();
        flashBlock.SetColor(BaseColorId, flashColor);
    }

    // moves the mesh, not the collider
    private void CreateBody()
    {
        Body = new GameObject("Body").transform;
        while (transform.childCount > 0)
        {
            transform.GetChild(0).SetParent(Body, false);
        }
        Body.SetParent(transform, false);

        MeshRenderer original = GetComponent<MeshRenderer>();
        Body.gameObject.AddComponent<MeshFilter>().sharedMesh = GetComponent<MeshFilter>().sharedMesh;
        bodyRenderer = Body.gameObject.AddComponent<MeshRenderer>();
        bodyRenderer.sharedMaterial = original.sharedMaterial;
        original.enabled = false;
    }

    void Start()
    {
        gatherer = GetComponent<PlayerGatherer>();
        gear = GetComponent<PlayerGear>();
        attack = GetComponent<PlayerAttack>();
        health = GetComponent<PlayerHealth>();
        slashPrefab = Resources.Load<SlashEffect>("Player/Slash");
        gatherer.Started += OnWorkStarted;
        gatherer.Gathered += OnGathered;
        attack.Swung += OnSwung;
        health.Damaged += OnDamaged;
        health.Died += OnDied;
        movement.TakingStep += OnStep;
    }

    void OnDestroy()
    {
        if (gatherer != null)
        {
            gatherer.Started -= OnWorkStarted;
            gatherer.Gathered -= OnGathered;
        }
        if (attack != null)
        {
            attack.Swung -= OnSwung;
        }
        if (health != null)
        {
            health.Damaged -= OnDamaged;
            health.Died -= OnDied;
        }
        movement.TakingStep -= OnStep;
    }

    void Update()
    {
        if (Time.timeScale <= 0f || health.IsDead)
        {
            return;
        }

        if (blend <= 0f)
        {
            phase = 0f; // starts with the first footstep
        }
        bool sprinting = movement.IsSprinting;
        blend = Mathf.MoveTowards(blend, gatherer.IsWorking ? 0f : movement.MoveAmount, 7f * Time.deltaTime);
        phase += (sprinting ? sprintRate : walkRate) * blend * Time.deltaTime;
        float targetLean = gatherer.IsWorking ? workLean
            : movement.IsExhausted ? sprintLean : (sprinting ? sprintLean : walkLean) * blend;
        lean = Mathf.Lerp(lean, targetLean, 1f - Mathf.Exp(-9f * Time.deltaTime));
        nod = Mathf.MoveTowards(nod, 0f, nodSpeed * Time.deltaTime);

        float step = Mathf.Abs(Mathf.Sin(phase)) * blend;
        breathPhase += (movement.IsExhausted ? 9f : 2.2f) * Time.deltaTime;
        breathSize = Mathf.MoveTowards(breathSize, movement.IsExhausted ? 0.035f : 0.012f, 0.08f * Time.deltaTime);
        float breath = Mathf.Sin(breathPhase) * breathSize;
        float stretch = 1f + breath + 0.05f * (step - 0.5f * blend);

        // keeps the feet on the ground
        float nodding = nodAngle * nodSize * Mathf.Sin(nod * Mathf.PI);
        Body.localRotation = Quaternion.Euler(lean + nodding, 0f, Mathf.Sin(phase) * rollAngle * blend);
        Body.localScale = new Vector3(2f - stretch, stretch, 2f - stretch);
        Body.localPosition = new Vector3(0f, step * bobHeight + stretch - 1f, gatherer.IsWorking ? WorkMove() : 0f);

        bodyRenderer.SetPropertyBlock(Time.time < flashEndTime ? flashBlock : null);
    }

    private void OnWorkStarted(ResourceType type, float seconds)
    {
        workStart = Time.time;
        workSeconds = seconds;
        gear.SwingToolFor(type, seconds);
        if (PlayerGatherer.IsHard(type))
        {
            Vector3 way = gatherer.CurrentTarget.transform.position - transform.position;
            way.y = 0f;
            Instantiate(slashPrefab, transform.position, Quaternion.LookRotation(way)).Play(workSlashRange, workSlashArc);
        }
    }

    // goes back, then into the hit
    private float WorkMove()
    {
        float t = (Time.time - workStart) / workSeconds;
        float hit = PlayerGatherer.HitMoment;
        if (t < hit * 0.5f)
        {
            return -workPull * Mathf.Sin(t / (hit * 0.5f) * Mathf.PI * 0.5f);
        }
        if (t < hit)
        {
            return Mathf.Lerp(-workPull, workPush, (t - hit * 0.5f) / (hit * 0.5f));
        }
        return workPush * (1f - Mathf.SmoothStep(0f, 1f, (t - hit) / (1f - hit)));
    }

    private void OnGathered(ResourceType type)
    {
        nod = 1f;
        nodSize = 1f;
    }

    private void OnSwung()
    {
        nod = 1f;
        nodSize = attackNod;
    }

    private void OnDamaged()
    {
        flashEndTime = Time.time + flashSeconds;
    }

    private void OnDied()
    {
        StartCoroutine(FallOver());
    }

    // runs in real time
    private IEnumerator FallOver()
    {
        const float Duration = 0.55f;
        bodyRenderer.SetPropertyBlock(null);
        Quaternion start = Body.localRotation;
        for (float time = 0f; time < Duration; time += Time.unscaledDeltaTime)
        {
            float t = time / Duration;
            Body.localRotation = start * Quaternion.Euler(0f, 0f, 86f * t * t);
            Body.localPosition = Vector3.down * (0.5f * t * t);
            yield return null;
        }
    }

    private void OnStep(bool sprinting)
    {
        if (sprinting)
        {
            BurstEffect.Spawn(transform.position + Vector3.down * 0.95f, DustColor, 3, 0.1f);
        }
    }
}
