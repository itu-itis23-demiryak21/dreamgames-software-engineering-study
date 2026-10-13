using UnityEngine;
using UnityEngine.UI;

public class ChaliceBoxController : MonoBehaviour
{
    [SerializeField] private Image backgroundImage;
    [SerializeField] private Image doorsImage;
    [SerializeField] private Image chaliceImage;

    [SerializeField, Min(1)] private int initialDoorHitPoints = 1;

    private const int InitialChaliceCount = 10;
    private const int CupsPerRow = 5;
    private readonly Image[] smallChalices = new Image[InitialChaliceCount];

    public int OriginX { get; private set; }
    public int OriginY { get; private set; }

    public int DoorHitPoints { get; private set; }
    public int RemainingChalices { get; private set; }

    public bool AreDoorsOpen => DoorHitPoints <= 0;
    public bool IsCompleted => AreDoorsOpen && RemainingChalices <= 0;

    public void Initialize(
        int originX,
        int originY,
        Image background,
        Image doors,
        Image chalice)
    {
        OriginX = originX;
        OriginY = originY;

        backgroundImage = background;
        doorsImage = doors;
        chaliceImage = chalice;

        DoorHitPoints = Mathf.Max(1, initialDoorHitPoints);
        RemainingChalices = InitialChaliceCount;

        CreateSmallChalices();
        RefreshVisuals();
    }

    public int ApplyBlastDamage(int damageAmount)
    {
        if (damageAmount <= 0 || IsCompleted)
        {
            return 0;
        }

        // Closed doors receive one hit per blast.
        // The blast that opens the doors does not collect chalices.
        if (!AreDoorsOpen)
        {
            DoorHitPoints = Mathf.Max(0, DoorHitPoints - 1);
            RefreshVisuals();

            return 0;
        }

        int collectedCount = Mathf.Min(
            damageAmount,
            RemainingChalices
        );

        RemainingChalices -= collectedCount;

        RefreshVisuals();

        return collectedCount;
    }

    private void CreateSmallChalices()
    {
        // Reuse the existing sprite; the old single image is only a template.
        for (int i = 0; i < smallChalices.Length; i++)
        {
            if (smallChalices[i] == null) continue;
            smallChalices[i].gameObject.SetActive(false);
            Destroy(smallChalices[i].gameObject);
            smallChalices[i] = null;
        }

        if (chaliceImage == null || chaliceImage.sprite == null)
            return;

        chaliceImage.enabled = false;
        chaliceImage.raycastTarget = false;
        RectTransform boxRect = transform as RectTransform;
        if (boxRect == null) return;

        for (int i = 0; i < InitialChaliceCount; i++)
        {
            GameObject cupObject = new GameObject(
                $"SmallChalice_{i + 1}", typeof(RectTransform),
                typeof(CanvasRenderer), typeof(Image));
            cupObject.layer = gameObject.layer;
            RectTransform rect = cupObject.GetComponent<RectTransform>();
            rect.SetParent(boxRect, false);

            // Two rows of five, inside the frame. Relative anchors scale with the box.
            int column = i % CupsPerRow;
            int row = i / CupsPerRow;
            Vector2 center = new Vector2(0.16f + column * 0.17f, 0.70f - row * 0.40f);
            Vector2 halfSize = new Vector2(0.078f, 0.15f);
            rect.anchorMin = center - halfSize;
            rect.anchorMax = center + halfSize;
            rect.pivot = Vector2.one * 0.5f;
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = Vector2.zero;
            rect.localScale = Vector3.one;

            Image cup = cupObject.GetComponent<Image>();
            cup.sprite = chaliceImage.sprite;
            cup.color = chaliceImage.color;
            cup.preserveAspect = true;
            cup.raycastTarget = false;
            cup.enabled = false;
            smallChalices[i] = cup;
        }
    }

    private void RefreshVisuals()
    {
        if (backgroundImage != null)
        {
            backgroundImage.enabled = !IsCompleted;
            backgroundImage.raycastTarget = false;
        }

        if (doorsImage != null)
        {
            doorsImage.enabled = !AreDoorsOpen;
            doorsImage.raycastTarget = false;
        }

        if (chaliceImage != null)
        {
            chaliceImage.enabled = false;
            chaliceImage.raycastTarget = false;
        }

        for (int i = 0; i < smallChalices.Length; i++)
        {
            if (smallChalices[i] != null)
                smallChalices[i].enabled = AreDoorsOpen && !IsCompleted && i < RemainingChalices;
        }
    }
}
