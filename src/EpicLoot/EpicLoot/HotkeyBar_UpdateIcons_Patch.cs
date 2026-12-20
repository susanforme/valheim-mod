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

[HarmonyPatch(typeof(HotkeyBar), "UpdateIcons", new Type[] { typeof(Player) })]
public static class HotkeyBar_UpdateIcons_Patch
{
	public static void UpdateElements(HotkeyBar.ElementData element, bool used)
	{
		element.m_used = used;
		Transform transform = element.m_go.transform.Find("magicItem");
		if (transform != null)
		{
			Image component = transform.GetComponent<Image>();
			if (component != null)
			{
				component.enabled = false;
			}
		}
	}

	public static void UpdateIcons(HotkeyBar.ElementData element, ItemDrop.ItemData itemData)
	{
		API.ApplyMagicItemBackground(element.m_go, element.m_equiped, itemData, inventoryGrid: false);
	}

	[UsedImplicitly]
	public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
	{
		List<CodeInstruction> instrs = instructions.ToList();
		FieldInfo elementDataEquipedField = AccessTools.DeclaredField(typeof(HotkeyBar.ElementData), "m_equiped");
		FieldInfo itemDataEquipedField = AccessTools.DeclaredField(typeof(ItemDrop.ItemData), "m_equipped");
		MethodInfo setActiveMethod = AccessTools.DeclaredMethod(typeof(GameObject), "SetActive");
		FieldInfo elementUsedField = AccessTools.DeclaredField(typeof(HotkeyBar.ElementData), "m_used");
		HashSet<int> hashSet = new HashSet<int>();
		HashSet<int> hashSet2 = new HashSet<int>();
		for (int i = 0; i < instrs.Count; i++)
		{
			if (IsElementClearStore(i))
			{
				hashSet.Add(i);
			}
			else if (IsEquippedSite(i))
			{
				hashSet2.Add(i);
			}
		}
		if (hashSet.Count == 0 || hashSet2.Count == 0)
		{
			EpicLoot.LogWarningForce("Could not find where HotkeyBar.UpdateIcons " + ((hashSet.Count == 0) ? "clears its slots" : "marks equipped items") + ", so magic items on the hotbar will not show their rarity background. Another mod may have changed that method.");
			return instrs;
		}
		List<CodeInstruction> list = new List<CodeInstruction>(instrs.Count + 3 * hashSet2.Count);
		for (int j = 0; j < instrs.Count; j++)
		{
			if (hashSet.Contains(j))
			{
				CodeInstruction codeInstruction = new CodeInstruction(OpCodes.Call, AccessTools.DeclaredMethod(typeof(HotkeyBar_UpdateIcons_Patch), "UpdateElements"));
				instrs[j].MoveLabelsTo(codeInstruction);
				list.Add(codeInstruction);
				continue;
			}
			list.Add(instrs[j]);
			if (hashSet2.Contains(j))
			{
				list.Add(new CodeInstruction(OpCodes.Ldloc_S, instrs[j - 4].operand));
				list.Add(new CodeInstruction(OpCodes.Ldloc_S, instrs[j - 2].operand));
				list.Add(new CodeInstruction(OpCodes.Call, AccessTools.DeclaredMethod(typeof(HotkeyBar_UpdateIcons_Patch), "UpdateIcons")));
			}
		}
		return list;
		bool IsElementClearStore(int num)
		{
			if (num >= 3 && instrs[num].opcode == OpCodes.Stfld && elementUsedField.Equals(instrs[num].operand) && instrs[num - 1].opcode == OpCodes.Ldc_I4_0 && instrs[num - 2].opcode == OpCodes.Call)
			{
				return instrs[num - 3].opcode == OpCodes.Ldloca_S;
			}
			return false;
		}
		bool IsEquippedSite(int num)
		{
			if (num >= 4 && instrs[num].opcode == OpCodes.Callvirt && setActiveMethod.Equals(instrs[num].operand) && instrs[num - 1].opcode == OpCodes.Ldfld && itemDataEquipedField.Equals(instrs[num - 1].operand) && instrs[num - 2].opcode == OpCodes.Ldloc_S && instrs[num - 3].opcode == OpCodes.Ldfld && elementDataEquipedField.Equals(instrs[num - 3].operand))
			{
				return instrs[num - 4].opcode == OpCodes.Ldloc_S;
			}
			return false;
		}
	}
}
