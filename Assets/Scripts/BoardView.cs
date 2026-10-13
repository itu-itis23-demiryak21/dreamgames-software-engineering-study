using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

internal sealed class BoardView
{
    private readonly Transform transform;
    private readonly BoardAssets assets;
    private readonly BoardEffects boardEffects;
    private readonly int Columns;
    private readonly int Rows;
    private readonly float CellSize;
    private readonly float CubeSize;
    private const float GatherDuration = 0.2f;
    private const float RocketStepDuration = 0.04f;

    public float CellWidth => CellSize;

    public BoardView(Transform transform, BoardAssets assets, BoardEffects effects, int columns, int rows)
    {
        this.transform = transform;
        this.assets = assets;
        boardEffects = effects;
        Columns = columns;
        Rows = rows;
        CellSize = 880f / Mathf.Max(columns, rows);
        CubeSize = CellSize * 100f / 110f;
        RectTransform boardRect = transform.GetComponent<RectTransform>();
        boardRect.sizeDelta = new Vector2(columns * CellSize, rows * CellSize);
        if (transform.parent != null)
        {
            RectTransform frame = transform.parent.GetComponent<RectTransform>();
            if (frame != null) frame.sizeDelta = boardRect.sizeDelta + Vector2.one * 80f;
        }
    }

    public CubeController CreateCell(int x, int y)
    {
        GameObject itemObject = UnityEngine.Object.Instantiate(assets.cubePrefab, transform);
        RectTransform rect = itemObject.GetComponent<RectTransform>();
        SetCenteredRect(rect, Vector2.one * CubeSize);
        rect.anchoredPosition = GetCellPosition(x, y);
        return itemObject.GetComponent<CubeController>();
    }

    public ChaliceBoxController CreateBox(int originX, int originY)
    {
        GameObject boxObject = new GameObject($"ChaliceBox_{originX}_{originY}",
            typeof(RectTransform), typeof(ChaliceBoxController));
        boxObject.layer = transform.gameObject.layer;
        boxObject.transform.SetParent(transform, false);
        RectTransform rect = boxObject.GetComponent<RectTransform>();
        SetCenteredRect(rect, Vector2.one * (CellSize + CubeSize));
        rect.anchoredPosition = GetCellPosition(originX, originY) + Vector2.one * CellSize * 0.5f;
        Image background = CreateBoxImage(rect, "Background", assets.chaliceBoxBackgroundSprite, 1f);
        Image doors = CreateBoxImage(rect, "Doors", assets.chaliceBoxDoorsSprite, 1f);
        Image chalice = CreateBoxImage(rect, "Chalice", assets.chaliceSprite, 0.6f);
        ChaliceBoxController box = boxObject.GetComponent<ChaliceBoxController>();
        box.Initialize(originX, originY, background, doors, chalice);
        return box;
    }

    private Image CreateBoxImage(
        RectTransform parent,
        string objectName,
        Sprite sprite,
        float sizeMultiplier)
    {
        GameObject imageObject = new GameObject(
            objectName,
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image)
        );

        imageObject.layer = transform.gameObject.layer;
        imageObject.transform.SetParent(parent, false);

        RectTransform rect =
            imageObject.GetComponent<RectTransform>();

        SetCenteredRect(
            rect,
            parent.sizeDelta * sizeMultiplier
        );

        rect.anchoredPosition = Vector2.zero;

        Image image = imageObject.GetComponent<Image>();

        image.sprite = sprite;
        image.preserveAspect = true;
        image.raycastTarget = false;

