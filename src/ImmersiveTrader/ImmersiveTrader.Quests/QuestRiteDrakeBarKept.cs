using System.Collections;
using HarmonyLib;

namespace ImmersiveTrader.Quests;

[HarmonyPatch(typeof(EnemyHud), "ShowHud")]
internal static class QuestRiteDrakeBarKept
{
	private static void Postfix(Character c, IDictionary ___m_huds)
	{
		if ((bool)c && (bool)c.GetComponent<QuestRiteDrake>())
		{
			object obj = ___m_huds[c];
			if (obj != null)
			{
				AccessTools.Field(obj.GetType(), "m_hoverTimer")?.SetValue(obj, 0f);
			}
		}
	}
}
