// Adapted from OdinPlus TeleportCreatures 0.4.0. See Modules.md.
using System.Runtime.CompilerServices;
using System;
using System.Collections.Generic;
using System.Globalization;

namespace TeleportCreatures;

internal sealed class TimedContextCache<TKey, TValue> where TKey : IEquatable<TKey>
{
	private readonly double _lifetimeSeconds;

	private TKey? _key;

	private TValue? _value;

	private double _storedAt;

	private bool _hasValue;

	public TimedContextCache(double lifetimeSeconds)
	{
		_lifetimeSeconds = Math.Max(0.0, lifetimeSeconds);
	}

	public bool TryGet(TKey key, double now, out TValue value)
	{
		if (!_hasValue || !EqualityComparer<TKey>.Default.Equals(_key, key) || now < _storedAt || !(now < _storedAt + _lifetimeSeconds))
		{
			Clear();
			value = default(TValue);
			return false;
		}
		value = _value;
		return true;
	}

	public void Store(TKey key, double now, TValue value)
	{
		_key = key;
		_storedAt = now;
		_value = value;
		_hasValue = true;
	}

	public void Clear()
	{
		_key = default(TKey);
		_value = default(TValue);
		_storedAt = 0.0;
		_hasValue = false;
	}
}

internal readonly struct CreaturePreviewCounts(int allyCount, int enemyCount) : IEquatable<CreaturePreviewCounts>
{
	public int AllyCount { get; } = allyCount;

	public int EnemyCount { get; } = enemyCount;

	public bool Equals(CreaturePreviewCounts other)
	{
		if (AllyCount == other.AllyCount)
		{
			return EnemyCount == other.EnemyCount;
		}
		return false;
	}

	public override bool Equals(object? obj)
	{
		if (obj is CreaturePreviewCounts other)
		{
			return Equals(other);
		}
		return false;
	}

	public override int GetHashCode()
	{
		return (AllyCount * 397) ^ EnemyCount;
	}
}

internal readonly struct CreaturePreviewCacheKey(object? player, object? session, object? portal, object policy, string prefabName, string tag, bool includeAllies, AllyTransportMessageMode allyDisplayMode, AllySelectionMode allyMode, bool includeEnemies, AllyTransportMessageMode enemyDisplayMode, EnemyPortalMode enemyMode) : IEquatable<CreaturePreviewCacheKey>
{
	private static class NullIdentity
	{
		public static readonly object Value = new object();
	}

	private readonly object? _player = player;

	private readonly object? _session = session;

	private readonly object? _portal = portal;

	private readonly object _policy = policy ?? throw new ArgumentNullException("policy");

	private readonly string _prefabName = prefabName ?? string.Empty;

	private readonly string _tag = tag ?? string.Empty;

	private readonly bool _includeAllies = includeAllies;

	private readonly AllyTransportMessageMode _allyDisplayMode = allyDisplayMode;

	private readonly AllySelectionMode _allyMode = allyMode;

	private readonly bool _includeEnemies = includeEnemies;

	private readonly AllyTransportMessageMode _enemyDisplayMode = enemyDisplayMode;

	private readonly EnemyPortalMode _enemyMode = enemyMode;

	public bool IsForPortal(object? portal)
	{
		return _portal == portal;
	}

	public bool Equals(CreaturePreviewCacheKey other)
	{
		if (_player == other._player && _session == other._session && _portal == other._portal && _policy == other._policy && string.Equals(_prefabName, other._prefabName, StringComparison.Ordinal) && string.Equals(_tag, other._tag, StringComparison.Ordinal) && _includeAllies == other._includeAllies && _allyDisplayMode == other._allyDisplayMode && _allyMode == other._allyMode && _includeEnemies == other._includeEnemies && _enemyDisplayMode == other._enemyDisplayMode)
		{
			return _enemyMode == other._enemyMode;
		}
		return false;
	}

	public override bool Equals(object? obj)
	{
		if (obj is CreaturePreviewCacheKey other)
		{
			return Equals(other);
		}
		return false;
	}

	public override int GetHashCode()
	{
		return AddHash(AddHash(AddHash(AddHash(AddHash(AddHash(AddHash(AddHash(AddHash(AddHash(AddHash(RuntimeHelpers.GetHashCode(_player ?? NullIdentity.Value), RuntimeHelpers.GetHashCode(_session ?? NullIdentity.Value)), RuntimeHelpers.GetHashCode(_portal ?? NullIdentity.Value)), RuntimeHelpers.GetHashCode(_policy)), StringComparer.Ordinal.GetHashCode(_prefabName)), StringComparer.Ordinal.GetHashCode(_tag)), _includeAllies ? 1 : 0), (int)_allyDisplayMode), (int)_allyMode), _includeEnemies ? 1 : 0), (int)_enemyDisplayMode), (int)_enemyMode);
	}

	private static int AddHash(int hash, int value)
	{
		return (hash * 397) ^ value;
	}
}

