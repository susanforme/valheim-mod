using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using JetBrains.Annotations;
using UnityEngine;

namespace EpicLoot.MagicItemEffects;

[HarmonyPatch(typeof(Attack), "FireProjectileBurst")]
public class StaggeringProjectileInstantiation_Attack_FireProjectileBurst_Patch
{
	private static readonly MethodInfo AttackProjectileMarker = AccessTools.DeclaredMethod(typeof(StaggeringProjectileInstantiation_Attack_FireProjectileBurst_Patch), "MarkAttackProjectile");

	private static readonly MethodInfo Instantiator = (from m in AccessTools.GetDeclaredMethods(typeof(Object))
		where m.Name == "Instantiate" && m.GetGenericArguments().Length == 1
		select m.MakeGenericMethod(typeof(GameObject))).First((MethodInfo m) => m.GetParameters().Length == 3 && m.GetParameters()[1].ParameterType == typeof(Vector3));

	private static GameObject MarkAttackProjectile(GameObject attackProjectile, Attack attack)
	{
		if (attack != null && attackProjectile != null && attack.m_character == Player.m_localPlayer)
		{
			ZNetView component = attackProjectile.GetComponent<ZNetView>();
			if (component != null && component.GetZDO() != null)
			{
				float value = 1f + Player.m_localPlayer.GetTotalActiveMagicEffectValue(MagicEffectType.ModifyStaggerDuration, 0.01f);
				component.GetZDO().Set("el-sd", value);
			}
		}
		return attackProjectile;
	}

	[UsedImplicitly]
	private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
	{
		foreach (CodeInstruction instruction in instructions)
		{
			yield return instruction;
			if (instruction.opcode == OpCodes.Call && instruction.OperandIs(Instantiator))
			{
				yield return new CodeInstruction(OpCodes.Ldarg_0);
				yield return new CodeInstruction(OpCodes.Call, AttackProjectileMarker);
			}
		}
	}
}
