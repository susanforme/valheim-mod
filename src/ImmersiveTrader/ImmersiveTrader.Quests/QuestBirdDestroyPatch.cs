using System.Linq;
using HarmonyLib;

namespace ImmersiveTrader.Quests;

[HarmonyPatch(typeof(Destructible), "Destroy")]
internal static class QuestBirdDestroyPatch
{
	private static bool IsBird(Destructible d)
	{
		string prefabName = Utils.GetPrefabName(d.gameObject);
		if (prefabName == "Crow" || prefabName == "Seagull")
		{
			return true;
		}
		DropOnDestroyed component = d.GetComponent<DropOnDestroyed>();
		if (component != null && component.m_dropWhenDestroyed != null)
		{
			return component.m_dropWhenDestroyed.m_drops.Any((DropTable.DropData x) => (bool)x.m_item && x.m_item.name == "Feathers");
		}
		return false;
	}

	private static void Postfix(Destructible __instance)
	{
		if ((bool)__instance && IsBird(__instance))
		{
			QuestAreaNet.Report("bird", __instance.transform.position);
		}
	}
}
