using EpicLoot.ShardStones;
using HarmonyLib;

namespace EpicLoot;

[HarmonyPatch(typeof(ItemDrop), "LoadFromZDO")]
public static class ItemDrop_LoadFromZDO_Patch
{
	public static void Postfix(ItemDrop.ItemData itemData, int index)
	{
		if (index >= 0 && itemData?.m_shared != null)
		{
			Shards.EnsureShardMetadata(itemData);
		}
	}
}
