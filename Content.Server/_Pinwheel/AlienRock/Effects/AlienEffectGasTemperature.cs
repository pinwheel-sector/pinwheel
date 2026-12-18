using Content.Server.Atmos.EntitySystems;
using Content.Shared._Pinwheel.AlienRock;
using Robust.Shared.Containers;
using Robust.Shared.Serialization;
using Robust.Shared.Prototypes;

namespace Content.Server._Pinwheel.AlienRock.Effects;

[RegisterComponent]
public sealed partial class AlienEffectGasTemperatureComponent : Component
{
    /// <summary>Mutliply strength by this much. Used for sign.</summary>
    [DataField]
    public int Factor = 1;

    /// <summary>Increment tile temperature by this much per second.</summary>
    /// <remarks>I have no idea what unit this is in.</remarks>
    [DataField]
    public float Strength = 20;
}

public sealed partial class AlienEffectGasTemperatureSystem : EntitySystem
{
    [Dependency] private AtmosphereSystem _atmosphere = default!;
    [Dependency] private SharedContainerSystem _container = default!;
    [Dependency] private SharedTransformSystem _xform = default!;

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var query = EntityQueryEnumerator<AlienEffectGasTemperatureComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out var gas, out var xform))
        {
            var grid = xform.GridUid;
            var map = xform.MapUid;
            var indices = _xform.GetGridTilePositionOrDefault((uid, xform));
            var mixture = _atmosphere.GetTileMixture(grid, map, indices, true);

            if (mixture is { })
                mixture.Temperature += (gas.Factor * gas.Strength) * frameTime;
        }
    }

    [SubscribeLocalEvent]
    private void OnEntRemovedFromContainer(
        Entity<AlienEffectGasTemperatureComponent> ent,
        ref EntRemovedFromContainerMessage args)
    {
        AdjustStrength(ent);
    }

    [SubscribeLocalEvent]
    private void OnMapInit(
        Entity<AlienEffectGasTemperatureComponent> ent,
        ref MapInitEvent args)
    {
        AdjustStrength(ent);
    }

    private void AdjustStrength(Entity<AlienEffectGasTemperatureComponent> ent)
    {
        if (!TryComp(ent.Owner, out AlienRockComponent? rock)
            || rock.Nodes is null)
            return;

        // BAD: MAGIC NUMBER
        var strength = (rock.Nodes.Count * 3);

        ent.Comp.Strength = strength;
    }
}
