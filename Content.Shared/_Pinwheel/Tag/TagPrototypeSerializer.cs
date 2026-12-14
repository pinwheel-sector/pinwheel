using Content.Shared.Tag;
using Robust.Shared.IoC;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization.Manager;
using Robust.Shared.Serialization.Manager.Attributes;
using Robust.Shared.Serialization.Markdown;
using Robust.Shared.Serialization.Markdown.Mapping;
using Robust.Shared.Serialization.Markdown.Sequence;
using Robust.Shared.Serialization.Markdown.Validation;
using Robust.Shared.Serialization.Markdown.Value;
using Robust.Shared.Serialization.TypeSerializers.Interfaces;
using static Robust.Shared.Serialization.Manager.ISerializationManager;

namespace Robust.Shared.Serialization.TypeSerializers.Implementations;

/// <summary>
///     Serializer used automatically for <see cref="TagPrototype"/> types.
/// </summary>
[TypeSerializer]
public sealed partial class TagPrototypeSerializer :
    ITypeSerializer<TagPrototype, ValueDataNode>,
    ITypeCopyCreator<TagPrototype>
{
    [Dependency] private IPrototypeManager _proto = default!;

    public ValidationNode Validate(
        ISerializationManager serialization,
        ValueDataNode node,
        IDependencyCollection dependencies,
        ISerializationContext? context = null)
    {
        if (_proto.TryGetKindFrom<TagPrototype>(out _) && _proto.HasMapping<TagPrototype>(node.Value))
            return new ValidatedValueNode(node);

        return new ErrorNode(node, $"No {nameof(TagPrototype)} found with id {node.Value}");
    }

    public TagPrototype Read(
        ISerializationManager serialization,
        ValueDataNode node,
        IDependencyCollection dependencies,
        SerializationHookContext hookCtx,
        ISerializationContext? context = null,
        InstantiationDelegate<TagPrototype>? instanceProvider = null)
    {
        return new TagPrototype(node.Value);
    }

    public DataNode Write(
        ISerializationManager serialization,
        TagPrototype value,
        IDependencyCollection dependencies,
        bool alwaysWrite = false,
        ISerializationContext? context = null)
    {
        return new ValueDataNode(value.ID);
    }

    public TagPrototype CreateCopy(
        ISerializationManager serializationManager,
        TagPrototype source,
        IDependencyCollection dependencies,
        SerializationHookContext hookCtx,
        ISerializationContext? context = null)
    {
        return source;
    }
}
