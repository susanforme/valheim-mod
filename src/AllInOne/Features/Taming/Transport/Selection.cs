// Adapted from OdinPlus TeleportCreatures 0.4.0. See Modules.md.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using YamlDotNet.Serialization;

namespace TeleportCreatures;

public sealed class PlayerCreaturePreferences
{
	public int SchemaVersion { get; set; } = 1;

	public PlayerAllyPreferences Allies { get; set; } = new PlayerAllyPreferences();

	public MountFilterConfig Mounts { get; set; } = new MountFilterConfig();

	public static PlayerCreaturePreferences CreateDefault()
	{
		return new PlayerCreaturePreferences();
	}
}

public sealed class PlayerAllyPreferences
{
	public bool Enabled { get; set; } = true;

	public AllySelectionMode Mode { get; set; }

	public PlayerAllyTeleportConfig Teleport { get; set; } = new PlayerAllyTeleportConfig();

	public float SearchRadius { get; set; } = 10f;

	public float SearchHeightRadius { get; set; } = 3f;

	public List<string> Allow { get; set; } = new List<string> { "all" };

	public List<string> Deny { get; set; } = new List<string>();
}

public sealed class PlayerAllyTeleportConfig
{
	public PortalTransportConfig Portals { get; set; } = new PortalTransportConfig();

	public TransitionToggleConfig Dungeons { get; set; } = new TransitionToggleConfig();

	public TransitionToggleConfig Basements { get; set; } = new TransitionToggleConfig();
}

public static class PlayerCreaturePreferencesValidator
{
	public static void Validate(PlayerCreaturePreferences preferences)
	{
		if (preferences == null)
		{
			throw new InvalidDataException("Player creature preferences cannot be null.");
		}
		if (preferences.SchemaVersion != 1)
		{
			throw new InvalidDataException("Only SchemaVersion 1 is supported.");
		}
		if (preferences.Allies == null || preferences.Allies.Teleport == null || preferences.Allies.Teleport.Portals == null || preferences.Allies.Teleport.Dungeons == null || preferences.Allies.Teleport.Basements == null)
		{
			throw new InvalidDataException("Allies and Allies.Teleport sections are required.");
		}
		if (!Enum.IsDefined(typeof(AllySelectionMode), preferences.Allies.Mode))
		{
			throw new InvalidDataException("Allies.Mode must be valid.");
		}
		if (preferences.Allies.SearchRadius <= 0f || preferences.Allies.SearchHeightRadius <= 0f)
		{
			throw new InvalidDataException("Allies.SearchRadius and Allies.SearchHeightRadius must be positive.");
		}
		MountConfigValidator.Validate(preferences.Mounts, "Mounts");
		CreatureMatcher.ValidateList(preferences.Allies.Allow, "Allies.Allow");
		CreatureMatcher.ValidateList(preferences.Allies.Deny, "Allies.Deny");
		CreatureConfigValidator.ValidatePortalRules(preferences.Allies.Teleport.Portals.Rules);
	}
}

public static class PlayerPreferenceSnapshot
{
	public static bool TryReplace(PlayerCreaturePreferences lastValid, string yaml, out PlayerCreaturePreferences retained, out string error)
	{
		try
		{
			PlayerCreaturePreferences playerCreaturePreferences = new DeserializerBuilder().Build().Deserialize<PlayerCreaturePreferences>(yaml);
			PlayerCreaturePreferencesValidator.Validate(playerCreaturePreferences);
			retained = playerCreaturePreferences;
			error = string.Empty;
			return true;
		}
		catch (Exception ex)
		{
			retained = lastValid;
			error = ex.Message;
			return false;
		}
	}
}

public static class CreatureMatcher
{
	private static readonly char[] LegacyRegexCharacters = new char[9] { '^', '$', '[', ']', '(', ')', '|', '+', '\\' };

