using UnityEngine;
using UnityEngine.UI;

internal sealed class BoardBuilder
{
    private readonly BoardController owner;
    private readonly BoardView view;
    private readonly BoardGoals goals;
    private readonly CubeController[,] grid;
    private readonly int Columns;

    public BoardBuilder(BoardController owner, BoardView view,
        BoardGoals goals, CubeController[,] grid)
    {
        this.owner = owner;
        this.view = view;
        this.goals = goals;
        this.grid = grid;
        Columns = grid.GetLength(0);
    }

    public void Populate(LevelData level)
    {
        for (int i = 0; i < level.grid.Length; i++)
            if (!IsBoxCode(level.grid[i])) CreateItem(i % Columns, i / Columns, level.grid[i]);
        for (int i = 0; i < level.grid.Length; i++)
            if (level.grid[i] == "cbBL") CreateChaliceBox(i % Columns, i / Columns);
    }

    public static bool ValidateReferences(BoardController owner, BoardAssets assets)
    {
        if (owner.GetComponent<RectTransform>() == null)
        {
            Debug.LogError("Board requires a RectTransform.");
            return false;
        }

        if (assets.cubePrefab == null ||
            assets.cubePrefab.GetComponent<CubeController>() == null ||
            assets.cubePrefab.GetComponent<RectTransform>() == null ||
            assets.cubePrefab.GetComponent<Image>() == null)
        {
            Debug.LogError(
                "Assign a Cube Prefab with CubeController, RectTransform and Image."
            );
            return false;
        }

        if (assets.cubeSprites == null || assets.cubeSprites.Length != 4)
        {
            Debug.LogError("Assign exactly four default cube sprites.");
            return false;
        }

        foreach (Sprite sprite in assets.cubeSprites)
        {
            if (sprite == null)
            {
                Debug.LogError("A default cube sprite is missing.");
                return false;
            }
        }

        if (assets.horizontalRocketSprite == null ||
            assets.verticalRocketSprite == null ||
            assets.tntSprite == null ||
            assets.stoneSprite == null ||
            assets.rocketPartLeft == null ||
            assets.rocketPartRight == null ||
            assets.rocketPartTop == null ||
            assets.rocketPartBottom == null)
        {
            Debug.LogError(
                "A special item, stone or rocket part sprite is missing."
            );
            return false;
        }

        return true;
    }

    public static bool ValidateLevelItems(LevelData level, BoardAssets assets)
    {
        bool needsVases = false;
        bool needsBoxes = false;

        for (int i = 0; i < level.grid.Length; i++)
        {
            string code = level.grid[i];

            if (!IsSupportedCode(code))
            {
                Debug.LogError($"Unsupported item code: {code}");
                return false;
            }

            needsVases |= code == "v";
            needsBoxes |= IsBoxCode(code);

            if (!IsBoxCode(code))
                continue;

            int x = i % level.grid_width;
            int y = i / level.grid_width;

            int originX = x;
            int originY = y;

            if (code == "cbBR" || code == "cbTR")
                originX--;

            if (code == "cbTL" || code == "cbTR")
                originY--;

            if (!HasBoxLayout(level, originX, originY))
            {
                Debug.LogError(
                    $"Invalid chalice box layout near ({x}, {y})."
                );
                return false;
            }
        }

        if (needsVases &&
            (assets.vaseSprite == null || assets.damagedVaseSprite == null))
        {
            Debug.LogError("Assign both vase sprites.");
            return false;
        }

        if (needsBoxes &&
            (assets.chaliceBoxBackgroundSprite == null ||
             assets.chaliceBoxDoorsSprite == null ||
             assets.chaliceSprite == null))
        {
            Debug.LogError("Assign all three chalice box sprites.");
            return false;
        }

        return true;
    }

    private static bool HasBoxLayout(LevelData level, int x, int y)
    {
        int width = level.grid_width;

        if (x < 0 || y < 0 ||
            x + 1 >= width || y + 1 >= level.grid_height)
        {
            return false;
        }

        return level.grid[y * width + x] == "cbBL" &&
               level.grid[y * width + x + 1] == "cbBR" &&
               level.grid[(y + 1) * width + x] == "cbTL" &&
               level.grid[(y + 1) * width + x + 1] == "cbTR";
    }

    private static bool IsBoxCode(string code)
    {
        return code == "cbBL" ||
               code == "cbBR" ||
               code == "cbTL" ||
               code == "cbTR";
    }

    private static bool IsSupportedCode(string code)
    {
        switch (code)
        {
            case "b":
            case "g":
            case "r":
            case "y":
            case "rand":
            case "hro":
            case "vro":
            case "t":
            case "s":
            case "v":
            case "cbBL":
            case "cbBR":
            case "cbTL":
            case "cbTR":
                return true;

            default:
                return false;
        }
    }

    public CubeController CreateItem(int x, int y, string code)
    {
        ItemType type = ItemType.Cube;
        int color = -1;

        switch (code)
        {
            case "b":
                color = 0;
                break;

            case "g":
                color = 1;
                break;

            case "r":
                color = 2;
                break;

            case "y":
                color = 3;
                break;

            case "rand":
                color = Random.Range(0, 4);
                break;

            case "hro":
                type = ItemType.HorizontalRocket;
                break;

            case "vro":
                type = ItemType.VerticalRocket;
                break;

            case "t":
                type = ItemType.TNT;
                break;

            case "s":
                type = ItemType.Stone;

                break;

            case "v":
                type = ItemType.Vase;
                break;

            default:
                throw new System.ArgumentException($"Cannot create a single item from code: {code}", nameof(code));
        }

        CubeController item = view.CreateCell(x, y);
        item.Initialize(owner, x, y, type, color);

        item.gameObject.name = $"{item.itemType}_{x}_{y}";
        grid[x, y] = item;
        goals.RegisterItem(type);

        view.RefreshItemImage(item);

        return item;
    }

    private void CreateChaliceBox(int originX, int originY)
    {
        ChaliceBoxController box = view.CreateBox(originX, originY);
        goals.RegisterBox(box.RemainingChalices);
        for (int x = originX; x < originX + 2; x++)
        {
            for (int y = originY; y < originY + 2; y++)
            {
                CubeController cell = view.CreateCell(x, y);
                cell.Initialize(owner, x, y, ItemType.ChaliceBox);
                cell.AssignChaliceBox(box);
                cell.gameObject.name = $"ChaliceBoxCell_{x}_{y}";
                grid[x, y] = cell;
                view.RefreshItemImage(cell);
            }
        }
    }
}
