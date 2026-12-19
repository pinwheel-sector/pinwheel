using Robust.Shared.Physics.Systems;
using Robust.Shared.Timing;

namespace Content.Server._Pinwheel.Gravity;

public sealed partial class GravityDriftSystem : EntitySystem
{
    [Dependency] private SharedPhysicsSystem _physics = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private SharedTransformSystem _transform = default!;


    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var query = EntityQueryEnumerator<GravityDriftTargetComponent>();
        while (query.MoveNext(out var uid, out var comp))
        {
            if (comp.DriftNext < _timing.CurTime)
                DoDrift((uid, comp));
        }
    }
    
    private void DoDrift(Entity<GravityDriftTargetComponent> ent)
    {
        ent.Comp.DriftNext += ent.Comp.DriftRate;

        var xform = Transform(ent.Owner);
        var worldPos = _transform.GetWorldPosition(xform);

        var drifters = EntityQueryEnumerator<GravityDriftComponent, TransformComponent>();
        while (drifters.MoveNext(out var driftUid, out var drift, out var driftXform))
        {
            // reset the strength and skip to the next entity if grounded
            if (driftXform.GridUid != null)
                {
                    drift.DriftStrength = 0;
                    continue;
                }

            var dir = (_transform.GetWorldPosition(driftXform) - worldPos).Normalized();

            if (drift.DriftStrength < drift.DriftMax)
                drift.DriftStrength += drift.DriftAdd;

            _physics.ApplyLinearImpulse(driftUid, (-dir * drift.DriftStrength));
        }
    }
}
