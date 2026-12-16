using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;

namespace ImmersiveTrader.Roots;

[HarmonyPatch]
internal static class StaminaPatch
{
	private static IEnumerable<MethodBase> TargetMethods()
	{
		string[] array = new string[5] { "ModifyRunStaminaDrain", "ModifyBlockStaminaUsage", "ModifyAttackStaminaUsage", "ModifyJumpStaminaUsage", "ModifyDodgeStaminaUsage" };
		foreach (string name in array)
		{
			yield return AccessTools.Method(typeof(SEMan), name);
		}
	}

	private static void Postfix(MethodBase __originalMethod, Character ___m_character, float __0, ref float __1)
	{
		string effect;
		if (__originalMethod.Name.Contains("Run"))
		{
			effect = "run stamina";
		}
		else if (__originalMethod.Name.Contains("Block"))
		{
			effect = "block stamina";
		}
		else if (__originalMethod.Name.Contains("Attack"))
		{
			effect = "attack stamina";
		}
		else
		{
			effect = (__originalMethod.Name.Contains("Jump") ? "jump stamina" : "dodge stamina");
		}
		float num = RootsModule.Percent(___m_character, effect);
		if (num > 0f)
		{
			__1 = FoodRules.Reduce(__1, __0, num);
		}
	}
}
