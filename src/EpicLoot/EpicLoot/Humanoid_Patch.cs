using HarmonyLib;

namespace EpicLoot;

[HarmonyPatch(typeof(Humanoid))]
public static class Humanoid_Patch
{
	[HarmonyPatch("SetupVisEquipment")]
	[HarmonyPrefix]
	public static void SetupVisEquipment_Prefix(Humanoid __instance, VisEquipment visEq, bool isRagdoll)
	{
		if (EpicAssets.DummyPrefab() == null)
		{
			EpicLoot.LogWarning("Unable to find empty object, may cause unexpected errors for Humanoid.SetupVisEquipment method.");
			return;
		}
		AssignEmptyToNull(ref __instance.m_leftItem);
		AssignEmptyToNull(ref __instance.m_rightItem);
		AssignEmptyToNull(ref __instance.m_hiddenLeftItem);
		AssignEmptyToNull(ref __instance.m_hiddenRightItem);
		AssignEmptyToNull(ref __instance.m_chestItem);
		AssignEmptyToNull(ref __instance.m_legItem);
		AssignEmptyToNull(ref __instance.m_helmetItem);
		AssignEmptyToNull(ref __instance.m_shoulderItem);
		AssignEmptyToNull(ref __instance.m_utilityItem);
		AssignEmptyToNull(ref __instance.m_trinketItem);
	}

	[HarmonyPatch("SetupVisEquipment")]
	[HarmonyPostfix]
	public static void SetupVisEquipment_Postfix(Humanoid __instance, bool isRagdoll)
	{
		if (!isRagdoll && __instance is Player player)
		{
			VisEquipment_Patch.RefreshPlayerFx(player);
		}
	}

	private static void AssignEmptyToNull(ref ItemDrop.ItemData data)
	{
		if (data != null && !(data.m_dropPrefab != null) && !data.HealDropPrefab())
		{
			data.m_dropPrefab = EpicAssets.DummyPrefab();
		}
	}
}