        return image;
    }

    private void SetCenteredRect(
        RectTransform rect,
        Vector2 size)
    {
        rect.anchorMin = Vector2.one * 0.5f;
        rect.anchorMax = Vector2.one * 0.5f;
        rect.pivot = Vector2.one * 0.5f;
        rect.localScale = Vector3.one;
        rect.sizeDelta = size;
    }

    public IEnumerator GatherItems(
        List<CubeController> items,
        Vector2 target,
        CubeController clickedItem)
    {
        Vector2[] starts = new Vector2[items.Count];

        for (int i = 0; i < items.Count; i++)
        {
            starts[i] = items[i]
                .GetComponent<RectTransform>()
                .anchoredPosition;
        }

        if (clickedItem != null)
            clickedItem.transform.SetAsLastSibling();

        float elapsed = 0f;

        while (elapsed < GatherDuration)
        {
            elapsed += Time.deltaTime;

            float progress = Mathf.SmoothStep(
                0f,
                1f,
                Mathf.Clamp01(elapsed / GatherDuration)
            );

            for (int i = 0; i < items.Count; i++)
            {
                if (items[i] != null)
                {
                    items[i].GetComponent<RectTransform>()
                        .anchoredPosition = Vector2.Lerp(
                            starts[i],
                            target,
                            progress
                        );
                }
            }

            yield return null;
        }

        foreach (CubeController item in items)
        {
            if (item != null)
            {
                item.GetComponent<RectTransform>()
                    .anchoredPosition = target;
            }
        }
    }

    private RectTransform CreateRocketPart(
        Sprite sprite,
        string objectName)
    {
        GameObject partObject = new GameObject(
            objectName,
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image)
        );

        partObject.layer = transform.gameObject.layer;
        partObject.transform.SetParent(transform, false);

        RectTransform rect =
            partObject.GetComponent<RectTransform>();

        float longest =
            Mathf.Max(sprite.rect.width, sprite.rect.height);

        SetCenteredRect(
            rect,
            new Vector2(
                sprite.rect.width / longest * CubeSize,
                sprite.rect.height / longest * CubeSize
            )
        );

        Image image = partObject.GetComponent<Image>();

        image.sprite = sprite;
        image.preserveAspect = true;
        image.raycastTarget = false;

        rect.SetAsLastSibling();

        return rect;
    }

    public IEnumerator AnimateRocket(
        int centerX,
        int centerY,
        bool horizontal,
        Action<int, int> damageCell)
    {
        RectTransform negative = CreateRocketPart(
            horizontal ? assets.rocketPartLeft : assets.rocketPartBottom,
            horizontal ? "RocketLeft" : "RocketBottom"
        );

        RectTransform positive = CreateRocketPart(
            horizontal ? assets.rocketPartRight : assets.rocketPartTop,
            horizontal ? "RocketRight" : "RocketTop"
        );

        Vector2 center =
            GetCellPosition(centerX, centerY);

        Vector2 axis =
            horizontal ? Vector2.right : Vector2.up;

        float negativeOffset = horizontal
            ? negative.sizeDelta.x * 0.5f
            : negative.sizeDelta.y * 0.5f;

        float positiveOffset = horizontal
            ? positive.sizeDelta.x * 0.5f
            : positive.sizeDelta.y * 0.5f;

        negative.anchoredPosition =
            center - axis * negativeOffset;

        positive.anchoredPosition =
            center + axis * positiveOffset;

        if (boardEffects != null)
        {
            boardEffects.StartRocketTrail(negative, -axis, CellSize);
            boardEffects.StartRocketTrail(positive, axis, CellSize);
        }

        int maximumDistance = horizontal
            ? Mathf.Max(centerX, Columns - 1 - centerX)
            : Mathf.Max(centerY, Rows - 1 - centerY);

        for (int distance = 1;
             distance <= maximumDistance + 1;
             distance++)
        {
            float elapsed = 0f;

            while (elapsed < RocketStepDuration)
            {
                elapsed += Time.deltaTime;

                float progress =
                    Mathf.Clamp01(elapsed / RocketStepDuration);

                float travel =
                    (distance - 1 + progress) * CellSize;

                negative.anchoredPosition =
                    center - axis * (negativeOffset + travel);

                positive.anchoredPosition =
                    center + axis * (positiveOffset + travel);

                yield return null;
            }

            if (horizontal)
            {
                damageCell(centerX - distance, centerY);

                damageCell(centerX + distance, centerY);
            }
            else
            {
                damageCell(centerX, centerY - distance);

                damageCell(centerX, centerY + distance);
            }
        }

        UnityEngine.Object.Destroy(negative.gameObject);
        UnityEngine.Object.Destroy(positive.gameObject);
    }

    public void RefreshItemImage(CubeController item)
    {
        Image image = item.GetComponent<Image>();

        // Box cells reserve grid positions but have no separate visuals.
        image.enabled =
            item.itemType != ItemType.ChaliceBox;

        if (!image.enabled)
        {
            image.raycastTarget = false;
            return;
        }

        image.sprite = GetItemSprite(item);
        image.preserveAspect =
            item.itemType != ItemType.Cube;
    }

    public Sprite GetItemSprite(CubeController item)
    {
        switch (item.itemType)
        {
            case ItemType.HorizontalRocket:
                return assets.horizontalRocketSprite;

            case ItemType.VerticalRocket:
                return assets.verticalRocketSprite;

            case ItemType.TNT:
                return assets.tntSprite;

            case ItemType.Stone:
                return assets.stoneSprite;

            case ItemType.Vase:
                return item.HitPoints >= 2
                    ? assets.vaseSprite
                    : assets.damagedVaseSprite;

            case ItemType.ChaliceBox:
                return null;

            default:
                return assets.cubeSprites[item.colorIndex];
        }
    }

    public Vector2 GetCellPosition(int x, int y)
    {
        return new Vector2(
            (x - (Columns - 1) * 0.5f) * CellSize,
            (y - (Rows - 1) * 0.5f) * CellSize
        );
    }

}

