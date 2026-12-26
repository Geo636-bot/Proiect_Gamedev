using UnityEngine;

// fades leaves that cover the player
public class LeavesFade : MonoBehaviour
{
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

    [SerializeField] private MeshRenderer leaves;
    [SerializeField] private Material clearMaterial;
    [SerializeField] private float radius = 1.5f;
    [SerializeField, Range(0f, 1f)] private float clearAlpha = 0.28f;
    [SerializeField] private float fadeSpeed = 5f;

    private Material normalMaterial;
    private MaterialPropertyBlock block;
    private Transform player;
    private Transform cameraTransform;
    private float alpha = 1f;
    private int turn; // trees check in different frames

    void Start()
    {
        PlayerMovement movement = FindAnyObjectByType<PlayerMovement>();
        if (movement == null)
        {
            enabled = false; // no player in main menu
            return;
        }
        player = movement.transform;
        cameraTransform = Camera.main.transform;
        normalMaterial = leaves.sharedMaterial;
        block = new MaterialPropertyBlock();
        turn = Random.Range(0, 8);
    }

    void Update()
    {
        if (alpha == 1f && (Time.frameCount + turn) % 8 != 0)
        {
            return;
        }

        float target = CoversPlayer() ? clearAlpha : 1f;
        if (Mathf.Approximately(alpha, target))
        {
            return;
        }

        alpha = Mathf.MoveTowards(alpha, target, fadeSpeed * Time.deltaTime);
        bool isClear = alpha < 1f;
        leaves.sharedMaterial = isClear ? clearMaterial : normalMaterial;
        if (isClear)
        {
            Color color = normalMaterial.GetColor(BaseColorId);
            color.a = alpha;
            block.SetColor(BaseColorId, color);
        }
        leaves.SetPropertyBlock(isClear ? block : null);
    }

    // leaves between player and camera
    private bool CoversPlayer()
    {
        Vector3 toCamera = cameraTransform.position - player.position;
        Vector3 toLeaves = leaves.transform.position - player.position;
        float along = Vector3.Dot(toLeaves, toCamera.normalized);
        if (along < 0f || along > toCamera.magnitude)
        {
            return false;
        }
        Vector3 closest = player.position + toCamera.normalized * along;
        return (leaves.transform.position - closest).sqrMagnitude < radius * radius;
    }
}
