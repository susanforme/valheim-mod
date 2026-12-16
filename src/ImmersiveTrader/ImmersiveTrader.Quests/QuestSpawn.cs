using UnityEngine;

namespace ImmersiveTrader.Quests;

internal static class QuestSpawn
{
	internal const string Help = "it spawn quest [1-10]   (every quest item in front of you: satchel, clan banner, supplies, figurine, letters...)";

	private static readonly string[] Ids = new string[27]
	{
		"IT_Satchel", "IT_ClanSign", "IT_TornHide", "IT_JackieToy", "IT_Figurine", "IT_MidkaSupplies", "IT_MikiLetter", "IT_FishermanBook", "IT_KelpBarrel", "IT_BjarkiBarrel",
		"IT_TrophyBrinewyrm", "IT_BaitFly", "IT_EncekNotes", "IT_WarBanner", "IT_RottenLetter", "IT_SmugglerLetters", "IT_StinkAmulet", "IT_GossipDiary", "IT_RagnarLetter", "IT_MokraFlyTrap",
		"IT_DragonRepellent", "IT_MeasuringCylinder", "IT_RagnarBook", "IT_BjarkiCultivator", "IT_TyrronLetter", "IT_TyrronBanner", "IT_ZenekSupplies"
	};

	internal static bool Command(string[] args, Terminal context)
	{
		if (args.Length < 2 || args[0] != "spawn" || args[1] != "quest")
		{
			return false;
		}
		Player localPlayer = Player.m_localPlayer;
		if (!localPlayer || ZNetScene.instance == null)
		{
			context.AddString("Enter a world first.");
			return true;
		}
		int result = 1;
		if (args.Length > 2 && (!int.TryParse(args[2], out result) || result < 1 || result > 10))
		{
			context.AddString("it spawn quest [1-10]   (every quest item in front of you: satchel, clan banner, supplies, figurine, letters...)");
			return true;
		}
		int num = 0;
		string[] ids = Ids;
		foreach (string text in ids)
		{
			GameObject prefab = ZNetScene.instance.GetPrefab(text);
			if (!prefab)
			{
				context.AddString("Missing prefab " + text);
				continue;
			}
			Vector3 position = localPlayer.transform.position + localPlayer.transform.forward * (2.5f + (float)(num / 9) * 0.8f) + localPlayer.transform.right * (((float)(num % 9) - 4f) * 0.6f) + Vector3.up * 1f;
			ItemDrop component = Object.Instantiate(prefab, position, Quaternion.identity).GetComponent<ItemDrop>();
			if ((bool)component)
			{
				component.SetStack(Mathf.Min(result, component.m_itemData.m_shared.m_maxStackSize));
			}
			num++;
		}
		context.AddString("Spawned " + num + " quest items in front of you.");
		return true;
	}
}
