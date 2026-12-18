using Content.Shared.DeviceLinking.Components;
using Content.Shared.DeviceLinking.Systems;
using Content.Shared.DeviceLinking.Events;
using Content.Shared.Placeable;
using Content.Shared._Pinwheel.AlienRock;
using Content.Shared.Power.EntitySystems;
using System.Diagnostics.CodeAnalysis;

namespace Content.Shared._Pinwheel.AlienRock.Equipment;

/// <summary>
/// Manages linking and controlling the console & destroyer, and destruction
/// </summary>
public abstract partial class SharedAlienDestroyerSystem : EntitySystem
{
    [Dependency] private SharedPowerReceiverSystem _powerReceiver = default!;
    [Dependency] private DeviceLinkSystem _deviceLink = default!;

    [SubscribeLocalEvent]
    private void OnItemPlaced(
        Entity<AlienDestroyerComponent> ent,
        ref ItemPlacedEvent args)
    {
        ent.Comp.CurrentArtifact = args.OtherEntity;
        Dirty(ent);
    }

    [SubscribeLocalEvent]
    private void OnItemRemoved(
        Entity<AlienDestroyerComponent> ent,
        ref ItemRemovedEvent args)
    {
        if (args.OtherEntity != ent.Comp.CurrentArtifact)
            return;

        ent.Comp.CurrentArtifact = null;
        Dirty(ent);
    }

    [SubscribeLocalEvent]
    private void OnConsoleMapInit(
        Entity<AlienDestroyerConsoleComponent> ent,
        ref MapInitEvent args)
    {
        if (!TryComp<DeviceLinkSourceComponent>(ent, out var source))
            return;

        var linkedEntities = _deviceLink.GetLinkedSinks((ent.Owner, source), ent.Comp.LinkingPort);

        foreach (var sink in linkedEntities)
        {
            if (!TryComp<AlienDestroyerComponent>(sink, out var destroyer))
                continue;

            ent.Comp.Destroyer = sink;
            destroyer.Console = ent.Owner;
            Dirty(ent);
            Dirty(sink, destroyer);
            break;
        }
    }

    [SubscribeLocalEvent]
    private void OnNewLinkConsole(
        Entity<AlienDestroyerConsoleComponent> ent,
        ref NewLinkEvent args)
    {
        if (args.SourcePort != ent.Comp.LinkingPort
            || !HasComp<AlienDestroyerComponent>(args.Sink))
            return;

        ent.Comp.Destroyer = args.Sink;
        Dirty(ent);
    }

    [SubscribeLocalEvent]
    private void OnNewLinkDestroyer(
        Entity<AlienDestroyerComponent> ent,
        ref NewLinkEvent args)
    {
        if (args.SinkPort != ent.Comp.LinkingPort
            || !HasComp<AlienDestroyerConsoleComponent>(args.Source))
            return;

        ent.Comp.Console = args.Source;
        Dirty(ent);
    }

    [SubscribeLocalEvent]
    private void OnLinkAttemptConsole(
        Entity<AlienDestroyerConsoleComponent> ent,
        ref LinkAttemptEvent args)
    {
        if (ent.Comp.Destroyer != null)
            args.Cancelled = true;
    }

    [SubscribeLocalEvent]
    private void OnLinkAttemptDestroyer(
        Entity<AlienDestroyerComponent> ent,
        ref LinkAttemptEvent args)
    {
        if (ent.Comp.Console != null)
            args.Cancelled = true;
    }

    [SubscribeLocalEvent]
    private void OnPortDisconnectedConsole(
        Entity<AlienDestroyerConsoleComponent> ent,
        ref SinkPortDisconnectedEvent args)
    {
        if (args.Port != ent.Comp.LinkingPort
            || ent.Comp.Destroyer == null)
            return;

        ent.Comp.Destroyer = null;
        Dirty(ent);
    }

    [SubscribeLocalEvent]
    private void OnPortDisconnectedDestroyer(
        Entity<AlienDestroyerComponent> ent,
        ref SourcePortDisconnectedEvent args)
    {
        if (args.Port != ent.Comp.LinkingPort
            || ent.Comp.Console == null)
            return;

        ent.Comp.Console = null;
        Dirty(ent);
    }

    public bool TryGetDestroyer(
        Entity<AlienDestroyerConsoleComponent> ent,
        [NotNullWhen(true)]
        out Entity<AlienDestroyerComponent>? destroyer)
    {
        destroyer = null;

        var consoleEnt = ent.Owner;
        if (!_powerReceiver.IsPowered(consoleEnt))
            return false;

        if (!TryComp<AlienDestroyerComponent>(ent.Comp.Destroyer, out var destroyerComp))
            return false;

        if (!_powerReceiver.IsPowered(ent.Comp.Destroyer.Value))
            return false;

        destroyer = (ent.Comp.Destroyer.Value, destroyerComp);
        return true;
    }

    public bool TryGetArtifactFromConsole(
        Entity<AlienDestroyerConsoleComponent> ent,
        [NotNullWhen(true)]
        out Entity<AlienRockComponent>? artifact)
    {
        artifact = null;

        if (!TryGetDestroyer(ent, out var destroyer))
            return false;

        if (!TryComp<AlienRockComponent>(destroyer.Value.Comp.CurrentArtifact, out var comp))
            return false;

        artifact = (destroyer.Value.Comp.CurrentArtifact.Value, comp);
        return true;
    }

    public bool TryGetConsole(
        Entity<AlienDestroyerComponent> ent,
        [NotNullWhen(true)]
        out Entity<AlienDestroyerConsoleComponent>? console)
    {
        console = null;

        if (!TryComp<AlienDestroyerConsoleComponent>(ent.Comp.Console, out var consoleComp))
            return false;

        console = (ent.Comp.Console.Value, consoleComp);
        return true;
    }
}
