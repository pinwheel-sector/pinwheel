using Content.Shared.Radiation.Components;
using Content.Shared.Radiation.Systems;
using Content.Shared._Pinwheel.AlienRock;
using Robust.Shared.Containers;
using Robust.Shared.Serialization;
using Robust.Shared.Prototypes;

namespace Content.Shared._Pinwheel.AlienRock.Equipment;

[RegisterComponent]
public sealed partial class AlienEffectRadiationComponent : Component;

public sealed partial class AlienEffectRadiationSystem : EntitySystem
{
    [Dependency] private SharedContainerSystem _container = default!;
    [Dependency] private SharedRadiationSystem _radiation = default!;

    [SubscribeLocalEvent]
    private void OnEntRemovedFromContainer(
        Entity<AlienEffectRadiationComponent> ent,
        ref EntRemovedFromContainerMessage args)
    {
        AdjustRadiation(ent);
    }

    [SubscribeLocalEvent]
    private void OnMapInit(
        Entity<AlienEffectRadiationComponent> ent,
        ref MapInitEvent args)
    {
        AdjustRadiation(ent);
    }

    private void AdjustRadiation(Entity<AlienEffectRadiationComponent> ent)
    {
        if (!TryComp(ent.Owner, out RadiationSourceComponent? radiation)
            || !TryComp(ent.Owner, out AlienRockComponent? rock))
            return;

        if (rock.Nodes is null)
            return;

        // BAD: magic numbers city
        // WORSE: DIFFERENT MAGIC NUMBERS FROM FUCKING AlienRockSystem
        var intensity = (1 + (rock.Nodes.Count / 1.5));

        _radiation.SetIntensity((ent.Owner, radiation), (float)intensity);
    }
}
