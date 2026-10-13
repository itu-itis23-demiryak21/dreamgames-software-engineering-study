using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Draws hints using the group finder, without controlling moves or explosions.
internal sealed class BoardHintPresenter
{
    private readonly CubeController[,] grid;
    private readonly int Columns;
    private readonly int Rows;
    private readonly BoardGroupFinder groupFinder;
    private readonly Func<CubeController, Sprite> GetItemSprite;
    private readonly Action<CubeController> RefreshItemImage;
    private readonly Func<Sprite[]> getRocketHints;
    private readonly Func<Sprite[]> getTntHints;
    private Sprite[] rocketHintSprites => getRocketHints();
    private Sprite[] tntHintSprites => getTntHints();

    public BoardHintPresenter(
        CubeController[,] grid, BoardGroupFinder groupFinder,
        Func<CubeController, Sprite> getItemSprite,
        Action<CubeController> refreshItemImage,
        Func<Sprite[]> getRocketHints, Func<Sprite[]> getTntHints)
    {
        this.grid = grid ?? throw new ArgumentNullException(nameof(grid));
        Columns = grid.GetLength(0);
        Rows = grid.GetLength(1);
        this.groupFinder = groupFinder ?? throw new ArgumentNullException(nameof(groupFinder));
        GetItemSprite = getItemSprite ?? throw new ArgumentNullException(nameof(getItemSprite));
        RefreshItemImage = refreshItemImage ?? throw new ArgumentNullException(nameof(refreshItemImage));
        this.getRocketHints = getRocketHints ?? throw new ArgumentNullException(nameof(getRocketHints));
        this.getTntHints = getTntHints ?? throw new ArgumentNullException(nameof(getTntHints));
    }

    public void UpdateGroupHints()
    {
        HashSet<CubeController> processed =
            new HashSet<CubeController>();

        for (int x = 0; x < Columns; x++)
        {
            for (int y = 0; y < Rows; y++)
            {
                CubeController item = grid[x, y];

                if (item == null)
                    continue;

                if (item.itemType != ItemType.Cube)
                {
                    RefreshItemImage(item);
                    continue;
                }

                if (processed.Contains(item))
                    continue;

                List<CubeController> group =
                    groupFinder.FindGroup(item, false);

                foreach (CubeController member in group)
                {
                    processed.Add(member);

                    Sprite sprite = GetItemSprite(member);

                    if (group.Count >= 6)
                    {
                        sprite = GetHintSprite(
                            tntHintSprites,
                            member.colorIndex,
                            sprite
                        );
                    }
                    else if (group.Count >= 4)
                    {
                        sprite = GetHintSprite(
                            rocketHintSprites,
                            member.colorIndex,
                            sprite
                        );
                    }

                    Image image = member.GetComponent<Image>();

                    image.enabled = true;
                    image.sprite = sprite;
                    image.preserveAspect = false;
                }
            }
        }
    }
    private static Sprite GetHintSprite(
        Sprite[] sprites,
        int colorIndex,
        Sprite fallback)
    {
        if (sprites == null ||
            colorIndex < 0 ||
            colorIndex >= sprites.Length ||
            sprites[colorIndex] == null)
        {
            return fallback;
        }

        return sprites[colorIndex];
    }
}
