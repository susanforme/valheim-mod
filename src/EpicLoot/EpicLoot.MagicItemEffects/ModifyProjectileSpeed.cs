using HarmonyLib;

namespace EpicLoot.MagicItemEffects;

public class ModifyProjectileSpeed
{
	[HarmonyPatch(typeof(Attack), "FireProjectileBurst")]
	public static class ModifyProjectileSpeed_Patch
	{
		public static void Prefix(Attack __instance, out float? __state)
		{
			__state = null;
			if (__instance.m_character is Player player && !(player != Player.m_localPlayer))
			{
				float totalActiveMagicEffectValue = player.GetTotalActiveMagicEffectValue(MagicEffectType.ModifyProjectileSpeed, 0.01f);
				if (totalActiveMagicEffectValue > 0f)
				{
					__state = __instance.m_projectileVel;
					__instance.m_projectileVel *= 1f + totalActiveMagicEffectValue;
				}
			}
		}

		public static void Finalizer(Attack __instance, float? __state)
		{
			if (__state.HasValue)
			{
				__instance.m_projectileVel = __state.Value;
			}
		}
	}
}
