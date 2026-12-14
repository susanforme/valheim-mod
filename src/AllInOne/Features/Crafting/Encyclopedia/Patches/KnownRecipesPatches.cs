using System;
using HarmonyLib;

namespace VNEI.Patches;

[HarmonyPatch]
public class KnownRecipesPatches
{
	public static event Action OnUpdateKnownRecipes;

	[HarmonyPatch(typeof(Player), "UpdateKnownRecipesList")]
	[HarmonyPatch(typeof(Player), "OnSpawned")]
	[HarmonyPatch(typeof(Player), "ResetCharacterKnownItems")]
	[HarmonyPostfix]
	public static void UpdateKnownRecipesListPatch()
	{
		if (Plugin.Active) OnUpdateKnownRecipes?.Invoke();
	}
}
