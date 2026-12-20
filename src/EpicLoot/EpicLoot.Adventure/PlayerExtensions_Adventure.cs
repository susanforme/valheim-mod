using HarmonyLib;

namespace EpicLoot.Adventure;

public static class PlayerExtensions_Adventure
{
	[HarmonyPatch(typeof(Player), "Save")]
	public static class Player_Save_Patch
	{
		public static void Prefix(Player __instance)
		{
			__instance.SaveAdventureSaveData();
		}
	}

	private static AdventureComponent GetAdventureComponent(Player player)
	{
		AdventureComponent adventureComponent = player.GetComponent<AdventureComponent>();
		if (adventureComponent == null)
		{
			adventureComponent = player.gameObject.AddComponent<AdventureComponent>();
		}
		return adventureComponent;
	}

	public static AdventureSaveData GetAdventureSaveData(this Player player)
	{
		long worldId = ZNet.m_world?.m_uid ?? 0;
		AdventureComponent adventureComponent = GetAdventureComponent(player);
		AdventureSaveData adventureSaveData = adventureComponent.SaveData.AllSaveData.Find((AdventureSaveData x) => (int)worldId == x.WorldID);
		if (adventureSaveData == null)
		{
			adventureSaveData = new AdventureSaveData
			{
				WorldID = (int)worldId
			};
			adventureComponent.SaveData.AllSaveData.Add(adventureSaveData);
		}
		return adventureSaveData;
	}

	public static void SaveAdventureSaveData(this Player player)
	{
		GetAdventureComponent(player).Save();
	}

	public static void PersistLocalPlayerAdventureData()
	{
		Player localPlayer = Player.m_localPlayer;
		if (!(localPlayer == null))
		{
			localPlayer.SaveAdventureSaveData();
		}
	}
}
