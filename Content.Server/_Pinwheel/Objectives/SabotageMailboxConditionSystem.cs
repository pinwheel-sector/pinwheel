using Content.Server.Objectives.Components;
using Content.Shared.Delivery;
using Content.Shared.Mind;
using Content.Shared.Objectives.Components;

namespace Content.Server._Pinwheel.Objectives;

[RegisterComponent]
public sealed partial class SabotageMailboxConditionComponent : Component;

public sealed partial class SabotageMailboxConditionSystem : EntitySystem
{
    [SubscribeLocalEvent]
    private void OnGetProgress(
        Entity<SabotageMailboxConditionComponent> ent,
        ref ObjectiveGetProgressEvent args)
    {
        var enumerator = EntityQueryEnumerator<DeliverySpawnerComponent>();
        args.Progress = 0f;
        // If there's any hacked mailbox, succeed.
        while (enumerator.MoveNext(out var comp))
        {
            if (comp.SabotageComplete)
                args.Progress = 1f;
        }
    }
}
