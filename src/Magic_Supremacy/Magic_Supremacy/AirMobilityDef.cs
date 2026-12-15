
namespace Magic_Supremacy;

public sealed class AirMobilityDef
{
	public string DefName = "";
	public string RequiredSEName = "";
	public AirMobilityMode Mode;
	public AirMobilityDirectionMode DirectionMode;
	public float StaminaCost;
	public float EitrCost;
	public float AdrenalineCost;
	public string JumpFxPrefabName = "";
	public string AttachedFxPrefabName = "";
	public bool RequireJumpRelease = true;
	public float MinAirborneTimeBeforeRelease = 0.05f;
	public float MinAirborneTimeBeforeSecondJump = 0.05f;
	public bool AllowStandingStillActivation = true;
	public float MinimumHorizontalSpeedForActivation;
	public float MinimumMoveInputMagnitudeForActivation;
	public bool ResetNegativeVerticalVelocity = true;
	public bool ZeroVerticalVelocityBeforeJump;
	public bool PreserveCurrentHorizontalVelocity = true;
	public bool OverrideVerticalVelocity;
	public float VerticalVelocity;
	public float ForwardVelocity;
	public float DashDistance;
	public float DashLockDuration;
	public bool DashFlattenVerticalVelocity;
	public bool DashKeepConstantHeight;
	public float DashWallBuffer = 0.2f;
	public float DashMinimumUsableDistance = 0.75f;
}
