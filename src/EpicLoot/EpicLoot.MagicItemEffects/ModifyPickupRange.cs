using HarmonyLib;

namespace EpicLoot.MagicItemEffects;

public class ModifyPickupRange
{
	[HarmonyPatch(typeof(Player), "AutoPickup")]
	public static class ModifyPickupRange_Patch
	{
		public static void Prefix(Player __instance, out float? __state)
		{
			__state = null;
			if (!(__instance == null))
			{
				float totalActiveMagicEffectValue = __instance.GetTotalActiveMagicEffectValue(MagicEffectType.ModifyPickupRange, 0.01f);
				if (totalActiveMagicEffectValue > 0f)
				{
					__state = __instance.m_autoPickupRange;
					__instance.m_autoPickupRange *= 1f + totalActiveMagicEffectValue;
				}
			}
		}

		public static void Finalizer(Player __instance, float? __state)
		{
			if (__state.HasValue)
			{
				__instance.m_autoPickupRange = __state.Value;
			}
		}
	}
}
