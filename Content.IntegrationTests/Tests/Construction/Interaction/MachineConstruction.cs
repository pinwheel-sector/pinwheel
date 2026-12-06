#nullable enable
using Content.IntegrationTests.Tests.Interaction;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests.Construction.Interaction;

public sealed class MachineConstruction : InteractionTest
{
    private static readonly EntProtoId MachineFrame = "MachineFrame";
    private static readonly EntProtoId Unfinished = "UnfinishedMachineFrame";
    private static readonly EntProtoId ProtolatheBoard = "BoardLatheScience"; // Pinwheel
    private static readonly EntProtoId Protolathe = "MachineLatheScience"; // Pinwheel
    private static readonly EntProtoId Beaker = "Beaker";
    private static readonly EntProtoId AutolatheBoard = "BoardLatheEngineering"; // Pinwheel
    private static readonly EntProtoId Autolathe = "MachineLatheEngineering"; // Pinwheel

    [Test]
    public async Task ConstructProtolathe()
    {
        await StartConstruction(MachineFrame);
        await InteractUsing(Steel, 5);
        ClientAssertPrototype(Unfinished, Target);
        await Interact(Wrench, Cable);
        AssertPrototype(MachineFrame);
        await Interact(ProtolatheBoard, Manipulator1, Manipulator1, Manipulator1, Manipulator1, Manipulator1, Steel, Steel, Steel, Steel, Steel, Screw); // Pinwheel
        AssertPrototype(Protolathe);
    }

    [Test]
    public async Task DeconstructProtolathe()
    {
        await StartDeconstruction(Protolathe);
        await Interact(Screw, Pry);
        AssertPrototype(MachineFrame);
        await Interact(Pry, Cut);
        AssertPrototype(Unfinished);
        await Interact(Wrench, Screw);
        AssertDeleted();
        await AssertEntityLookup(
            (Steel, 10),
            (Cable, 1),
            (Manipulator1, 5),
            (ProtolatheBoard, 1));
    }

    [Test]
    public async Task ChangeMachine()
    {
        // Partially deconstruct a protolathe.
        await SpawnTarget(Protolathe);
        await Interact(Screw, Pry, Pry);
        AssertPrototype(MachineFrame);

        // Change it into an autolathe
        await InteractUsing(AutolatheBoard);
        AssertPrototype(MachineFrame);
        await Interact(Manipulator1, Manipulator1, Manipulator1, Manipulator1, Manipulator1, Steel, Steel, Steel, Steel, Steel, Screw);
        AssertPrototype(Autolathe);
    }
}

