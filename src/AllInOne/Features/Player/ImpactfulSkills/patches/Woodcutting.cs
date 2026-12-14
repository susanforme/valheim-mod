using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;
using ImpactfulSkills.common;
using UnityEngine;

namespace ImpactfulSkills.patches;

public static class Woodcutting
{
	[HarmonyPatch(typeof(TreeLog), "Damage")]
	public static class IncreaseTreeLogDamage
	{
		private static void Prefix(HitData hit)
		{
			ModifyChop(hit);
		}
	}

	[HarmonyPatch(typeof(TreeBase), "Damage")]
	public static class IncreaseTreeBaseDamage
	{
		private static void Prefix(HitData hit)
		{
			ModifyChop(hit);
		}
	}

	[HarmonyPatch(typeof(Destructible), "Damage")]
	public static class DestructibleIncreaseChopDamage
	{
		private static void Prefix(Destructible __instance, HitData hit)
		{
			if ((ValConfig.EnableWoodcutting.Value && __instance.m_destructibleType == DestructibleType.Tree) || (__instance.m_destructibleType == DestructibleType.Default && __instance.gameObject.name == "shrub_2"))
			{
				ModifyChop(hit);
			}
		}
	}

	[HarmonyPatch(typeof(TreeLog), "Destroy")]
	public static class IncreaseDropsFromTree
	{
		private static void Postfix(TreeLog __instance, HitData hitData)
		{
			if (ValConfig.EnableWoodcutting.Value && hitData != null && Player.m_localPlayer != null && hitData.m_attacker == Player.m_localPlayer.GetZDOID())
			{
				IncreaseTreeLogDrops(__instance);
			}
		}
	}

	[HarmonyPatch(typeof(Destructible), "Destroy")]
	public static class IncreaseDropsFromDestructibleTree
	{
		private static void Prefix(Destructible __instance, HitData hit)
		{
			if (ValConfig.EnableWoodcutting.Value && __instance.m_destructibleType == DestructibleType.Tree && hit != null && Player.m_localPlayer != null && hit.m_attacker == Player.m_localPlayer.GetZDOID())
			{
				IncreaseDestructibleTreeDrops(__instance);
			}
		}
	}

	[HarmonyPatch(typeof(TreeBase))]
	public static class DamageHandler_Apply_Patch
	{
		[HarmonyTranspiler]
		[HarmonyPatch("RPC_Damage")]
		private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
		{
			CodeMatcher codeMatcher = new CodeMatcher(instructions);
			if (codeMatcher.TryMatchStartForward("Unable to patch drop increase for trees.", new CodeMatch(OpCodes.Ldloc_0), new CodeMatch(OpCodes.Ldc_R4)))
			{
				codeMatcher.Advance(3).InsertAndAdvance(new CodeInstruction(OpCodes.Ldarg_0), Transpilers.EmitDelegate<Action<TreeBase>>(IncreaseTreeDrops));
			}
			return codeMatcher.Instructions();
		}
	}

	public static void ModifyChop(HitData hit)
	{
		if (ValConfig.EnableWoodcutting.Value && hit != null && Player.m_localPlayer != null && hit.m_attacker == Player.m_localPlayer.GetZDOID())
		{
			float bonusSkillFactor = Player.m_localPlayer.GetBonusSkillFactor(Skills.SkillType.WoodCutting, ValConfig.WoodcuttingBonusesPastLevel100);
			Logger.LogDebug($"Player skillfactor: {bonusSkillFactor}");
			float num = 1f + ValConfig.WoodCuttingDmgMod.Value * (bonusSkillFactor * 100f) / 100f;
			Logger.LogDebug($"Player woodcutting dmg multiplier: {num}");
			hit.m_damage.m_chop *= num;
		}
	}

	public static void IncreaseDestructibleTreeDrops(Destructible dtree)
	{
		Vector3 position = dtree.transform.position;
		DropTable dropTable = dtree.GetComponent<DropOnDestroyed>()?.m_dropWhenDestroyed;
		if (dropTable != null)
		{
			IncreaseWoodDrops(dropTable, position);
		}
	}

	public static void IncreaseTreeLogDrops(TreeLog tree)
	{
		Vector3 position = tree.transform.position;
		IncreaseWoodDrops(tree.m_dropWhenDestroyed, position);
	}

	public static void IncreaseTreeDrops(TreeBase tree)
	{
		if (ValConfig.EnableWoodcutting.Value)
		{
			Vector3 position = tree.transform.position;
			IncreaseWoodDrops(tree.m_dropWhenDestroyed, position);
		}
	}

	public static void IncreaseWoodDrops(DropTable drops, Vector3 position)
	{
		Dictionary<GameObject, int> dictionary = new Dictionary<GameObject, int>();
		foreach (DropTable.DropData drop in drops.m_drops)
		{
			if (dictionary.ContainsKey(drop.m_item))
			{
				dictionary[drop.m_item] += drop.m_stackMin;
			}
			else
			{
				dictionary.Add(drop.m_item, drop.m_stackMin);
			}
		}
		int num = 0;
		float bonusSkillFactor = Player.m_localPlayer.GetBonusSkillFactor(Skills.SkillType.WoodCutting, ValConfig.WoodcuttingBonusesPastLevel100);
		float num2 = (ValConfig.WoodCuttingLootFactor.Value - 1f) * bonusSkillFactor;
		float num3 = (float)drops.m_dropMin * num2;
		float num4 = (float)drops.m_dropMax * num2;
		if (num4 < 1f)
		{
			return;
		}
		if (num3 > 0f && num4 > 0f && num3 != num4)
		{
			num = UnityEngine.Random.Range((int)num3, (int)num4);
		}
		else if (num3 == num4)
		{
			num = (int)Math.Round(num3, 0);
		}
		Logger.LogDebug(string.Format("Tree drop increase min_drop: ({0}) {1}, max_drop: ({2}) {3} drop amount: {4}", new object[5] { drops.m_dropMin, num3, drops.m_dropMax, num4, num }));
		if (dictionary.Count <= 0)
		{
			return;
		}
		foreach (KeyValuePair<GameObject, int> item in dictionary)
		{
			Quaternion rotation = Quaternion.Euler(0f, UnityEngine.Random.Range(0, 360), 0f);
			int maxStackSize = item.Key.GetComponent<ItemDrop>().m_itemData.m_shared.m_maxStackSize;
			if (num > maxStackSize)
			{
				int num5 = num / maxStackSize;
				for (int i = 0; i < num5; i++)
				{
					UnityEngine.Object.Instantiate(item.Key, position, rotation).GetComponent<ItemDrop>().m_itemData.m_stack = maxStackSize;
					Logger.LogDebug($"Dropping {maxStackSize} of {item.Key.name} to the world.");
				}
				num -= maxStackSize * num5;
			}
			else
			{
				UnityEngine.Object.Instantiate(item.Key, position, rotation).GetComponent<ItemDrop>().m_itemData.m_stack = num;
				Logger.LogDebug($"Dropping {num} of {item.Key.name} to the world.");
			}
		}
	}
}
