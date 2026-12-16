using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace ImmersiveTrader.Patches;

[HarmonyPatch(typeof(ZoneSystem), "HaveLocationInRange")]
internal static class TraderCampSpacingPatch
{
	private const float MinSpacing = 120f;

	internal const float CrossBiomeSpacing = 600f;

	internal const float EdgeGap = 30f;

	private const string Prefix = "ImmersiveTrader_";

	internal const string CampPrefix = "ImmersiveTrader_Location_";

	private static readonly Dictionary<string, float> SpacingByGroup = new Dictionary<string, float>();

	private static readonly Dictionary<string, string> BiomeByGroup = new Dictionary<string, string>();

	private static readonly Dictionary<string, float> FootprintByGroup = new Dictionary<string, float>();

	private static readonly Dictionary<string, float> FootprintByCamp = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);

	private static readonly HashSet<string> BossAltars = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "Eikthyrnir", "GDKing", "Bonemass", "Dragonqueen", "GoblinKing", "Mistlands_DvergrBossEntrance1", "FaderLocation" };

	private static readonly List<(Vector3 Position, float Spacing, string? Biome, float Edge)> Camps = new List<(Vector3, float, string, float)>();

	private static int _cachedCount = -1;

	private static object? _cachedFor;

	internal static void Register(string group, string camp, float exteriorRadius, string biome, float footprint)
	{
		SpacingByGroup[group] = Mathf.Max(120f, exteriorRadius + 60f);
		BiomeByGroup[group] = biome;
		FootprintByGroup[group] = (FootprintByGroup.TryGetValue(group, out var value) ? Mathf.Max(value, footprint) : footprint);
		FootprintByCamp[camp] = footprint;
	}

	private static float SpacingOf(string? group)
	{
		if (group == null || !SpacingByGroup.TryGetValue(group, out var value))
		{
			return 120f;
		}
		return value;
	}

	private static string? BiomeOf(string? group)
	{
		if (group == null || !BiomeByGroup.TryGetValue(group, out string value))
		{
			return null;
		}
		return value;
	}

	internal static string NameOf(ZoneSystem.ZoneLocation? location)
	{
		string text = location?.m_prefabName ?? string.Empty;
		int num = text.IndexOf('(');
		return ((num >= 0) ? text.Substring(0, num) : text).Trim();
	}

	internal static bool IsCamp(ZoneSystem.ZoneLocation? location)
	{
		return NameOf(location).StartsWith("ImmersiveTrader_Location_", StringComparison.OrdinalIgnoreCase);
	}

	internal static bool IsBossAltar(ZoneSystem.ZoneLocation? location)
	{
		return BossAltars.Contains(NameOf(location));
	}

	internal static bool IsRuin(ZoneSystem.ZoneLocation? location)
	{
		if (location == null)
		{
			return false;
		}
		string text = NameOf(location);
		if (text.IndexOf("ruin", StringComparison.OrdinalIgnoreCase) >= 0 && !text.StartsWith("ImmersiveTrader_", StringComparison.Ordinal) && !BossAltars.Contains(text) && location.m_interiorRadius <= 0f && !location.m_prioritized && !location.m_unique && !location.m_iconAlways)
		{
			return !location.m_iconPlaced;
		}
		return false;
	}

	internal static bool GivesWay(ZoneSystem.LocationInstance instance)
	{
		if (!instance.m_placed)
		{
			return IsRuin(instance.m_location);
		}
		return false;
	}

	internal static float EdgeOf(ZoneSystem.ZoneLocation camp)
	{
		if (!FootprintByCamp.TryGetValue(NameOf(camp), out var value))
		{
			return SpacingOf(camp.m_group);
		}
		return value + 30f;
	}

	internal static bool ZoneFree(ZoneSystem zones, Vector2s zone, ZoneSystem.ZoneLocation placing)
	{
		if (zones.m_locationInstances.TryGetValue(zone, out var value))
		{
			if (IsCamp(placing))
			{
				return GivesWay(value);
			}
			return false;
		}
		return true;
	}

	internal static void Forget()
	{
		_cachedCount = -1;
	}

	private static void Refresh(Dictionary<Vector2s, ZoneSystem.LocationInstance> instances)
	{
		if (instances.Count == _cachedCount && instances == _cachedFor)
		{
			return;
		}
		Camps.Clear();
		foreach (ZoneSystem.LocationInstance value in instances.Values)
		{
			ZoneSystem.ZoneLocation location = value.m_location;
			if ((location?.m_prefabName ?? string.Empty).StartsWith("ImmersiveTrader_", StringComparison.Ordinal))
			{
				float num = SpacingOf(location.m_group);
				Camps.Add((value.m_position, num, BiomeOf(location.m_group), IsCamp(location) ? EdgeOf(location) : num));
			}
		}
		_cachedCount = instances.Count;
		_cachedFor = instances;
	}

	internal static bool KeepsOut(Vector3 p, ZoneSystem.ZoneLocation? asking)
	{
		Dictionary<Vector2s, ZoneSystem.LocationInstance> dictionary = ((ZoneSystem.instance != null) ? ZoneSystem.instance.m_locationInstances : null);
		if (dictionary == null)
		{
			return false;
		}
		Refresh(dictionary);
		if (Camps.Count == 0)
		{
			return false;
		}
		bool flag = IsBossAltar(asking);
		foreach (var camp in Camps)
		{
			if (Utils.DistanceXZ(camp.Position, p) < (flag ? camp.Spacing : camp.Edge))
			{
				return true;
			}
		}
		return false;
	}

	internal static float LastResortGap(ZoneSystem.ZoneLocation placing, ZoneSystem.ZoneLocation other)
	{
		if (!IsCamp(placing) || !IsCamp(other))
		{
			return 300f;
		}
		if (TraderPlacementCheck.IsStarter(placing) && TraderPlacementCheck.IsStarter(other))
		{
			return 600f;
		}
		string text = BiomeOf(placing.m_group);
		string text2 = BiomeOf(other.m_group);
		if (text == null || text2 == null || !(text != text2))
		{
			return 300f;
		}
		return 600f;
	}

	private static void Postfix(ZoneSystem __instance, string group, Vector3 p, ref bool __result)
	{
		Dictionary<Vector2s, ZoneSystem.LocationInstance> locationInstances = __instance.m_locationInstances;
		if (__result || locationInstances == null)
		{
			return;
		}
		bool flag = group?.StartsWith("ImmersiveTrader_", StringComparison.Ordinal) ?? false;
		if (flag && !CoastalCampPlacement.Accept(group, p, __instance.m_waterLevel))
		{
			__result = true;
			return;
		}
		Refresh(locationInstances);
		if (!flag)
		{
			bool flag2 = IsBossAltar(CampGeneration.Asking);
			{
				foreach (var camp in Camps)
				{
					if (Utils.DistanceXZ(camp.Position, p) < (flag2 ? camp.Spacing : camp.Edge))
					{
						__result = true;
						break;
					}
				}
				return;
			}
		}
		float num = SpacingOf(group);
		string text = BiomeOf(group);
		foreach (var camp2 in Camps)
		{
			float num2 = ((text != null && camp2.Biome != null && camp2.Biome != text) ? Mathf.Max(num, 600f) : num);
			if (Utils.DistanceXZ(camp2.Position, p) < num2)
			{
				__result = true;
				return;
			}
		}
		bool flag3 = FootprintByGroup.TryGetValue(group, out var value);
		float num3 = (flag3 ? (value + 30f) : num);
		foreach (ZoneSystem.LocationInstance value2 in locationInstances.Values)
		{
			ZoneSystem.ZoneLocation location = value2.m_location;
			string text2 = location?.m_prefabName ?? string.Empty;
			if (text2.Length != 0 && !text2.StartsWith("ImmersiveTrader_", StringComparison.Ordinal) && (!flag3 || !GivesWay(value2)) && Utils.DistanceXZ(value2.m_position, p) < (IsBossAltar(location) ? num : num3))
			{
				__result = true;
				return;
			}
		}
		if (!AshlandsCampPlacement.Accept(group, p))
		{
			__result = true;
		}
	}
}
