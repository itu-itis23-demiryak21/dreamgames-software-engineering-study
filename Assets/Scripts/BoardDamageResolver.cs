using System.Collections.Generic;
using UnityEngine;

internal sealed class BlastContext
{
    public readonly HashSet<CubeController> DamagedItems = new HashSet<CubeController>();
    public readonly Dictionary<ChaliceBoxController, HashSet<Vector2Int>> BoxHits =
        new Dictionary<ChaliceBoxController, HashSet<Vector2Int>>();
}

internal sealed class BoardDamageResolver
{
    private readonly CubeController[,] grid;
    private readonly BoardGoals goals;
    private readonly BoardView view;
    private readonly BoardEffects boardEffects;
    private readonly ChaliceCollectionEffects chaliceCollectionEffects;
    private float CellSize => view.CellWidth;
    private static readonly Vector2Int[] directions =
    {
        Vector2Int.left, Vector2Int.right, Vector2Int.up, Vector2Int.down
    };

    public BoardDamageResolver(CubeController[,] grid, BoardGoals goals, BoardView view,
        BoardEffects effects, ChaliceCollectionEffects collectionEffects)
    {
        this.grid = grid;
        this.goals = goals;
        this.view = view;
        boardEffects = effects;
        chaliceCollectionEffects = collectionEffects;
    }

    public bool IsInsideGrid(int x, int y)
    {
        return x >= 0 && x < grid.GetLength(0) && y >= 0 && y < grid.GetLength(1);
    }

    public bool Contains(CubeController item)
    {
        return item != null && IsInsideGrid(item.x, item.y) && grid[item.x, item.y] == item;
    }

    public void DamageAdjacentObstacles(
        List<CubeController> group)
    {
        HashSet<CubeController> damagedVases =
            new HashSet<CubeController>();

        Dictionary<
            ChaliceBoxController,
            HashSet<CubeController>> boxNeighbors =
            new Dictionary<ChaliceBoxController, HashSet<CubeController>>();

        foreach (CubeController cube in group)
        {
            foreach (Vector2Int direction in directions)
            {
                int x = cube.x + direction.x;
                int y = cube.y + direction.y;

                if (!IsInsideGrid(x, y))
                    continue;

                CubeController neighbor = grid[x, y];

                if (neighbor == null)
                    continue;

                if (neighbor.LimitDamagePerSource)
                {
                    DamageLimitedItem(neighbor, damagedVases, DamageSource.AdjacentCubeBlast);
                }
                else if (neighbor.itemType == ItemType.ChaliceBox)
                {
                    ChaliceBoxController box =
                        neighbor.ChaliceBox;

                    if (!boxNeighbors.TryGetValue(
                        box,
                        out HashSet<CubeController> cubes))
                    {
                        cubes = new HashSet<CubeController>();
                        boxNeighbors.Add(box, cubes);
                    }

                    // A cube touching two box cells counts only once.
                    cubes.Add(cube);
                }
            }
        }

        foreach (var entry in boxNeighbors)
            ApplyBoxDamage(entry.Key, entry.Value.Count);
    }

    private void DamageLimitedItem(CubeController item,
        HashSet<CubeController> damagedItems, DamageSource source)
    {
        if (!damagedItems.Add(item)) return;
        DamageResult result = item.ReceiveDamage(source);
        if (result == DamageResult.Destroyed) RemoveItem(item);
        else if (result == DamageResult.Damaged) view.RefreshItemImage(item);
    }

    private void ApplyBoxDamage(
        ChaliceBoxController box,
        int amount)
    {
        if (box == null || box.IsCompleted)
            return;

        bool doorsWereOpen = box.AreDoorsOpen;
        Vector2 boxPosition =
            box.GetComponent<RectTransform>().anchoredPosition;

        int collected = box.ApplyBlastDamage(amount);
        goals.CollectChalices(collected);

        if (collected > 0 && chaliceCollectionEffects != null)
        {
            chaliceCollectionEffects.PlayCollection(
                box.transform.position,
                collected,
                CellSize);
        }

        if (!doorsWereOpen && box.AreDoorsOpen && boardEffects != null)
        {
            boardEffects.PlayChaliceDoorBurst(boxPosition, CellSize);
        }

        if (!box.IsCompleted)
            return;

        if (boardEffects != null)
        {
            boardEffects.PlayChaliceBaseBurst(boxPosition, CellSize);
        }

        for (int x = box.OriginX; x < box.OriginX + 2; x++)
        {
            for (int y = box.OriginY; y < box.OriginY + 2; y++)
            {
                CubeController cell = grid[x, y];

                if (cell != null && cell.ChaliceBox == box)
                {
                    grid[x, y] = null;

                    cell.gameObject.SetActive(false);
                    UnityEngine.Object.Destroy(cell.gameObject);
                }
            }
        }

        goals.CompleteBox();

        box.gameObject.SetActive(false);
        UnityEngine.Object.Destroy(box.gameObject);
    }

    public void ApplyBoxHits(BlastContext context)
    {
        foreach (var entry in context.BoxHits)
            ApplyBoxDamage(entry.Key, entry.Value.Count);
    }

    public void DamageCell(
        int x,
        int y,
        Queue<CubeController> pending,
        HashSet<CubeController> scheduled,
        BlastContext context)
    {
        if (!IsInsideGrid(x, y))
            return;

        CubeController item = grid[x, y];

        if (item == null)
            return;

        // Polymorphic dispatch: item behavior decides its response.
        DamageResult result;
        if (item.LimitDamagePerSource)
        {
            // One hit per source, even where combo rocket paths intersect.
            DamageLimitedItem(item, context.DamagedItems, DamageSource.SpecialExplosion);
            return;
        }

        result = item.ReceiveDamage(DamageSource.SpecialExplosion);
        if (result == DamageResult.TriggerSpecial)
        {
            if (scheduled.Add(item)) pending.Enqueue(item);
            return;
        }

        if (result == DamageResult.SharedBox)
        {
            ChaliceBoxController box = item.ChaliceBox;

            if (!context.BoxHits.TryGetValue(
                box,
                out HashSet<Vector2Int> cells))
            {
                cells = new HashSet<Vector2Int>();
                context.BoxHits.Add(box, cells);
            }

            cells.Add(new Vector2Int(x, y));
            return;
        }

        if (result != DamageResult.Destroyed) return;

        RemoveItem(item);
    }

    public void RemoveItem(CubeController item)
    {
        if (item == null ||
            !IsInsideGrid(item.x, item.y) ||
            grid[item.x, item.y] != item ||
            item.itemType == ItemType.ChaliceBox)
        {
            return;
        }

        grid[item.x, item.y] = null;

        goals.RemoveItem(item.itemType);

        if (boardEffects != null)
        {
            RectTransform itemRect = item.GetComponent<RectTransform>();
            Vector2 position = itemRect.anchoredPosition;

            switch (item.itemType)
            {
                case ItemType.Cube:
                    boardEffects.PlayCubeBurst(position, item.colorIndex, CellSize);
                    break;

                case ItemType.Stone:
                    boardEffects.PlayStoneBurst(position, CellSize);
                    break;

                case ItemType.Vase:
                    boardEffects.PlayVaseBurst(position, CellSize);
                    break;
            }
        }

        item.gameObject.SetActive(false);
        UnityEngine.Object.Destroy(item.gameObject);
    }

}