	public static bool IsMatch(string pattern, string prefabName)
	{
		ValidatePattern(pattern, "filter");
		string text = pattern.Trim();
		if (text.Equals("all", StringComparison.OrdinalIgnoreCase) || text == "*")
		{
			return true;
		}
		if (text.Equals("none", StringComparison.OrdinalIgnoreCase))
		{
			return false;
		}
		string pattern2 = "^" + GlobToRegex(text) + "$";
		return Regex.IsMatch(prefabName ?? string.Empty, pattern2, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
	}

	public static void ValidateList(IEnumerable<string> patterns, string section)
	{
		if (patterns == null)
		{
			throw new InvalidDataException(section + " cannot be null.");
		}
		foreach (string pattern in patterns)
		{
			ValidatePattern(pattern, section);
		}
	}

	private static void ValidatePattern(string pattern, string section)
	{
		if (string.IsNullOrWhiteSpace(pattern))
		{
			throw new InvalidDataException(section + " cannot contain an empty filter.");
		}
		string text = pattern.Trim();
		if (text.StartsWith("regex:", StringComparison.OrdinalIgnoreCase) || text.IndexOfAny(LegacyRegexCharacters) >= 0)
		{
			throw new InvalidDataException(section + " uses legacy regular-expression syntax. Use an exact prefab name or * / ? glob instead.");
		}
	}

	private static string GlobToRegex(string pattern)
	{
		StringBuilder stringBuilder = new StringBuilder();
		for (int i = 0; i < pattern.Length; i++)
		{
			char c = pattern[i];
			StringBuilder stringBuilder2 = stringBuilder;
			stringBuilder2.Append(c switch
			{
				'*' => ".*",
				'?' => ".",
				_ => Regex.Escape(c.ToString()),
			});
		}
		return stringBuilder.ToString();
	}
}

public sealed class PortalContext
{
	public string PrefabName { get; }

	public string Tag { get; }

	internal ZDOID Source { get; set; }

	public bool IsUsable => !string.IsNullOrWhiteSpace(PrefabName);

	public PortalContext(string prefabName, string tag)
	{
		PrefabName = prefabName ?? string.Empty;
		Tag = tag ?? string.Empty;
	}
}

public static class PortalRuleResolver
{
	public static PortalRuleConfig? Select(PortalTransportConfig portals, PortalContext context)
	{
		if (portals == null || context == null || !context.IsUsable)
		{
			return null;
		}
		PortalRuleConfig portalRuleConfig = null;
		foreach (PortalRuleConfig rule in portals.Rules)
		{
			if (Matches(rule, context) && (portalRuleConfig == null || GetEffectivePriority(rule) < GetEffectivePriority(portalRuleConfig)))
			{
				portalRuleConfig = rule;
			}
		}
		return portalRuleConfig;
	}

	public static int GetEffectivePriority(PortalRuleConfig rule)
	{
		return rule.Priority ?? 100;
	}

	public static bool Matches(PortalRuleConfig rule, PortalContext context)
	{
		if (rule?.Source == null || context == null || !context.IsUsable)
		{
			return false;
		}
		List<string> tags = rule.Source.Tags;
		bool flag = tags != null && tags.Count > 0;
		tags = rule.Source.Prefabs;
		bool flag2 = tags != null && tags.Count > 0;
		if (!flag && !flag2)
		{
			return false;
		}
		if (!flag || MatchesAny(rule.Source.Tags, context.Tag))
		{
			if (flag2)
			{
				return MatchesAny(rule.Source.Prefabs, context.PrefabName);
			}
			return true;
		}
		return false;
	}

	private static bool MatchesAny(IEnumerable<string> patterns, string value)
	{
		return patterns.Any((string pattern) => CreatureMatcher.IsMatch(pattern, value));
	}
}

public sealed class EffectiveCreaturePolicy
{
	public CreatureConfig ServerPolicy { get; }

	public PlayerCreaturePreferences PlayerPreferences { get; }

	public bool ShouldCountEnemiesForPortalBlock
	{
		get
		{
			if (ServerPolicy.Enemies.Enabled)
			{
				return ServerPolicy.Enemies.Mode == EnemyPortalMode.VikingsDontRun;
			}
			return false;
		}
	}

