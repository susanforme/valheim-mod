using HarmonyLib;

namespace EpicLoot.MagicItemEffects;

[HarmonyPatch(typeof(Character), "SetMaxHealth")]
public class ModifySummonHealth
{
	public static void Prefix(Character __instance, ref float health)
	{
		if (ModifySummonDamage.IsMagicSummon(__instance) && !(__instance.m_nview == null) && __instance.m_nview.IsValid())
		{
			float num = __instance.m_nview.GetZDO().GetFloat("el-msh");
			if (num > 0f)
			{
				health *= 1f + num;
			}
		}
	}
}
