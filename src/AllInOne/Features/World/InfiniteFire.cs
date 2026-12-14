// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using System.Collections.Generic;
using HarmonyLib;

namespace AllInOne;

internal static class InfiniteFire
{
	private static readonly Dictionary<Fireplace, bool> Original = new Dictionary<Fireplace, bool>();

	internal static void Apply(Fireplace f)
	{
		if (f == null)
		{
			return;
		}
		if (!Original.TryGetValue(f, out var value))
		{
			value = f.m_infiniteFuel;
			Original[f] = value;
			if (Original.Count > 512)
			{
				List<Fireplace> list = new List<Fireplace>();
				foreach (Fireplace key in Original.Keys)
				{
					if (key == null)
					{
						list.Add(key);
					}
				}
				foreach (Fireplace item in list)
				{
					Original.Remove(item);
				}
			}
		}
		bool flag = AllInOnePlugin.InfiniteFireFuel != null && AllInOnePlugin.InfiniteFireFuel.Value;
		f.m_infiniteFuel = value || flag;
	}
}

[HarmonyPatch(typeof(Fireplace), "Awake")]
internal static class Patch_Fireplace_Awake_Infinite
{
	private static void Postfix(Fireplace __instance)
	{
		InfiniteFire.Apply(__instance);
	}
}

[HarmonyPatch(typeof(Fireplace), "UpdateFireplace")]
internal static class Patch_Fireplace_UpdateFireplace_Infinite
{
	[HarmonyPriority(800)]
	private static void Prefix(Fireplace __instance)
	{
		InfiniteFire.Apply(__instance);
	}
}
