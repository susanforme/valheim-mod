using HarmonyLib;
using JetBrains.Annotations;
using UnityEngine;

namespace EpicLoot.MagicItemEffects;

[HarmonyPatch(typeof(Player), "Awake")]
public class RPC_WeaponRecall_Player_Awake_Patch
{
	[UsedImplicitly]
	private static void Postfix(Player __instance)
	{
		((Character)__instance).m_nview.Register("el-wr", (long s, ZDOID item) =>
		{
			RPC_WeaponRecall(__instance, item);
		});
	}

	private static void RPC_WeaponRecall(Player player, ZDOID item)
	{
		GameObject gameObject = ZNetScene.instance.FindInstance(item);
		if (!(gameObject == null))
		{
			ItemDrop component = gameObject.GetComponent<ItemDrop>();
			if (!(component == null))
			{
				component.Pickup(player);
			}
		}
	}
}
