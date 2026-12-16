using HarmonyLib;
using UnityEngine;

namespace HypnoCode.ItIsle;

internal static class LevHard
{
	[HarmonyPatch(typeof(WearNTear), "ApplyDamage")]
	internal static class NoDamage
	{
		private static bool Prefix(WearNTear __instance, ref bool __result)
		{
			if (!Is(__instance))
			{
				return true;
			}
			__result = false;
			return false;
		}
	}

	[HarmonyPatch(typeof(WearNTear), "Remove")]
	internal static class NoRemove
	{
		private static bool Prefix(WearNTear __instance)
		{
			return !Is(__instance);
		}
	}

	[HarmonyPatch(typeof(Player), "CheckCanRemovePiece")]
	internal static class NoHammer
	{
		private static void Postfix(Piece piece, ref bool __result)
		{
			if (__result && Is(piece))
			{
				__result = false;
			}
		}
	}

	[HarmonyPatch(typeof(Destructible), "Damage")]
	internal static class NoBreaking
	{
		private static bool Prefix(Destructible __instance)
		{
			if (!(__instance.GetComponent<Pickable>() != null))
			{
				return !Is(__instance);
			}
			return true;
		}
	}

	internal static bool Is(Component thing)
	{
		if (thing == null || LevCastle.All.Count == 0)
		{
			return false;
		}
		ZNetView component = thing.GetComponent<ZNetView>();
		ZDO zDO = ((component != null && component.IsValid()) ? component.GetZDO() : null);
		if (zDO == null)
		{
			return false;
		}
		foreach (LevCastle item in LevCastle.All)
		{
			if (!(item == null) && !(item.Island == null) && LevCastle.IsOf(zDO, item.Site))
			{
				return !item.Editing && item.Layout.InBuilding(item.transform.InverseTransformPoint(zDO.GetPosition()));
			}
		}
		return false;
	}
}
