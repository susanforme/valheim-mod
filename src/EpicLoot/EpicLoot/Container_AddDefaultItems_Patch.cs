using EpicLoot.Config;
using HarmonyLib;

namespace EpicLoot;

[HarmonyPatch(typeof(Container), "AddDefaultItems")]
public static class Container_AddDefaultItems_Patch
{
	public static void Postfix(Container __instance)
	{
		if (!PendingChestLoot.TryGetLootTables(__instance, out var containerName, out var lootTables))
		{
			return;
		}
		PendingChestLoot.DeAliasInventory(__instance, containerName);
		ZDO zDO = ((__instance.m_nview == null) ? null : __instance.m_nview.GetZDO());
		if (!ELConfig.DeferChestLootRoll.Value || __instance.m_autoDestroyEmpty || zDO == null || !zDO.IsValid())
		{
			if (ZNetView.m_useInitZDO)
			{
				PendingChestLoot.RequestDirectRoll(__instance);
			}
			else
			{
				PendingChestLoot.Roll(__instance, containerName, lootTables);
			}
		}
		else
		{
			zDO.Set(PendingChestLoot.PendingKeyHash, value: true);
		}
	}
}
