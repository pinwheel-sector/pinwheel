using Content.Shared.Whitelist;
using Robust.Shared.Audio;
using Robust.Shared.Containers;
using Robust.Shared.GameStates;
using Robust.Shared.Serialization;
using Robust.Shared.Timing;

namespace Content.Shared._Pinwheel.Sabotage;

/// <summary>
/// Generic component handling sabotage tool insertion and function.
/// Event based, consequences are handled by target systems.
/// </summary>
[RegisterComponent]
[NetworkedComponent, AutoGenerateComponentState]
[Access(typeof(SabotagableMachineSystem))]
public sealed partial class SabotagableMachineComponent : Component
{
    /// <summary>How long the sabotage takes.</summary>
    [DataField, AutoNetworkedField]
    [ViewVariables(VVAccess.ReadWrite)]
    public TimeSpan SabotageLength = TimeSpan.FromMinutes(2);

    /// <summary>Remaining sabotage time at last pause.</summary>
    [DataField, AutoNetworkedField]
    [ViewVariables(VVAccess.ReadWrite)]
    public TimeSpan SabotageTimeStored = new();

    /// <summary>When the sabotage will complete.</summary>
    [DataField, AutoNetworkedField]
    [ViewVariables(VVAccess.ReadOnly)]
    public TimeSpan SabotageComplete = new();

    /// <summary>Should we un/pause when we get gain/lose power.</summary>
    [DataField, AutoNetworkedField]
    [ViewVariables(VVAccess.ReadWrite)]
    public bool PauseWithPower = true;

    /// <summary>Is the container obstructed by a lock or panel or somesuch.</summary>
    [DataField, AutoNetworkedField]
    [ViewVariables(VVAccess.ReadWrite)]
    public bool StatusClosed = true;

    /// <summary>Is the sabotage complete.</summary>
    [DataField, AutoNetworkedField]
    [ViewVariables(VVAccess.ReadOnly)]
    public bool StatusSabotaged = false;

    /// <summary>Is the sabotage currently in progress.</summary>
    [DataField, AutoNetworkedField]
    [ViewVariables(VVAccess.ReadOnly)]
    public bool StatusSabotaging = false;

    /// <summary>Delay on inserting the tool.</summary>
    [DataField, AutoNetworkedField]
    [ViewVariables(VVAccess.ReadWrite)]
    public TimeSpan ToolInsertTime = TimeSpan.FromSeconds(6);

    /// <summary>Delay on removing the tool.</summary>
    [DataField, AutoNetworkedField]
    [ViewVariables(VVAccess.ReadWrite)]
    public TimeSpan ToolRemoveTime = TimeSpan.FromSeconds(6);

    /// <summary>Reference to tool container.</summary>
    /// <remarks>This is not a DataField because it gets written to at CompInit which trips serialization tests.</remarks>
    public ContainerSlot? ToolContainer;

    /// <summary>Whitelist for inserting the tool.</summary>
    [DataField, ViewVariables(VVAccess.ReadOnly)]
    public EntityWhitelist ToolWhitelist = new();

    /// <summary>Tool insert sound.</summary>
    [DataField, ViewVariables(VVAccess.ReadWrite)]
    public SoundSpecifier? SoundInsert = default!;

    /// <summary>Tool remove sound</summary>
    [DataField, ViewVariables(VVAccess.ReadWrite)]
    public SoundSpecifier? SoundRemove = default!;

    /// <summary>Sabotage complete sound.</summary>
    [DataField, ViewVariables(VVAccess.ReadWrite)]
    public SoundSpecifier? SoundComplete = default!;

    /// <summary>Ambience while the machine is not being sabotaged.</summary>
    /// <remarks>This only exists because AmbientSoundSystem is so sucks.</remarks>
    [DataField, ViewVariables(VVAccess.ReadWrite)]
    public SoundSpecifier? SoundAmbientBase = default!;

    /// <summary>Ambience while the machine is, in fact, being sabotaged.</summary>
    [DataField, ViewVariables(VVAccess.ReadWrite)]
    public SoundSpecifier? SoundAmbientSabotage = default!;
}

[Serializable, NetSerializable]
public enum SabotagableMachineVisuals
{
    ShellState,
    ToolState,
    LightState,
}

[Serializable, NetSerializable]
public enum SabotagableMachineVisualLayers
{
    Label, // part of shell
    Cover, // part of shell
    Tool,
    Lights,
}
