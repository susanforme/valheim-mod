// Adapted from PlantEverything 1.21.4 by Advize. See Modules.md for provenance.
using HarmonyLib;

namespace AllInOne.Flora;

[HarmonyPatch(typeof(Piece), "SetCreator")]
internal static class PieceCreationPatches
{
	private static void Postfix(Piece __instance)
	{
		if (!Settings.Ready || !__instance.m_nview || !__instance.m_nview.IsValid() || !__instance.m_nview.IsOwner()) return;
		if (PluginUtils.IsModdedPrefabOrSapling(__instance.m_name))
		{
			if (StaticMembers.config.ResourcesSpawnEmpty && (bool)__instance.GetComponent<Pickable>() && PluginUtils.GetPrefabName(__instance) != "Pickable_Stone")
			{
				__instance.m_nview.InvokeRPC(ZNetView.Everybody, "RPC_SetPicked", true);
			}
			if (StaticMembers.config.PlaceAnywhere && __instance.TryGetComponent<StaticPhysics>(out var component))
			{
				component.m_fall = false;
				__instance.m_nview.GetZDO().Set(StaticMembers.PlaceAnywhereHash, value: true);
			}
		}
	}
}
