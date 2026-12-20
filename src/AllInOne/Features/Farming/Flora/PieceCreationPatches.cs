// Adapted from PlantEverything 1.21.4 by Advize. See Modules.md for provenance.
using HarmonyLib;

namespace AllInOne.Flora;

[HarmonyPatch(typeof(Piece), "SetCreator")]
internal static class PieceCreationPatches
{
	[HarmonyPrefix]
	internal static void AllInOne_BeforePlanting(Piece __instance, out bool __state) =>
		__state = __instance.GetCreator() == 0;

	[HarmonyPostfix]
	internal static void AllInOne_AfterPlanting(Piece __instance, bool __state, bool __runOriginal)
	{
		var view = __instance.m_nview;
		if (!__runOriginal || !__state || !Settings.Ready || !view || !view.IsValid() || !view.IsOwner() ||
			!__instance.IsPlacedByPlayer()) return;
		var record = view.GetZDO();
		if (StaticMembers.config.ResourcesSpawnEmpty && FarmingModule.IsPlantedZdo(record) &&
			__instance.TryGetComponent<Pickable>(out var crop) && crop.m_respawnTimeMinutes > 0f &&
			!__instance.GetComponent<Plant>() && PluginUtils.GetPrefabName(__instance) != "Pickable_Stone")
		{
			// Vanilla SetPicked timestamps the ZDO only. A zero local timestamp
			// makes the first UpdateRespawn backdate a newly planted resource.
			view.InvokeRPC(ZNetView.Everybody, "RPC_SetPicked", true);
			crop.m_pickedTime = record.GetLong(ZDOVars.s_pickedTime, 0L);
		}
		if (StaticMembers.config.PlaceAnywhere && PluginUtils.IsModdedPrefabOrSapling(__instance.m_name) &&
			__instance.TryGetComponent<StaticPhysics>(out var component))
		{
			component.m_fall = false;
			record.Set(StaticMembers.PlaceAnywhereHash, value: true);
		}
	}
}
