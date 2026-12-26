using System.Collections.Generic;
using UnityEngine;

// makes the wall meshes
public static class StructureShapes
{
    private const float Half = BaseGrid.CellSize * 0.5f;
    private const float LogRadius = 0.19f;
    private const float WallHeight = 1.3f;

    private static readonly Dictionary<int, Mesh> Walls = new Dictionary<int, Mesh>();
    private static readonly List<Vector3> Vertices = new List<Vector3>();
    private static readonly List<Vector3> Normals = new List<Vector3>();
    private static readonly List<int> Triangles = new List<int>();

    public static Mesh GetWall(bool isStone, int sides, int damageState)
    {
        int key = (isStone ? 1000 : 0) + sides * 10 + damageState;
        if (Walls.TryGetValue(key, out Mesh mesh) && mesh != null)
        {
            return mesh;
        }

        Vertices.Clear();
        Normals.Clear();
        Triangles.Clear();
        if (isStone)
        {
            AddStones(sides, damageState);
        }
        else
        {
            AddLogs(sides, damageState);
        }
        mesh = new Mesh { name = $"Wall_{key}" };
        mesh.SetVertices(Vertices);
        mesh.SetNormals(Normals);
        mesh.SetTriangles(Triangles, 0);
        mesh.RecalculateBounds();
        Walls[key] = mesh;
        return mesh;
    }

    // a row of pointed logs
    private static void AddLogs(int sides, int damageState)
    {
        AddLog(Vector3.zero, 1.05f, damageState, 0);
        for (int side = 0; side < 4; side++)
        {
            if ((sides & (1 << side)) == 0)
            {
                continue;
            }
            Vector3 direction = DirectionOf(side);
            AddLog(direction * 0.375f, side % 2 == 0 ? 0.94f : 1f, damageState, side + 1);
            if (side < 2)
            {
                AddLog(direction * Half, 0.98f, damageState, side + 5);
            }
        }
    }

    private static void AddLog(Vector3 position, float size, int damageState, int index)
    {
        float left = 1f;
        if (damageState > 0)
        {
            float random = Mathf.Repeat(index * 0.37f + 0.2f, 1f);
            left = damageState == 1 ? Mathf.Lerp(0.6f, 1f, random) : Mathf.Lerp(0.25f, 0.5f, random);
        }
        float height = WallHeight * size * left;
        float tip = damageState == 2 ? 0.04f : 0.22f;
        const int Corners = 7;
        for (int i = 0; i < Corners; i++)
        {
            float a = i * Mathf.PI * 2f / Corners;
            float b = (i + 1) * Mathf.PI * 2f / Corners;
            Vector3 left0 = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * LogRadius;
            Vector3 right0 = new Vector3(Mathf.Cos(b), 0f, Mathf.Sin(b)) * LogRadius;
            Vector3 up = Vector3.up * height;
            AddQuad(position + left0, position + right0, position + right0 + up, position + left0 + up, left0, right0);
            Vector3 top = position + up + Vector3.up * tip;
            AddTriangle(position + left0 + up, position + right0 + up, top, (left0 + right0 + Vector3.up * 0.25f).normalized);
        }
    }

    // rows of stone blocks
    private static void AddStones(int sides, int damageState)
    {
        const int Rows = 3;
        float rowHeight = WallHeight / Rows;
        for (int row = 0; row < Rows; row++)
        {
            float y = rowHeight * (row + 0.5f);
            float shrink = 1f - row * 0.04f;
            bool isMissing = damageState == 2 ? row > 0 : damageState == 1 && row == 2;
            if (!isMissing)
            {
                AddBox(new Vector3(0f, y, 0f), new Vector3(0.5f, rowHeight * 0.97f, 0.5f) * shrink);
            }
            for (int side = 0; side < 4; side++)
            {
                if ((sides & (1 << side)) == 0 || (isMissing && (side + row) % 2 == 0) || (damageState == 2 && row == 2))
                {
                    continue;
                }
                Vector3 direction = DirectionOf(side);
                float length = Half - 0.25f;
                Vector3 size = side % 2 == 0
                    ? new Vector3(0.46f * shrink, rowHeight * 0.95f, length + (row % 2 == 0 ? 0f : 0.02f))
                    : new Vector3(length + (row % 2 == 0 ? 0f : 0.02f), rowHeight * 0.95f, 0.46f * shrink);
                AddBox(direction * (0.25f + length * 0.5f) + Vector3.up * y, size);
            }
        }
    }

    private static Vector3 DirectionOf(int side)
    {
        return side == 0 ? Vector3.forward : side == 1 ? Vector3.right : side == 2 ? Vector3.back : Vector3.left;
    }

    private static void AddBox(Vector3 center, Vector3 size)
    {
        Vector3 half = size * 0.5f;
        AddSide(center, Vector3.up, Vector3.right, half);
        AddSide(center, Vector3.forward, Vector3.right, half);
        AddSide(center, Vector3.back, Vector3.right, half);
        AddSide(center, Vector3.right, Vector3.forward, half);
        AddSide(center, Vector3.left, Vector3.forward, half);
    }

    private static void AddSide(Vector3 center, Vector3 normal, Vector3 along, Vector3 half)
    {
        Vector3 other = Vector3.Cross(normal, along);
        Vector3 middle = center + Vector3.Scale(normal, half);
        Vector3 u = Vector3.Scale(along, half);
        Vector3 v = Vector3.Scale(other, half);
        int first = Vertices.Count;
        Vertices.Add(middle - u - v);
        Vertices.Add(middle + u - v);
        Vertices.Add(middle + u + v);
        Vertices.Add(middle - u + v);
        for (int i = 0; i < 4; i++)
        {
            Normals.Add(normal);
        }
        AddFace(first, normal);
    }

    private static void AddQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normalA, Vector3 normalB)
    {
        int first = Vertices.Count;
        Vertices.Add(a);
        Vertices.Add(b);
        Vertices.Add(c);
        Vertices.Add(d);
        Normals.Add(normalA.normalized);
        Normals.Add(normalB.normalized);
        Normals.Add(normalB.normalized);
        Normals.Add(normalA.normalized);
        AddFace(first, (normalA + normalB).normalized);
    }

    // corner order decides the visible side
    private static void AddFace(int first, Vector3 normal)
    {
        Vector3 facing = Vector3.Cross(Vertices[first + 1] - Vertices[first], Vertices[first + 2] - Vertices[first]);
        bool isRight = Vector3.Dot(facing, normal) > 0f;
        int[] order = isRight ? new[] { 0, 1, 2, 0, 2, 3 } : new[] { 0, 2, 1, 0, 3, 2 };
        foreach (int corner in order)
        {
            Triangles.Add(first + corner);
        }
    }

    private static void AddTriangle(Vector3 a, Vector3 b, Vector3 c, Vector3 normal)
    {
        int first = Vertices.Count;
        Vertices.Add(a);
        Vertices.Add(b);
        Vertices.Add(c);
        for (int i = 0; i < 3; i++)
        {
            Normals.Add(normal);
        }
        bool isRight = Vector3.Dot(Vector3.Cross(b - a, c - a), normal) > 0f;
        Triangles.Add(first);
        Triangles.Add(isRight ? first + 1 : first + 2);
        Triangles.Add(isRight ? first + 2 : first + 1);
    }
}
