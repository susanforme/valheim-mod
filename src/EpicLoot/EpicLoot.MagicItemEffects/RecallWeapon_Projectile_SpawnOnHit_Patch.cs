using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using JetBrains.Annotations;
using UnityEngine;

namespace EpicLoot.MagicItemEffects;

[HarmonyPatch]
public class RecallWeapon_Projectile_SpawnOnHit_Patch
{
	public const float AutoRecallDistance = 80f;

	private static readonly MethodInfo ItemDropper = AccessTools.DeclaredMethod(typeof(ItemDrop), "DropItem");

	private static readonly MethodInfo ItemRecaller = AccessTools.DeclaredMethod(typeof(RecallWeapon_Projectile_SpawnOnHit_Patch), "IssueItemRecall");

	private static ItemDrop IssueItemRecall(ItemDrop item, Projectile projectile)
	{
		if ((bool)item && item.m_itemData.HasMagicEffect(MagicEffectType.RecallWeapon))
		{
			projectile.m_owner?.m_nview.InvokeRPC("el-wr", item.m_nview.GetZDO().m_uid);
		}
		return item;
	}

	[UsedImplicitly]
	[HarmonyPatch(typeof(Projectile), "SpawnOnHit")]
	[HarmonyTranspiler]
	private static IEnumerable<CodeInstruction> Projectile_SpawnOnHit_Transpiler(IEnumerable<CodeInstruction> instructions)
	{
		foreach (CodeInstruction instruction in instructions)
		{
			yield return instruction;
			if (instruction.opcode == OpCodes.Call && instruction.OperandIs(ItemDropper))
			{
				yield return new CodeInstruction(OpCodes.Ldarg_0);
				yield return new CodeInstruction(OpCodes.Call, ItemRecaller);
			}
		}
	}

	[HarmonyPatch(typeof(Projectile), "LateUpdate")]
	[HarmonyPostfix]
	public static void Projectile_LateUpdate_Postfix(Projectile __instance)
	{
		ItemDrop.ItemData spawnItem = __instance.m_spawnItem;
		Player localPlayer = Player.m_localPlayer;
		if (!(__instance.m_nview == null) && __instance.m_nview.IsValid() && __instance.m_nview.IsOwner())
		{
			Transform transform;
			if (__instance.m_owner != null)
			{
				transform = __instance.m_owner.transform;
			}
			else
			{
				transform = ((localPlayer != null) ? localPlayer.transform : null);
			}
			if (transform != null && spawnItem != null && spawnItem.HasMagicEffect(MagicEffectType.RecallWeapon) && (transform.position - __instance.transform.position).sqrMagnitude > 6400f)
			{
				IssueItemRecall(ItemDrop.DropItem(__instance.m_spawnItem, 0, __instance.transform.position, __instance.transform.rotation), __instance);
				__instance.m_spawnItem = null;
				ZNetScene.instance.Destroy(__instance.gameObject);
			}
		}
	}
}
