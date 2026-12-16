using System;
using HarmonyLib;
using ImmersiveTrader.Quests;

namespace ImmersiveTrader.Patches;

[HarmonyPatch(typeof(BaseAI), "IsEnemy", new Type[]
{
	typeof(Character),
	typeof(Character)
})]
internal static class PeacefulNpcPatch
{
	private static bool Prefix(Character a, Character b, ref bool __result)
	{
		if (IsPeaceful(a) || IsPeaceful(b))
		{
			__result = false;
			return false;
		}
		return true;
	}

	private static bool IsPeaceful(Character? c)
	{
		if (c != null && !c.IsPlayer())
		{
			if (!c.gameObject.name.StartsWith("ImmersiveTrader_", StringComparison.Ordinal))
			{
				return QuestDwarfFlag.Is(c);
			}
			return true;
		}
		return false;
	}
}
