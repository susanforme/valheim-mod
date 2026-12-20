using HarmonyLib;

namespace EpicLoot.MagicItemEffects;

[HarmonyPatch(typeof(Demister), "Awake")]
public static class ModifyWispRange_Demister_Awake_Patch
{
	public static void Postfix(Demister __instance)
	{
		ZNetView component = __instance.transform.root.GetComponent<ZNetView>();
		if (!(component == null) && component.GetZDO() != null)
		{
			float magicEffectValue = component.GetZDO().GetFloat("el-demist");
			ModifyWispRange.SetDemister(ref __instance, magicEffectValue);
		}
	}
}
