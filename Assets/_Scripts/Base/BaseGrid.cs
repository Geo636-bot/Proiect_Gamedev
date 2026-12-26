using System;
using UnityEngine;

// the building grid around the fire
public class BaseGrid : MonoBehaviour
{
    public const float CellSize = 1.5f;
    public const int Size = 61; // cells per side
    public const int Half = Size / 2;

    [SerializeField] private float checkInterval = 0.6f; // seconds to check the whole grid
    [SerializeField] private float obstacleRadius = 0.4f;
    [SerializeField] private int fireCells = 1; // free cells around the fire

    public static BaseGrid Current { get; private set; }

    // walls or obstacles have changed
    public event Action Changed;

    private static readonly Collider[] Hits = new Collider[16];
    private readonly Structure[] structures = new Structure[Size * Size];
    private readonly bool[] isBlocked = new bool[Size * Size]; // cells with an obstacle
    private int nextRow;
    private float nextCheckTime;
    private bool hasChanged;

    void Awake()
    {
        Current = this;
        // close the border of the grid
        for (int i = 0; i < Size; i++)
        {
            isBlocked[IndexOf(new Vector2Int(i, 0))] = true;
            isBlocked[IndexOf(new Vector2Int(i, Size - 1))] = true;
            isBlocked[IndexOf(new Vector2Int(0, i))] = true;
            isBlocked[IndexOf(new Vector2Int(Size - 1, i))] = true;
        }
    }

    void OnDestroy()
    {
        if (Current == this)
        {
            Current = null;
        }
    }

    // checks one row at a time
    void FixedUpdate()
    {
        if (Time.time >= nextCheckTime)
        {
            nextCheckTime = Time.time + checkInterval / Size;
            nextRow = (nextRow + 1) % Size;
            for (int x = 0; x < Size; x++)
            {
                CheckCell(new Vector2Int(x, nextRow));
            }
        }

        if (hasChanged)
        {
            hasChanged = false;
            Changed?.Invoke();
        }
    }

    public static Vector2Int CellAt(Vector3 position)
    {
        return new Vector2Int(Mathf.RoundToInt(position.x / CellSize) + Half, Mathf.RoundToInt(position.z / CellSize) + Half);
    }

    public static Vector3 CenterOf(Vector2Int cell)
    {
        return new Vector3((cell.x - Half) * CellSize, 0f, (cell.y - Half) * CellSize);
    }

    public static bool Contains(Vector2Int cell)
    {
        return cell.x >= 0 && cell.y >= 0 && cell.x < Size && cell.y < Size;
    }

    // keeps the cell inside the border
    public static Vector2Int Clamp(Vector2Int cell)
    {
        return new Vector2Int(Mathf.Clamp(cell.x, 1, Size - 2), Mathf.Clamp(cell.y, 1, Size - 2));
    }

    public static int IndexOf(Vector2Int cell)
    {
        return cell.y * Size + cell.x;
    }

    public Structure Get(Vector2Int cell)
    {
        return Contains(cell) ? structures[IndexOf(cell)] : null;
    }

    public Structure GetAt(int index)
    {
        return structures[index];
    }

    public bool IsBlockedAt(int index)
    {
        return isBlocked[index];
    }

    public bool IsBlocked(Vector2Int cell)
    {
        return !Contains(cell) || isBlocked[IndexOf(cell)];
    }

    // has a wall or an obstacle
    public bool IsSolid(Vector2Int cell)
    {
        Structure structure = Get(cell);
        return IsBlocked(cell) || (structure != null && structure.Blocks);
    }

    // nearest free cell to the body
    public Vector2Int StandingCell(Vector3 position)
    {
        Vector2Int cell = Clamp(CellAt(position));
        Structure structure = Get(cell);
        bool isInWall = structure != null && structure.Blocks && !structure.IsOpen;
        if (!isInWall && !IsBlocked(cell))
        {
            return cell;
        }

        Vector2Int best = cell;
        float closest = float.MaxValue;
        for (int x = -1; x <= 1; x++)
        {
            for (int y = -1; y <= 1; y++)
            {
                Vector2Int other = cell + new Vector2Int(x, y);
                Vector3 offset = CenterOf(other) - position;
                offset.y = 0f;
                if (!IsSolid(other) && offset.sqrMagnitude < closest)
                {
                    closest = offset.sqrMagnitude;
                    best = other;
                }
            }
        }
        return best;
    }

    // the fire and space around it
    public bool IsFire(Vector2Int cell)
    {
        return Mathf.Abs(cell.x - Half) <= fireCells && Mathf.Abs(cell.y - Half) <= fireCells;
    }

    public void Set(Vector2Int cell, Structure structure)
    {
        structures[IndexOf(cell)] = structure;
        ConnectAround(cell);
        hasChanged = true;
    }

    // only if it still stands there
    public void Clear(Vector2Int cell, Structure structure)
    {
        if (Get(cell) == structure)
        {
            Set(cell, null);
        }
    }

    // updates if the cell is blocked
    private void CheckCell(Vector2Int cell)
    {
        if (Clamp(cell) != cell || IsFire(cell))
        {
            return;
        }

        bool blocked = HasObstacle(cell);
        int index = IndexOf(cell);
        if (blocked != isBlocked[index])
        {
            isBlocked[index] = blocked;
            ConnectAround(cell);
            hasChanged = true;
        }
    }

    private bool HasObstacle(Vector2Int cell)
    {
        int count = Physics.OverlapSphereNonAlloc(CenterOf(cell) + Vector3.up * 0.7f, obstacleRadius, Hits, ~0,
            QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            // ignore characters, ground and built pieces
            if (Hits[i].attachedRigidbody == null && !(Hits[i] is MeshCollider)
                && Hits[i].GetComponentInParent<Structure>() == null)
            {
                return true;
            }
        }
        return false;
    }

    // connects walls to their neighbors
    private void ConnectAround(Vector2Int cell)
    {
        Connect(cell);
        Connect(cell + Vector2Int.up);
        Connect(cell + Vector2Int.right);
        Connect(cell + Vector2Int.down);
        Connect(cell + Vector2Int.left);
    }

    private void Connect(Vector2Int cell)
    {
        Structure structure = Get(cell);
        if (structure != null)
        {
            structure.Connect((IsSolid(cell + Vector2Int.up) ? 1 : 0) + (IsSolid(cell + Vector2Int.right) ? 2 : 0)
                + (IsSolid(cell + Vector2Int.down) ? 4 : 0) + (IsSolid(cell + Vector2Int.left) ? 8 : 0));
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 1f, 1f, 0.3f);
        Gizmos.DrawWireCube(Vector3.zero, new Vector3(Size * CellSize, 0.1f, Size * CellSize));
    }
}
