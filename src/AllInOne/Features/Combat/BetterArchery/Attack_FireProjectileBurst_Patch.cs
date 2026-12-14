using HarmonyLib;

namespace BetterArchery;

[HarmonyPatch(typeof(Attack), "FireProjectileBurst")]
public static class Attack_FireProjectileBurst_Patch
{
	public static bool Prefix(ref Attack __instance)
	{
		if (!AllInOne.Settings.Ready || !Player.m_localPlayer || __instance.m_character != Player.m_localPlayer || !BetterArchery.ConfigArrowImprovementsEnabled.Value)
		{
			return true;
		}
		ItemDrop.ItemData ammoItem = Player.m_localPlayer.m_ammoItem;
		ItemDrop.ItemData leftItem = Player.m_localPlayer.GetLeftItem();
		if (leftItem == null)
		{
			return true;
		}
		if (leftItem.m_shared.m_itemType != ItemDrop.ItemData.ItemType.Bow)
		{
			return true;
		}
		if (ammoItem != null)
		{
			__instance.m_projectileVel = BetterArchery.ArrowVelocity.Value;
			if (BetterArchery.ArrowAccuracy.Value >= 0f)
			{
				__instance.m_projectileAccuracy = BetterArchery.ArrowAccuracy.Value;
			}
		}
		return true;
	}
}