internal static class CreaturePreviewCountCalculator
{
	public static CreaturePreviewCounts Count<T>(IReadOnlyList<T> candidates, bool includeAllies, bool includeEnemies, Func<T, bool> isEligibleAlly, Func<T, bool> isEligibleEnemy)
	{
		int num = 0;
		int num2 = 0;
		for (int i = 0; i < candidates.Count; i++)
		{
			T arg = candidates[i];
			if (includeAllies && isEligibleAlly(arg))
			{
				num++;
			}
			if (includeEnemies && isEligibleEnemy(arg))
			{
				num2++;
			}
		}
		return new CreaturePreviewCounts(num, num2);
	}
}

internal static class CreatureTeleportDiagnostics
{
	public static string FormatCapture(TransportTransitionKind transitionKind, string player, string source, string requestedDestination, int allies, int enemies)
	{
		return string.Format("TeleportCaptured: transition={0} player={1} source={2} requestedDestination={3} allies={4} enemies={5}", new object[6] { transitionKind, player, source, requestedDestination, allies, enemies });
	}

	public static string FormatMovement(bool isEnemy, TransportTransitionKind transitionKind, string prefabName, string customName, string zdoId, string source, string destination, string method)
	{
		return string.Format("{0}: transition={1} prefab={2} name={3} zdo={4} source={5} destination={6} method={7}", new object[8]
		{
			isEnemy ? "EnemyMoved" : "AllyMoved",
			transitionKind,
			prefabName,
			customName,
			zdoId,
			source,
			destination,
			method
		});
	}

	public static string FormatCompletion(TransportTransitionKind transitionKind, string player, string source, string destination, int movedAllies, int movedEnemies, int skippedAllies, int skippedEnemies)
	{
		return string.Format("TeleportCompleted: transition={0} player={1} source={2} destination={3} movedAllies={4} movedEnemies={5} skippedAllies={6} skippedEnemies={7}", new object[8] { transitionKind, player, source, destination, movedAllies, movedEnemies, skippedAllies, skippedEnemies });
	}

	public static string FormatSkip(bool isEnemy, TransportTransitionKind transitionKind, string prefabName, string customName, string zdoId, string source, string reason)
	{
		return string.Format("{0}: transition={1} prefab={2} name={3} zdo={4} source={5} reason={6}", new object[7]
		{
			isEnemy ? "EnemySkipped" : "AllySkipped",
			transitionKind,
			prefabName,
			customName,
			zdoId,
			source,
			reason
		});
	}

	public static string FormatFiltered(TransportTransitionKind transitionKind, string player, int eligibleAllies, int eligibleEnemies, int outOfRangeAllies, int outOfRangeEnemies, int transitionDisabledAllies, int transitionDisabledEnemies, int policyDeniedAllies, int policyDeniedEnemies)
	{
		return string.Format("CreatureFilterSummary: transition={0} player={1} eligibleAllies={2} eligibleEnemies={3} outOfRangeAllies={4} outOfRangeEnemies={5} transitionDisabledAllies={6} transitionDisabledEnemies={7} policyDeniedAllies={8} policyDeniedEnemies={9}", new object[10] { transitionKind, player, eligibleAllies, eligibleEnemies, outOfRangeAllies, outOfRangeEnemies, transitionDisabledAllies, transitionDisabledEnemies, policyDeniedAllies, policyDeniedEnemies });
	}

