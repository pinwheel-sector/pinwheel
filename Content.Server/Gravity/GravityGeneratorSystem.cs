using Content.Server.Power.EntitySystems;
using Content.Shared.Power.Components;
using Content.Shared.Gravity;
// Pinwheel-stt
using Content.Server.Buckle.Systems;
using Content.Server.Radio.EntitySystems;
using Content.Server.Stunnable;
using Content.Shared.Atmos.Components;
using Content.Shared.Buckle.Components;
using Content.Shared.Chat;
using Content.Shared.Speech.Components;
using Content.Shared.Throwing;
using Content.Shared._Pinwheel.Sabotage;
using Robust.Shared.Map.Components;
using Robust.Shared.Physics;
using Robust.Shared.Physics.Components;
using Robust.Shared.Physics.Dynamics;
using Robust.Shared.Physics.Systems;
using Robust.Shared.Random;
using Robust.Shared.Timing;
using System.Numerics;
// Pinwheel-end

namespace Content.Server.Gravity;

public sealed partial class GravityGeneratorSystem : SharedGravityGeneratorSystem
{
    [Dependency] private GravitySystem _gravitySystem = default!;
    [Dependency] private SharedPointLightSystem _lights = default!;
    // Pinwheel-stt
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private SharedPhysicsSystem _physics = default!;

    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private BuckleSystem _buckle = default!;
    [Dependency] private SharedChatSystem _chat = default!;
    [Dependency] private RadioSystem _radio = default!;
    [Dependency] private StunSystem _stuns = default!;
    [Dependency] private ThrowingSystem _throwing = default!;

    [Dependency] private IRobustRandom _random = default!;

