using System.Reflection;
using HarmonyLib;

namespace DreadRifts.Runtime;

internal static class ModCompatibility
{
	[HarmonyPatch]
	private static class EpicLootGuardianDrops
	{
		private static MethodBase TargetMethod()
		{
			return AccessTools.Method(AccessTools.TypeByName("EpicLoot.CharacterDrop_OnDeath_Patch"), "Postfix");
		}

		private static bool Prepare()
		{
			return AccessTools.TypeByName("EpicLoot.CharacterDrop_OnDeath_Patch") != null;
		}

		private static bool Prefix(CharacterDrop __0)
		{
			RiftActor riftActor = (__0 ? __0.GetComponent<RiftActor>() : null);
			if ((bool)riftActor && (bool)riftActor.View && riftActor.View.IsValid())
			{
				return riftActor.View.GetZDO().GetString("dr_gate").Length == 0;
			}
			return true;
		}
	}
}
