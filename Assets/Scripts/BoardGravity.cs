using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Resolves vertical gravity between fixed obstacles, then refills from above.
// Creation and rendering are supplied by the board builder and view.
internal sealed class BoardGravity
{
    private readonly CubeController[,] grid;
    private readonly int Columns;
    private readonly int Rows;
    private readonly Func<int, int, string, CubeController> CreateItem;
    private readonly Func<int, int, Vector2> GetCellPosition;
    private readonly Action<CubeController> RefreshItemImage;
    private const float FallDuration = 0.25f;

    public BoardGravity(
        CubeController[,] grid,
        Func<int, int, string, CubeController> createItem,
        Func<int, int, Vector2> getCellPosition,
        Action<CubeController> refreshItemImage)
    {
        this.grid = grid ?? throw new ArgumentNullException(nameof(grid));
        Columns = grid.GetLength(0);
        Rows = grid.GetLength(1);
        CreateItem = createItem ?? throw new ArgumentNullException(nameof(createItem));
        GetCellPosition = getCellPosition ?? throw new ArgumentNullException(nameof(getCellPosition));
        RefreshItemImage = refreshItemImage ?? throw new ArgumentNullException(nameof(refreshItemImage));
    }

    private void ApplyGravity()
    {
        for (int x = 0; x < Columns; x++)
        {
            int targetY = 0;

            for (int y = 0; y < Rows; y++)
            {
                CubeController item = grid[x, y];

                if (item == null)
                    continue;

                if (!item.CanFall)
                {
                    targetY = y + 1;
                    continue;
                }

                if (y != targetY)
                {
                    grid[x, y] = null;
                    grid[x, targetY] = item;

                    item.MoveToRow(targetY);

                    item.gameObject.name =
                        $"{item.itemType}_{x}_{targetY}";
                }

                targetY++;
            }
        }
    }

    public IEnumerator AnimateFallAndRefill()
    {
        Dictionary<CubeController, Vector2> starts =
            new Dictionary<CubeController, Vector2>();

        for (int x = 0; x < Columns; x++)
        {
            for (int y = 0; y < Rows; y++)
            {
                CubeController item = grid[x, y];

                if (item != null)
                {
                    starts[item] = item
                        .GetComponent<RectTransform>()
                        .anchoredPosition;
                }
            }
        }

        ApplyGravity();

        for (int x = 0; x < Columns; x++)
        {
            int lowestReachableY = 0;

            for (int y = Rows - 1; y >= 0; y--)
            {
                CubeController item = grid[x, y];

                if (item != null && !item.CanFall)
                {
                    lowestReachableY = y + 1;
                    break;
                }
            }

            int spawnOffset = 0;

            for (int y = lowestReachableY; y < Rows; y++)
            {
                if (grid[x, y] != null)
                    continue;

                CubeController item =
                    CreateItem(x, y, "rand");

                Vector2 spawn =
                    GetCellPosition(x, Rows + spawnOffset);

                item.GetComponent<RectTransform>()
                    .anchoredPosition = spawn;

                starts[item] = spawn;
                spawnOffset++;
            }
        }

        foreach (var entry in starts)
        {
            if (entry.Key == null)
                continue;

            entry.Key.GetComponent<RectTransform>()
                .anchoredPosition = entry.Value;

            RefreshItemImage(entry.Key);
        }

        float elapsed = 0f;

        while (elapsed < FallDuration)
        {
            elapsed += Time.deltaTime;

            float progress =
                Mathf.Clamp01(elapsed / FallDuration);

            progress *= progress;

            foreach (var entry in starts)
            {
                CubeController item = entry.Key;

                if (item != null)
                {
                    item.GetComponent<RectTransform>()
                        .anchoredPosition = Vector2.Lerp(
                            entry.Value,
                            GetCellPosition(item.x, item.y),
                            progress
                        );
                }
            }

            yield return null;
        }

        foreach (var entry in starts)
        {
            if (entry.Key != null)
            {
                entry.Key.GetComponent<RectTransform>()
                    .anchoredPosition = GetCellPosition(
                        entry.Key.x,
                        entry.Key.y
                    );
            }
        }
    }

}
