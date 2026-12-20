using EpicLoot.LootBeams;
using HarmonyLib;

namespace EpicLoot;

[HarmonyPatch(typeof(ItemDrop), "Start")]
public static class ItemDrop_Start_Patch
{
	public static void Postfix(ItemDrop __instance)
	{
		if (__instance.m_itemData != null && __instance.m_itemData.IsMagic())
		{
			if (!__instance.TryGetComponent<LootBeam>(out var component))
			{
				component = __instance.gameObject.AddComponent<LootBeam>();
			}
			component.BeamRarity = __instance.m_itemData.GetMagicItem()?.Rarity;
		}
	}
}
