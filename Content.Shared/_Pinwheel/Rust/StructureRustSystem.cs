using Content.Shared.DoAfter;
using Content.Shared.Interaction;
using Content.Shared.Tools;
using Content.Shared.Tools.Components;
using Content.Shared.Tools.Systems;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;

namespace Content.Shared._Pinwheel.Rust;

/// <summary>
/// Handles the visuals and removal of rust on structures like walls.
/// </summary>
public sealed partial class StructureRustSystem : EntitySystem
{
    [Dependency] private SharedAppearanceSystem _appearance = default!;
    [Dependency] private SharedDoAfterSystem _doAfter = default!;
    [Dependency] private SharedToolSystem _tool = default!;

    [SubscribeLocalEvent]
    private void OnMapInit(
        Entity<StructureRustComponent> ent,
        ref MapInitEvent args)
    {
        _appearance.SetData(ent, StructureRustVisuals.Rust, ent.Comp.Rusted);
    }

    [SubscribeLocalEvent]
    private void OnInteractUsing(
        Entity<StructureRustComponent> ent,
        ref InteractUsingEvent args)
    {
        if (!ent.Comp.Rusted
            || !TryComp<ToolComponent>(args.Used, out var tool))
            return;

        args.Handled = _tool.UseTool(
            args.Used,
            args.User,
            ent.Owner,
            ent.Comp.RemoveTime.Seconds,
            ent.Comp.RemoveQuality,
            new StructureRustDoAfterEvent());
    }

    [SubscribeLocalEvent]
    private void OnDoAfter(
        Entity<StructureRustComponent> ent,
        ref StructureRustDoAfterEvent args)
    {
        if (args.Cancelled)
            return;

        ent.Comp.Rusted = false;
        _appearance.SetData(ent, StructureRustVisuals.Rust, false);
    }
}

[Serializable, NetSerializable]
public sealed partial class StructureRustDoAfterEvent : SimpleDoAfterEvent
{}
