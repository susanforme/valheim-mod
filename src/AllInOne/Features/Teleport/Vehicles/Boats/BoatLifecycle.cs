// Adapted from OdinPlus TeleportBoats 0.1.8. See Modules.md.
using System;

namespace AllInOne.Vehicles.Boats;

internal enum BoatTransportOutcome
{
	NoAttempt,
	NativeNotStarted,
	NativeFailed,
	NoArrivalWater,
	NoOwnedNetworkState,
	MoveBoat
}

internal readonly struct BoatTransportAttempt
{
	public static BoatTransportAttempt None { get; } = new BoatTransportAttempt(string.Empty, BoatTransitionKind.Portal, string.Empty, isStarted: false);

	public string AttemptId { get; }

	public BoatTransitionKind Transition { get; }

	public string BoatId { get; }

	public bool IsStarted { get; }

	private BoatTransportAttempt(string attemptId, BoatTransitionKind transition, string boatId, bool isStarted)
	{
		AttemptId = attemptId;
		Transition = transition;
		BoatId = boatId;
		IsStarted = isStarted;
	}

	public static BoatTransportAttempt Started(string attemptId, BoatTransitionKind transition, string boatId)
	{
		return new BoatTransportAttempt(attemptId, transition, boatId, isStarted: true);
	}

	public BoatTransportCompletion Complete(bool nativeStarted, bool nativeSucceeded, bool hasArrivalWater, bool hasOwnedNetworkState)
	{
		if (!IsStarted)
		{
			return new BoatTransportCompletion(BoatTransportOutcome.NoAttempt, shouldMoveBoat: false);
		}
		if (!nativeStarted)
		{
			return new BoatTransportCompletion(BoatTransportOutcome.NativeNotStarted, shouldMoveBoat: false);
		}
		if (!nativeSucceeded)
		{
			return new BoatTransportCompletion(BoatTransportOutcome.NativeFailed, shouldMoveBoat: false);
		}
		if (!hasArrivalWater)
		{
			return new BoatTransportCompletion(BoatTransportOutcome.NoArrivalWater, shouldMoveBoat: false);
		}
		if (!hasOwnedNetworkState)
		{
			return new BoatTransportCompletion(BoatTransportOutcome.NoOwnedNetworkState, shouldMoveBoat: false);
		}
		return new BoatTransportCompletion(BoatTransportOutcome.MoveBoat, shouldMoveBoat: true);
	}
}

internal readonly struct BoatTransportCompletion(BoatTransportOutcome outcome, bool shouldMoveBoat)
{
	public BoatTransportOutcome Outcome { get; } = outcome;

	public bool ShouldMoveBoat { get; } = shouldMoveBoat;
}

internal enum BoatArrivalAction
{
	Skip,
	MoveLive,
	MoveOwnedRecord
}

internal static class BoatArrivalDecision
{
	public static BoatArrivalAction Select(bool live, bool record, bool owned, bool sourceUnoccupied, bool arrivalUnoccupied)
	{
		if (record && owned && sourceUnoccupied && (!live || arrivalUnoccupied))
		{
			if (!live)
			{
				return BoatArrivalAction.MoveOwnedRecord;
			}
			return BoatArrivalAction.MoveLive;
		}
		return BoatArrivalAction.Skip;
	}
}

internal sealed class BoatTransportLifecycle
{
	private bool _accepted;

	private bool _completed;

	private bool _finished;

	private float? _observeAt;

	private float _nativeAcceptedAt;

	public bool NativeStarted { get; private set; }

	public bool NativeSucceeded { get; private set; }

	public void RecordNativeResult(bool succeeded, float now = 0f)
	{
		if (!_finished)
		{
			NativeStarted = true;
			NativeSucceeded = succeeded;
			_accepted = succeeded;
			_nativeAcceptedAt = now;
		}
	}

	public bool CanComplete(bool arrived, bool areaReady)
	{
		return _accepted && !_completed && !_finished && arrived && areaReady;
	}

	public bool TryBeginCompletion()
	{
		if (!_accepted || _completed || _finished)
		{
			return false;
		}
		_completed = true;
		return true;
	}

	public void AwaitObservation(float now, float delay)
	{
		if (_completed && !_finished)
		{
			_observeAt = now + delay;
		}
	}

	public bool ShouldObserve(float now)
	{
		if (!_finished && _observeAt.HasValue)
		{
			return now >= _observeAt.Value;
		}
		return false;
	}

	public bool TryFinish()
	{
		if (_finished)
		{
			return false;
		}
		_finished = true;
		return true;
	}

	public void Cancel()
	{
		_finished = true;
	}

	public bool ShouldExpire(float now, float timeout)
	{
		if (_accepted && !_completed && !_finished)
		{
			return now - _nativeAcceptedAt >= timeout;
		}
		return false;
	}
}

internal static class BoatWaterSurfaceDecision
{
	public static bool IsUsable(float surface, float ground, float referenceHeight, float maxVerticalDistance, float waterClearance, bool colliderContainsWaterPoint)
	{
		if (colliderContainsWaterPoint && !float.IsNaN(surface) && !float.IsInfinity(surface) && surface > ground + waterClearance)
		{
			return Math.Abs(surface - referenceHeight) <= maxVerticalDistance;
		}
		return false;
	}
}

internal static class BoatWorldGate
{
	public static bool ShouldBlock(bool noPortals, bool noBossPortals, bool bossEventActive)
	{
		if (!noPortals)
		{
			return noBossPortals && bossEventActive;
		}
		return true;
	}
}
