using HarmonyLib;

namespace EpicLoot.MagicItemEffects;

[HarmonyPatch(typeof(SE_Demister), "UpdateStatusEffect")]
public static class ModifyWispRange_SE_Demister_UpdateStatusEffect_Patch
{
	public static void Prefix(SE_Demister __instance, ref bool __state)
	{
		if (!__instance.m_character.IsPlayer())
		{
			__state = false;
		}
		else
		{
			__state = __instance.m_ballInstance == null;
		}
	}

	public static void Postfix(SE_Demister __instance, ref bool __state)
	{
		if (__state && !(__instance.m_ballInstance == null))
		{
			ZNetView component = __instance.m_ballInstance.GetComponent<ZNetView>();
			if (component != null && component.GetZDO() != null && component.GetZDO().IsOwner() && ((Player)__instance.m_character).HasActiveMagicEffect(MagicEffectType.ModifyWispRange, out var effectValue, 0.01f))
			{
				component.GetZDO().Set("el-demist", effectValue);
				Demister demister = __instance.m_ballInstance.GetComponentInChildren<Demister>();
				ModifyWispRange.SetDemister(ref demister, effectValue);
			}
		}
	}
}
