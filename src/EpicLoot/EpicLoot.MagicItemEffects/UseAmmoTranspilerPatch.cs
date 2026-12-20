using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;

namespace EpicLoot.MagicItemEffects;

[HarmonyPatch(typeof(Attack))]
public static class UseAmmoTranspilerPatch
{
	[HarmonyTranspiler]
	[HarmonyPatch("UseAmmo")]
	private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
	{
		CodeMatcher codeMatcher = new CodeMatcher(instructions);
		codeMatcher.MatchStartForward(new CodeMatch(OpCodes.Callvirt, AccessTools.DeclaredMethod(typeof(Humanoid), "GetInventory")), new CodeMatch(OpCodes.Ldarg_1), new CodeMatch(OpCodes.Ldind_Ref), new CodeMatch(OpCodes.Ldc_I4_1), new CodeMatch(OpCodes.Callvirt, AccessTools.DeclaredMethod(typeof(Inventory), "RemoveItem", new Type[2]
		{
			typeof(ItemDrop.ItemData),
			typeof(int)
		})));
		if (codeMatcher.IsInvalid)
		{
			EpicLoot.LogWarningForce("Multishot: could not find where Attack.UseAmmo removes the ammo, so extra shots will not use extra ammo. Another mod may have changed that method.");
			return codeMatcher.Instructions();
		}
		codeMatcher.Advance(4).SetAndAdvance(OpCodes.Call, AccessTools.DeclaredMethod(typeof(UseAmmoTranspilerPatch), "CustomRemoveItem"));
		return codeMatcher.Instructions();
	}

	public static bool CustomRemoveItem(Inventory inventory, ItemDrop.ItemData item, int amount)
	{
		if (MultiShot.IsTripleShotActive)
		{
			amount *= MultiShot.ShotProjectiles;
			MultiShot.IsTripleShotActive = false;
			MultiShot.ShotProjectiles = 0;
		}
		return inventory.RemoveItem(item, amount);
	}
}
