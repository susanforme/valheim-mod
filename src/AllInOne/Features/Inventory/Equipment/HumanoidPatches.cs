using AllInOne.InventoryFeatures.Interface;
using AllInOne.InventoryFeatures.Storage;
using Bags = global::AdventureBackpacks.AdventureBackpacks;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection.Emit;
using System.Threading;
using AdventureBackpacks.Assets;
using AdventureBackpacks.Assets.Factories;
using AdventureBackpacks.Components;
using AdventureBackpacks.Extensions;
using HarmonyLib;
using UnityEngine.SceneManagement;
using Vapok.Common.Managers;

namespace AllInOne.InventoryFeatures.Equipment;

public class HumanoidPatches
{
	[HarmonyPatch(typeof(Humanoid), "UpdateEquipmentStatusEffects")]
	private static class HumanoidUpdateEquipmentStatusEffectsPatch
	{
		[HarmonyPrepare]
		private static bool Prepare()
		{
			return !PlayerExtensions.IsDedicatedOrHeadless();
		}

		public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
		{
			bool patchedSuccess = false;
			List<CodeInstruction> instrs = instructions.ToList();
			int counter = 0;
			CodeInstruction ldlocInstruction = new CodeInstruction(OpCodes.Ldloc_0);
			int i = 0;
			while (i < instrs.Count)
			{
				yield return LogMessage(instrs[i]);
				counter++;
				if (i > 0 && (instrs[i].opcode == OpCodes.Stloc_0 || instrs[i].opcode == OpCodes.Stloc_S || instrs[i].opcode == OpCodes.Stloc) && instrs[i - 1].opcode == OpCodes.Newobj)
				{
					if (instrs[i].labels.Count > 0)
					{
						instrs[i].MoveLabelsTo(ldlocInstruction);
					}
					yield return LogMessage(ldlocInstruction);
					counter++;
					yield return LogMessage(new CodeInstruction(OpCodes.Ldarg_0));
					counter++;
					yield return LogMessage(new CodeInstruction(OpCodes.Call, AccessTools.DeclaredMethod(typeof(EquipmentEffectCache), "AddActiveBackpackEffects")));
					counter++;
					yield return LogMessage(new CodeInstruction(OpCodes.Stloc_0));
					counter++;
					patchedSuccess = true;
				}
				int num = i + 1;
				i = num;
			}
			if (!patchedSuccess)
			{
				Bags.Log.Error("UpdateEquipmentStatusEffects Transpiler Failed To Patch");
			}
			CodeInstruction LogMessage(CodeInstruction instruction)
			{
				Bags.Log.Debug($"IL_{counter}: Opcode: {instruction.opcode} Operand: {instruction.operand}");
				return instruction;
			}
		}

		[HarmonyPostfix]
		private static void Postfix(Humanoid __instance)
		{
			if (__instance == null || Player.m_localPlayer == null || __instance != Player.m_localPlayer || !(__instance is Player player))
			{
				return;
			}
			SEMan sEMan = player.GetSEMan();
			if (sEMan == null)
			{
				return;
			}
			if (player.IsBackpackEquipped())
			{
				EquipmentEffectCache.AddActiveBackpackEffects(__instance.m_equipmentStatusEffects, __instance);
				if (EquipmentEffectCache.ActiveEffects == null)
				{
					return;
				}
				HashSet<StatusEffect> registeredEffects = EffectsFactory.GetRegisteredEffects();
				if (registeredEffects != null)
				{
					foreach (StatusEffect item in registeredEffects)
					{
						if (!(item == null) && item.name.StartsWith("SE_vapok_ab_") && !EquipmentEffectCache.ActiveEffects.Contains(item) && sEMan.HaveStatusEffect(item.NameHash()))
						{
							sEMan.RemoveStatusEffect(item.NameHash());
							__instance.m_equipmentStatusEffects.Remove(item);
						}
					}
				}
				{
					foreach (StatusEffect activeEffect in EquipmentEffectCache.ActiveEffects)
					{
						if (!(activeEffect == null))
						{
							if (!__instance.m_equipmentStatusEffects.Contains(activeEffect))
							{
								__instance.m_equipmentStatusEffects.Add(activeEffect);
							}
							if (!sEMan.HaveStatusEffect(activeEffect.NameHash()))
							{
								sEMan.AddStatusEffect(activeEffect, resetTime: false, 0, 0f, -1);
							}
						}
					}
					return;
				}
			}
			if (EquipmentEffectCache.ActiveEffects != null && EquipmentEffectCache.ActiveEffects.Count > 0)
			{
				EquipmentEffectCache.ActiveEffects.Clear();
			}
			HashSet<StatusEffect> registeredEffects2 = EffectsFactory.GetRegisteredEffects();
			if (registeredEffects2 == null)
			{
				return;
			}
			foreach (StatusEffect item2 in registeredEffects2)
			{
				if (!(item2 == null) && item2.name.StartsWith("SE_vapok_ab_") && sEMan.HaveStatusEffect(item2.NameHash()))
				{
					sEMan.RemoveStatusEffect(item2.NameHash());
					__instance.m_equipmentStatusEffects.Remove(item2);
				}
			}
		}
	}

