using HarmonyLib;

namespace BalrondExtraSkills;

public static class BalrondDamageHub
{
	[HarmonyPatch(typeof(Character), "ApplyDamage")]
	private static class Character_ApplyDamage_Patch
	{
		[HarmonyPrefix]
		private static void Prefix(Character __instance, out float __state)
		{
			__state = -1f;
			Player player = __instance as Player;
			if (!(player == null) && !(player != Player.m_localPlayer))
			{
				__state = player.GetHealth();
			}
		}

		[HarmonyPostfix]
		private static void Postfix(Character __instance, HitData hit, float __state)
		{
			if (__state < 0f)
			{
				return;
			}
			Player player = __instance as Player;
			if (!(player == null) && !(player != Player.m_localPlayer))
			{
				float num = __state - player.GetHealth();
				if (!(num <= 0f))
				{
					FortitudeSkill.OnDamageTaken(player, hit, num);
				}
			}
		}
	}
}
