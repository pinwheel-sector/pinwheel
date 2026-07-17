using Content.Shared.DeviceNetwork;
using Content.Shared.Medical.SuitSensors;
using Content.Shared.Radio; // Pinwheel - traitor sabotage
using Robust.Shared.Map;
using Robust.Shared.Prototypes; // Pinwheel - traitor sabotage

namespace Content.Server.Medical.CrewMonitoring;

/// <summary>
/// Stores suit sensor status received by a crew monitoring server.
/// </summary>
[RegisterComponent]
[Access(typeof(CrewMonitoringServerSystem))]
public sealed partial class CrewMonitoringServerComponent : Component
{
    /// <summary>
    /// List of all currently connected sensors to this server.
    /// </summary>
    public readonly Dictionary<DeviceAddress, SuitSensorStatus> SensorStatus = new();

    /// <summary>
    /// How long without an update before a sensor is considered lost, in seconds.
    /// </summary>
    [DataField]
    public float SensorTimeout = 10f;

    // Pinwheel-stt - traitor sabotage
    /// <summary>
    /// Has this server been sabotaged
    /// </summary>
    [DataField, ViewVariables(VVAccess.ReadOnly)]
    public bool Sabotaged = false;

    /// <summary>
    /// The radio channel to whine on when something goes wrong
    /// </summary>
    [DataField]
    public ProtoId<RadioChannelPrototype> MessageChannel = "Medical";

    /// <summary>
    /// Message to send when the server's shell is removed
    /// </summary>
    [DataField]
    public LocId MessageOpen = "sabotage-message-open-servers";

    /// <summary>
    /// Message to use when the disk is removed
    /// </summary>
    [DataField]
    public LocId MessageRemove = "sabotage-message-stop-servers";
    // Pinwheel-end - traitor sabotage
}
