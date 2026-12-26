using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public enum PreviewColor
{
    Good, // will be built
    Bad, // not possible here
    Back, // will be taken back
    Neutral // nothing to do
}

// shows what will be built
public class BuildPreview : MonoBehaviour
{
    private const string MaterialPath = "Base/M_Ghost"; // inside a Resources folder
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly Color[] Colors =
    {
        new Color(0.35f, 1f, 0.45f, 0.42f),
        new Color(1f, 0.25f, 0.2f, 0.42f),
        new Color(1f, 0.74f, 0.28f, 0.5f),
        new Color(1f, 1f, 1f, 0.2f)
    };

    private struct Part
    {
        public MeshFilter Filter;
        public MeshRenderer Renderer;
    }

    private readonly List<Part> parts = new List<Part>();
    private Material[] materials;
    private Mesh square;
    private int used;

    void Awake()
    {
        Material material = Resources.Load<Material>(MaterialPath);
        materials = new Material[Colors.Length];
        for (int i = 0; i < Colors.Length; i++)
        {
            materials[i] = new Material(material);
            materials[i].SetColor(BaseColorId, Colors[i]);
        }

        const float Half = BaseGrid.CellSize * 0.47f;
        square = new Mesh
        {
            name = "Cell",
            vertices = new[]
            {
                new Vector3(-Half, 0f, -Half), new Vector3(-Half, 0f, Half), new Vector3(Half, 0f, Half), new Vector3(Half, 0f, -Half)
            },
            normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up },
            triangles = new[] { 0, 1, 2, 0, 2, 3 }
        };
    }

    void OnDestroy()
    {
        foreach (Material material in materials)
        {
            Destroy(material);
        }
        Destroy(square);
    }

    public void Begin()
    {
        used = 0;
    }

    // no piece shows only the cell
    public void Add(Vector2Int cell, PieceData piece, int sides, PreviewColor color)
    {
        Vector3 position = BaseGrid.CenterOf(cell);
        Show(square, position + Vector3.up * 0.06f, Quaternion.identity, color);
        if (piece == null)
        {
            return;
        }
        if (piece.PreviewMesh == null)
        {
            Show(StructureShapes.GetWall(piece.Kind == PieceKind.Stone, sides, 0), position, Quaternion.identity, color);
        }
        else
        {
            Quaternion rotation = piece.Kind == PieceKind.Gate ? GatePiece.FindRotation(sides, position) : Quaternion.identity;
            Show(piece.PreviewMesh, position, rotation, color);
        }
    }

    public void End()
    {
        for (int i = used; i < parts.Count; i++)
        {
            parts[i].Renderer.enabled = false;
        }
    }

    public void Hide()
    {
        Begin();
        End();
    }

    private void Show(Mesh mesh, Vector3 position, Quaternion rotation, PreviewColor color)
    {
        if (used == parts.Count)
        {
            GameObject thing = new GameObject("Part");
            thing.transform.SetParent(transform, false);
            Part part = new Part { Filter = thing.AddComponent<MeshFilter>(), Renderer = thing.AddComponent<MeshRenderer>() };
            part.Renderer.shadowCastingMode = ShadowCastingMode.Off;
            part.Renderer.receiveShadows = false;
            parts.Add(part);
        }

        Part next = parts[used++];
        next.Filter.sharedMesh = mesh;
        next.Filter.transform.SetPositionAndRotation(position, rotation);
        next.Renderer.sharedMaterial = materials[(int)color];
        next.Renderer.enabled = true;
    }
}
