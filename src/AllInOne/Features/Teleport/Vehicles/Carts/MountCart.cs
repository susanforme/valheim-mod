// Adapted from OdinPlus TeleportCarts 0.3.0. See Modules.md.
using System;
using UnityEngine;

namespace AllInOne.Vehicles.Carts;

internal sealed class MountCartCapture
{
	public ZDOID PullerId { get; }

	public Vector3 PullerSourcePosition { get; }

	public Vector3 LocalPosition { get; }

	public Quaternion LocalRotation { get; }

	public MountCartJointSettings Joint { get; }

	public Vector3 AttachOffset { get; }

	public float DetachDistance { get; }

	public bool HitchFlag { get; }

	public MountCartCapture(ZDOID pullerId, Vector3 pullerSourcePosition, Vector3 localPosition, Quaternion localRotation, MountCartJointSettings joint, Vector3 attachOffset, float detachDistance, bool hitchFlag)
	{
		PullerId = pullerId;
		PullerSourcePosition = pullerSourcePosition;
		LocalPosition = localPosition;
		LocalRotation = localRotation;
		Joint = joint;
		AttachOffset = attachOffset;
		DetachDistance = detachDistance;
		HitchFlag = hitchFlag;
	}
}

internal sealed class MountCartJointSettings
{
	private readonly Vector3 _anchor;

	private readonly Vector3 _connectedAnchor;

	private readonly Vector3 _axis;

	private readonly Vector3 _secondaryAxis;

	private readonly bool _configuredInWorldSpace;

	private readonly bool _swapBodies;

	private readonly bool _enableCollision;

	private readonly bool _enablePreprocessing;

	private readonly SoftJointLimit _linearLimit;

	private readonly SoftJointLimit _lowAngularXLimit;

	private readonly SoftJointLimit _highAngularXLimit;

	private readonly SoftJointLimit _angularYLimit;

	private readonly SoftJointLimit _angularZLimit;

	private readonly SoftJointLimitSpring _linearLimitSpring;

	private readonly float _breakForce;

	private readonly float _breakTorque;

	private readonly float _projectionDistance;

	private readonly float _projectionAngle;

	private readonly float _massScale;

	private readonly float _connectedMassScale;

	private readonly ConfigurableJointMotion _x;

	private readonly ConfigurableJointMotion _y;

	private readonly ConfigurableJointMotion _z;

	private readonly ConfigurableJointMotion _ax;

	private readonly ConfigurableJointMotion _ay;

	private readonly ConfigurableJointMotion _az;

	private readonly JointProjectionMode _projectionMode;

	public MountCartJointSettings(ConfigurableJoint j)
	{
		_anchor = j.anchor;
		_connectedAnchor = j.connectedAnchor;
		_axis = j.axis;
		_secondaryAxis = j.secondaryAxis;
		_configuredInWorldSpace = j.configuredInWorldSpace;
		_swapBodies = j.swapBodies;
		_enableCollision = j.enableCollision;
		_enablePreprocessing = j.enablePreprocessing;
		_linearLimit = j.linearLimit;
		_lowAngularXLimit = j.lowAngularXLimit;
		_highAngularXLimit = j.highAngularXLimit;
		_angularYLimit = j.angularYLimit;
		_angularZLimit = j.angularZLimit;
		_linearLimitSpring = j.linearLimitSpring;
		_breakForce = j.breakForce;
		_breakTorque = j.breakTorque;
		_projectionMode = j.projectionMode;
		_projectionDistance = j.projectionDistance;
		_projectionAngle = j.projectionAngle;
		_massScale = j.massScale;
		_connectedMassScale = j.connectedMassScale;
		_x = j.xMotion;
		_y = j.yMotion;
		_z = j.zMotion;
		_ax = j.angularXMotion;
		_ay = j.angularYMotion;
		_az = j.angularZMotion;
	}

	public void ApplyTo(ConfigurableJoint j)
	{
		j.autoConfigureConnectedAnchor = false;
		j.configuredInWorldSpace = _configuredInWorldSpace;
		j.swapBodies = _swapBodies;
		j.anchor = _anchor;
		j.connectedAnchor = _connectedAnchor;
		j.axis = _axis;
		j.secondaryAxis = _secondaryAxis;
		j.enableCollision = _enableCollision;
		j.enablePreprocessing = _enablePreprocessing;
		j.linearLimit = _linearLimit;
		j.lowAngularXLimit = _lowAngularXLimit;
		j.highAngularXLimit = _highAngularXLimit;
		j.angularYLimit = _angularYLimit;
		j.angularZLimit = _angularZLimit;
		j.linearLimitSpring = _linearLimitSpring;
		j.breakForce = _breakForce;
		j.breakTorque = _breakTorque;
		j.projectionMode = _projectionMode;
		j.projectionDistance = _projectionDistance;
		j.projectionAngle = _projectionAngle;
		j.massScale = _massScale;
		j.connectedMassScale = _connectedMassScale;
		j.xMotion = _x;
		j.yMotion = _y;
		j.zMotion = _z;
		j.angularXMotion = _ax;
		j.angularYMotion = _ay;
		j.angularZMotion = _az;
	}
}

internal readonly struct CartAttachedPose(Vector3 localPosition, Quaternion localRotation, bool hitchFlag = true)
{
	public Vector3 LocalPosition { get; } = localPosition;

	public Quaternion LocalRotation { get; } = localRotation;

	public bool HitchFlag { get; } = hitchFlag;
}

internal readonly struct CartPlacementResult
{
	public bool Success { get; }

	public Vector3 Position { get; }

	private CartPlacementResult(bool success, Vector3 position)
	{
		Success = success;
		Position = position;
	}

	public static CartPlacementResult Placed(Vector3 position)
	{
		return new CartPlacementResult(success: true, position);
	}

	public static CartPlacementResult Failed(Vector3 position)
	{
		return new CartPlacementResult(success: false, position);
	}
}
