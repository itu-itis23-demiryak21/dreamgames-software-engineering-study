using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Serialization;

public enum ItemType
{
    Cube,
    HorizontalRocket,
    VerticalRocket,
    TNT,
    Stone,
    Vase,
    ChaliceBox
}

public class CubeController : MonoBehaviour, IPointerClickHandler
{
    [SerializeField, FormerlySerializedAs("x")] private int gridX;
    [SerializeField, FormerlySerializedAs("y")] private int gridY;
    [SerializeField, FormerlySerializedAs("colorIndex")] private int cubeColor;
    [SerializeField, FormerlySerializedAs("itemType")] private ItemType type = ItemType.Cube;
    [SerializeField, HideInInspector, FormerlySerializedAs("board")]
    private BoardController owner;

    // Runtime state is read-only outside the controller.
    public int x => gridX;
    public int y => gridY;
    public int colorIndex => cubeColor;
    public ItemType itemType => type;

    internal void Initialize(BoardController board, int x, int y, ItemType type, int color = -1)
    {
        if (board == null) throw new System.ArgumentNullException(nameof(board));
        if (x < 0 || y < 0) throw new System.ArgumentOutOfRangeException("position");
        if (type == ItemType.Cube && (color < 0 || color > 3))
            throw new System.ArgumentOutOfRangeException(nameof(color));
        // Construct first so invalid enum values cannot partially update this item.
        ItemBehavior nextBehavior = ItemBehaviorFactory.Create(type);
        owner = board;
        gridX = x;
        gridY = y;
        this.type = type;
        cubeColor = type == ItemType.Cube ? color : -1;
        ChaliceBox = null;
        behaviorType = type;
        behavior = nextBehavior;
    }

    internal void MoveToRow(int row)
    {
        if (row < 0) throw new System.ArgumentOutOfRangeException(nameof(row));
        gridY = row;
    }

    internal void TransformToSpecial(ItemType specialType)
    {
        if (specialType != ItemType.HorizontalRocket &&
            specialType != ItemType.VerticalRocket && specialType != ItemType.TNT)
            throw new System.ArgumentOutOfRangeException(nameof(specialType));
        type = specialType;
        cubeColor = -1;
        ChaliceBox = null;
        InitializeHitPoints();
    }

    private ItemBehavior behavior;
    private ItemType behaviorType;

    private ItemBehavior Behavior
    {
        get
        {
            // Rebuild behavior on first access or a serialized type change.
            if (behavior == null || behaviorType != itemType)
                InitializeHitPoints();
            return behavior;
        }
    }

    internal SpecialItemBehavior SpecialBehavior => Behavior as SpecialItemBehavior;
    public int HitPoints => Behavior.HitPoints;
    public ChaliceBoxController ChaliceBox { get; private set; }
    public bool IsSpecial => Behavior.IsSpecial;
    public bool IsObstacle => Behavior.IsObstacle;
    public bool CanFall => Behavior.CanFall;
    public bool LimitDamagePerSource => Behavior.LimitDamagePerSource;

    private void InitializeHitPoints()
    {
        behaviorType = itemType;
        behavior = ItemBehaviorFactory.Create(itemType);
    }

    internal void AssignChaliceBox(ChaliceBoxController chaliceBox)
    {
        if (chaliceBox == null) throw new System.ArgumentNullException(nameof(chaliceBox));
        ChaliceBox = chaliceBox;
        type = ItemType.ChaliceBox;
        cubeColor = -1;
        InitializeHitPoints();
    }

    public DamageResult ReceiveDamage(DamageSource source)
    {
        return Behavior.ReceiveDamage(source);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (IsObstacle)
        {
            return;
        }

        if (owner != null)
        {
            owner.OnCubeClicked(this);
        }
    }
}
