using Content.Shared.Audio;
using Content.Shared.DoAfter;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Interaction;
using Content.Shared.Power;
using Content.Shared.Power.EntitySystems;
using Content.Shared.UserInterface;
using Content.Shared.Whitelist;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Containers;
using Robust.Shared.Network;
using Robust.Shared.Serialization;
using Robust.Shared.Timing;

namespace Content.Shared._Pinwheel.Sabotage;

/// <summary>
/// Generic system handling sabotage tool insertion and function.
/// Event based, the consequences are handled in a bespoke manner on target systems.
/// </summary>
public sealed partial class SabotagableMachineSystem : EntitySystem
{
    [Dependency] private SharedAmbientSoundSystem _ambient = default!;
    [Dependency] private SharedAppearanceSystem _appearance = default!;
    [Dependency] private SharedAudioSystem _audio = default!;
    [Dependency] private SharedContainerSystem _container = default!;
    [Dependency] private SharedDoAfterSystem _doAfter = default!;
    [Dependency] private SharedHandsSystem _hands = default!;
    [Dependency] private INetManager _net = default!;
    [Dependency] private SharedPowerReceiverSystem _power = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private EntityWhitelistSystem _whitelist = default!;

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var query = EntityQueryEnumerator<SabotagableMachineComponent>();
        while (query.MoveNext(out var uid, out var machine))
        {
            if (machine.StatusSabotaged
                || !_power.IsPowered(uid))
                continue; // skip if we're already sabotaged or we're missing power

            if ((_timing.CurTime < machine.SabotageComplete)
                || (!machine.StatusSabotaging))
                continue; // skip if we're not being sabotaged or it's not done yet

            var ev = new SabotageCompleteEvent();
            RaiseLocalEvent(uid, ev);
        }
    }

    [SubscribeLocalEvent]
    private void OnComponentInit(
        Entity<SabotagableMachineComponent> ent,
        ref ComponentInit args)
    {
        ent.Comp.ToolContainer = _container.EnsureContainer<ContainerSlot>(
            ent, nameof(SabotagableMachineComponent));
    }

    [SubscribeLocalEvent]
    private void OnInteractUsing(
        Entity<SabotagableMachineComponent> ent,
        ref InteractUsingEvent args)
    {
        if (args.Handled || ent.Comp.StatusClosed)
            return;

        if (!_whitelist.IsValid(ent.Comp.ToolWhitelist, args.Used))
            return;

        var ev = new SabotageStartEvent();

        var doAfter = new DoAfterArgs(
            EntityManager,
            args.User,
            ent.Comp.ToolInsertTime,
            new SabotageToolInsertDoAfterEvent(),
            eventTarget: ent.Owner,
            target: ent.Owner,
            used: args.Used)
            {
                BreakOnHandChange = false,
                BreakOnDropItem = true,
                BreakOnMove = true,
                BreakOnWeightlessMove = true,
                NeedHand = true,
                RequireCanInteract = true
            };

        _doAfter.TryStartDoAfter(doAfter);
    }

    [SubscribeLocalEvent]
    private void OnInteractHand(
        Entity<SabotagableMachineComponent> ent,
        ref InteractHandEvent args)
    {
        if (args.Handled || ent.Comp.StatusClosed)
            return;

        if (ent.Comp.ToolContainer is null)
            return;

        if (ent.Comp.ToolContainer.ContainedEntities.Count < 1)
            return;

        var ev = new SabotageStopEvent();

        var doAfter = new DoAfterArgs(
            EntityManager,
            args.User,
            ent.Comp.ToolRemoveTime,
            new SabotageToolRemoveDoAfterEvent(),
            eventTarget: ent.Owner,
            target: ent.Owner)
            {
                BreakOnHandChange = false,
                BreakOnDropItem = true,
                BreakOnMove = true,
                BreakOnWeightlessMove = true,
                NeedHand = true,
                RequireCanInteract = true
            };

        _doAfter.TryStartDoAfter(doAfter);
    }

    [SubscribeLocalEvent]
    private void OnUIOpenAttempt(
        Entity<SabotagableMachineComponent> ent,
        ref ActivatableUIOpenAttemptEvent args)
    { /* skip opening the UI when stopping the sabotage is more important
       * doesn't actually work if ToolRemoveTime = 0 */
        if (args.Cancelled)
            return;

        if (ent.Comp.ToolContainer is null)
            return;

        if (ent.Comp.ToolContainer.Count > 0)
            args.Cancel();
    }

    [SubscribeLocalEvent]
    private void OnMachineOpened(
        Entity<SabotagableMachineComponent> ent,
        ref SabotagableMachineOpenedEvent args)
    {
        ent.Comp.StatusClosed = false;
    }

    [SubscribeLocalEvent]
    private void OnPowerChanged(
        Entity<SabotagableMachineComponent> ent,
        ref PowerChangedEvent args)
    {
        if (!ent.Comp.StatusSabotaging
            || !ent.Comp.PauseWithPower)
            return;

        EntityEventArgs ev = default!;

        switch (args.Powered)
        {
            case true: // restore our time
                ent.Comp.SabotageComplete = (_timing.CurTime + ent.Comp.SabotageTimeStored);
                ev = new SabotageUnPausedEvent();
                break;

            case false: // store our remaining time
                ent.Comp.SabotageTimeStored = (ent.Comp.SabotageComplete - _timing.CurTime);
                ev = new SabotagePausedEvent();
                break;
        }

        RaiseLocalEvent(ent, (object)ev);
    }

    [SubscribeLocalEvent]
    private void OnInsertDoAfter(
        Entity<SabotagableMachineComponent> ent,
        ref SabotageToolInsertDoAfterEvent args)
    {
        if (args.Cancelled
            || args.Used is null)
            return;

        if (ent.Comp.ToolContainer is null)
            return;

        ent.Comp.StatusSabotaging = true;
        ent.Comp.SabotageComplete = (_timing.CurTime + ent.Comp.SabotageLength);

        _audio.PlayPredicted(ent.Comp.SoundInsert, ent.Owner, args.User);
        UpdateAmbience(ent, true);

        _appearance.SetData(ent, SabotagableMachineVisuals.ToolState, true);
        _appearance.SetData(ent, SabotagableMachineVisuals.LightState, true);
        _container.Insert(args.Used.Value, ent.Comp.ToolContainer);

        var ev = new SabotageStartEvent();
        RaiseLocalEvent(ent.Owner, ev);
    }

    [SubscribeLocalEvent]
    private void OnRemoveDoAfter(
        Entity<SabotagableMachineComponent> ent,
        ref SabotageToolRemoveDoAfterEvent args)
    {
        if (args.Cancelled)
            return;

        if (ent.Comp.ToolContainer is null)
            return;

        ent.Comp.StatusSabotaging = false;

        _audio.PlayPredicted(ent.Comp.SoundRemove, ent.Owner, args.User);
        UpdateAmbience(ent, false);

        foreach (var tool in ent.Comp.ToolContainer.ContainedEntities)
        {
            _appearance.SetData(ent, SabotagableMachineVisuals.ToolState, false);
            _appearance.SetData(ent, SabotagableMachineVisuals.LightState, false);
            _hands.TryPickupAnyHand(args.User, tool);
        }

        var ev = new SabotageStopEvent();
        RaiseLocalEvent(ent.Owner, ev);
    }

    /* // These are currently not needed for anything internally
    [SubscribeLocalEvent]
    private void OnSabotageStart(
        Entity<SabotagableMachineComponent> ent,
        ref SabotageStartEvent args)
    {
        UpdateAmbience(ent, true);
    }

    [SubscribeLocalEvent]
    private void OnSabotageStop(
        Entity<SabotagableMachineComponent> ent,
        ref SabotageStopEvent args)
    {
        UpdateAmbience(ent, false);
    }
    */

    [SubscribeLocalEvent]
    private void OnSabotagePaused(
        Entity<SabotagableMachineComponent> ent,
        ref SabotagePausedEvent args)
    {
        _appearance.SetData(ent, SabotagableMachineVisuals.LightState, false);
        UpdateAmbience(ent, false);
    }

    [SubscribeLocalEvent]
    private void OnSabotageUnPaused(
        Entity<SabotagableMachineComponent> ent,
        ref SabotageUnPausedEvent args)
    {
        _appearance.SetData(ent, SabotagableMachineVisuals.LightState, true);
        UpdateAmbience(ent, true);
    }

    [SubscribeLocalEvent]
    private void OnSabotageComplete(
        Entity<SabotagableMachineComponent> ent,
        ref SabotageCompleteEvent args)
    {
        ent.Comp.StatusSabotaging = false;
        ent.Comp.StatusSabotaged = true;

        _appearance.SetData(ent, SabotagableMachineVisuals.LightState, false);

        UpdateAmbience(ent, false);

        if (_net.IsServer)
            _audio.PlayPvs(ent.Comp.SoundComplete, ent.Owner);
    }

    private void UpdateAmbience(
        Entity<SabotagableMachineComponent> ent,
        bool sabotaging)
    {
        var sound = sabotaging ? ent.Comp.SoundAmbientSabotage : ent.Comp.SoundAmbientBase;

        if (sound == null)
        {
            _ambient.SetAmbience(ent.Owner, false);
            return;
        }

        _ambient.SetAmbience(ent.Owner, true);
        _ambient.SetSound(ent.Owner, sound);
    }
}

/// <summary>Raised on tool insertion.</summary>
public sealed class SabotageStartEvent : EntityEventArgs;

/// <summary>Raised on tool removal.</summary>
public sealed class SabotageStopEvent : EntityEventArgs;

/// <summary>Raised on power loss.</summary>
public sealed class SabotagePausedEvent : EntityEventArgs;

/// <summary>Raised on power gain.</summary>
public sealed class SabotageUnPausedEvent : EntityEventArgs;

/// <summary>Self explanatory.</summary>
public sealed class SabotageCompleteEvent : EntityEventArgs;

/// <summary>Raised by construction graphs to unlock the container.</summary>
[DataDefinition]
public sealed partial class SabotagableMachineOpenedEvent : EntityEventArgs;

/// <summary>Self explanatory.</summary>
[Serializable, NetSerializable]
public sealed partial class SabotageToolInsertDoAfterEvent : SimpleDoAfterEvent;

/// <summary>Self explanatory.</summary>
[Serializable, NetSerializable]
public sealed partial class SabotageToolRemoveDoAfterEvent : SimpleDoAfterEvent;
