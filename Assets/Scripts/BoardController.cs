using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

// Scene entry point: owns level lifecycle and move ordering, not individual item rules.
public class BoardController : MonoBehaviour
{
    [SerializeField] private GameObject cubePrefab;

    [SerializeField] private TMP_Text movesText;
    [SerializeField] private FailPanelController failPanel;
    [SerializeField] private WinController winController;

    [SerializeField] private Sprite[] cubeSprites;
    [SerializeField] private Sprite[] rocketHintSprites;
    [SerializeField] private Sprite[] tntHintSprites;

    [SerializeField] private Sprite horizontalRocketSprite;
    [SerializeField] private Sprite verticalRocketSprite;
    [SerializeField] private Sprite tntSprite;
    [SerializeField] private Sprite stoneSprite;

    [SerializeField] private Sprite vaseSprite;
    [SerializeField] private Sprite damagedVaseSprite;

    [SerializeField] private Sprite chaliceBoxBackgroundSprite;
    [SerializeField] private Sprite chaliceBoxDoorsSprite;
    [SerializeField] private Sprite chaliceSprite;

    [SerializeField] private Sprite rocketPartLeft;
    [SerializeField] private Sprite rocketPartRight;
    [SerializeField] private Sprite rocketPartTop;
    [SerializeField] private Sprite rocketPartBottom;

    [Range(1, 10)]
    [SerializeField] private int levelNumber = 1;

    public int RemainingStones => goals != null ? goals.Stones : 0;
    public int RemainingVases => goals != null ? goals.Vases : 0;
    public int RemainingChalices => goals != null ? goals.Chalices : 0;
    public bool IsInitialized { get; private set; }

    private int remainingMoves;
    private bool isBusy;
    private bool levelEnded;
    private BoardGoals goals;
    private BoardView view;
    private BoardGravity gravity;
    private BoardGroupFinder groups;
    private BoardHintPresenter hints;
    private BoardDamageResolver damage;
    private BoardExplosionResolver explosions;

    private void Start()
    {
        if (LevelProgress.IsFinished)
        {
            SceneManager.LoadScene("MainScene");
            return;
        }

        BoardAssets assets = CreateAssets();
        if (!BoardBuilder.ValidateReferences(this, assets)) return;
        if (movesText == null || failPanel == null || winController == null)
        {
            Debug.LogError("Assign Moves Text, Fail Panel and Win Controller on the board.");
            return;
        }

        levelNumber = LevelProgress.CurrentLevel;
        LevelData level = LevelLoader.LoadLevel(levelNumber);
        if (level == null || !BoardBuilder.ValidateLevelItems(level, assets)) return;

        remainingMoves = level.move_count;
        CubeController[,] grid = new CubeController[level.grid_width, level.grid_height];
        goals = new BoardGoals();
        BoardEffects effects = GetComponent<BoardEffects>();
        view = new BoardView(transform, assets, effects, level.grid_width, level.grid_height);
        BoardBuilder builder = new BoardBuilder(this, view, goals, grid);
        groups = new BoardGroupFinder(grid);
        hints = new BoardHintPresenter(grid, groups, view.GetItemSprite, view.RefreshItemImage,
            () => rocketHintSprites, () => tntHintSprites);
        damage = new BoardDamageResolver(grid, goals, view, effects, GetComponent<ChaliceCollectionEffects>());
        explosions = new BoardExplosionResolver(this, groups, effects, damage, view);
        gravity = new BoardGravity(grid, builder.CreateItem, view.GetCellPosition, view.RefreshItemImage);
        builder.Populate(level);

        hints.UpdateGroupHints();
        UpdateMovesText();
        IsInitialized = true;
        CheckOutcome();
    }

    private BoardAssets CreateAssets()
    {
        return new BoardAssets(
            cubePrefab,
            cubeSprites,
            horizontalRocketSprite,
            verticalRocketSprite,
            tntSprite,
            stoneSprite,
            vaseSprite,
            damagedVaseSprite,
            chaliceBoxBackgroundSprite,
            chaliceBoxDoorsSprite,
            chaliceSprite,
            rocketPartLeft,
            rocketPartRight,
            rocketPartTop,
            rocketPartBottom);
    }

    // Kept public because CubeController and existing scene events can call this entry point.
    public void OnCubeClicked(CubeController clickedItem)
    {
        if (!IsInitialized || isBusy || levelEnded || remainingMoves <= 0 || !damage.Contains(clickedItem) ||
            clickedItem.IsObstacle) return;

        List<CubeController> group = clickedItem.IsSpecial ? null : groups.FindGroup(clickedItem, false);
        if (group != null && group.Count < 2) return;

        isBusy = true;
        remainingMoves--;
        UpdateMovesText();
        StartCoroutine(ResolveMove(clickedItem, group));
    }

    private IEnumerator ResolveMove(CubeController clickedItem, List<CubeController> cubeGroup)
    {
        // Reset the input lock when the iterator completes or is disposed.
        try
        {
            if (cubeGroup == null) yield return explosions.Resolve(clickedItem);
            else yield return ResolveCubeGroup(clickedItem, cubeGroup);

            yield return gravity.AnimateFallAndRefill();
            hints.UpdateGroupHints();
            UpdateMovesText();
            CheckOutcome();
        }
        finally { isBusy = false; }
    }

    private IEnumerator ResolveCubeGroup(CubeController clickedItem, List<CubeController> group)
    {
        damage.DamageAdjacentObstacles(group);
        if (group.Count >= 4)
        {
            yield return view.GatherItems(group, view.GetCellPosition(clickedItem.x, clickedItem.y), clickedItem);
            foreach (CubeController item in group)
                if (item != clickedItem) damage.RemoveItem(item);

            ItemType specialType = group.Count >= 6 ? ItemType.TNT :
                Random.Range(0, 2) == 0 ? ItemType.HorizontalRocket : ItemType.VerticalRocket;
            clickedItem.TransformToSpecial(specialType);
            clickedItem.gameObject.name = $"{clickedItem.itemType}_{clickedItem.x}_{clickedItem.y}";
            view.RefreshItemImage(clickedItem);
        }
        else
        {
            foreach (CubeController item in group) damage.RemoveItem(item);
        }
    }

    private void UpdateMovesText() { movesText.text = remainingMoves.ToString(); }

    private void CheckOutcome()
    {
        if (levelEnded) return;
        if (goals.IsComplete)
        {
            levelEnded = true;
            LevelProgress.CompleteLevel(levelNumber);
            winController.ShowWin();
        }
        else if (remainingMoves <= 0)
        {
            levelEnded = true;
            failPanel.Show();
        }
    }
}