	[HarmonyPatch(typeof(Humanoid), "UnequipItem")]
	private static class HumanoidUnequipItemPatch
	{
		[HarmonyPrepare]
		private static bool Prepare()
		{
			return !PlayerExtensions.IsDedicatedOrHeadless();
		}

		private static void Prefix(ItemDrop.ItemData __0)
		{
			try
			{
				if (__0 == null || Player.m_localPlayer == null)
				{
					return;
				}
				Scene activeScene = SceneManager.GetActiveScene();
				if (activeScene.name == null || string.Equals(activeScene.name, "start"))
				{
					return;
				}
				Player localPlayer = Player.m_localPlayer;
				if (!__0.IsBackpack() || localPlayer.m_shoulderItem != __0)
				{
					return;
				}
				BackpackComponent equippedBackpack = localPlayer.GetEquippedBackpack();
				if (equippedBackpack == null)
				{
					return;
				}
				equippedBackpack.Save();
				InventoryGui instance = InventoryGui.instance;
				if (instance != null && instance.IsContainerOpen())
				{
					if (ContainerTabs.HasActiveExternalContainer)
					{
						if (ContainerTabs.IsViewingBackpack)
						{
							ContainerTabs.SwitchToChest(instance, localPlayer);
						}
						ContainerTabs.Reset(instance);
					}
					else if (instance.m_currentContainer != null && instance.m_currentContainer.IsBackpackProxy())
					{
						instance.CloseContainer();
						InventoryGuiPatches.BackpackIsOpen = false;
					}
				}
				localPlayer.DestroyBackpackContainerProxy();
				InventoryGuiPatches.BackpackEquipped = false;
			}
			catch (Exception ex)
			{
				Bags.Log?.Warning("Error during Humanoid.UnequipItem: " + ex.Message);
			}
		}

		private static void Postfix(Humanoid __instance, ItemDrop.ItemData __0)
		{
			try
			{
				if (__0 == null || Player.m_localPlayer == null || __instance != Player.m_localPlayer || !__0.IsBackpack())
				{
					return;
				}
				Player localPlayer = Player.m_localPlayer;
				if (localPlayer.m_shoulderItem != null)
				{
					return;
				}
				List<ItemDrop.ItemData> list = localPlayer.GetInventory()?.GetEquippedItems();
				if (list == null)
				{
					return;
				}
				for (int i = 0; i < list.Count; i++)
				{
					ItemDrop.ItemData itemData = list[i];
					if (itemData != null && itemData.m_equipped && itemData.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Shoulder && !itemData.IsBackpack())
					{
						localPlayer.m_shoulderItem = itemData;
						localPlayer.SetupEquipment();
						break;
					}
				}
			}
			catch (Exception ex)
			{
				Bags.Log?.Warning("Error during Humanoid.UnequipItem Postfix: " + ex.Message);
			}
		}
	}

	[HarmonyPatch(typeof(Humanoid), "EquipItem")]
	private static class HumanoidEquipItemPatch
	{
		[HarmonyPrepare]
		private static bool Prepare()
		{
			return !PlayerExtensions.IsDedicatedOrHeadless();
		}

		private static void Postfix(Humanoid __instance, ItemDrop.ItemData __0, bool __result)
		{
			try
			{
				Bags.Log.Debug("##########   EquipItem Start");
				if (__0 == null || !__result || __instance == null || Player.m_localPlayer == null || __instance != Player.m_localPlayer)
				{
					return;
				}
				Scene activeScene = SceneManager.GetActiveScene();
				if (activeScene.name == null || string.Equals(activeScene.name, "start"))
				{
					return;
				}
				Player localPlayer = Player.m_localPlayer;
				if (__0.IsBackpack() && __0.TryGetBackpackItem(out var backpack))
				{
					InventoryGuiPatches.BackpackEquipped = true;
					BackpackComponent orCreate = __0.Data().GetOrCreate<BackpackComponent>();
					if (!orCreate.IsEmptyingBackpack)
					{
						Vector2i inventorySize = backpack.GetInventorySize(orCreate.Item.m_quality);
						if (orCreate.InventoryNeedsValidating(inventorySize))
						{
							Backpacks.ValidateBackpackInventorySizing(localPlayer, orCreate.Item);
						}
						else
						{
							Container backpackContainer = localPlayer.GetBackpackContainerProxy(createIfMissing: false);
							if (backpackContainer != null)
							{
								orCreate.UpdateContainerSizing(ref backpackContainer);
							}
						}
					}
				}
				Bags.Log.Debug("##########   EquipItem End");
			}
			catch (Exception ex)
			{
				Bags.Log?.Warning("Error during Humanoid.EquipItem: " + ex.Message);
			}
		}
	}
}
