// Adapted from OdinPlus QuickTeleport 2.0.9 (elg). See Modules.md.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace QuickTeleport.Teleport
{
	public enum ArrivalSafety
	{
		FullWorld,
		TerrainOnly,
		Immediate
	}
	public readonly struct DestinationState(int objectCount, int identityHash, int revisionHash) : IEquatable<DestinationState>
	{
		public int ObjectCount { get; } = objectCount;

		public int IdentityHash { get; } = identityHash;

		public int RevisionHash { get; } = revisionHash;

		public bool HasSameMembership(DestinationState other)
		{
			if (ObjectCount == other.ObjectCount)
			{
				return IdentityHash == other.IdentityHash;
			}
			return false;
		}

		public bool HasSameRevisions(DestinationState other)
		{
			return RevisionHash == other.RevisionHash;
		}

		public bool Equals(DestinationState other)
		{
			if (ObjectCount == other.ObjectCount && IdentityHash == other.IdentityHash)
			{
				return RevisionHash == other.RevisionHash;
			}
			return false;
		}

		public override bool Equals(object? obj)
		{
			if (obj is DestinationState other)
			{
				return Equals(other);
			}
			return false;
		}

		public override int GetHashCode()
		{
			return (((ObjectCount * 397) ^ IdentityHash) * 397) ^ RevisionHash;
		}

		public static bool operator ==(DestinationState left, DestinationState right)
		{
			return left.Equals(right);
		}

		public static bool operator !=(DestinationState left, DestinationState right)
		{
			return !left.Equals(right);
		}
	}
	internal static class DestinationStateFactory
	{
		public static DestinationState FromObjects(IList<ZDO> objects)
		{
			int num = 0;
			bool measure = QuickTeleportPlugin.DiagnosticsEnabled;
			int num2 = 0;
			for (int i = 0; i < objects.Count; i++)
			{
				ZDO zDO = objects[i];
				int hashCode = zDO.m_uid.GetHashCode();
				num ^= RotateLeft(hashCode, hashCode & 0xF);
				if (measure) num2 += (zDO.DataRevision.GetHashCode() * 397) ^ hashCode;
			}
			return new DestinationState(objects.Count, num, num2);
		}

		private static int RotateLeft(int value, int count)
		{
			return (value << count) | (value >>> 32 - count);
		}
	}
	internal static class ExcludedTeleportContext
	{
		private sealed class Scope : IDisposable
		{
			private readonly string? _previousReason;

			private bool _disposed;

			public Scope(string? previousReason)
			{
				_previousReason = previousReason;
			}

			public void Dispose()
			{
				if (!_disposed)
				{
					_disposed = true;
					_depth--;
					_reason = ((_depth > 0) ? _previousReason : null);
				}
			}
		}

		private sealed class EmptyScope : IDisposable
		{
			public static readonly EmptyScope Instance = new EmptyScope();

			public void Dispose()
			{
			}
		}

		public const string ConsoleGotoReason = "console goto";

		public const string MapDebugReason = "map debug";

		public const string RoutedRpcReason = "RPC_TeleportTo";

		private static readonly char[] CommandSeparators = new char[4] { ' ', '\t', '\r', '\n' };

		private static int _depth;

		private static string? _reason;

		public static bool IsActive => _depth > 0;

		public static string? ActiveReason
		{
			get
			{
				if (!IsActive)
				{
					return null;
				}
				return _reason;
			}
		}

		public static bool IsGotoCommand(string? command)
		{
			if (command == null || string.IsNullOrWhiteSpace(command))
			{
				return false;
			}
			string text = command.TrimStart(Array.Empty<char>());
			int num = text.IndexOfAny(CommandSeparators);
			return string.Equals((num < 0) ? text : text.Substring(0, num), "goto", StringComparison.OrdinalIgnoreCase);
		}

		public static IDisposable BeginConsoleCommand(string command)
		{
			if (!IsGotoCommand(command))
			{
				return EmptyScope.Instance;
			}
			return Begin("console goto");
		}

		public static IDisposable BeginMapDebugTeleport()
		{
			return Begin("map debug");
		}

		public static IDisposable BeginRoutedTeleport()
		{
			return Begin("RPC_TeleportTo");
		}

		private static IDisposable Begin(string reason)
		{
			Scope result = new Scope(_reason);
			_depth++;
			_reason = reason;
			return result;
		}
	}
	public static class TeleportEligibility
	{
		public static bool IsEnabled(bool masterEnabled, bool profileEnabled)
		{
			return masterEnabled && profileEnabled;
		}
	}
	public sealed class TeleportPolicy
	{
		public const float PortalVanillaWindow = 8f;

		private const float PortalMoveTimer = 8.001f;

		private const float DungeonMoveTimer = 2.001f;

		private const float TimingEpsilon = 0.0001f;

		private bool _readyObserved;

		private float _readySince;

		private bool _destinationObserved;

		private DestinationState _lastDestinationState;

		private float _stableSince;

		public TeleportProfile Profile { get; }

		public float Elapsed { get; private set; }

		public bool MoveRequested { get; private set; }

		public bool PlayerMoved { get; private set; }

		public bool UsedVanillaFallback { get; private set; }

		public int DestinationMembershipChanges { get; private set; }

		public int DestinationRevisionChanges { get; private set; }

		public int ReadinessLosses { get; private set; }

		public float FirstReadyAt { get; private set; } = -1f;

		public float ReadySince => _readySince;

		public float StableSince => _stableSince;

		public TeleportPolicy(TeleportProfile profile)
		{
			Profile = profile;
		}

		public float Advance(float deltaTime, bool screenIsBlack)
		{
			Elapsed += Math.Max(0f, deltaTime);
			if (!MoveRequested && screenIsBlack)
			{
				MoveRequested = true;
			}
			if (!MoveRequested)
			{
				return 0f;
			}
			if (!Profile.IsPortal)
			{
				return 2.001f;
			}
			return 8.001f;
		}

		public void MarkPlayerMoved()
		{
			PlayerMoved = true;
		}

		public bool CanComplete(bool vanillaReady, DestinationState? destinationState)
		{
			if (!PlayerMoved)
			{
				return false;
			}
			if (Profile.ArrivalSafety == ArrivalSafety.Immediate)
			{
				return true;
			}
			if (!vanillaReady)
			{
				ResetReadiness();
				return false;
			}
			if (!_readyObserved)
			{
				_readyObserved = true;
				_readySince = Elapsed;
				_stableSince = Elapsed;
				if (QuickTeleportPlugin.DiagnosticsEnabled && FirstReadyAt < 0f)
				{
					FirstReadyAt = Elapsed;
				}
			}
			if (Profile.IsPortal && Elapsed >= 8f)
			{
				if (QuickTeleportPlugin.DiagnosticsEnabled) UsedVanillaFallback = true;
				return true;
			}
			if (Profile.ArrivalSafety == ArrivalSafety.FullWorld)
			{
				if (!destinationState.HasValue)
				{
					return false;
				}
				if (!_destinationObserved)
				{
					_destinationObserved = true;
					_lastDestinationState = destinationState.Value;
					_stableSince = Elapsed;
				}
				else
				{
					DestinationState value = destinationState.Value;
					if (!_lastDestinationState.HasSameMembership(value))
					{
						if (QuickTeleportPlugin.DiagnosticsEnabled) DestinationMembershipChanges++;
						_stableSince = Elapsed;
					}
					if (QuickTeleportPlugin.DiagnosticsEnabled && !_lastDestinationState.HasSameRevisions(value))
					{
						DestinationRevisionChanges++;
					}
					_lastDestinationState = value;
				}
				return HasWaitedSince(_stableSince);
			}
			return HasWaitedSince(_readySince);
		}

		public void ResetReadiness()
		{
			if (_readyObserved && QuickTeleportPlugin.DiagnosticsEnabled)
			{
				ReadinessLosses++;
			}
			_readyObserved = false;
			_destinationObserved = false;
			_readySince = 0f;
			_stableSince = 0f;
		}

		private bool HasWaitedSince(float since)
		{
			return Elapsed - since >= Profile.LoadSafetyDelay - 0.0001f;
		}
	}
	public readonly struct TeleportProfile(bool isPortal, float fadeTime, float loadSafetyDelay, ArrivalSafety arrivalSafety)
	{
		public bool IsPortal { get; } = isPortal;

		public float FadeTime { get; } = (fadeTime < 0f) ? 0f : fadeTime;

		public float LoadSafetyDelay { get; } = (loadSafetyDelay < 0f) ? 0f : loadSafetyDelay;

		public ArrivalSafety ArrivalSafety { get; } = arrivalSafety;
	}
	internal sealed class TeleportSession
	{
		public Player Player { get; }

		public TeleportPolicy Policy { get; }

		public bool PositionAnnounced { get; set; }

		public TeleportSession(Player player, TeleportProfile profile)
		{
			Player = player;
			Policy = new TeleportPolicy(profile);
		}
	}
	internal static class TeleportTracker
	{
		private static TeleportSession? _current;

		private static Player? _lastFadedPlayer;

		private static float _lastFadeDuration;

		public static TeleportSession? Updating { get; set; }

		internal static void Reset()
		{
			_current = Updating = null;
			_lastFadedPlayer = null;
			_lastFadeDuration = 0f;
		}

		public static TeleportSession? CurrentFor(Player player)
		{
			if (_current == null || !(_current.Player == player))
			{
				return null;
			}
			return _current;
		}

		public static void Start(Player player, TeleportProfile profile)
		{
			_current = new TeleportSession(player, profile);
			_lastFadedPlayer = player;
			_lastFadeDuration = profile.FadeTime;
		}

		public static void Complete(TeleportSession session)
		{
			if (_current == session)
			{
				_current = null;
			}
		}

		public static void CancelFor(Player player)
		{
			if (_current != null && _current.Player == player)
			{
				_current = null;
			}
			if (Updating != null && Updating.Player == player)
			{
				Updating = null;
			}
		}

		public static bool TryGetFadeDuration(Player player, bool screenIsStillBlack, out float duration)
		{
			TeleportSession teleportSession = CurrentFor(player);
			if (teleportSession != null)
			{
				duration = teleportSession.Policy.Profile.FadeTime;
				return true;
			}
			if (_lastFadedPlayer == player && screenIsStillBlack)
			{
				duration = _lastFadeDuration;
				return true;
			}
			if (_lastFadedPlayer == player)
			{
				_lastFadedPlayer = null;
			}
			duration = 0f;
			return false;
		}
	}
}
