using Content.Server.Objectives.Components;
using Content.Shared.Mind;
using Content.Shared.Objectives.Components;
using Content.Shared.Roles;
using Content.Shared.Roles.Components;
using Content.Shared.Roles.Jobs;
using Robust.Shared.Prototypes;

namespace Content.Server._Pinwheel.Objectives;

[RegisterComponent, Access(typeof(PresentJobRequirementSystem))]
public sealed partial class PresentJobRequirementComponent : Component
{
    /// <summary>Job that has to be present for the objective to roll.</summary>
    [DataField(required: true)]
    public ProtoId<JobPrototype>? Job = default!;
}

/// <summary>Requires that the supplied job has at least one person present.</summary>
/// <remarks>Excludes the objective owner from the check.</remarks>
public sealed partial class PresentJobRequirementSystem : EntitySystem
{
    [Dependency] private SharedJobSystem _jobs = default!;

    [SubscribeLocalEvent]
    private void OnCheck(
        Entity<PresentJobRequirementComponent> ent,
        ref RequirementCheckEvent args)
    {
        if (args.Cancelled)
            return;

        bool failed = true;

        var allJobs = EntityQueryEnumerator<MindComponent>();
        while (allJobs.MoveNext(out var uid, out var mind))
        {
            if (uid == args.MindId)
                continue; // skip the objective owner

            if (_jobs.MindTryGetJobId(uid, out var proto) && (proto == ent.Comp.Job))
                failed = false; // pass the test if the job has someone
        }

        args.Cancelled = failed;
    }
}
