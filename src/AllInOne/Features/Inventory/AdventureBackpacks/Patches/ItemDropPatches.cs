using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Threading;
using AdventureBackpacks.API;
using AdventureBackpacks.Assets;
using AdventureBackpacks.Assets.Effects;
using AdventureBackpacks.Assets.Factories;
using AdventureBackpacks.Components;
using AdventureBackpacks.Configuration;
using AdventureBackpacks.Extensions;
using HarmonyLib;
using Vapok.Common.Managers;

namespace AdventureBackpacks.Patches;

public class ItemDropPatches
{
	[HarmonyPatch(typeof(ItemDrop.ItemData), "GetWeight")]
	private static class ItemDataGetWeightTranspiler
	{
		public static float OverrideBackpackWeight(ItemDrop.ItemData item, float originalWeight)
		{
			float num = originalWeight;
			if (!string.IsNullOrEmpty(item.m_shared.m_name) && item.TryGetBackpackItem(out var backpack))
			{
				BackpackComponent orCreate = item.Data().GetOrCreate<BackpackComponent>();
				Vector2i inventorySize = backpack.GetInventorySize(orCreate.Item.m_quality);
				if (!orCreate.IsEmptyingBackpack && orCreate.InventoryNeedsValidating(inventorySize))
				{
					AdventureBackpacks.Log.Debug("[GetWeight() - Item Name: " + item.m_shared.m_name);
					AdventureBackpacks.Log.Debug("[GetWeight() - Backpack Item: " + orCreate.Item.m_shared.m_name);
					AdventureBackpacks.Log.Debug("[GetWeight() - Backpack: " + backpack.ItemName);
					if (Player.m_localPlayer != null)
					{
						Backpacks.ValidateBackpackInventorySizing(Player.m_localPlayer, orCreate.Item);
					}
				}
				float num2 = orCreate.GetInventory()?.GetTotalWeight() ?? 0f;
				num += num2 * backpack.WeightMultiplier.Value;
			}
			return num;
		}

		public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
		{
			bool patchedSuccess = false;
			List<CodeInstruction> instrs = instructions.ToList();
			int counter = 0;
			FieldInfo scaleWeightByQualityField = AccessTools.DeclaredField(typeof(ItemDrop.ItemData.SharedData), "m_scaleWeightByQuality");
			int i = 0;
			while (i < instrs.Count)
			{
				if (i > 6 && instrs[i].opcode == OpCodes.Ldloc_1 && instrs[i - 1].opcode == OpCodes.Stloc_1 && instrs[i - 2].opcode == OpCodes.Add && instrs[i - 3].opcode == OpCodes.Mul && instrs[i - 4].opcode == OpCodes.Ldfld && instrs[i - 4].operand.Equals(scaleWeightByQualityField))
				{
					CodeInstruction codeInstruction = new CodeInstruction(OpCodes.Ldarg_0);
					if (instrs[i].labels.Count > 0)
					{
						instrs[i].MoveLabelsTo(codeInstruction);
					}
					yield return LogMessage(codeInstruction);
					counter++;
					yield return LogMessage(new CodeInstruction(OpCodes.Ldloc_1));
					counter++;
					yield return LogMessage(new CodeInstruction(OpCodes.Call, AccessTools.DeclaredMethod(typeof(ItemDataGetWeightTranspiler), "OverrideBackpackWeight")));
					counter++;
					yield return LogMessage(new CodeInstruction(OpCodes.Stloc_1));
					counter++;
					yield return LogMessage(instrs[i]);
					counter++;
					patchedSuccess = true;
				}
				else
				{
					yield return LogMessage(instrs[i]);
					counter++;
				}
				int num = i + 1;
				i = num;
			}
			if (!patchedSuccess)
			{
				AdventureBackpacks.Log.Error("GetWeight Transpiler Failed To Patch");
			}
			CodeInstruction LogMessage(CodeInstruction instruction)
			{
				AdventureBackpacks.Log.Debug($"IL_{counter}: Opcode: {instruction.opcode} Operand: {instruction.operand}");
				return instruction;
			}
		}
	}

	[HarmonyPatch(typeof(ItemDrop.ItemData), "GetTooltip", new Type[]
	{
		typeof(ItemDrop.ItemData),
		typeof(int),
		typeof(bool),
		typeof(float),
		typeof(int),
		typeof(bool)
	})]
	internal static class ItemDataGetTooltipPatch
	{
		[HarmonyPrepare]
		private static bool Prepare()
		{
			return !PlayerExtensions.IsDedicatedOrHeadless();
		}

