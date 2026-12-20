using HarmonyLib;

namespace EpicLoot.Abilities;

[HarmonyPatch(typeof(Humanoid), "EquipItem")]
public static class Player_EquipItem_Patch
{
	public static void Postfix(Humanoid __instance)
	{
		AbilityController component = __instance.GetComponent<AbilityController>();
		if (component != null)
		{
			component.OnEquipItem();
		}
	}
}
