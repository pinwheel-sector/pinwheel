using Content.Shared.Actions;
using Content.Shared.Humanoid;
using Robust.Shared.Audio;
using Robust.Shared.Prototypes;

namespace Content.Shared._Pinwheel.Whistle;

/// <summary>
/// On action or use, plays a sound and spawns an entity attached to all entities with <see cref="HumanoidAppearanceComponent"/> in range.
/// </summary>
[RegisterComponent]
public sealed partial class WhistleComponent : Component
{
    /// <summary>Entity prototype to spawn on affected entities.</summary>
    [DataField]
    public EntProtoId Effect = "WhistleExclamation";

    /// <summary>Maximum distance for spawning the effect.</summary>
    [DataField]
    public float Distance = 5f;

    /// <summary>Entity prototype for the whistling action. </summary>
    [DataField]
    public EntProtoId ActionId = "ActionWhistle";

    [DataField]
    public EntityUid? Action;

    /// <summary>Sound to play on use.</summary>
    [DataField]
    public SoundSpecifier? WhistleSound;
}

public sealed partial class WhistleActionEvent : InstantActionEvent;
