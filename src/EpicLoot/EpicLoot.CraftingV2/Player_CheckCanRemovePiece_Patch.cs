using EpicLoot_UnityLib;
using HarmonyLib;

namespace EpicLoot.CraftingV2;

[HarmonyPatch(typeof(Player), "CheckCanRemovePiece")]
public static class Player_CheckCanRemovePiece_Patch
{
	public static void Postfix(Player __instance, Piece piece, ref bool __result)
	{
		if (__result && !(piece == null))
		{
			EnchantingTable component = piece.GetComponent<EnchantingTable>();
			if (!(component == null) && component.Stash != null && component.Stash.TotalCount != 0)
			{
				__instance.Message(MessageHud.MessageType.Center, "$mod_epicloot_storage_cantremove");
				__result = false;
			}
		}
	}
}
