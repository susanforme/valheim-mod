using HarmonyLib;

namespace EpicLoot.MagicItemEffects;

public class ModifyBuildDistance
{
	[HarmonyPatch(typeof(Player), "PieceRayTest")]
	public static class ModifyBuildDistance_Patch
	{
		public static void Prefix(Player __instance, out float? __state)
		{
			__state = null;
			if (!(__instance == null))
			{
				float totalActiveMagicEffectValue = __instance.GetTotalActiveMagicEffectValue(MagicEffectType.ModifyBuildDistance, 0.01f);
				if (totalActiveMagicEffectValue > 0f)
				{
					__state = __instance.m_maxPlaceDistance;
					__instance.m_maxPlaceDistance *= 1f + totalActiveMagicEffectValue;
				}
			}
		}

		public static void Finalizer(Player __instance, float? __state)
		{
			if (__state.HasValue)
			{
				__instance.m_maxPlaceDistance = __state.Value;
			}
		}
	}
}
