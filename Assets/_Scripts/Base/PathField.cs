using UnityEngine;

// shortest way from every cell
public class PathField
{
    public const int NoWay = 1 << 20;
    private const int Size = BaseGrid.Size;
    private const int Straight = 10; // tenths of a cell
    private const int Diagonal = 14;
    private static readonly Vector2Int[] Steps =
    {
        new Vector2Int(0, 1), new Vector2Int(1, 0), new Vector2Int(0, -1), new Vector2Int(-1, 0),
        new Vector2Int(1, 1), new Vector2Int(1, -1), new Vector2Int(-1, -1), new Vector2Int(-1, 1)
    };

    // same steps in index numbers, keep order
    private static readonly int[] IndexSteps = { Size, 1, -Size, -1, Size + 1, 1 - Size, -Size - 1, Size - 1 };

    private readonly BaseGrid grid;
    private readonly float wallFactor; // high means go around walls
    private readonly int[] costs = new int[Size * Size];
    private readonly int[] heap = new int[Size * Size * 4]; // open cells, closest first
    private readonly int[] heapCosts = new int[Size * Size * 4];
    private int heapCount;

    public PathField(BaseGrid targetGrid, float targetWallFactor)
    {
        grid = targetGrid;
        wallFactor = targetWallFactor;
        System.Array.Fill(costs, NoWay);
    }

    // cells around the target count too
    public void Compute(Vector2Int target, int around)
    {
        System.Array.Fill(costs, NoWay);
        heapCount = 0;
        target = BaseGrid.Clamp(target);
        for (int x = -around; x <= around; x++)
        {
            for (int y = -around; y <= around; y++)
            {
                Vector2Int cell = target + new Vector2Int(x, y);
                if (BaseGrid.Contains(cell))
                {
                    costs[BaseGrid.IndexOf(cell)] = 0;
                    Push(BaseGrid.IndexOf(cell), 0);
                }
            }
        }

        while (heapCount > 0)
        {
            int index = Pop(out int cost);
            if (cost > costs[index])
            {
                continue; // a shorter way was found
            }

            // the target itself costs nothing
            int through = cost == 0 ? 0 : cost + PassCost(index);
            for (int i = 0; i < IndexSteps.Length; i++)
            {
                int next = index + IndexSteps[i];
                int nextCost = through + (i < 4 ? Straight : Diagonal);
                bool cutsCorner = i >= 4
                    && (grid.IsBlockedAt(index + IndexSteps[i - 4]) || grid.IsBlockedAt(index + IndexSteps[(i - 3) % 4]));
                if (!cutsCorner && nextCost < costs[next] && !grid.IsBlockedAt(next))
                {
                    costs[next] = nextCost;
                    Push(next, nextCost);
                }
            }
        }
    }

    public int CostAt(Vector2Int cell)
    {
        return costs[BaseGrid.IndexOf(BaseGrid.Clamp(cell))];
    }

    // best neighbour, same cell if none
    public Vector2Int NextOf(Vector2Int cell)
    {
        Vector2Int best = cell;
        int bestCost = grid.IsBlocked(cell) ? NoWay : CostAt(cell);
        for (int i = 0; i < Steps.Length; i++)
        {
            Vector2Int next = cell + Steps[i];
            if (!BaseGrid.Contains(next) || (i >= 4 && CutsCorner(cell, Steps[i])))
            {
                continue;
            }
            int index = BaseGrid.IndexOf(next);
            int cost = costs[index] + PassCost(index);
            if (cost < bestCost && !grid.IsBlockedAt(index))
            {
                bestCost = cost;
                best = next;
            }
        }
        return best;
    }

    private int PassCost(int index)
    {
        Structure structure = grid.GetAt(index);
        // walls count the same every night
        return !ReferenceEquals(structure, null) && structure.Blocks
            ? Mathf.CeilToInt(structure.Health / MonsterSpawner.DamageFactor * wallFactor)
            : 0;
    }

    // no diagonal steps past blocked cells
    private bool CutsCorner(Vector2Int cell, Vector2Int step)
    {
        return grid.IsBlocked(cell + new Vector2Int(step.x, 0)) || grid.IsBlocked(cell + new Vector2Int(0, step.y));
    }

    private void Push(int index, int cost)
    {
        if (heapCount == heap.Length)
        {
            return;
        }
        int i = heapCount++;
        while (i > 0)
        {
            int parent = (i - 1) / 2;
            if (heapCosts[parent] <= cost)
            {
                break;
            }
            heap[i] = heap[parent];
            heapCosts[i] = heapCosts[parent];
            i = parent;
        }
        heap[i] = index;
        heapCosts[i] = cost;
    }

    private int Pop(out int cost)
    {
        int result = heap[0];
        cost = heapCosts[0];
        int last = heap[--heapCount];
        int lastCost = heapCosts[heapCount];
        int i = 0;
        while (true)
        {
            int child = i * 2 + 1;
            if (child >= heapCount)
            {
                break;
            }
            if (child + 1 < heapCount && heapCosts[child + 1] < heapCosts[child])
            {
                child++;
            }
            if (heapCosts[child] >= lastCost)
            {
                break;
            }
            heap[i] = heap[child];
            heapCosts[i] = heapCosts[child];
            i = child;
        }
        heap[i] = last;
        heapCosts[i] = lastCost;
        return result;
    }
}
