// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;

namespace AllInOne;

[HarmonyPatch]
internal static class CarryWeight
{
	internal static bool Unlimited => Settings.Ready && AllInOnePlugin.UnlimitedCarryWeight.Value;

	// Keep GetMaxCarryWeight finite for Hauling XP. Vanilla applies equipment and
	// the world rate to this base, then the active Hauling postfix adds its bonus.
	internal static float BaseLimit(float original) =>
		Settings.Ready && AllInOnePlugin.CustomCarryWeightEnabled.Value
			? Math.Max(original, AllInOnePlugin.MaxCarryWeight.Value) : original;

	[HarmonyTranspiler, HarmonyPatch(typeof(Player), "GetMaxCarryWeight")]
	private static IEnumerable<CodeInstruction> Capacity(IEnumerable<CodeInstruction> instructions)
	{
		var field = typeof(Player).GetField("m_maxCarryWeight", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		bool found = false;
		foreach (var instruction in instructions)
		{
			yield return instruction;
			if (field == null || !instruction.LoadsField(field)) continue;
			found = true;
			yield return new CodeInstruction(OpCodes.Call, ((Func<float, float>)BaseLimit).Method);
		}
		if (!found) throw new MissingFieldException(typeof(Player).FullName, "m_maxCarryWeight");
	}

	// Furniture movement can still impose its own penalty in a separate postfix.
	[HarmonyPrefix, HarmonyPatch(typeof(Player), "IsEncumbered")]
	internal static bool CheckWeight(ref bool __result)
	{
		if (!Unlimited) return true;
		__result = false;
		return false;
	}

	internal static float PickupLimit(Player player) => Unlimited ? float.PositiveInfinity : player.GetMaxCarryWeight();

	[HarmonyTranspiler, HarmonyPatch(typeof(Player), "AutoPickup")]
	private static IEnumerable<CodeInstruction> Pickup(IEnumerable<CodeInstruction> instructions)
	{
		var limit = typeof(Player).GetMethod(nameof(Player.GetMaxCarryWeight), Type.EmptyTypes);
		bool found = false;
		foreach (var instruction in instructions)
		{
			if (limit != null && instruction.Calls(limit))
			{
				found = true;
				instruction.opcode = OpCodes.Call;
				instruction.operand = ((Func<Player, float>)PickupLimit).Method;
			}
			yield return instruction;
		}
		if (!found) throw new MissingMethodException(typeof(Player).FullName, nameof(Player.GetMaxCarryWeight));
	}
}
