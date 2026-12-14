using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.SkillFeatures;

public static class Woodcutting
{
	// Resolve rewards on the object owner with the original hit, not the
	// observing peer's skill. Direct damage is handled by WoodcuttingSkillBonus.
	[HarmonyPatch(typeof(TreeLog), "Destroy")]
	private static class IncreaseDropsFromTree
	{
		private static void Prefix(TreeLog __instance, HitData hitData, bool __runOriginal)
		{
			if (__runOriginal && Owned(__instance.m_nview))
				IncreaseWoodDrops(__instance.m_dropWhenDestroyed, __instance.transform.position, hitData);
		}
	}

	[HarmonyPatch(typeof(Destructible), "Destroy")]
	private static class IncreaseDropsFromDestructibleTree
	{
		private static void Prefix(Destructible __instance, HitData hit, bool __runOriginal)
		{
			if (__runOriginal && __instance.m_destructibleType == DestructibleType.Tree && Owned(__instance.m_nview) &&
				__instance.TryGetComponent(out DropOnDestroyed source))
				IncreaseWoodDrops(source.m_dropWhenDestroyed, __instance.transform.position, hit);
		}
	}

	[HarmonyPatch(typeof(TreeBase), "RPC_Damage")]
	private static class FellTree
	{
		[HarmonyTranspiler]
		private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
		{
			var spawn = AccessTools.Method(typeof(TreeBase), "SpawnLog");
			foreach (var instruction in instructions)
			{
				yield return instruction;
				if (spawn == null || !instruction.Calls(spawn)) continue;
				yield return new CodeInstruction(OpCodes.Ldarg_0);
				yield return new CodeInstruction(OpCodes.Ldarg_2);
				yield return Transpilers.EmitDelegate<Action<TreeBase, HitData>>(OnFelled);
			}
		}

		private static void OnFelled(TreeBase tree, HitData hit)
		{
			var view = tree.m_nview;
			if (!Settings.Ready || !view || !view.IsValid() || !view.IsOwner() || !(hit?.GetAttacker() is Player)) return;
			WoodcuttingSeedReturn.OnFelled(tree, hit);
			if (PerkConfig.EnableWoodcutting.Value) IncreaseWoodDrops(tree.m_dropWhenDestroyed, tree.transform.position, hit);
		}
	}

	private static bool Owned(ZNetView view) =>
		Settings.Ready && PerkConfig.EnableWoodcutting.Value && view && view.IsValid() && view.IsOwner();

	private static void IncreaseWoodDrops(DropTable drops, Vector3 position, HitData hit)
	{
		if (drops?.m_drops == null || !(hit?.GetAttacker() is Player)) return;
		float factor = SkillCaps.BonusFactor(GatherWork.Level(hit, Skills.SkillType.WoodCutting, PerkConfig.WoodcuttingBonusesPastLevel100.Value) / 100f,
			PerkConfig.WoodcuttingBonusesPastLevel100);
		float bonus = (PerkConfig.WoodCuttingLootFactor.Value - 1f) * factor;
		float min = drops.m_dropMin * bonus;
		float max = drops.m_dropMax * bonus;
		if (!(max >= 1f)) return;
		int amount = min == max ? Mathf.RoundToInt(min) : UnityEngine.Random.Range((int)min, (int)max);
		if (amount <= 0) return;
		var items = new HashSet<GameObject>();
		foreach (var drop in drops.m_drops)
		{
			if (!drop.m_item || !items.Add(drop.m_item) || !drop.m_item.TryGetComponent(out ItemDrop prefab)) continue;
			int remaining = amount;
			while (GatherWork.NextStack(ref remaining, prefab.m_itemData.m_shared.m_maxStackSize, out int count))
			{
				var rotation = Quaternion.Euler(0f, UnityEngine.Random.Range(0, 360), 0f);
				var item = UnityEngine.Object.Instantiate(prefab, position, rotation);
				item.m_itemData.m_stack = count;
				item.m_itemData.m_worldLevel = (byte)Game.m_worldLevel;
			}
		}
	}
}