	public bool ShouldTransportEnemiesThroughPortals
	{
		get
		{
			if (ServerPolicy.Enemies.Enabled)
			{
				return ServerPolicy.Enemies.Mode == EnemyPortalMode.TakeThemWithYou;
			}
			return false;
		}
	}

	private EffectiveCreaturePolicy(CreatureConfig serverPolicy, PlayerCreaturePreferences playerPreferences)
	{
		ServerPolicy = serverPolicy;
		PlayerPreferences = playerPreferences;
	}

	public static EffectiveCreaturePolicy Create(CreatureConfig server, PlayerCreaturePreferences player)
	{
		CreatureConfigValidator.Validate(server);
		PlayerCreaturePreferencesValidator.Validate(player);
		return new EffectiveCreaturePolicy(server, player);
	}

	public bool IsAllowed(string prefabName, bool isTamed, bool isFollowingPlayer, bool hasCustomName, PortalContext? portalContext = null)
	{
		if (!isTamed || !ServerPolicy.Allies.Enabled || !PlayerPreferences.Allies.Enabled || string.IsNullOrWhiteSpace(prefabName))
		{
			return false;
		}
		if (!AllySelectionPolicy.IsSelected(PlayerPreferences.Allies.Mode, isFollowingPlayer, hasCustomName))
		{
			return false;
		}
		PortalRuleConfig portalRuleConfig = ((portalContext == null) ? null : PortalRuleResolver.Select(ServerPolicy.Allies.Teleport.Portals, portalContext));
		PortalRuleConfig portalRuleConfig2 = ((portalContext == null) ? null : PortalRuleResolver.Select(PlayerPreferences.Allies.Teleport.Portals, portalContext));
		IEnumerable<string> patterns = portalRuleConfig2?.Allow ?? PlayerPreferences.Allies.Allow;
		if (MatchesAllowedList(ServerPolicy.Allies.Allow, prefabName) && (portalRuleConfig?.Allow == null || MatchesAllowedList(portalRuleConfig.Allow, prefabName)) && MatchesAllowedList(patterns, prefabName) && !MatchesAny(ServerPolicy.Allies.Deny, prefabName) && (portalRuleConfig == null || !MatchesAny(portalRuleConfig.Deny, prefabName)) && !MatchesAny(PlayerPreferences.Allies.Deny, prefabName))
		{
			if (portalRuleConfig2 != null)
			{
				return !MatchesAny(portalRuleConfig2.Deny, prefabName);
			}
			return true;
		}
		return false;
	}

	public bool IsTransitionEnabled(TransportTransitionKind transitionKind, bool basementsInstalled)
	{
		if (CreatureTransitionPolicy.IsEnabled(ServerPolicy.Allies.Teleport, transitionKind, basementsInstalled))
		{
			return CreatureTransitionPolicy.IsEnabled(PlayerPreferences.Allies.Teleport, transitionKind, basementsInstalled);
		}
		return false;
	}

	public bool IsMountTransportAllowed(string prefabName, TransportTransitionKind transitionKind, bool basementsInstalled)
	{
		if (ServerPolicy.Mounts.Enabled && PlayerPreferences.Mounts.Enabled && !string.IsNullOrWhiteSpace(prefabName) && CreatureTransitionPolicy.IsEnabled(ServerPolicy.Mounts.Teleport, transitionKind, basementsInstalled) && CreatureTransitionPolicy.IsEnabled(PlayerPreferences.Mounts.Teleport, transitionKind, basementsInstalled) && MatchesAllowedList(ServerPolicy.Mounts.Allow, prefabName) && MatchesAllowedList(PlayerPreferences.Mounts.Allow, prefabName) && !MatchesAny(ServerPolicy.Mounts.Deny, prefabName))
		{
			return !MatchesAny(PlayerPreferences.Mounts.Deny, prefabName);
		}
		return false;
	}

	public bool ShouldScanAlliesFor(TransportTransitionKind transitionKind, bool basementsInstalled)
	{
		if (ServerPolicy.Allies.Enabled && PlayerPreferences.Allies.Enabled && PlayerPreferences.Allies.Mode != AllySelectionMode.None)
		{
			return IsTransitionEnabled(transitionKind, basementsInstalled);
		}
		return false;
	}

