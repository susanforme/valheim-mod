using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using JetBrains.Annotations;
using UnityEngine;
using UnityEngine.UI;

namespace EpicLoot;

[HarmonyPatch(typeof(InventoryGrid), "UpdateGui", new Type[]
{
	typeof(Player),
	typeof(ItemDrop.ItemData)
})]
public static class InventoryGrid_UpdateGui_MagicItemComponent_Patch
{
	public static void UpdateGuiElements(InventoryElement element, bool used)
	{
		element.m_used = used;
		Transform transform = element.gameObject.transform.Find("magicItem");
		if (transform != null)
		{
			Image component = transform.GetComponent<Image>();
			if (component != null)
			{
				component.enabled = false;
			}
		}
		Transform transform2 = element.gameObject.transform.Find("setItem");
		if (transform2 != null)
		{
			Image component2 = transform2.GetComponent<Image>();
			if (component2 != null)
			{
				component2.enabled = false;
			}
		}
		ItemBackgroundHelper.HideUniqueEffects(element.gameObject.transform);
	}

	public static void UpdateGuiItems(ItemDrop.ItemData itemData, InventoryElement element)
	{
		API.ApplyMagicItemBackground(element.gameObject, element.m_equiped.gameObject, itemData, inventoryGrid: true);
	}

	[UsedImplicitly]
	public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
	{
		List<CodeInstruction> instrs = instructions.ToList();
		FieldInfo elementUsedField = AccessTools.DeclaredField(typeof(InventoryElement), "m_used");
		FieldInfo elementQueuedField = AccessTools.DeclaredField(typeof(InventoryElement), "m_queued");
		FieldInfo itemEquippedField = AccessTools.DeclaredField(typeof(ItemDrop.ItemData), "m_equipped");
		HashSet<int> hashSet = new HashSet<int>();
		Dictionary<int, object> dictionary = new Dictionary<int, object>();
		for (int i = 0; i < instrs.Count; i++)
		{
			object itemLocal;
			if (IsElementClearStore(i))
			{
				hashSet.Add(i);
			}
			else if (IsItemSite(i, out itemLocal))
			{
				dictionary.Add(i, itemLocal);
			}
		}
		if (hashSet.Count == 0 || dictionary.Count == 0)
		{
			EpicLoot.LogWarningForce("Could not find where InventoryGrid.UpdateGui " + ((hashSet.Count == 0) ? "clears its cells" : "draws each item") + ", so magic items in the inventory will not show their rarity background. Another mod may have changed that method.");
			return instrs;
		}
		List<CodeInstruction> list = new List<CodeInstruction>(instrs.Count + 3 * dictionary.Count);
		for (int j = 0; j < instrs.Count; j++)
		{
			if (hashSet.Contains(j))
			{
				CodeInstruction codeInstruction = new CodeInstruction(OpCodes.Call, AccessTools.DeclaredMethod(typeof(InventoryGrid_UpdateGui_MagicItemComponent_Patch), "UpdateGuiElements"));
				instrs[j].MoveLabelsTo(codeInstruction);
				list.Add(codeInstruction);
				continue;
			}
			if (dictionary.TryGetValue(j, out var value))
			{
				CodeInstruction codeInstruction2 = new CodeInstruction(OpCodes.Ldloc_S, value);
				instrs[j].MoveLabelsTo(codeInstruction2);
				list.Add(codeInstruction2);
				list.Add(new CodeInstruction(OpCodes.Ldloc_S, instrs[j].operand));
				list.Add(new CodeInstruction(OpCodes.Call, AccessTools.DeclaredMethod(typeof(InventoryGrid_UpdateGui_MagicItemComponent_Patch), "UpdateGuiItems")));
			}
			list.Add(instrs[j]);
		}
		return list;
		bool IsElementClearStore(int num)
		{
			if (num < 4 || instrs[num].opcode != OpCodes.Stfld || !elementUsedField.Equals(instrs[num].operand))
			{
				return false;
			}
			if (instrs[num - 1].opcode != OpCodes.Ldc_I4_0)
			{
				return false;
			}
			int num2 = ((instrs[num - 2].opcode == OpCodes.Dup) ? (num - 3) : (num - 2));
			if (instrs[num2].opcode == OpCodes.Call)
			{
				return instrs[num2 - 1].opcode == OpCodes.Ldloca_S;
			}
			return false;
		}
		bool IsItemSite(int num, out object reference)
		{
			reference = null;
			if (num < 2 || num + 3 >= instrs.Count || instrs[num].opcode != OpCodes.Ldloc_S || instrs[num + 1].opcode != OpCodes.Ldfld || !elementQueuedField.Equals(instrs[num + 1].operand) || instrs[num + 2].opcode != OpCodes.Ldarg_1 || instrs[num + 3].opcode != OpCodes.Call)
			{
				return false;
			}
			int num2 = num - 1;
			while (num2 >= 1 && num2 >= num - 8)
			{
				if (instrs[num2].opcode == OpCodes.Ldfld && itemEquippedField.Equals(instrs[num2].operand))
				{
					if (instrs[num2 - 1].opcode == OpCodes.Ldloc_S && instrs[num2 - 1].operand is LocalBuilder localBuilder && localBuilder.LocalType == typeof(ItemDrop.ItemData))
					{
						reference = localBuilder;
						return true;
					}
					return false;
				}
				num2--;
			}
			return false;
		}
	}
}
