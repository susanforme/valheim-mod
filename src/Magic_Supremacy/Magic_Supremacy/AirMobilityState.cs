using UnityEngine;

namespace Magic_Supremacy;

public sealed class AirMobilityState
{
	public bool WasGrounded = true;
	public bool SecondJumpUsed;
	public bool JumpReleasedAfterTakeoff;
	public bool WasJumpHeldLastFrame;
	public bool AirMobilityArmed;
	public float AirborneTime;
	public float DashLockUntil;
	public Vector3 DashDirection = Vector3.zero;
	public float DashSpeed;
	public bool DashFlattenVerticalVelocity;
	public bool DashKeepConstantHeight;
	public float DashFlatY;
}
