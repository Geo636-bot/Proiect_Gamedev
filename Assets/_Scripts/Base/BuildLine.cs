using System.Collections.Generic;
using UnityEngine;

// the line the player draws
public class BuildLine
{
    private const int CornerDistance = 2; // sideways cells that make a corner

    private readonly List<Vector2Int> corners = new List<Vector2Int>();
    private Vector2Int end;
    private bool alongX;

    public void Start(Vector2Int cell)
    {
        corners.Clear();
        corners.Add(cell);
        end = cell;
    }

    public void Follow(Vector2Int mouse)
    {
        Vector2Int start = corners[0];
        bool isBackAtStart = Mathf.Max(Mathf.Abs(mouse.x - start.x), Mathf.Abs(mouse.y - start.y)) <= 1;
        if (corners.Count >= 3 && isBackAtStart)
        {
            mouse = start; // close the ring
        }
        if (corners.Count == 1 && end == start)
        {
            alongX = Mathf.Abs(mouse.x - start.x) >= Mathf.Abs(mouse.y - start.y);
        }

        for (int i = 0; i < 6; i++)
        {
            Vector2Int from = corners[corners.Count - 1];
            Vector2Int way = mouse - from;
            int along = alongX ? way.x : way.y;
            int aside = alongX ? way.y : way.x;
            Vector2Int tip = from + (alongX ? new Vector2Int(along, 0) : new Vector2Int(0, along));
            if (Mathf.Abs(aside) < CornerDistance)
            {
                if (along != 0 || corners.Count == 1)
                {
                    end = tip;
                    return;
                }
                corners.RemoveAt(corners.Count - 1); // went back
            }
            else if (Mathf.Abs(along) >= CornerDistance)
            {
                corners.Add(tip);
            }
            else if (corners.Count > 1)
            {
                corners.RemoveAt(corners.Count - 1); // too short for a corner
            }
            alongX = !alongX;
        }
        end = corners[corners.Count - 1];
    }

    // every cell once, in drawing order
    public void GetCells(List<Vector2Int> cells)
    {
        cells.Clear();
        cells.Add(corners[0]);
        for (int i = 1; i < corners.Count; i++)
        {
            AddStraight(cells, corners[i - 1], corners[i]);
        }
        AddStraight(cells, corners[corners.Count - 1], end);
    }

    private static void AddStraight(List<Vector2Int> cells, Vector2Int from, Vector2Int to)
    {
        Vector2Int step = new Vector2Int(System.Math.Sign(to.x - from.x), System.Math.Sign(to.y - from.y));
        int count = Mathf.Max(Mathf.Abs(to.x - from.x), Mathf.Abs(to.y - from.y));
        for (int i = 1; i <= count; i++)
        {
            Vector2Int cell = from + step * i;
            if (!cells.Contains(cell))
            {
                cells.Add(cell);
            }
        }
    }
}
