using System.Reflection;
using HarmonyLib;
using JetBrains.Annotations;

namespace EpicLoot.MagicItemEffects;

[HarmonyPatch]
public static class AddSkillLevel_GameplaySkillLevel_Patch
{
	[HarmonyPatch]
	private static class SpawnAbility_Spawn_Patch
	{
		[UsedImplicitly]
		private static MethodBase TargetMethod()
		{
			return AccessTools.EnumeratorMoveNext(AccessTools.Method(typeof(SpawnAbility), "Spawn"));
		}

		[UsedImplicitly]
		private static void Prefix()
		{
			_gameplayReads++;
		}

		[UsedImplicitly]
		private static void Finalizer()
		{
			_gameplayReads--;
		}
	}

	private static int _gameplayReads;

	[HarmonyPatch(typeof(Skills), "GetSkillLevel")]
	[HarmonyPostfix]
	private static void Skills_GetSkillLevel_Postfix(Skills __instance, Skills.SkillType skillType, ref float __result)
	{
		if (_gameplayReads > 0 && __instance.m_player != null && skillType != Skills.SkillType.None)
		{
			__result += AddSkillLevel_Skills_GetSkillFactor_Patch.SkillIncrease(__instance.m_player, skillType);
		}
	}

	[HarmonyPatch(typeof(Character), "GetSkillLevel")]
	[HarmonyPrefix]
	private static void Character_GetSkillLevel_Prefix()
	{
		_gameplayReads++;
	}

	[HarmonyPatch(typeof(Character), "GetSkillLevel")]
	[HarmonyFinalizer]
	private static void Character_GetSkillLevel_Finalizer()
	{
		_gameplayReads--;
	}

	[HarmonyPatch(typeof(Skills), "GetSkillFactor")]
	[HarmonyPrefix]
	private static void Skills_GetSkillFactor_Prefix(out int __state)
	{
		__state = _gameplayReads;
		_gameplayReads = 0;
	}

	[HarmonyPatch(typeof(Skills), "GetSkillFactor")]
	[HarmonyFinalizer]
	private static void Skills_GetSkillFactor_Finalizer(int __state)
	{
		_gameplayReads = __state;
	}
}