	public bool ShouldScanEnemiesFor(TransportTransitionKind transitionKind, bool basementsInstalled)
	{
		if (ServerPolicy.Enemies.Enabled && (transitionKind != TransportTransitionKind.Portal || ShouldTransportEnemiesThroughPortals))
		{
			return IsEnemyTransitionEnabled(transitionKind, basementsInstalled);
		}
		return false;
	}

	public bool ShouldCountEnemiesForPortal(bool requirePortalTransition, bool basementsInstalled)
	{
		if (ServerPolicy.Enemies.Enabled)
		{
			if (requirePortalTransition)
			{
				return IsEnemyTransitionEnabled(TransportTransitionKind.Portal, basementsInstalled);
			}
			return true;
		}
		return false;
	}

	public bool ShouldCapturePortalTransport(bool basementsInstalled)
	{
		if (!ShouldScanAlliesFor(TransportTransitionKind.Portal, basementsInstalled))
		{
			return ShouldScanEnemiesFor(TransportTransitionKind.Portal, basementsInstalled);
		}
		return true;
	}

	public bool ShouldEvaluatePortalWork(bool basementsInstalled)
	{
		if (!ShouldCapturePortalTransport(basementsInstalled))
		{
			return ShouldCountEnemiesForPortalBlock;
		}
		return true;
	}

	public float GetAllySearchRadius()
	{
		return Math.Min(ServerPolicy.Allies.MaximumSearchRadius, PlayerPreferences.Allies.SearchRadius);
	}

	public float GetAllySearchHeightRadius()
	{
		return Math.Min(ServerPolicy.Allies.MaximumSearchHeightRadius, PlayerPreferences.Allies.SearchHeightRadius);
	}

	public bool IsEnemyAllowed(string prefabName)
	{
		return IsEnemyAllowed(prefabName, null);
	}

	public bool IsEnemyAllowed(string prefabName, PortalContext? portalContext)
	{
		if (!ServerPolicy.Enemies.Enabled || string.IsNullOrWhiteSpace(prefabName) || !MatchesAllowedList(ServerPolicy.Enemies.Allow, prefabName) || MatchesAny(ServerPolicy.Enemies.Deny, prefabName))
		{
			return false;
		}
		PortalRuleConfig portalRuleConfig = ((portalContext == null) ? null : PortalRuleResolver.Select(ServerPolicy.Enemies.Teleport.Portals, portalContext));
		if (portalRuleConfig?.Allow == null || MatchesAllowedList(portalRuleConfig.Allow, prefabName))
		{
			if (portalRuleConfig != null)
			{
				return !MatchesAny(portalRuleConfig.Deny, prefabName);
			}
			return true;
		}
		return false;
	}

	public bool IsEnemyTransitionEnabled(TransportTransitionKind transitionKind, bool basementsInstalled)
	{
		return CreatureTransitionPolicy.IsEnabled(ServerPolicy.Enemies.Teleport, transitionKind, basementsInstalled);
	}

	public bool ShouldBlockPortalForNearbyEnemies(int eligibleEnemyCount)
	{
		if (ServerPolicy.Enemies.Enabled && ServerPolicy.Enemies.Mode == EnemyPortalMode.VikingsDontRun)
		{
			return eligibleEnemyCount > 0;
		}
		return false;
	}

	public float GetEnemySearchRadius()
	{
		return ServerPolicy.Enemies.MaximumSearchRadius;
	}

	public float GetEnemySearchHeightRadius()
	{
		return ServerPolicy.Enemies.MaximumSearchHeightRadius;
	}

	private static bool MatchesAllowedList(IEnumerable<string> patterns, string prefabName)
	{
		return patterns.Any((string pattern) => CreatureMatcher.IsMatch(pattern, prefabName));
	}

	private static bool MatchesAny(IEnumerable<string> patterns, string prefabName)
	{
		return patterns.Any((string pattern) => CreatureMatcher.IsMatch(pattern, prefabName));
	}
}
