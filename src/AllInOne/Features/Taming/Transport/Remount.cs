// Adapted from OdinPlus TeleportCreatures 0.4.0. See Modules.md.
using System;

namespace TeleportCreatures;

internal enum MountRemountState
{
	Pending,
	WaitingForInstance,
	RemountRequested,
	Remounted,
	Fallback
}

internal enum MountRemountAction
{
	None,
	RequestRemount
}

internal enum MountFallbackReason
{
	None,
	Timeout,
	NoSaddle,
	OutOfRange,
	RemountRefused,
	PlayerDead,
	NewTeleport,
	ControllingOther
}

internal readonly struct MountRemountObservation(bool instanceFound, bool viewValid, bool saddleActive, bool inRange, bool playerControllingMount, bool playerControllingOther, bool playerDead, bool playerTeleporting)
{
	public bool InstanceFound { get; } = instanceFound;

	public bool ViewValid { get; } = viewValid;

	public bool SaddleActive { get; } = saddleActive;

	public bool InRange { get; } = inRange;

	public bool PlayerControllingMount { get; } = playerControllingMount;

	public bool PlayerControllingOther { get; } = playerControllingOther;

	public bool PlayerDead { get; } = playerDead;

	public bool PlayerTeleporting { get; } = playerTeleporting;
}

internal sealed class MountRemountDecision
{
	public const float DefaultArrivalTimeoutSeconds = 6f;

	public const float DefaultPendingTimeoutSeconds = 60f;

	public const float DefaultRetrySeconds = 1f;

	public const int DefaultMaximumRequests = 3;

	private readonly float _arrivalTimeout;

	private readonly float _pendingTimeout;

	private readonly float _retrySeconds;

	private readonly int _maximumRequests;

	private float _startedAt;

	private float _deadline;

	private float _lastRequestAt;

	private bool _sawInstance;

	private bool _sawSaddle;

	private bool _sawInRange;

	public MountRemountState State { get; private set; }

	public MountFallbackReason FallbackReason { get; private set; }

	public int RequestCount { get; private set; }

	public bool IsFinished
	{
		get
		{
			MountRemountState state = State;
			if ((uint)(state - 3) <= 1u)
			{
				return true;
			}
			return false;
		}
	}

	public MountRemountDecision(float startedAt, float arrivalTimeout = 6f, float pendingTimeout = 60f, float retrySeconds = 1f, int maximumRequests = 3)
	{
		_startedAt = startedAt;
		_arrivalTimeout = arrivalTimeout;
		_pendingTimeout = pendingTimeout;
		_retrySeconds = retrySeconds;
		_maximumRequests = maximumRequests;
	}

	public void OnArrived(float now)
	{
		if (State == MountRemountState.Pending)
		{
			State = MountRemountState.WaitingForInstance;
			_deadline = now + _arrivalTimeout;
		}
	}

	public void Abort(MountFallbackReason reason)
	{
		Fail(reason);
	}

	public MountRemountAction Tick(float now, in MountRemountObservation observation)
	{
		if (IsFinished)
		{
			return MountRemountAction.None;
		}
		if (observation.PlayerDead)
		{
			Fail(MountFallbackReason.PlayerDead);
			return MountRemountAction.None;
		}
		if (State == MountRemountState.Pending)
		{
			if (now - _startedAt > _pendingTimeout)
			{
				Fail(MountFallbackReason.Timeout);
			}
			return MountRemountAction.None;
		}
		if (observation.PlayerControllingMount)
		{
			State = MountRemountState.Remounted;
			return MountRemountAction.None;
		}
		if (observation.PlayerTeleporting)
		{
			Fail(MountFallbackReason.NewTeleport);
			return MountRemountAction.None;
		}
		if (observation.PlayerControllingOther)
		{
			Fail(MountFallbackReason.ControllingOther);
			return MountRemountAction.None;
		}
		bool flag = observation.InstanceFound && observation.ViewValid;
		_sawInstance |= flag;
		_sawSaddle |= flag && observation.SaddleActive;
		_sawInRange |= flag && observation.SaddleActive && observation.InRange;
		if (flag && observation.SaddleActive && observation.InRange && RequestCount < _maximumRequests && (RequestCount == 0 || now - _lastRequestAt >= _retrySeconds))
		{
			RequestCount++;
			_lastRequestAt = now;
			State = MountRemountState.RemountRequested;
			return MountRemountAction.RequestRemount;
		}
		if (RequestCount >= _maximumRequests && now - _lastRequestAt >= _retrySeconds)
		{
			Fail(MountFallbackReason.RemountRefused);
			return MountRemountAction.None;
		}
		if (now >= _deadline)
		{
			Fail((!_sawInstance) ? MountFallbackReason.Timeout : ((!_sawSaddle) ? MountFallbackReason.NoSaddle : ((!_sawInRange) ? MountFallbackReason.OutOfRange : MountFallbackReason.RemountRefused)));
		}
		return MountRemountAction.None;
	}

	private void Fail(MountFallbackReason reason)
	{
		if (!IsFinished)
		{
			State = MountRemountState.Fallback;
			FallbackReason = reason;
		}
	}
}
