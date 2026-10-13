using System.Collections;
using System.Collections.Generic;

// Plain C# domain objects: these are not attached to Unity GameObjects.
public enum DamageSource { AdjacentCubeBlast, SpecialExplosion }
public enum DamageResult { Ignored, Damaged, Destroyed, TriggerSpecial, SharedBox }

public abstract class ItemBehavior
{
    public int HitPoints { get; private set; }
    public virtual bool IsSpecial => false;
    public virtual bool IsObstacle => false;
    public virtual bool CanFall => true;
    public virtual bool LimitDamagePerSource => false;

    protected ItemBehavior(int hitPoints = 1) { HitPoints = hitPoints; }

    protected DamageResult LoseHitPoint()
    {
        if (HitPoints <= 0) return DamageResult.Ignored;
        HitPoints--;
        return HitPoints == 0 ? DamageResult.Destroyed : DamageResult.Damaged;
    }

    public abstract DamageResult ReceiveDamage(DamageSource source);
}

public sealed class ColoredCubeBehavior : ItemBehavior
{
    public override DamageResult ReceiveDamage(DamageSource source) =>
        source == DamageSource.SpecialExplosion ? LoseHitPoint() : DamageResult.Ignored;
}

public sealed class VaseBehavior : ItemBehavior
{
    public VaseBehavior() : base(2) { }
    public override bool LimitDamagePerSource => true;
    public override bool IsObstacle => true;
    public override DamageResult ReceiveDamage(DamageSource source) => LoseHitPoint();
}

public sealed class StoneBehavior : ItemBehavior
{
    public override bool IsObstacle => true;
    public override bool CanFall => false;
    public override DamageResult ReceiveDamage(DamageSource source) =>
        source == DamageSource.SpecialExplosion ? LoseHitPoint() : DamageResult.Ignored;
}

public sealed class ChaliceBoxCellBehavior : ItemBehavior
{
    public override bool IsObstacle => true;
    public override bool CanFall => false;
    // The four cells share one ChaliceBoxController; do not store door HP here.
    public override DamageResult ReceiveDamage(DamageSource source) => DamageResult.SharedBox;
}

public abstract class SpecialItemBehavior : ItemBehavior
{
    internal abstract IEnumerator Explode(BoardExplosionResolver resolver, int x, int y,
        Queue<CubeController> pending, HashSet<CubeController> scheduled, BlastContext context);
    public override bool IsSpecial => true;
    public override DamageResult ReceiveDamage(DamageSource source) =>
        source == DamageSource.SpecialExplosion ? DamageResult.TriggerSpecial : DamageResult.Ignored;
}

public sealed class RocketBehavior : SpecialItemBehavior
{
    private readonly bool horizontal;
    internal RocketBehavior(bool horizontal) { this.horizontal = horizontal; }
    internal override IEnumerator Explode(BoardExplosionResolver resolver, int x, int y,
        Queue<CubeController> pending, HashSet<CubeController> scheduled, BlastContext context)
    {
        return resolver.ExplodeRocket(x, y, horizontal, pending, scheduled, context);
    }
}
public sealed class TntBehavior : SpecialItemBehavior
{
    internal override IEnumerator Explode(BoardExplosionResolver resolver, int x, int y,
        Queue<CubeController> pending, HashSet<CubeController> scheduled, BlastContext context)
    {
        return resolver.ExplodeTnt(x, y, 2, pending, scheduled, context);
    }
}

public static class ItemBehaviorFactory
{
    public static ItemBehavior Create(ItemType type)
    {
        switch (type)
        {
            case ItemType.Cube: return new ColoredCubeBehavior();
            case ItemType.Vase: return new VaseBehavior();
            case ItemType.Stone: return new StoneBehavior();
            case ItemType.ChaliceBox: return new ChaliceBoxCellBehavior();
            case ItemType.HorizontalRocket: return new RocketBehavior(true);
            case ItemType.VerticalRocket: return new RocketBehavior(false);
            case ItemType.TNT: return new TntBehavior();
            default: throw new System.ArgumentOutOfRangeException(nameof(type), type, null);
        }
    }
}
