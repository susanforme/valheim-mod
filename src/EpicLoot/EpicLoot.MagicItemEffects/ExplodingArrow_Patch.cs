using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;

namespace EpicLoot.MagicItemEffects;

[HarmonyPatch(typeof(Attack))]
public static class ExplodingArrow_Patch
{
	[HarmonyTranspiler]
	[HarmonyPatch("FireProjectileBurst")]
	private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
	{
		CodeMatcher codeMatcher = new CodeMatcher(instructions);
		codeMatcher.MatchStartForward(new CodeMatch(OpCodes.Ldfld, AccessTools.Field(typeof(Attack), "m_weapon")), new CodeMatch(OpCodes.Ldloc_S), new CodeMatch(OpCodes.Stfld, AccessTools.Field(typeof(ItemDrop.ItemData), "m_lastProjectile")));
		if (codeMatcher.IsInvalid)
		{
			EpicLoot.LogWarningForce("Explosive Arrows: could not find where Attack.FireProjectileBurst keeps the projectile, so arrows will not explode. Another mod may have changed that method.");
			return codeMatcher.Instructions();
		}
		object operand = codeMatcher.InstructionAt(1).operand;
		codeMatcher.Advance(3).InsertAndAdvance(new CodeInstruction(OpCodes.Ldloc_S, operand), new CodeInstruction(OpCodes.Ldarg_0), Transpilers.EmitDelegate<Action<GameObject, Attack>>(UpdateProjectileHit));
		return codeMatcher.Instructions();
	}

	private static void UpdateProjectileHit(GameObject shot, Attack instance)
	{
		if (Player.m_localPlayer != null && instance.m_character == Player.m_localPlayer && Player.m_localPlayer.HasActiveMagicEffect(MagicEffectType.ExplosiveArrows, out var effectValue, 0.01f))
		{
			Projectile component = shot.GetComponent<Projectile>();
			if (component != null && component.m_nview != null && component.m_nview.IsValid())
			{
				component.m_nview.GetZDO().Set("el-aw", effectValue);
			}
		}
	}
}
