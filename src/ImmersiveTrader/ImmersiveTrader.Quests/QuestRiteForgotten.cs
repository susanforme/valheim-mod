using System.Reflection;
using HarmonyLib;

namespace ImmersiveTrader.Quests;

[HarmonyPatch(typeof(MonsterAI), "UpdateAI")]
internal static class QuestRiteForgotten
{
	private static readonly MethodInfo Alert = AccessTools.Method(typeof(BaseAI), "SetAlerted");

	private static void Prefix(MonsterAI __instance, ref Character ___m_targetCreature, ref StaticTarget ___m_targetStatic)
	{
		Player player = ___m_targetCreature as Player;
		if ((bool)player && QuestRite.Unseen(player))
		{
			ZNetView component = __instance.GetComponent<ZNetView>();
			if ((bool)component && component.IsValid() && component.IsOwner())
			{
				___m_targetCreature = null;
				___m_targetStatic = null;
				Alert?.Invoke(__instance, new object[1] { false });
			}
		}
	}
}
