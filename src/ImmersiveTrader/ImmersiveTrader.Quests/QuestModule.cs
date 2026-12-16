using ImmersiveTrader.Quests.Wyrm;
using Jotunn.Managers;

namespace ImmersiveTrader.Quests;

internal static class QuestModule
{
	private static void RegisterWyrm()
	{
		PrefabManager.OnVanillaPrefabsAvailable -= RegisterWyrm;
		WyrmCreatures.Register((string message) =>
		{
			ImmersiveTrader.Plugin.Log.LogError(message);
		});
	}

	internal static void Init(ImmersiveTrader.Plugin plugin)
	{
		Plugin.Instance.BindConfig(plugin.Config);
		QuestHud.Bind(plugin.Config);
		QuestGroundRing.Bind(plugin.Config);
		QuestCompass.Bind(plugin.Config);
		plugin.gameObject.AddComponent<QuestRunner>();
		plugin.gameObject.AddComponent<SeaEncounterRunner>();
		PrefabManager.OnVanillaPrefabsAvailable += QuestItems.Register;
		QuestFind.Init();
		ItBridge.Connect();
		QuestBossNet.Init();
		QuestAreaNet.Init();
		PrefabManager.OnVanillaPrefabsAvailable += RegisterWyrm;
	}
}
