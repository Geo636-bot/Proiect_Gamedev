using UnityEngine;

// shared paths to fire and player
public class MonsterPaths : MonoBehaviour
{
    [Header("What a wall counts (tenths of a cell for one health)")]
    [SerializeField] private float aroundFactor = 5f;
    [SerializeField] private float throughFactor = 0.3f;

    [SerializeField] private float refreshTime = 0.2f;
    [SerializeField, Min(1)] private int lookAhead = 4; // in cells

    [Header("Straight over open ground")]
    [SerializeField] private float maxStraight = 9f;
    [SerializeField] private float minGain = 4.5f; // least cost saved per metre
    [SerializeField] private float halfWidth = 0.5f; // of a monster body

    public static MonsterPaths Current { get; private set; }

    private BaseGrid grid;
    private Transform player;
    private PathField fireAround;
    private PathField fireThrough;
    private PathField playerAround;
    private PathField playerThrough;
    private Vector2Int playerCell = new Vector2Int(-1, -1);
    private float nextRefreshTime;
    private bool isGridNew = true;
    private int waiting; // fields left to compute

    void Awake()
    {
        Current = this;
    }

    public void Initialize(BaseGrid targetGrid, Transform targetPlayer)
    {
        grid = targetGrid;
        player = targetPlayer;
        fireAround = new PathField(grid, aroundFactor);
        fireThrough = new PathField(grid, throughFactor);
        playerAround = new PathField(grid, aroundFactor);
        playerThrough = new PathField(grid, throughFactor);
        grid.Changed += OnGridChanged;
    }

    void OnDestroy()
    {
        if (grid != null)
        {
            grid.Changed -= OnGridChanged;
        }
        if (Current == this)
        {
            Current = null;
        }
    }

    private void OnGridChanged()
    {
        isGridNew = true;
    }

    void FixedUpdate()
    {
        if (grid == null || Monster.Alive.Count == 0)
        {
            return; // no monster needs a path
        }
        if (waiting > 0)
        {
            ComputeNext(waiting);
            waiting--;
            return;
        }

        Vector2Int cell = grid.StandingCell(player.position);
        if (Time.time >= nextRefreshTime && (isGridNew || cell != playerCell))
        {
            nextRefreshTime = Time.time + refreshTime;
            waiting = isGridNew ? 4 : 2;
            isGridNew = false;
            playerCell = cell;
        }
    }

    private void ComputeNext(int number)
    {
        Vector2Int fireCell = new Vector2Int(BaseGrid.Half, BaseGrid.Half);
        switch (number)
        {
            case 4:
                fireAround.Compute(fireCell, 1);
                break;
            case 3:
                fireThrough.Compute(fireCell, 1);
                break;
            case 2:
                playerAround.Compute(playerCell, 0);
                break;
            default:
                playerThrough.Compute(playerCell, 0);
                break;
        }
    }

    public int CostTo(bool isPlayer, bool breaksThrough, Vector3 position)
    {
        return Field(isPlayer, breaksThrough).CostAt(grid.StandingCell(position));
    }

    // next point and wall to break
    public Vector3 NextPoint(bool isPlayer, bool breaksThrough, Vector3 position, Vector3 target, out Structure wall)
    {
        wall = null;
        if (IsFarAway(position) || IsFarAway(target))
        {
            return target; // no walls out there
        }

        PathField field = Field(isPlayer, breaksThrough);
        Vector2Int cell = grid.StandingCell(position);
        if (TryGoStraight(field, field.CostAt(cell), position, target, out Vector3 point))
        {
            return point;
        }

        point = target;
        for (int i = 0; i < lookAhead; i++)
        {
            Vector2Int next = field.NextOf(cell);
            if (next == cell)
            {
                return i == 0 || field.CostAt(cell) == 0 ? target : point;
            }

            Structure structure = grid.Get(next);
            if (structure != null && structure.Blocks && !structure.IsOpen)
            {
                if (i <= 1)
                {
                    wall = structure;
                    return structure.transform.position;
                }
                return point;
            }
            if (i > 0 && !IsStraight(position, BaseGrid.CenterOf(next)))
            {
                return point;
            }
            point = BaseGrid.CenterOf(next);
            cell = next;
        }
        return point;
    }

    private static bool IsFarAway(Vector3 position)
    {
        Vector2Int cell = BaseGrid.CellAt(position);
        return BaseGrid.Clamp(cell) != cell;
    }

    // straight if free and shorter
    private bool TryGoStraight(PathField field, int cost, Vector3 from, Vector3 target, out Vector3 point)
    {
        Vector3 way = target - from;
        way.y = 0f;
        for (float distance = Mathf.Min(way.magnitude, maxStraight); distance > 2f; distance -= 2.5f)
        {
            point = from + way.normalized * distance;
            if (cost - field.CostAt(BaseGrid.CellAt(point)) > distance * minGain && IsStraight(from, point))
            {
                return true;
            }
        }
        point = target;
        return false;
    }

    private PathField Field(bool isPlayer, bool breaksThrough)
    {
        return isPlayer ? (breaksThrough ? playerThrough : playerAround) : (breaksThrough ? fireThrough : fireAround);
    }

    // free for a whole body
    private bool IsStraight(Vector3 from, Vector3 to)
    {
        Vector3 way = to - from;
        way.y = 0f;
        Vector3 side = Vector3.Cross(Vector3.up, way.normalized) * halfWidth;
        int samples = Mathf.CeilToInt(way.magnitude / 0.5f);
        for (int i = 1; i <= samples; i++)
        {
            Vector3 place = from + way * ((float)i / samples);
            if (grid.IsSolid(BaseGrid.CellAt(place + side)) || grid.IsSolid(BaseGrid.CellAt(place - side)))
            {
                return false;
            }
        }
        return true;
    }
}