// Snapshot of Inspector references; constructed by the controller, never attached to a scene.
internal sealed class BoardAssets
{
    public readonly GameObject cubePrefab;
    public readonly Sprite[] cubeSprites;
    public readonly Sprite horizontalRocketSprite;
    public readonly Sprite verticalRocketSprite;
    public readonly Sprite tntSprite;
    public readonly Sprite stoneSprite;
    public readonly Sprite vaseSprite;
    public readonly Sprite damagedVaseSprite;
    public readonly Sprite chaliceBoxBackgroundSprite;
    public readonly Sprite chaliceBoxDoorsSprite;
    public readonly Sprite chaliceSprite;
    public readonly Sprite rocketPartLeft;
    public readonly Sprite rocketPartRight;
    public readonly Sprite rocketPartTop;
    public readonly Sprite rocketPartBottom;
    public BoardAssets(
        GameObject cubePrefab,
        Sprite[] cubeSprites,
        Sprite horizontalRocketSprite,
        Sprite verticalRocketSprite,
        Sprite tntSprite,
        Sprite stoneSprite,
        Sprite vaseSprite,
        Sprite damagedVaseSprite,
        Sprite chaliceBoxBackgroundSprite,
        Sprite chaliceBoxDoorsSprite,
        Sprite chaliceSprite,
        Sprite rocketPartLeft,
        Sprite rocketPartRight,
        Sprite rocketPartTop,
        Sprite rocketPartBottom)
    {
        this.cubePrefab = cubePrefab;
        this.cubeSprites = cubeSprites;
        this.horizontalRocketSprite = horizontalRocketSprite;
        this.verticalRocketSprite = verticalRocketSprite;
        this.tntSprite = tntSprite;
        this.stoneSprite = stoneSprite;
        this.vaseSprite = vaseSprite;
        this.damagedVaseSprite = damagedVaseSprite;
        this.chaliceBoxBackgroundSprite = chaliceBoxBackgroundSprite;
        this.chaliceBoxDoorsSprite = chaliceBoxDoorsSprite;
        this.chaliceSprite = chaliceSprite;
        this.rocketPartLeft = rocketPartLeft;
        this.rocketPartRight = rocketPartRight;
        this.rocketPartTop = rocketPartTop;
        this.rocketPartBottom = rocketPartBottom;
    }
}
