using TMPro;
using UnityEngine;

public class StoneGoalDisplay : MonoBehaviour
{
    [SerializeField] private Transform board;

    [Header("Stone Goal")]
    [SerializeField] private GameObject stoneGoal;
    [SerializeField] private TMP_Text stoneCountText;
    [SerializeField] private GameObject stoneCheckmark;

    [Header("Vase Goal")]
    [SerializeField] private GameObject vaseGoal;
    [SerializeField] private TMP_Text vaseCountText;
    [SerializeField] private GameObject vaseCheckmark;

    [Header("Chalice Goal")]
    [SerializeField] private GameObject chaliceGoal;
    [SerializeField] private TMP_Text chaliceCountText;
    [SerializeField] private GameObject chaliceCheckmark;

    private BoardController boardController;
    private bool targetsInitialized;
    private bool showStones;
    private bool showVases;
    private bool showChalices;
    private int lastStones = -1;
    private int lastVases = -1;
    private int lastChalices = -1;

    private void LateUpdate()
    {
        if (board == null)
            return;

        if (boardController == null)
            boardController = board.GetComponent<BoardController>();

        if (boardController == null || !boardController.IsInitialized)
            return;

        int stones = boardController.RemainingStones;
        int vases = boardController.RemainingVases;
        int chalices = boardController.RemainingChalices;

        if (!targetsInitialized)
        {
            // Keep completed goals visible; hide goals absent from this level.
            showStones = stones > 0;
            showVases = vases > 0;
            showChalices = chalices > 0;
            targetsInitialized = true;
            ArrangeGoals();
        }

        if (stones == lastStones && vases == lastVases &&
            chalices == lastChalices)
            return;

        lastStones = stones;
        lastVases = vases;
        lastChalices = chalices;

        UpdateGoal(stoneGoal, stoneCountText, stoneCheckmark, showStones, stones);
        UpdateGoal(vaseGoal, vaseCountText, vaseCheckmark, showVases, vases);
        UpdateGoal(chaliceGoal, chaliceCountText, chaliceCheckmark,
            showChalices, chalices);
    }

    private void ArrangeGoals()
    {
        int count = (showChalices ? 1 : 0) + (showStones ? 1 : 0) +
            (showVases ? 1 : 0);

        // Preserve the existing triangle when all three goals are present.
        if (count == 0 || count == 3)
            return;

        int index = 0;
        if (showChalices)
            PositionGoal(chaliceGoal, count, index++);
        if (showStones)
            PositionGoal(stoneGoal, count, index++);
        if (showVases)
            PositionGoal(vaseGoal, count, index++);
    }

    private static void PositionGoal(GameObject goal, int count, int index)
    {
        if (goal == null)
            return;

        RectTransform rect = goal.GetComponent<RectTransform>();
        if (rect == null)
            return;

        rect.anchorMin = Vector2.one * 0.5f;
        rect.anchorMax = Vector2.one * 0.5f;
        rect.pivot = Vector2.one * 0.5f;
        rect.anchoredPosition = count == 1
            ? Vector2.zero
            : new Vector2(index == 0 ? -50f : 50f, 0f);
    }

    private static void UpdateGoal(GameObject goal, TMP_Text countText,
        GameObject checkmark, bool visible, int remaining)
    {
        if (goal != null)
            goal.SetActive(visible);

        bool complete = remaining <= 0;

        if (countText != null)
        {
            countText.text = Mathf.Max(0, remaining).ToString();
            countText.gameObject.SetActive(visible && !complete);
        }

        if (checkmark != null)
            checkmark.SetActive(visible && complete);
    }
}
