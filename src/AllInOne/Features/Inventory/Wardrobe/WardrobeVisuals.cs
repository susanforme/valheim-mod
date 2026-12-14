using HarmonyLib;

namespace AllInOne;

// The normal equipped-item data and ZDO remain untouched. Replace only the inputs
// used to assemble each player's rendered meshes on graphical clients.
[HarmonyPatch]
internal static class WardrobeVisuals
{
	[HarmonyPrefix, HarmonyPatch(typeof(VisEquipment), nameof(VisEquipment.SetHelmetEquipped))]
	private static void Helmet(VisEquipment __instance, ref int hash)
	{
		if (Wardrobe.TryGetVisual(__instance, Wardrobe.Slot.Helmet, out var look)) hash = look.Prefab;
	}

	[HarmonyPrefix, HarmonyPatch(typeof(VisEquipment), nameof(VisEquipment.SetChestEquipped))]
	private static void Chest(VisEquipment __instance, ref int hash)
	{
		if (Wardrobe.TryGetVisual(__instance, Wardrobe.Slot.Chest, out var look)) hash = look.Prefab;
	}

	[HarmonyPrefix, HarmonyPatch(typeof(VisEquipment), nameof(VisEquipment.SetLegEquipped))]
	private static void Legs(VisEquipment __instance, ref int hash)
	{
		if (Wardrobe.TryGetVisual(__instance, Wardrobe.Slot.Legs, out var look)) hash = look.Prefab;
	}

	[HarmonyPrefix, HarmonyPatch(typeof(VisEquipment), nameof(VisEquipment.SetShoulderEquipped))]
	private static void Cape(VisEquipment __instance, ref int hash, ref int variant, ref int quality)
	{
		if (!Wardrobe.TryGetVisual(__instance, Wardrobe.Slot.Cape, out var look)) return;
		hash = look.Prefab;
		variant = look.Prefab == 0 ? 0 : look.Variant;
		quality = 1;
	}
}
