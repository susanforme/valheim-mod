using HarmonyLib;
using UnityEngine;

namespace AllInOne.SkillFeatures;

internal static class PickaxeStaminaReduction
{
	internal static class Patches
	{
		[HarmonyPatch(typeof(Attack), "GetAttackStamina")]
		private static class Attack_GetAttackStamina_Patch
		{
			[HarmonyPostfix]
			private static void Postfix(Attack __instance, ref float __result)
			{
				if (!Settings.Ready || __instance == null || __result <= 0f)
				{
					return;
				}
				Player player = __instance.m_character as Player;
				if (!(player == null) && !(player != Player.m_localPlayer))
				{
					ItemDrop.ItemData weapon = __instance.m_weapon;
					if (weapon?.m_shared != null && weapon.m_shared.m_skillType == Skills.SkillType.Pickaxes)
					{
						__result = Mathf.Max(0f, __result * GetPickaxeAttackCostMultiplier(player));
					}
				}
			}
		}
	}

	private static float GetPickaxeAttackCostMultiplier(Player player)
	{
		if (player == null)
		{
			return 1f;
		}
		ExtraSkillsConfig settings = SkillServices.Settings;
		if (settings != null && !settings.PickaxeStaminaReductionEnabled.Value)
		{
			return 1f;
		}
		float level = SkillRuntime.GetLevel(player, Skills.SkillType.Pickaxes);
		float num = Mathf.Clamp(level / 100f, -1f, 1f);
		float b = settings?.PickaxeStaminaReductionMultiplier.Value ?? 1f;
		float value = settings?.PickaxeMaxReductionAt100.Value ?? 0.25f;
		float value2 = settings?.PickaxeMinCostMultiplier.Value ?? 0.2f;
		float num2 = num * Mathf.Clamp01(value) * Mathf.Max(0f, b);
		float b2 = 1f - num2;
		return (num >= 0f) ? Mathf.Max(Mathf.Clamp01(value2), b2) : Mathf.Min(2f, b2);
	}
}
