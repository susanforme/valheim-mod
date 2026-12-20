using EpicLoot.MagicItemEffects.Shards;
using HarmonyLib;
using UnityEngine;

namespace EpicLoot;

[HarmonyPatch(typeof(Ragdoll), "SpawnLoot")]
public static class Ragdoll_SpawnLoot_Patch
{
	public static void Postfix(Ragdoll __instance, Vector3 center)
	{
		string text = __instance.m_nview.m_zdo.GetString("characterName");
		int level = __instance.m_nview.m_zdo.GetInt("level");
		if (!string.IsNullOrEmpty(text))
		{
			Vector3 dropPoint = center + Vector3.up * 0.75f;
			EpicLootDropsHelper.OnCharacterDeath(text, level, dropPoint);
			LuckyLoot.RollBonusEpicLootDrops(text, level, dropPoint, __instance.m_nview.m_zdo.GetInt("el-lky-rolls"));
		}
	}
}
