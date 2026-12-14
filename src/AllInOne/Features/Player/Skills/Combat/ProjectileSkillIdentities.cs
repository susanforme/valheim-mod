using HarmonyLib;
using UnityEngine;

namespace AllInOne.SkillFeatures;

internal static class ProjectileSkillIdentities
{
	[HarmonyPatch(typeof(Projectile), "Setup")]
	private static class ProjectileSetupPatch
	{
		[HarmonyPrefix]
		private static void Prefix(object[] __args)
		{
			ExtraSkillsConfig settings = SkillServices.Settings;
			if (settings == null || !settings.CombatIdentitiesEnabled.Value || __args == null)
			{
				return;
			}
			HitData hitData = null;
			Character character = null;
			int num = -1;
			for (int i = 0; i < __args.Length; i++)
			{
				if (__args[i] is HitData)
				{
					hitData = (HitData)__args[i];
				}
				else if (__args[i] is Character)
				{
					character = (Character)__args[i];
				}
				else if (__args[i] is Vector3 && num < 0)
				{
					num = i;
				}
			}
			Player player = character as Player;
			if (player == null || hitData == null || num < 0)
			{
				return;
			}
			Vector3 vector = (Vector3)__args[num];
			float value = settings.CombatIdentityPowerBudgetAt100.Value;
			float num2 = SkillRuntime.SignedFactor(player, hitData.m_skill);
			if (hitData.m_skill == Skills.SkillType.Spears)
			{
				vector *= Mathf.Max(0.1f, 1f + value * 0.5f * num2);
			}
			else if (hitData.m_skill == Skills.SkillType.Crossbows)
			{
				vector *= Mathf.Max(0.1f, 1f + value * num2);
			}
			else if (hitData.m_skill == Skills.SkillType.Bows)
			{
				Vector3 normalized = vector.normalized;
				Vector3 normalized2 = player.GetLookDir().normalized;
				normalized = Vector3.Slerp(normalized, normalized2, Mathf.Clamp01(Mathf.Abs(value * num2)));
				if (num2 >= 0f)
				{
					vector = normalized * vector.magnitude;
				}
			}
			__args[num] = vector;
		}
	}
}
