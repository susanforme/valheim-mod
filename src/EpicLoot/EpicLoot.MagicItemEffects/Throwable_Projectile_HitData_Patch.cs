using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;

namespace EpicLoot.MagicItemEffects;

[HarmonyPatch]
public static class Throwable_Projectile_HitData_Patch
{
	private static IEnumerable<MethodBase> TargetMethods()
	{
		yield return AccessTools.Method(typeof(Projectile), "OnHit");
		yield return AccessTools.Method(typeof(Projectile), "DoAOE");
	}

	private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, MethodBase original)
	{
		ConstructorInfo objB = AccessTools.Constructor(typeof(HitData));
		MethodInfo operand = AccessTools.Method(typeof(Throwable_Projectile_HitData_Patch), "RestoreToolTier");
		List<CodeInstruction> list = new List<CodeInstruction>();
		int num = 0;
		foreach (CodeInstruction instruction in instructions)
		{
			list.Add(instruction);
			if (instruction.opcode == OpCodes.Newobj && object.Equals(instruction.operand, objB))
			{
				list.Add(new CodeInstruction(OpCodes.Dup));
				list.Add(new CodeInstruction(OpCodes.Ldarg_0));
				list.Add(new CodeInstruction(OpCodes.Call, operand));
				num++;
			}
		}
		if (num == 0)
		{
			EpicLoot.LogWarningForce("Throwable: could not find where Projectile." + original?.Name + " creates its hit, so thrown weapons there will not keep their tool tier. Another mod may have changed that method.");
		}
		return list;
	}

	private static void RestoreToolTier(HitData hit, Projectile projectile)
	{
		HitData originalHitData = projectile.m_originalHitData;
		if (originalHitData != null && projectile.m_weapon != null && projectile.m_weapon.HasMagicEffect(MagicEffectType.Throwable))
		{
			hit.m_toolTier = originalHitData.m_toolTier;
			hit.m_itemWorldLevel = originalHitData.m_itemWorldLevel;
		}
	}
}
