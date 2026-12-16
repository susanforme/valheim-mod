using System;
using System.Linq;
using HarmonyLib;

namespace ImmersiveTrader.Quests;

[HarmonyPatch(typeof(Character), "RPC_Damage")]
internal static class QuestBossDamagePatch
{
	private static void Postfix(Character __instance, HitData hit)
	{
		try
		{
			if (!__instance || hit == null || !__instance.IsBoss())
			{
				return;
			}
			Player player = hit.GetAttacker() as Player;
			if (!player)
			{
				return;
			}
			ZNetView component = __instance.GetComponent<ZNetView>();
			if (!(component == null) && component.IsValid() && component.IsOwner())
			{
				ZDO zDO = component.GetZDO();
				string text = player.GetPlayerID().ToString();
				string text2 = zDO.GetString("it_dmg");
				if (!Enumerable.Contains(text2.Split(','), text))
				{
					zDO.Set("it_dmg", (text2.Length == 0) ? text : (text2 + "," + text));
				}
			}
		}
		catch (Exception)
		{
		}
	}
}
