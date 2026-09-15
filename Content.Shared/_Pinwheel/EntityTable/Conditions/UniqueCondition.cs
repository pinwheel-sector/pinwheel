using Content.Shared.EntityTable.EntitySelectors;
using Robust.Shared.Prototypes;

namespace Content.Shared.EntityTable.Conditions;

/// <summary>
/// Condition for checking that a given entity prototype has not already been spawned in the current context.
/// </summary>
public sealed partial class UniqueCondition : EntityTableCondition
{
    public static readonly EntityTableContextKey<HashSet<EntProtoId>> UsedSpawnsKey = new ("UsedSpawns");

    /// <inheritdoc/>>
    protected override bool EvaluateImplementation(
        EntityTableSelector root,
        IEntityManager entMan,
        IPrototypeManager proto,
        EntityTableContext ctx
    )
    {
        if (!ctx.TryGetData<HashSet<EntProtoId>>(UsedSpawnsKey, out var used))
            return true;

        if (root is not EntSelector entSelector)
            return true;

        return !used.Contains(entSelector.Id);
    }
}
