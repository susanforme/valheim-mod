using System.Linq;
using HarmonyLib;

namespace ImmersiveTrader.Quests;

[HarmonyPatch(typeof(Character), "OnDeath")]
internal static class QuestBirdPatch
{
	private static bool IsBird(Character c)
	{
		string prefabName = Utils.GetPrefabName(c.gameObject);
		if (prefabName == "Crow" || prefabName == "Seagull")
		{
			return true;
		}
		CharacterDrop component = c.GetComponent<CharacterDrop>();
		if (component != null)
		{
			return component.m_drops.Any((CharacterDrop.Drop d) => (bool)d.m_prefab && d.m_prefab.name == "Feathers");
		}
		return false;
	}

	private static void Postfix(Character __instance)
	{
		if ((bool)__instance && IsBird(__instance))
		{
			QuestAreaNet.Report("bird", __instance.transform.position);
		}
	}
}