		[HarmonyPriority(200)]
		private static void Postfix(ItemDrop.ItemData item, int qualityLevel, float worldLevel, ref string __result)
		{
			if (item == null || item.m_shared == null || string.IsNullOrEmpty(__result) || !item.IsBackpack())
			{
				return;
			}
			if (!__result.Contains("$item_armor"))
			{
				float armor = item.GetArmor(qualityLevel, worldLevel);
				string text = $"\n$item_armor: <color=orange>{armor}</color>";
				int num = __result.IndexOf("$item_quality", StringComparison.Ordinal);
				if (num >= 0)
				{
					int num2 = __result.IndexOf('\n', num);
					if (num2 >= 0)
					{
						__result = __result.Insert(num2, text);
					}
					else
					{
						__result += text;
					}
				}
				else
				{
					int num3 = __result.IndexOf("$item_weight", StringComparison.Ordinal);
					if (num3 >= 0)
					{
						int num4 = __result.IndexOf('\n', num3);
						if (num4 >= 0)
						{
							__result = __result.Insert(num4, text);
						}
						else
						{
							__result += text;
						}
					}
					else
					{
						__result += text;
					}
				}
			}
			List<HitData.DamageModPair> list = item.m_shared.m_damageModifiers;
			if ((list == null || list.Count == 0) && item.m_shared.m_equipStatusEffect is SE_Stats { m_mods: not null } sE_Stats && sE_Stats.m_mods.Count > 0)
			{
				list = sE_Stats.m_mods;
			}
			if ((list == null || list.Count == 0) && item.TryGetBackpackItem(out var backpack) && backpack != null && backpack.BackpackBiome != null && EffectsFactory.EffectList != null && EffectsFactory.EffectList.TryGetValue(BackpackEffect.FrostResistance, out var value) && value != null && value.EnabledEffect != null && value.EnabledEffect.Value && value.BiomeQualityLevels != null)
			{
				int num5 = 0;
				foreach (BackpackBiomes key in value.BiomeQualityLevels.Keys)
				{
					if ((backpack.BackpackBiome.Value & key) != BackpackBiomes.None && value.BiomeQualityLevels.TryGetValue(key, out var value2) && value2 != null)
					{
						num5 = ((value2.Value > num5) ? value2.Value : num5);
					}
				}
				if (num5 > 0 && qualityLevel >= num5)
				{
					list = new List<HitData.DamageModPair> { FrostResistance.EffectMod };
				}
			}
			if (list != null && list.Count > 0)
			{
				string damageModifiersTooltipString = SE_Stats.GetDamageModifiersTooltipString(list);
				if (!string.IsNullOrEmpty(damageModifiersTooltipString) && !__result.Contains(damageModifiersTooltipString))
				{
					int num6 = __result.IndexOf("$item_armor", StringComparison.Ordinal);
					if (num6 >= 0)
					{
						int num7 = __result.IndexOf('\n', num6);
						if (num7 >= 0)
						{
							__result = __result.Insert(num7, damageModifiersTooltipString);
						}
						else
						{
							__result += damageModifiersTooltipString;
						}
					}
					else
					{
						__result += damageModifiersTooltipString;
					}
				}
			}
			if (item.m_equipped && ConfigRegistry.HotKeyOpen != null)
			{
				bool flag = InventoryGui.instance != null && InventoryGui.instance.m_currentContainer != null && InventoryGui.instance.m_currentContainer.IsBackpackProxy();
				string text2 = ConfigRegistry.HotKeyOpen.Value.MainKey.ToString();
				string text3 = (flag ? "$vapok_mod_close_backpack" : "$vapok_mod_open_backpack");
				string text4 = ((Localization.instance != null) ? Localization.instance.Localize(text3) : (flag ? "Close Backpack" : "Open Backpack"));
				string text5 = "\n[<color=yellow><b>" + text2 + "</b></color>] " + text4;
				if (ConfigRegistry.OutwardMode != null && ConfigRegistry.OutwardMode.Value && ConfigRegistry.HotKeyDrop != null)
				{
					string text6 = ConfigRegistry.HotKeyDrop.Value.MainKey.ToString();
					string text7 = Loc.GameText("$vapok_mod_quickdrop_backpack");
					text5 = text5 + "\n[<color=yellow><b>" + text6 + "</b></color>] " + text7;
				}
				__result += text5;
			}
		}
	}
}