    [Dependency] private EntityQuery<BuckleComponent> _buckleQuery = default!;
    [Dependency] private EntityQuery<MapGridComponent> _gridQuery = default!;
    [Dependency] private EntityQuery<MovedByPressureComponent> _movedByPressureQuery = default!;
    [Dependency] private EntityQuery<PhysicsComponent> _physicsQuery = default!;
    // Pinwheel-end

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<GravityGeneratorComponent, EntParentChangedMessage>(OnParentChanged);
        SubscribeLocalEvent<GravityGeneratorComponent, ChargedMachineActivatedEvent>(OnActivated);
        SubscribeLocalEvent<GravityGeneratorComponent, ChargedMachineDeactivatedEvent>(OnDeactivated);
    }


    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var query = EntityQueryEnumerator<GravityGeneratorComponent, PowerChargeComponent>();
        while (query.MoveNext(out var uid, out var grav, out var charge))
        {
            if (!_lights.TryGetLight(uid, out var pointLight))
                continue;

            _lights.SetEnabled(uid, charge.Charge > 0, pointLight);
            _lights.SetRadius(uid, MathHelper.Lerp(grav.LightRadiusMin, grav.LightRadiusMax, charge.Charge),
                pointLight);

            // Pinwheel-stt
            if ((grav.DriftNext < _timing.CurTime)
                && grav.DriftEnabled)
                DoDrift((uid, grav));

            if ((grav.QuakeNext < (_timing.CurTime + grav.QuakeWarning))
                && grav.SabotageComplete)
                DoQuakeWarning((uid, grav));

            if ((grav.QuakeNext < _timing.CurTime)
                && grav.SabotageComplete)
                DoQuake((uid, grav));
            // Pinwheel-end
        }
    }

    // Pinwheel-stt
    private void DoDrift(Entity<GravityGeneratorComponent> ent)
    {
        ent.Comp.DriftNext += ent.Comp.DriftRate;

        var xform = Transform(ent.Owner);
        var worldPos = _transform.GetWorldPosition(xform);

        // get all entities with GravityDrift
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

    private void DoQuakeWarning(Entity<GravityGeneratorComponent> ent)
    {
        if (ent.Comp.QuakeWarned)
            return;

        if (!ProtoMan.TryIndex(ent.Comp.MessageChannel, out var channel)
            || !TryComp(ent, out VoiceOverrideComponent? voice))
            return;

        _chat.DispatchStationAnnouncement(
            ent,
            Loc.GetString(ent.Comp.MessageQuake),
            voice.NameOverride,
            announcementSound: ent.Comp.SabotageAnnouncementSound,
            colorOverride: channel.Color);

        ent.Comp.QuakeWarned = true;
    }

    private void DoQuake(Entity<GravityGeneratorComponent> ent)
    {
        var randTime = _random.Next(ent.Comp.QuakeMin, ent.Comp.QuakeMax);
        var xform = Transform(ent);

        ent.Comp.QuakeNext = (_timing.CurTime + randTime);

        _gravitySystem.StartGridShake(xform.ParentUid);
        ThrowEntitiesOnGrid(xform.ParentUid, ent);

        ent.Comp.QuakeWarned = false;
    }

    private static bool GridQueryCallback(
        ref (List<Entity<PhysicsComponent>> List, HashSet<EntityUid> Processed, EntityQuery<PhysicsComponent> PhysicsQuery) state,
        in EntityUid uid)
    {
        if (state.Processed.Add(uid) && state.PhysicsQuery.TryComp(uid, out var body))
            state.List.Add((uid, body));

        return true;
    }

    private static bool GridQueryCallback(
        ref (List<Entity<PhysicsComponent>> List, HashSet<EntityUid> Processed, EntityQuery<PhysicsComponent> PhysicsQuery) state,
        in FixtureProxy proxy)
    {
        var owner = proxy.Entity;
        return GridQueryCallback(ref state, in owner);
    }

    private void ThrowEntitiesOnGrid(
        EntityUid gridUid,
        Entity<GravityGeneratorComponent> generator)
    { // ripped in large part from ShuttleSystem.Impact.cs

        var xform = Transform(generator);

        // iterate all dynamic entities on the grid
        if (!TryComp<BroadphaseComponent>(gridUid, out var lookup) || !_gridQuery.TryComp(gridUid, out var gridComp))
            return;

        var gridBox = gridComp.LocalAABB;
        List<Entity<PhysicsComponent>> list = new();
        HashSet<EntityUid> processed = new();
        var state = (list, processed, _physicsQuery);
        lookup.DynamicTree.QueryAabb(ref state, GridQueryCallback, gridBox, true);
        lookup.SundriesTree.QueryAabb(ref state, GridQueryCallback, gridBox, true);

        foreach (var ent in list)
        {
            // don't throw if buckled
            if (_buckle.IsBuckled(ent, _buckleQuery.CompOrNull(ent)))
                continue;

            // don't throw them if they have magboots
            if (_movedByPressureQuery.TryComp(ent, out var moved) && !moved.Enabled)
                continue;

            var dir = (_transform.GetWorldPosition(ent) - _transform.GetWorldPosition(xform)).Normalized();

            _stuns.TryCrawling(ent.Owner, generator.Comp.QuakeStunLength);
            _throwing.TryThrow(
                uid: ent.Owner,
                direction: (-dir * generator.Comp.QuakeDistance),
                baseThrowSpeed: (dir.Length() * generator.Comp.QuakeStrength),
                compensateFriction: true,
                doSpin: true);
        }
    }
    // Pinwheel-end

    private void OnActivated(Entity<GravityGeneratorComponent> ent, ref ChargedMachineActivatedEvent args)
    {
        ent.Comp.GravityActive = true;
        Dirty(ent, ent.Comp);

        var xform = Transform(ent);

        if (TryComp(xform.ParentUid, out GravityComponent? gravity))
        {
            _gravitySystem.EnableGravity(xform.ParentUid, gravity);
        }
    }

    private void OnDeactivated(Entity<GravityGeneratorComponent> ent, ref ChargedMachineDeactivatedEvent args)
    {
        ent.Comp.GravityActive = false;
        Dirty(ent, ent.Comp);

        var xform = Transform(ent);

        if (TryComp(xform.ParentUid, out GravityComponent? gravity))
        {
            _gravitySystem.RefreshGravity(xform.ParentUid, gravity);
        }
    }

    private void OnParentChanged(EntityUid uid, GravityGeneratorComponent component, ref EntParentChangedMessage args)
    {
        if (component.GravityActive && TryComp(args.OldParent, out GravityComponent? gravity))
        {
            _gravitySystem.RefreshGravity(args.OldParent.Value, gravity);
        }
    }

// Pinwheel-stt
    [SubscribeLocalEvent]
    private void OnMachineOpened(
        Entity<GravityGeneratorComponent> ent,
        ref SabotagableMachineOpenedEvent args)
    {
        string message = Loc.GetString(ent.Comp.MessageOpen);
        _radio.SendRadioMessage(ent, message, ent.Comp.MessageChannel, ent);
    }

    [SubscribeLocalEvent]
    private void OnSabotageStart(
        Entity<GravityGeneratorComponent> ent,
        ref SabotageStartEvent args)
    {
        if (!ProtoMan.TryIndex(ent.Comp.MessageChannel, out var channel)
            || !TryComp(ent, out VoiceOverrideComponent? voice))
            return;

        _chat.DispatchStationAnnouncement(
            ent,
            Loc.GetString(ent.Comp.MessageStart),
            voice.NameOverride,
            announcementSound: ent.Comp.SabotageAnnouncementSound,
            colorOverride: channel.Color);
    }

    [SubscribeLocalEvent]
    private void OnSabotageStop(
        Entity<GravityGeneratorComponent> ent,
        ref SabotageStopEvent args)
    {
        if (!ProtoMan.TryIndex(ent.Comp.MessageChannel, out var channel)
            || !TryComp(ent, out VoiceOverrideComponent? voice))
            return;

        _chat.DispatchStationAnnouncement(
            ent,
            Loc.GetString(ent.Comp.MessageStop),
            voice.NameOverride,
            announcementSound: ent.Comp.SabotageAnnouncementSound,
            colorOverride: channel.Color);
    }

    [SubscribeLocalEvent]
    private void OnSabotageComplete(
        Entity<GravityGeneratorComponent> ent,
        ref SabotageCompleteEvent args)
    {
        if (!ProtoMan.TryIndex(ent.Comp.MessageChannel, out var channel)
            || !TryComp(ent, out VoiceOverrideComponent? voice))
            return;

        var randTime = _random.Next(ent.Comp.QuakeMin, ent.Comp.QuakeMax);

        ent.Comp.QuakeNext = (_timing.CurTime + randTime);
        ent.Comp.SabotageComplete = true;

        _chat.DispatchStationAnnouncement(
            ent,
            Loc.GetString(ent.Comp.MessageComplete),
            voice.NameOverride,
            announcementSound: ent.Comp.SabotageAnnouncementSound,
            colorOverride: channel.Color);
    }
// Pinwheel-end
}
