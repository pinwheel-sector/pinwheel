using Content.Shared.Actions;
using Content.Shared.Coordinates;
using Content.Shared.Humanoid;
using Content.Shared.Interaction.Events;
using Content.Shared.Inventory;
using Content.Shared.Stealth.Components;
using Content.Shared.Timing.Components;
using Content.Shared.Timing.Systems;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Timing;

namespace Content.Shared._Pinwheel.Whistle;

/// <summary>
/// On action or use, plays a sound and spawns an entity attached to all entities with <see cref="HumanoidAppearanceComponent"/> in range.
/// </summary>
public sealed partial class WhistleSystem : EntitySystem
{
    [Dependency] private SharedActionsSystem _actions = default!;
    [Dependency] private SharedAudioSystem _audio = default!;
    [Dependency] private EntityLookupSystem _entityLookup = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private UseDelaySystem _useDelay = default!;

    [SubscribeLocalEvent]
    private void OnGetActions(
        Entity<WhistleComponent> ent,
        ref GetItemActionsEvent args)
    {
        if (args.SlotFlags == SlotFlags.POCKET)
            return;

        args.AddAction(ref ent.Comp.Action, ent.Comp.ActionId);
    }

    [SubscribeLocalEvent]
    private void OnWhistleAction(
        Entity<WhistleComponent> ent,
        ref WhistleActionEvent args)
    {
        if (args.Handled || !_timing.IsFirstTimePredicted)
            return;

        if (!TryComp(ent, out UseDelayComponent? delay))
            return;

        MakeLoudWhistle(ent, delay, args.Performer);
        args.Handled = true;
    }

    [SubscribeLocalEvent]
    private void OnUseInHand(
        Entity<WhistleComponent> ent,
        ref UseInHandEvent args)
    {
        if (args.Handled || !_timing.IsFirstTimePredicted)
            return;

        if (!TryComp(ent, out UseDelayComponent? delay))
            return;

        MakeLoudWhistle(ent, delay, args.User);
        args.Handled = true;
    }

    private void MakeLoudWhistle(
        Entity<WhistleComponent> ent,
        UseDelayComponent delayComp,
        EntityUid user)
    {
        _actions.SetCooldown(ent.Comp.Action, delayComp.Delay);
        _useDelay.SetLength(user, delayComp.Delay);
        _useDelay.TryResetDelay((ent, delayComp));

        _audio.PlayPredicted(ent.Comp.WhistleSound, ent.Owner, user);

        foreach (var iterator in
            _entityLookup.GetEntitiesInRange<HumanoidProfileComponent>(_transform.GetMapCoordinates(ent),
            ent.Comp.Distance))
        {
            if (TryComp(iterator, out StealthComponent? stealth)
                && stealth.Enabled)
                continue;

            if (iterator.Owner == user)
                continue;

            SpawnAttachedTo(ent.Comp.Effect, iterator.Owner.ToCoordinates());
        }
    }
}
