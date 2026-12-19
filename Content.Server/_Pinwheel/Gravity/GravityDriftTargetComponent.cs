namespace Content.Server._Pinwheel.Gravity;

[RegisterComponent]
public sealed partial class GravityDriftTargetComponent : Component
{
    /// <summary>How often the drift impulse is applied.</summary>
    [DataField]
    [ViewVariables(VVAccess.ReadWrite)]
    public TimeSpan DriftRate = TimeSpan.FromSeconds(1);

    /// <summary>Next drift impulse time.</summary>
    [DataField]
    [ViewVariables(VVAccess.ReadOnly)]
    public TimeSpan DriftNext;
}
