// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;

namespace AllInOne;

internal static class DismantleRefund
{
	[ThreadStatic]
	internal static int Depth;

	internal static Piece.Requirement[] Copy(Piece.Requirement[] original)
	{
		Piece.Requirement[] array = new Piece.Requirement[original.Length];
		for (int i = 0; i < array.Length; i++)
		{
			Piece.Requirement requirement = original[i];
			if (requirement == null)
			{
				array[i] = null;
				continue;
			}
			array[i] = new Piece.Requirement
			{
				m_resItem = requirement.m_resItem,
				m_amount = requirement.m_amount,
				m_amountPerLevel = requirement.m_amountPerLevel,
				m_extraAmountOnlyOneIngredient = requirement.m_extraAmountOnlyOneIngredient,
				m_upgraderResource = requirement.m_upgraderResource,
				m_recover = true
			};
		}
		return array;
	}
}

[HarmonyPatch]
internal static class Patch_ManualDismantle_Context
{
	private sealed class Scope
	{
		internal int Previous;
	}

	private static IEnumerable<MethodBase> TargetMethods()
	{
		yield return AccessTools.Method(typeof(Player), "RemovePiece");
		yield return AccessTools.Method(typeof(WearNTear), "RPC_Remove");
	}

	private static void Prefix(out Scope __state)
	{
		__state = new Scope
		{
			Previous = DismantleRefund.Depth
		};
		DismantleRefund.Depth++;
	}

	private static void Finalizer(Scope __state)
	{
		if (__state != null)
		{
			DismantleRefund.Depth = __state.Previous;
		}
	}
}

[HarmonyPatch(typeof(Piece), "DropResources")]
internal static class Patch_Piece_DropResources_Refund
{
	private static void Prefix(Piece __instance, out Piece.Requirement[] __state)
	{
		__state = null;
		if (DismantleRefund.Depth != 0 && AllInOnePlugin.ReturnAllBuildMaterials != null && AllInOnePlugin.ReturnAllBuildMaterials.Value && __instance.IsPlacedByPlayer() && __instance.m_resources != null && !(__instance.GetComponent<Pickable>() != null) && !(__instance.GetComponent<Feast>() != null))
		{
			__state = __instance.m_resources;
			__instance.m_resources = DismantleRefund.Copy(__state);
		}
	}

	private static void Finalizer(Piece __instance, Piece.Requirement[] __state)
	{
		if (__state != null)
		{
			__instance.m_resources = __state;
		}
	}
}
