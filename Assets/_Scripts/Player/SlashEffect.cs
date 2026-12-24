using UnityEngine;

// short arc shown when the player attacks
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class SlashEffect : MonoBehaviour
{
    private const int Segments = 16;
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

    [SerializeField] private float duration = 0.16f;
    [SerializeField] private float height = -0.4f;
    [SerializeField] private Color color = new Color(1f, 1f, 1f, 0.45f);

    private MeshRenderer meshRenderer;
    private MaterialPropertyBlock block;
    private Mesh mesh;
    private float elapsed;

    public void Play(float range, float arc)
    {
        meshRenderer = GetComponent<MeshRenderer>();
        block = new MaterialPropertyBlock();
        mesh = BuildArc(range, arc);
        GetComponent<MeshFilter>().sharedMesh = mesh;
        transform.position += Vector3.up * height;
        SetAlpha(1f);
    }

    void Update()
    {
        elapsed += Time.deltaTime;
        if (elapsed >= duration)
        {
            Destroy(gameObject);
            return;
        }
        SetAlpha(1f - elapsed / duration);
    }

    void OnDestroy()
    {
        Destroy(mesh);
    }

    private void SetAlpha(float alpha)
    {
        Color current = color;
        current.a *= alpha;
        block.SetColor(BaseColorId, current);
        meshRenderer.SetPropertyBlock(block);
    }

    private static Mesh BuildArc(float range, float arc)
    {
        Vector3[] vertices = new Vector3[(Segments + 1) * 2];
        int[] triangles = new int[Segments * 6];
        for (int i = 0; i <= Segments; i++)
        {
            float t = (float)i / Segments;
            float angle = Mathf.Lerp(-arc * 0.5f, arc * 0.5f, t) * Mathf.Deg2Rad;
            Vector3 direction = new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle));
            float thickness = Mathf.Sin(t * Mathf.PI) * range * 0.35f;
            vertices[i * 2] = direction * (range - thickness);
            vertices[i * 2 + 1] = direction * range;
        }
        for (int i = 0; i < Segments; i++)
        {
            int v = i * 2;
            int n = i * 6;
            triangles[n] = v;
            triangles[n + 1] = v + 1;
            triangles[n + 2] = v + 2;
            triangles[n + 3] = v + 2;
            triangles[n + 4] = v + 1;
            triangles[n + 5] = v + 3;
        }

        Mesh mesh = new Mesh { vertices = vertices, triangles = triangles };
        mesh.RecalculateBounds();
        return mesh;
    }
}
