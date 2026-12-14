// Adapted from PlantEverything 1.21.4 by Advize. See Modules.md for provenance.
using HarmonyLib;

namespace AllInOne.Flora;

[HarmonyPatch]
internal static class CheckZDOPatches
{
	[HarmonyPatch(typeof(Piece), "Awake"), HarmonyPostfix]
	private static void OnPieceAwake(Piece __instance) => Restore(__instance.m_nview);

	[HarmonyPatch(typeof(TreeBase), "Awake"), HarmonyPostfix]
	private static void OnTreeAwake(TreeBase __instance) => Restore(__instance.m_nview);

	private static void Restore(ZNetView view)
	{
		ZDO zDO = view?.GetZDO();
		if (zDO != null && zDO.GetBool(StaticMembers.PlaceAnywhereHash) && view.TryGetComponent<StaticPhysics>(out var physics))
		{
			physics.m_fall = false;
		}
	}
}
