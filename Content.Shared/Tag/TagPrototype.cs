using Robust.Shared.Prototypes;
// Pinwheel-stt
using Robust.Shared.Serialization;
using Robust.Shared.Serialization.TypeSerializers.Implementations.Generic;
using Robust.Shared.Toolshed.TypeParsers;
// Pinwheel-end

namespace Content.Shared.Tag;

/// <summary>
/// Prototype representing a tag in YAML.
/// Meant to only have an ID property, as that is the only thing that
/// gets saved in TagComponent.
/// </summary>
[Prototype("Tag")]
[Serializable, NetSerializable] // Pinwheel
public sealed partial class TagPrototype : // Pinwheel
    IPrototype,
    IComparable<TagPrototype>,
    IEqualityComparer<TagPrototype>,
    IAsType<string>,
    IEquatable<string>
{
    [IdDataField, ViewVariables]
    public string ID { get; private set; } = string.Empty;

    // Pinwheel-stt
    public TagPrototype(string id)
    {
        ID = id;
    }

    public static implicit operator TagPrototype(string id)
    {
        return new TagPrototype(id);
    }

    public bool Equals(string? other)
    {
        return ID == other;
    }

    public bool Equals(TagPrototype? tagX, TagPrototype? tagY)
    {
        if (tagX is null) return false;
        if (tagY is null) return false;
        return tagX.ID == tagY.ID;
    }

    public int GetHashCode(TagPrototype tag)
    {
        return tag.ID.GetHashCode();
    }

    public int CompareTo(TagPrototype? other)
    {
        if (other == null)
            return 1;

        return string.Compare(ID, other.ID, StringComparison.Ordinal);
    }

    public string AsType() => ID;

    public override string ToString() => ID ?? string.Empty;
    // Pinwheel-end
}
