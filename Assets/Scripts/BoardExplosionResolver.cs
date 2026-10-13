using System.Collections;
using System.Collections.Generic;
using UnityEngine;

internal sealed class BoardExplosionResolver
{
    private readonly MonoBehaviour host;
    private readonly BoardGroupFinder groups;
    private readonly BoardEffects effects;
    private readonly BoardDamageResolver damage;
    private readonly BoardView view;

    public BoardExplosionResolver(MonoBehaviour host, BoardGroupFinder groups,
        BoardEffects effects, BoardDamageResolver damage, BoardView view)
    {
        this.host = host;
        this.groups = groups;
        this.effects = effects;
        this.damage = damage;
        this.view = view;
    }

    public IEnumerator Resolve(CubeController clickedItem)
    {
        Queue<CubeController> pending = new Queue<CubeController>();
        HashSet<CubeController> scheduled = new HashSet<CubeController>();
        List<CubeController> group = groups.FindGroup(clickedItem, true);
        if (group.Count >= 2)
            yield return ComboResolver.Resolve(this, clickedItem, group, pending, scheduled);
        else
        {
            scheduled.Add(clickedItem);
            pending.Enqueue(clickedItem);
        }

        while (pending.Count > 0)
        {
            CubeController item = pending.Dequeue();
            if (!damage.Contains(item)) continue;
            int x = item.x;
            int y = item.y;
            SpecialItemBehavior behavior = item.SpecialBehavior;
            BlastContext context = new BlastContext();
            damage.RemoveItem(item);
            yield return behavior.Explode(this, x, y, pending, scheduled, context);
            damage.ApplyBoxHits(context);
        }
    }

    public IEnumerator ExplodeTnt(int x, int y, int radius,
        Queue<CubeController> pending, HashSet<CubeController> scheduled, BlastContext context)
    {
        if (effects != null) effects.PlayTntBlast(view.GetCellPosition(x, y), view.CellWidth, radius);
        for (int column = x - radius; column <= x + radius; column++)
            for (int row = y - radius; row <= y + radius; row++)
                damage.DamageCell(column, row, pending, scheduled, context);
        yield return new WaitForSeconds(0.12f);
    }

    public IEnumerator ExplodeRocket(int x, int y, bool horizontal,
        Queue<CubeController> pending, HashSet<CubeController> scheduled, BlastContext context)
    {
        // The source cell matters for offset rockets spawned by TNT–rocket combos.
        damage.DamageCell(x, y, pending, scheduled, context);
        yield return view.AnimateRocket(x, y, horizontal,
            (column, row) => damage.DamageCell(column, row, pending, scheduled, context));
    }

    public IEnumerator ExplodeRocketLines(int x, int y, int radius,
        Queue<CubeController> pending, HashSet<CubeController> scheduled, BlastContext context)
    {
        List<Coroutine> animations = new List<Coroutine>();
        for (int offset = -radius; offset <= radius; offset++)
        {
            int row = y + offset;
            if (damage.IsInsideGrid(x, row))
                animations.Add(host.StartCoroutine(ExplodeRocket(x, row, true, pending, scheduled, context)));
            int column = x + offset;
            if (damage.IsInsideGrid(column, y))
                animations.Add(host.StartCoroutine(ExplodeRocket(column, y, false, pending, scheduled, context)));
        }
        foreach (Coroutine animation in animations) yield return animation;
    }

    public IEnumerator GatherCombo(List<CubeController> group, CubeController clickedItem)
    {
        yield return view.GatherItems(group, view.GetCellPosition(clickedItem.x, clickedItem.y), clickedItem);
        foreach (CubeController item in group) damage.RemoveItem(item);
    }

    public void FinishBlast(BlastContext context) { damage.ApplyBoxHits(context); }
}
