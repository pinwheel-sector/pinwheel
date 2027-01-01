using Content.Shared.Tools;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;

namespace Content.Shared._Pinwheel.Rust;

[RegisterComponent]
public sealed partial class StructureRustComponent : Component
{
    /// <summary>Is this entity rusted.</summary>
    [DataField]
    public bool Rusted = true;

    /// <summary>Tool quality needed to remove rust.</summary>
    [DataField]
    public ProtoId<ToolQualityPrototype> RemoveQuality = "Brushing";

    /// <summary>DoAfter length for removing rust.</summary>
    [DataField]
    public TimeSpan RemoveTime = TimeSpan.FromSeconds(4);
}

[Serializable, NetSerializable]
public enum StructureRustVisuals
{
    Rust
}
