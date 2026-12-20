using HarmonyLib;
using JetBrains.Annotations;

namespace EpicLoot.ShardStones;

[HarmonyPatch(typeof(Humanoid), "EquipItem")]
public static class UniqueShardGuard
{
	[UsedImplicitly]
	[HarmonyPriority(0)]
	private static bool Prefix(Humanoid __instance, ItemDrop.ItemData item, ref bool __result)
	{
		if (__instance == null || __instance != Player.m_localPlayer || item == null || !item.IsMagic(out var magicItem))
		{
			return true;
		}
		if (__instance.IsItemEquiped(item))
		{
			return true;
		}
		EquipDisplacement.Displaced displaced = EquipDisplacement.Predict(__instance, item);
		foreach (ShardCategory exclusiveCategory in Shards.ExclusiveCategories)
		{
			if (ShardSocketManager.ItemHasCategory(magicItem, exclusiveCategory) && ShardSocketManager.IsExclusiveCategoryEquipped(Player.m_localPlayer, exclusiveCategory, item, displaced))
			{
				Player.m_localPlayer.Message(MessageHud.MessageType.Center, Localization.instance.Localize("$mod_epicloot_equip_" + Shards.ExclusiveCategorySlug(exclusiveCategory) + "limit"));
				__result = false;
				return false;
			}
		}
		return true;
	}
}
