// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using HarmonyLib;
using UnityEngine;

namespace AllInOne;

[HarmonyPatch(typeof(Beehive), "Awake")]
internal static class Patch_Beehive_Awake_Production
{
	private static void Postfix(Beehive __instance)
	{
		Production.Apply(__instance);
	}
}

[HarmonyPatch(typeof(Beehive), "UpdateBees")]
internal static class Patch_Beehive_UpdateBees_Production
{
	private static AccessTools.FieldRef<Beehive, ZNetView> _nview;

	private static void Prefix(Beehive __instance)
	{
		Production.Apply(__instance);
	}

	private static void Postfix(Beehive __instance, bool __runOriginal)
	{
		if (__runOriginal) Production.Schedule(__instance, Production.AutoDeposit,
			Collect, Stations.BeehivePatch.Collect);
	}

	private static void Collect(Beehive __instance)
	{
		if (!Production.AutoDeposit || !AutomationRules.Allows(__instance, AutomationAction.Output) || __instance.m_honeyItem == null)
		{
			return;
		}
		if (_nview == null)
		{
			_nview = AccessTools.FieldRefAccess<Beehive, ZNetView>("m_nview");
		}
		ZNetView zNetView = _nview(__instance);
		if (zNetView == null || !zNetView.IsValid() || !zNetView.IsOwner())
		{
			return;
		}
		ZDO zDO = zNetView.GetZDO();
		int num = zDO.GetInt(ZDOVars.s_level);
		if (num <= 0)
		{
			return;
		}
		int num2 = ((!(Game.instance != null)) ? 1 : Game.instance.ScaleDrops(__instance.m_honeyItem.m_itemData, 1));
		if (num2 > 0)
		{
			int num3 = Production.Deposit(__instance.m_honeyItem.gameObject, num * num2, __instance, num2);
			if (num3 > 0)
			{
				int num4 = Mathf.Min(num, num3 / Mathf.Max(1, num2));
				zDO.Set(ZDOVars.s_level, num - num4);
			}
		}
	}
}
