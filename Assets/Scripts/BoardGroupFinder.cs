using System;
using System.Collections.Generic;
using UnityEngine;

// Finds connected groups in the live board; never caches outdated results.
internal sealed class BoardGroupFinder
{
    private readonly CubeController[,] grid;
    private readonly Vector2Int[] directions =
    {
        Vector2Int.left, Vector2Int.right, Vector2Int.up, Vector2Int.down
    };

    public BoardGroupFinder(CubeController[,] grid)
    {
        this.grid = grid ?? throw new ArgumentNullException(nameof(grid));
    }

    private bool IsInsideGrid(int x, int y)
    {
        return x >= 0 && x < grid.GetLength(0) &&
               y >= 0 && y < grid.GetLength(1);
    }

    public List<CubeController> FindGroup(
        CubeController start,
        bool specialGroup)
    {
        List<CubeController> result =
            new List<CubeController>();

        if (start == null || !IsInsideGrid(start.x, start.y) || grid[start.x, start.y] != start ||
            (specialGroup ? !start.IsSpecial : start.itemType != ItemType.Cube))
            return result;

        Queue<CubeController> pending =
            new Queue<CubeController>();

        HashSet<CubeController> visited =
            new HashSet<CubeController>();

        pending.Enqueue(start);
        visited.Add(start);

        while (pending.Count > 0)
        {
            CubeController item = pending.Dequeue();
            result.Add(item);

            foreach (Vector2Int direction in directions)
            {
                int x = item.x + direction.x;
                int y = item.y + direction.y;

                if (!IsInsideGrid(x, y))
                    continue;

                CubeController next = grid[x, y];

                if (next == null ||
                    next.IsObstacle ||
                    visited.Contains(next))
                {
                    continue;
                }

                bool matches = specialGroup
                    ? next.IsSpecial
                    : next.itemType == ItemType.Cube &&
                      next.colorIndex == start.colorIndex;

                if (!matches)
                    continue;

                visited.Add(next);
                pending.Enqueue(next);
            }
        }

        return result;
    }
}
