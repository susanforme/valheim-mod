using EpicLoot.ShardStones;
using HarmonyLib;

namespace EpicLoot;

[HarmonyPatch(typeof(ItemDrop), "LoadFromExternalZDO")]
public static class ItemDrop_LoadFromExternalZDO_Patch
{
	public static void Postfix(ItemDrop __instance)
	{
		Shards.EnsureShardMetadata(__instance.m_itemData);
	}
}
