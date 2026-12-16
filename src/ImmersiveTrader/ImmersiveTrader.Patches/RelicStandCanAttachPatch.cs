using HarmonyLib;

namespace ImmersiveTrader.Patches;

[HarmonyPatch(typeof(ItemStand), "CanAttach")]
internal static class RelicStandCanAttachPatch
{
	private static void Postfix(ItemDrop.ItemData item, ref bool __result)
	{
		if (!__result && item != null && (bool)item.m_dropPrefab && IsCore(item.m_dropPrefab.name) && (bool)ItemStand.GetAttachPrefab(item.m_dropPrefab))
		{
			__result = true;
		}
	}

	internal static bool IsCore(string prefab)
	{
		RelicDefinition relicDefinition = RelicCatalog.Find(prefab);
		if (relicDefinition != null)
		{
			return relicDefinition.Kind == RelicKind.Core;
		}
		return false;
	}
}
