using System.Collections;
using System.Collections.Generic;

internal abstract class ComboStrategy
{
    public abstract IEnumerator Explode(BoardExplosionResolver resolver, int x, int y,
        Queue<CubeController> pending, HashSet<CubeController> scheduled, BlastContext context);
}

internal abstract class RocketComboStrategy : ComboStrategy
{
    protected abstract int Radius { get; }
    public override IEnumerator Explode(BoardExplosionResolver resolver, int x, int y,
        Queue<CubeController> pending, HashSet<CubeController> scheduled, BlastContext context)
    {
        return resolver.ExplodeRocketLines(x, y, Radius, pending, scheduled, context);
    }
}

internal sealed class RocketRocketCombo : RocketComboStrategy
{
    protected override int Radius => 0;
}

internal sealed class TntRocketCombo : RocketComboStrategy
{
    protected override int Radius => 1;
}

internal sealed class TntTntCombo : ComboStrategy
{
    public override IEnumerator Explode(BoardExplosionResolver resolver, int x, int y,
        Queue<CubeController> pending, HashSet<CubeController> scheduled, BlastContext context)
    {
        return resolver.ExplodeTnt(x, y, 3, pending, scheduled, context);
    }
}

internal static class ComboResolver
{
    private static readonly ComboStrategy RocketRocket = new RocketRocketCombo();
    private static readonly ComboStrategy TntRocket = new TntRocketCombo();
    private static readonly ComboStrategy TntTnt = new TntTntCombo();

    internal static ComboStrategy Select(int tntCount)
    {
        if (tntCount >= 2) return TntTnt;
        return tntCount == 1 ? TntRocket : RocketRocket;
    }

    public static IEnumerator Resolve(BoardExplosionResolver resolver, CubeController clickedItem,
        List<CubeController> group, Queue<CubeController> pending, HashSet<CubeController> scheduled)
    {
        int x = clickedItem.x;
        int y = clickedItem.y;
        int tntCount = 0;
        foreach (CubeController item in group)
        {
            scheduled.Add(item);
            if (item.itemType == ItemType.TNT) tntCount++;
        }

        BlastContext context = new BlastContext();
        ComboStrategy strategy = Select(tntCount);
        yield return resolver.GatherCombo(group, clickedItem);
        yield return strategy.Explode(resolver, x, y, pending, scheduled, context);
        resolver.FinishBlast(context);
    }
}