	public static string FormatMount(string outcome, TransportTransitionKind transitionKind, string prefabName, string zdoId, string source, string destination, string detail)
	{
		return string.Format("MountTransport: outcome={0} transition={1} prefab={2} zdo={3} source={4} destination={5} detail={6}", new object[7] { outcome, transitionKind, prefabName, zdoId, source, destination, detail });
	}

	public static string FormatPosition(float x, float y, float z)
	{
		return string.Format(CultureInfo.InvariantCulture, "({0:0.0}, {1:0.0}, {2:0.0})", x, y, z);
	}
}

public enum TransportTransitionKind
{
	Portal,
	DungeonEntry,
	DungeonExit,
	Basement
}

internal static class CreatureTransitionPolicy
{
	public static bool IsEnabled(EnemyTeleportConfig config, TransportTransitionKind kind, bool basementsInstalled)
	{
		switch (kind)
		{
		default:
			return config.Dungeons.Enabled;
		case TransportTransitionKind.Basement:
			if (basementsInstalled)
			{
				return config.Basements.Enabled;
			}
			return false;
		case TransportTransitionKind.Portal:
			return config.Portals.Enabled;
		}
	}

	public static bool IsEnabled(AllyTeleportConfig config, TransportTransitionKind kind, bool basementsInstalled)
	{
		switch (kind)
		{
		default:
			return config.Dungeons.Enabled;
		case TransportTransitionKind.Basement:
			if (basementsInstalled)
			{
				return config.Basements.Enabled;
			}
			return false;
		case TransportTransitionKind.Portal:
			return config.Portals.Enabled;
		}
	}

	public static bool IsEnabled(MountTeleportConfig config, TransportTransitionKind kind, bool basementsInstalled)
	{
		switch (kind)
		{
		default:
			return config.Dungeons.Enabled;
		case TransportTransitionKind.Basement:
			if (basementsInstalled)
			{
				return config.Basements.Enabled;
			}
			return false;
		case TransportTransitionKind.Portal:
			return config.Portals.Enabled;
		}
	}

	public static bool IsEnabled(PlayerAllyTeleportConfig config, TransportTransitionKind kind, bool basementsInstalled)
	{
		switch (kind)
		{
		default:
			return config.Dungeons.Enabled;
		case TransportTransitionKind.Basement:
			if (basementsInstalled)
			{
				return config.Basements.Enabled;
			}
			return false;
		case TransportTransitionKind.Portal:
			return config.Portals.Enabled;
		}
	}
}

internal sealed class CreatureTransportMetrics
{
	public int CharactersScanned { get; private set; }

	public int CandidatesEvaluated { get; private set; }

	public int ClearanceChecks { get; private set; }

	public void RecordCharacterScanned()
	{
		CharactersScanned++;
	}

	public void RecordCandidateEvaluated()
	{
		CandidatesEvaluated++;
	}

	public void RecordClearanceCheck()
	{
		ClearanceChecks++;
	}
}

internal static class DirectTeleportDecision
{
	public static bool ShouldShowVikingsDontRunAlert(bool isLocalPlayer, bool pluginEnabled, bool isAlive, bool messageHudAvailable, bool localizationAvailable, int eligibleEnemyCount, int frame, int lastAlertFrame)
	{
		if (isLocalPlayer && pluginEnabled && isAlive && messageHudAvailable && localizationAvailable && eligibleEnemyCount > 0)
		{
			return frame != lastAlertFrame;
		}
		return false;
	}

	public static bool ShouldBlockPortal(bool isLocalPlayer, bool isBasement, bool hasPortalContext, bool pluginEnabled, bool enemiesEnabled, EnemyPortalMode mode, int eligibleEnemyCount)
	{
		if (isLocalPlayer && !isBasement && hasPortalContext && pluginEnabled && enemiesEnabled && mode == EnemyPortalMode.VikingsDontRun)
		{
			return eligibleEnemyCount > 0;
		}
		return false;
	}

	public static bool ShouldCapture(bool teleportSucceeded, bool isLocalPlayer, bool isBasement, bool nativePortalTransition, bool hasPortalContext, bool transitionEnabled)
	{
		return teleportSucceeded && isLocalPlayer && !isBasement && !nativePortalTransition && hasPortalContext && transitionEnabled;
	}
}
