using HarmonyLib;
using UnityEngine;

namespace EpicLoot.Adventure;

[HarmonyPatch(typeof(Container), "RPC_OpenResponse")]
public static class Container_RPC_OpenRespons_Patch
{
	[HarmonyPostfix]
	public static void EpicLoot_Postfix(Container __instance, long uid, bool granted)
	{
		ZDO zDO = ((__instance.m_nview == null) ? null : __instance.m_nview.GetZDO());
		Player localPlayer = Player.m_localPlayer;
		TreasureMapChest component = __instance.GetComponent<TreasureMapChest>();
		if (!granted || localPlayer == null || component == null || zDO == null || !zDO.IsValid())
		{
			return;
		}
		long num = zDO.GetLong(ZDOVars.s_creator, 0L);
		if (num != 0L && num != localPlayer.GetPlayerID())
		{
			return;
		}
		AdventureSaveData adventureSaveData = localPlayer.GetAdventureSaveData();
		if (zDO.GetBool("TreasureMapChest.HasBeenFound"))
		{
			if (adventureSaveData.FoundTreasureChest(component.Interval, component.Biome))
			{
				localPlayer.SaveAdventureSaveData();
				MessageHud.instance.ShowBiomeFoundMsg(Common.EpicText.Word("mod_epicloot_treasure_found"), playStinger: true);
			}
			return;
		}
		EpicLoot.Log($"Player is opening treasure map chest ({component.Biome}, {component.Interval})!");
		adventureSaveData.FoundTreasureChest(component.Interval, component.Biome);
		localPlayer.SaveAdventureSaveData();
		zDO.Set("TreasureMapChest.HasBeenFound", value: true);
		__instance.m_privacy = Container.PrivacySetting.Public;
		MessageHud.instance.ShowBiomeFoundMsg(Common.EpicText.Word("mod_epicloot_treasure_found"), playStinger: true);
		Object.Destroy(component.GetComponent<Beacon>());
		Object.Destroy(component.GetComponent<Rigidbody>());
	}
}
