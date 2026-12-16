using System;
using System.Linq;
using System.Reflection;
using BepInEx.Bootstrap;
using ImmersiveTrader.Models;
using UnityEngine;

namespace ImmersiveTrader;

internal static class PovXp
{
	internal const string Guid = "treextr.pathofvalheiman";

	private static bool resolved;

	private static MethodInfo? treeXp;

	private static PropertyInfo? frozen;

	private static PropertyInfo? xpToNext;

	private static object? kills;

	private static object? travel;

	internal static bool Active
	{
		get
		{
			Resolve();
			if (treeXp == null || frozen == null)
			{
				return false;
			}
			try
			{
				return (bool)frozen.GetValue(null);
			}
			catch (Exception)
			{
				return false;
			}
		}
	}

	private static void Resolve()
	{
		if (resolved)
		{
			return;
		}
		resolved = true;
		try
		{
			if (!Chainloader.PluginInfos.TryGetValue("treextr.pathofvalheiman", out var value) || value.Instance == null)
			{
				return;
			}
			Assembly assembly = value.Instance.GetType().Assembly;
			Type type = assembly.GetType("Valheiman.Api.Pov");
			Type type2 = assembly.GetType("Valheiman.Api.Grant");
			Type type3 = assembly.GetType("Valheiman.Api.XpKind");
			Type type4 = assembly.GetType("Valheiman.Api.SkillFreeze");
			Type type5 = assembly.GetType("Valheiman.Api.Progression");
			if (type == null || type2 == null || type3 == null || type4 == null || type5 == null)
			{
				return;
			}
			MethodInfo method = type.GetMethod("Has", BindingFlags.Static | BindingFlags.Public, null, new Type[1] { typeof(string) }, null);
			if (!(method == null) && (bool)method.Invoke(null, new object[1] { "grant" }))
			{
				MethodInfo method2 = type2.GetMethod("TreeXp", BindingFlags.Static | BindingFlags.Public, null, new Type[3]
				{
					typeof(float),
					type3,
					typeof(string)
				}, null);
				PropertyInfo property = type4.GetProperty("Frozen", BindingFlags.Static | BindingFlags.Public);
				PropertyInfo property2 = type5.GetProperty("XpToNextLevel", BindingFlags.Static | BindingFlags.Public);
				if (!(method2 == null) && !(property == null) && !(property2 == null))
				{
					kills = Enum.Parse(type3, "Kills");
					travel = Enum.Parse(type3, "Travel");
					frozen = property;
					xpToNext = property2;
					treeXp = method2;
				}
			}
		}
		catch (Exception ex)
		{
			treeXp = null;
			Plugin.Log.LogWarning("Path of Valheiman: its experience interface could not be read, the contracts pay skill levels: " + ex.Message);
		}
	}

	internal static float Pay(float percentOfLevel, bool travelling, string source)
	{
		if (percentOfLevel <= 0f || !Active)
		{
			return 0f;
		}
		try
		{
			float num = Mathf.Min(Convert.ToSingle(xpToNext.GetValue(null)) * percentOfLevel / 100f, 5000f);
			if (num <= 0f)
			{
				return 0f;
			}
			return ((bool)treeXp.Invoke(null, new object[3]
			{
				num,
				travelling ? travel : kills,
				source
			})) ? num : 0f;
		}
		catch (Exception ex)
		{
			Plugin.Log.LogWarning("Path of Valheiman: the experience could not be paid: " + ex.Message);
			return 0f;
		}
	}

	internal static float ContractPercent(string traderId)
	{
		if (!TraderRegistry.Traders.Any((TraderDefinition x) => x.Id == traderId && x.IsLegendary))
		{
			return Plugin.ContractLevelPercent.Value;
		}
		return Plugin.LegendaryContractLevelPercent.Value;
	}

	internal static float CargoPercent(int reputationPoints, float routeMetres)
	{
		return (float)reputationPoints * RewardScaling.GetDistanceMultiplier(routeMetres) * Plugin.CargoPercentPerPoint.Value;
	}

	internal static string RewardText(string traderId)
	{
		return Tr.F("{0:0.#} % of a level in XP", ContractPercent(traderId));
	}
}
