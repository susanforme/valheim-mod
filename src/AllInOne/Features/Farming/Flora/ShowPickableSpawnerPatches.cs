// Adapted from PlantEverything 1.21.4 by Advize. See Modules.md for provenance.
using HarmonyLib;

namespace AllInOne.Flora;

[HarmonyPatch(typeof(Pickable))]
internal static class ShowPickableSpawnerPatches
{
	[HarmonyPatch("Awake")]
	private static void Postfix(Pickable __instance)
	{
		TogglePickedMesh(__instance, __instance.m_picked);
	}

	[HarmonyPatch("SetPicked")]
	private static void Postfix(Pickable __instance, bool picked)
	{
		TogglePickedMesh(__instance, picked);
	}

	private static void TogglePickedMesh(Pickable instance, bool picked)
	{
		if (!Settings.Dedicated) instance.transform.root.Find("PE_Picked")?.gameObject.SetActive(picked);
	}
}
