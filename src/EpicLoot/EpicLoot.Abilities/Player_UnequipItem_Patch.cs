using HarmonyLib;

namespace EpicLoot.Abilities;

[HarmonyPatch(typeof(Humanoid), "UnequipItem")]
public static class Player_UnequipItem_Patch
{
	public static void Postfix(Humanoid __instance)
	{
		AbilityController component = __instance.GetComponent<AbilityController>();
		if (component != null)
		{
			component.OnUnequipItem();
		}
	}
}
