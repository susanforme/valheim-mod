using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Text.RegularExpressions;
using System.Threading;
using AdventureBackpacks.Assets;
using AdventureBackpacks.Components;
using AdventureBackpacks.Configuration;
using AdventureBackpacks.Extensions;
using AdventureBackpacks.Features;
using HarmonyLib;
using TMPro;
using UnityEngine;
using Vapok.Common.Managers;

namespace AdventureBackpacks.Patches;

internal static class InventoryGuiPatches
{
	[HarmonyPatch(typeof(InventoryGui), "DoCrafting")]
	private static class InventoryGuiDoCraftingPatch
	{
		private class CraftUpgradeState
		{
			public ItemDrop.ItemData UpgradeItem;

			public BackpackComponent Backpack;

			public Vector2i GridPos;

			public string ItemName;
		}

		[HarmonyPrepare]
		private static bool Prepare()
		{
			return !PlayerExtensions.IsDedicatedOrHeadless();
		}

		[HarmonyPrefix]
		[HarmonyPriority(900)]
		private static bool Prefix(InventoryGui __instance, out CraftUpgradeState __state)
		{
			CraftingContext.Enter();
			if (__instance != null && __instance.m_craftUpgradeItem != null && __instance.m_craftUpgradeItem.IsBackpack())
			{
				ItemDrop.ItemData craftUpgradeItem = __instance.m_craftUpgradeItem;
				BackpackComponent backpack = craftUpgradeItem.Data().GetOrCreate<BackpackComponent>();
				if (backpack == null || backpack.ReadFailed)
				{
					__state = null;
					Player.m_localPlayer?.Message(MessageHud.MessageType.Center, Loc.T("extensions.invalidBag", craftUpgradeItem.m_shared.m_name));
					return false;
				}
				backpack.Save();
				__state = new CraftUpgradeState
				{
					UpgradeItem = craftUpgradeItem,
					Backpack = backpack,
					GridPos = craftUpgradeItem.m_gridPos,
					ItemName = (craftUpgradeItem.m_shared?.m_name ?? string.Empty)
				};
			}
			else
			{
				__state = null;
			}
			return true;
		}

		[HarmonyFinalizer]
		[HarmonyPriority(100)]
		private static void Finalizer()
		{
			CraftingContext.Exit();
		}

		[HarmonyPostfix]
		private static void Postfix(InventoryGui __instance, CraftUpgradeState __state)
		{
			if (Player.m_localPlayer == null)
			{
				return;
			}
			Player localPlayer = Player.m_localPlayer;
			if (__state == null || __state.Backpack == null)
			{
				return;
			}
			BackpackComponent backpack = __state.Backpack;
			ItemDrop.ItemData upgradeItem = __state.UpgradeItem;
			Inventory inventory = localPlayer.GetInventory();
			ItemDrop.ItemData itemData = null;
			bool flag = false;
			if (inventory != null)
			{
				if (backpack.Item != null && inventory.ContainsItem(backpack.Item))
				{
					flag = true;
					itemData = backpack.Item;
				}
				else
				{
					ItemDrop.ItemData itemAt = inventory.GetItemAt(__state.GridPos.x, __state.GridPos.y);
					if (itemAt != null && itemAt.IsBackpack() && itemAt.m_shared != null && itemAt.m_shared.m_name == __state.ItemName)
					{
						flag = true;
						itemData = itemAt;
					}
					else
					{
						CraftingStation currentCraftingStation = localPlayer.GetCurrentCraftingStation();
						if (!(currentCraftingStation != null) || !currentCraftingStation.m_upgrader)
						{
							ItemDrop.ItemData itemData2 = inventory.GetAllItems().FirstOrDefault((ItemDrop.ItemData i) => i.IsBackpack() && i.m_shared != null && i.m_shared.m_name == __state.ItemName);
							if (itemData2 != null)
							{
								flag = true;
								itemData = itemData2;
							}
						}
					}
				}
			}
			if (!flag)
			{
				Inventory inventory2 = backpack.GetInventory();
				if (inventory2 != null && inventory2.m_inventory.Count > 0)
				{
					Backpacks.UnloadBeforeRemoval(localPlayer, upgradeItem, alreadyRemoved: true);
				}
				return;
			}
			if (itemData != null)
			{
				BackpackComponent orCreate = itemData.Data().GetOrCreate<BackpackComponent>();
				orCreate.Load();
				Backpacks.ValidateBackpackInventorySizing(localPlayer, itemData);
				if (localPlayer.IsThisBackpackEquipped(itemData))
				{
					Container backpackContainer = localPlayer.GetBackpackContainerProxy();
					orCreate.UpdateContainerSizing(ref backpackContainer);
				}
			}
			localPlayer.UpdateEquipmentStatusEffects();
		}
	}

	[HarmonyPatch(typeof(InventoryGui), "OnSelectedItem")]
	private static class InventoryGuiOnSelectedItem
	{
		[HarmonyPrepare]
		private static bool Prepare()
		{
			return !PlayerExtensions.IsDedicatedOrHeadless();
		}

		private static Exception Finalizer(Exception __exception, InventoryGrid grid, ItemDrop.ItemData item, Vector2i pos, InventoryGrid.Modifier mod, InventoryGui __instance)
		{
			if (__exception != null)
			{
				if (__exception is NullReferenceException && __instance != null && __instance.m_currentContainer == null && grid != null && grid.GetInventory() != null && Player.m_localPlayer != null && item != null && item.m_shared != null && Backpacks.BackpackTypes.Contains(item.m_shared.m_name) && mod == InventoryGrid.Modifier.Drop)
				{
					Player.m_localPlayer.DropItem(Player.m_localPlayer.GetInventory(), item, 1);
					BackpackIsOpen = false;
					__instance.Hide();
					Player.m_localPlayer.Message(MessageHud.MessageType.TopLeft, "$vapok_mod_you_droped_bag");
					return null;
				}
				AdventureBackpacks.Log.Warning("The following error was captured by Adventure Backpacks, but was caused by another mod. Advanced Backpacks is going to allow the operation to continue, but is going to replay the error below:");
				AdventureBackpacks.Log.Error("External Mod Error Message: " + __exception.Message);
				AdventureBackpacks.Log.Error("External Mod Error Source: " + __exception.Source);
				AdventureBackpacks.Log.Error("External Mod Error Stack Trace: " + __exception.StackTrace);
				AdventureBackpacks.Log.Warning("Please check with other mod authors listed above.");
			}
			return null;
		}
	}

	[HarmonyPatch(typeof(InventoryGui), "Update")]
	private static class InventoryGuiUpdateTranspiler
	{
		[HarmonyPrepare]
		private static bool Prepare()
		{
			return !PlayerExtensions.IsDedicatedOrHeadless();
		}

		public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, ILGenerator ilGenerator)
		{
			List<CodeInstruction> instrs = instructions.ToList();
			int counter = 0;
			MethodInfo resetButtonStatus = AccessTools.DeclaredMethod(typeof(ZInput), "ResetButtonStatus");
			AccessTools.DeclaredMethod(typeof(Menu), "IsVisible");
			MethodInfo hideMethod = AccessTools.DeclaredMethod(typeof(InventoryGui), "Hide");
			MethodInfo showMethod = AccessTools.DeclaredMethod(typeof(InventoryGui), "Show");
			MethodInfo tutorialMethod = AccessTools.DeclaredMethod(typeof(Player), "ShowTutorial");
			MethodInfo zInputKeyDown = AccessTools.DeclaredMethod(typeof(ZInput), "GetKeyDown", new Type[2]
			{
				typeof(KeyCode),
				typeof(bool)
			});
			MethodInfo zInputButtonDown = AccessTools.DeclaredMethod(typeof(ZInput), "GetButtonDown", new Type[1] { typeof(string) });
			FieldInfo hiddenFramesField = AccessTools.DeclaredField(typeof(InventoryGui), "m_hiddenFrames");
			bool patchedHideBackpackMethod = false;
			bool patchedShowBackpackMethod = false;
			bool patchedDetectInputHideMethod = false;
			bool patchedDetectInputShowMethod = false;
			int i = 0;
			while (i < instrs.Count)
			{
				if (i > 6 && instrs[i].opcode == OpCodes.Call && instrs[i].operand.Equals(resetButtonStatus) && instrs[i + 1].opcode == OpCodes.Ldarg_0 && instrs[i + 2].opcode == OpCodes.Call && instrs[i + 2].operand.Equals(hideMethod))
				{
					CodeInstruction ldArgInstruction = new CodeInstruction(OpCodes.Ldarg_0);
					instrs[i].MoveLabelsTo(ldArgInstruction);
					yield return LogMessage(instrs[i]);
					counter++;
					yield return LogMessage(ldArgInstruction);
					counter++;
					yield return LogMessage(new CodeInstruction(OpCodes.Call, AccessTools.DeclaredMethod(typeof(InventoryGuiPatches), "HideBackpack")));
					counter++;
					patchedHideBackpackMethod = true;
				}
				else if (i > 6 && ((instrs[i].opcode == OpCodes.Call && instrs[i].operand.Equals(showMethod) && instrs[i - 1].opcode == OpCodes.Ldc_I4_1 && instrs[i - 2].opcode == OpCodes.Ldnull && instrs[i - 3].opcode == OpCodes.Ldarg_0) || (instrs[i - 4].opcode == OpCodes.Callvirt && instrs[i - 4].operand.Equals(tutorialMethod))))
				{
					CodeInstruction ldArgInstruction = new CodeInstruction(OpCodes.Ldloc_1);
					if (instrs[i].labels.Count > 0)
					{
						instrs[i].MoveLabelsTo(ldArgInstruction);
					}
					yield return LogMessage(instrs[i]);
					counter++;
					yield return LogMessage(ldArgInstruction);
					counter++;
					yield return LogMessage(new CodeInstruction(OpCodes.Ldarg_0));
					counter++;
					yield return LogMessage(new CodeInstruction(OpCodes.Call, AccessTools.DeclaredMethod(typeof(InventoryGuiPatches), "ShowBackpack")));
					counter++;
					patchedShowBackpackMethod = true;
				}
				else if (i > 6 && i + 3 < instrs.Count && instrs[i].opcode == OpCodes.Call && instrs[i].operand.Equals(zInputKeyDown) && instrs[i - 1].opcode == OpCodes.Ldc_I4_1 && instrs[i - 2].opcode == OpCodes.Ldc_I4_S && instrs[i - 2].operand.Equals((sbyte)27) && instrs[i + 2].opcode == OpCodes.Ldstr && instrs[i + 3].opcode == OpCodes.Call && instrs[i + 3].operand.Equals(zInputButtonDown))
				{
					yield return LogMessage(instrs[i]);
					counter++;
					yield return LogMessage(instrs[i + 1]);
					counter++;
					Label label = (Label)instrs[i + 1].operand;
					CodeInstruction codeInstruction = FindInstructionWithLabel(instrs, i + 2, label);
					if (codeInstruction == null)
					{
						AdventureBackpacks.Log.Error($"Can't Find Instruction with Label {label}");
					}
					else
					{
						i++;
						Label detectHideLabel = ilGenerator.DefineLabel();
						codeInstruction.labels.Add(detectHideLabel);
						yield return LogMessage(new CodeInstruction(OpCodes.Ldloc_1));
						counter++;
						yield return LogMessage(new CodeInstruction(OpCodes.Ldarg_0));
						counter++;
						yield return LogMessage(new CodeInstruction(OpCodes.Call, AccessTools.DeclaredMethod(typeof(InventoryGuiPatches), "DetectInputToHide")));
						counter++;
						yield return LogMessage(new CodeInstruction(OpCodes.Brtrue, detectHideLabel));
						counter++;
						patchedDetectInputHideMethod = true;
					}
				}
				else if (i > 6 && (instrs[i].opcode == OpCodes.Stloc_3 || instrs[i].opcode == OpCodes.Stloc_S || instrs[i].opcode == OpCodes.Stloc || instrs[i].opcode == OpCodes.Stloc_0 || instrs[i].opcode == OpCodes.Stloc_1 || instrs[i].opcode == OpCodes.Stloc_2) && instrs[i + 1].opcode == OpCodes.Ldarg_0 && instrs[i + 2].opcode == OpCodes.Ldfld && instrs[i + 2].operand.Equals(hiddenFramesField) && instrs.GetRange(Math.Max(0, i - 10), Math.Min(10, i)).Any((CodeInstruction inst) => inst.opcode == OpCodes.Ldstr && "JoyButtonY".Equals(inst.operand)))
				{
					yield return LogMessage(instrs[i]);
					counter++;
					Label detectHideLabel = ilGenerator.DefineLabel();
					yield return LogMessage(CreateLdlocFromStloc(instrs[i]));
					counter++;
					yield return LogMessage(new CodeInstruction(OpCodes.Brtrue, detectHideLabel));
					counter++;
					yield return LogMessage(new CodeInstruction(OpCodes.Ldloc_1));
					counter++;
					yield return LogMessage(new CodeInstruction(OpCodes.Ldarg_0));
					counter++;
					yield return LogMessage(new CodeInstruction(OpCodes.Call, AccessTools.DeclaredMethod(typeof(InventoryGuiPatches), "DetectInputToShow")));
					counter++;
					yield return LogMessage(CreateStlocFromStloc(instrs[i]));
					counter++;
					instrs[i + 1].labels.Add(detectHideLabel);
					patchedDetectInputShowMethod = true;
				}
				else
				{
					yield return LogMessage(instrs[i]);
					counter++;
				}
				int num = i + 1;
				i = num;
			}
			if (!patchedHideBackpackMethod || !patchedShowBackpackMethod || !patchedDetectInputHideMethod || !patchedDetectInputShowMethod)
			{
				AdventureBackpacks.Log.Error("InventoryGui.Update Transpiler Failed To Patch");
				AdventureBackpacks.Log.Warning($" patchedHideBackpackMethod {patchedHideBackpackMethod}");
				AdventureBackpacks.Log.Warning($" patchedShowBackpackMethod {patchedShowBackpackMethod}");
				AdventureBackpacks.Log.Warning($" patchedDetectInputHideMethod {patchedDetectInputHideMethod}");
				AdventureBackpacks.Log.Warning($" patchedDetectInputShowMethod {patchedDetectInputShowMethod}");
				AdventureBackpacks.Log.Error("Please inform Mod Author.");
			}
			static CodeInstruction CreateLdlocFromStloc(CodeInstruction stloc)
			{
				if (stloc.opcode == OpCodes.Stloc_0)
				{
					return new CodeInstruction(OpCodes.Ldloc_0);
				}
				if (stloc.opcode == OpCodes.Stloc_1)
				{
					return new CodeInstruction(OpCodes.Ldloc_1);
				}
				if (stloc.opcode == OpCodes.Stloc_2)
				{
					return new CodeInstruction(OpCodes.Ldloc_2);
				}
				if (stloc.opcode == OpCodes.Stloc_3)
				{
					return new CodeInstruction(OpCodes.Ldloc_3);
				}
				if (stloc.opcode == OpCodes.Stloc_S)
				{
					return new CodeInstruction(OpCodes.Ldloc_S, stloc.operand);
				}
				return new CodeInstruction(OpCodes.Ldloc, stloc.operand);
			}
			static CodeInstruction CreateStlocFromStloc(CodeInstruction stloc)
			{
				return new CodeInstruction(stloc.opcode, stloc.operand);
			}
			static CodeInstruction FindInstructionWithLabel(List<CodeInstruction> codeInstructions, int index, Label label2)
			{
				if (index >= codeInstructions.Count)
				{
					return null;
				}
				if (codeInstructions[index].labels.Contains(label2))
				{
					return codeInstructions[index];
				}
				return FindInstructionWithLabel(codeInstructions, index + 1, label2);
			}
			CodeInstruction LogMessage(CodeInstruction instruction)
			{
				AdventureBackpacks.Log.Debug($"IL_{counter}: Opcode: {instruction.opcode} Operand: {instruction.operand}");
				return instruction;
			}
		}

		[HarmonyPostfix]
		private static void Postfix(InventoryGui __instance)
		{
			Player localPlayer = Player.m_localPlayer;
			if (localPlayer != null && ContainerTabs.HasActiveExternalContainer && ConfigRegistry.EnableContainerTabs != null && ConfigRegistry.EnableContainerTabs.Value)
			{
				ContainerTabs.Update(__instance, localPlayer);
			}
		}
	}

	[HarmonyPatch(typeof(InventoryGui), "SetupRequirement")]
	private static class InventoryGuiSetupRequirementPatch
	{
		[HarmonyPrepare]
		private static bool Prepare()
		{
			return !PlayerExtensions.IsDedicatedOrHeadless();
		}

		[HarmonyPrefix]
		[HarmonyPriority(900)]
		private static void Prefix(Player player)
		{
			if (player != null && player == Player.m_localPlayer)
			{
				CraftingContext.Enter();
			}
		}

		[HarmonyPostfix]
		[HarmonyPriority(0)]
		private static void Postfix(Transform elementRoot, Piece.Requirement req, Player player, bool craft, int quality, int craftMultiplier, ref bool __result)
		{
			if (!__result || elementRoot == null || req == null || req.m_resItem == null || req.m_resItem.m_itemData == null || player == null || player != Player.m_localPlayer || (CraftFromBackpack.DisplayTotalIngredientCount != null && !CraftFromBackpack.DisplayTotalIngredientCount.Value) || !CraftingContext.CanCraftFromBackpack)
			{
				return;
			}
			Transform transform = elementRoot.Find("res_amount");
			if (transform == null)
			{
				return;
			}
			TMP_Text component = transform.GetComponent<TMP_Text>();
			if (component == null || string.IsNullOrEmpty(component.text))
			{
				return;
			}
			string text = component.text.Trim();
			Regex ingredientRegex = CraftFromBackpack.IngredientRegex;
			if ((ingredientRegex != null && ingredientRegex.IsMatch(text)) || !int.TryParse(text, out var result))
			{
				return;
			}
			string name = req.m_resItem.m_itemData.m_shared.m_name;
			int num = player.GetInventory().CountItems(name);
			component.text = $"{num}/{result}";
			if (!(component.color == Color.white))
			{
				if (num >= result)
				{
					component.color = Color.white;
				}
				else
				{
					component.color = ((Mathf.Sin(Time.time * 10f) > 0f) ? Color.red : Color.white);
				}
			}
		}

		[HarmonyFinalizer]
		[HarmonyPriority(100)]
		private static void Finalizer(Player player)
		{
			if (player != null && player == Player.m_localPlayer)
			{
				CraftingContext.Exit();
			}
		}
	}

	[HarmonyPatch(typeof(InventoryGui), "UpdateRecipeList")]
	private static class InventoryGuiUpdateRecipeListPatch
	{
		[HarmonyPrepare]
		private static bool Prepare()
		{
			return !PlayerExtensions.IsDedicatedOrHeadless();
		}

		[HarmonyPrefix]
		[HarmonyPriority(900)]
		private static void Prefix()
		{
			CraftingContext.Enter();
		}

		[HarmonyFinalizer]
		[HarmonyPriority(100)]
		private static void Finalizer()
		{
			CraftingContext.Exit();
		}
	}

	[HarmonyPatch(typeof(InventoryGui), "UpdateRecipe")]
	private static class InventoryGuiUpdateRecipePatch
	{
		[HarmonyPrepare]
		private static bool Prepare()
		{
			return !PlayerExtensions.IsDedicatedOrHeadless();
		}

		[HarmonyPrefix]
		[HarmonyPriority(900)]
		private static void Prefix(Player player)
		{
			if (player != null && player == Player.m_localPlayer)
			{
				CraftingContext.Enter();
			}
		}

		[HarmonyFinalizer]
		[HarmonyPriority(100)]
		private static void Finalizer(Player player)
		{
			if (player != null && player == Player.m_localPlayer)
			{
				CraftingContext.Exit();
			}
		}
	}

	[HarmonyPatch(typeof(InventoryGui), "OnCraftPressed")]
	private static class InventoryGuiOnCraftPressedPatch
	{
		[HarmonyPrepare]
		private static bool Prepare()
		{
			return !PlayerExtensions.IsDedicatedOrHeadless();
		}

		[HarmonyPrefix]
		[HarmonyPriority(900)]
		private static void Prefix()
		{
			CraftingContext.Enter();
		}

		[HarmonyFinalizer]
		[HarmonyPriority(100)]
		private static void Finalizer()
		{
			CraftingContext.Exit();
		}
	}

	[HarmonyPatch(typeof(InventoryGui), "Hide")]
	private static class InventoryGuiHidePatch
	{
		[HarmonyPrepare]
		private static bool Prepare()
		{
			return !PlayerExtensions.IsDedicatedOrHeadless();
		}

		[HarmonyPostfix]
		private static void Postfix(InventoryGui __instance)
		{
			BackpackIsOpen = false;
			CraftingContext.Reset();
			ContainerTabs.Reset(__instance);
		}
	}

	[HarmonyPatch(typeof(InventoryGui), "CloseContainer")]
	private static class InventoryGuiCloseContainerPatch
	{
		[HarmonyPrepare]
		private static bool Prepare()
		{
			return !PlayerExtensions.IsDedicatedOrHeadless();
		}

		[HarmonyPostfix]
		private static void Postfix(InventoryGui __instance)
		{
			ContainerTabs.Reset(__instance);
		}
	}

	[HarmonyPatch(typeof(InventoryGui), "Show", new Type[]
	{
		typeof(Container),
		typeof(int)
	})]
	private static class InventoryGuiShowPatch
	{
		private static bool _isOpening;

		[HarmonyPrepare]
		private static bool Prepare()
		{
			return !PlayerExtensions.IsDedicatedOrHeadless();
		}

		[HarmonyPrefix]
		private static void Prefix(InventoryGui __instance, ref Container container, ref int activeGroup)
		{
			if (!(container == null) || activeGroup != 3 || ConfigRegistry.OpenWithCraftingStation == null || !ConfigRegistry.OpenWithCraftingStation.Value || (ConfigRegistry.OpenWithHoverInteract != null && ConfigRegistry.OpenWithHoverInteract.Value))
			{
				return;
			}
			Player localPlayer = Player.m_localPlayer;
			if (localPlayer == null || localPlayer.GetCurrentCraftingStation() == null || BackpackIsOpen || !localPlayer.CanOpenBackpack())
			{
				return;
			}
			BackpackComponent equippedBackpack = localPlayer.GetEquippedBackpack();
			if (equippedBackpack != null)
			{
				Container backpackContainer = localPlayer.GetBackpackContainerProxy();
				if (!(backpackContainer == null))
				{
					equippedBackpack.UpdateContainerSizing(ref backpackContainer);
					BackpackIsOpen = true;
					container = backpackContainer;
				}
			}
		}

		[HarmonyPostfix]
		private static void Postfix(InventoryGui __instance, Container container, int activeGroup)
		{
			if (_isOpening)
			{
				return;
			}
			Player localPlayer = Player.m_localPlayer;
			if (localPlayer == null)
			{
				return;
			}
			if (container != null && !container.IsBackpackProxy())
			{
				if (ConfigRegistry.EnableContainerTabs != null && ConfigRegistry.EnableContainerTabs.Value && localPlayer.CanOpenBackpack())
				{
					ContainerTabs.InitializeWithContainer(container, __instance, localPlayer);
				}
				else
				{
					ContainerTabs.Reset(__instance);
				}
			}
			else if (container != null && container.IsBackpackProxy())
			{
				if (!ContainerTabs.IsViewingBackpack)
				{
					ContainerTabs.ClearExternalContainer(__instance);
				}
			}
			else if (container == null && activeGroup == 3)
			{
				if (ConfigRegistry.OpenWithCraftingStation != null && ConfigRegistry.OpenWithCraftingStation.Value && (ConfigRegistry.OpenWithHoverInteract == null || !ConfigRegistry.OpenWithHoverInteract.Value) && !(localPlayer.GetCurrentCraftingStation() == null) && !BackpackIsOpen && localPlayer.CanOpenBackpack())
				{
					_isOpening = true;
					try
					{
						localPlayer.OpenBackpack(__instance, activeGroup);
					}
					finally
					{
						_isOpening = false;
					}
				}
			}
			else if (container == null)
			{
				ContainerTabs.Reset(__instance);
			}
		}
	}

	[HarmonyPatch(typeof(InventoryGui), "OnTakeAll")]
	private static class InventoryGuiOnTakeAllPatch
	{
		[HarmonyPrepare]
		private static bool Prepare()
		{
			return !PlayerExtensions.IsDedicatedOrHeadless();
		}

		[HarmonyPrefix]
		private static void Prefix()
		{
			AdventureBackpacks.PushBypassMoveProtection();
		}

		[HarmonyFinalizer]
		private static void Finalizer()
		{
			AdventureBackpacks.PopBypassMoveProtection();
		}
	}

	public static bool BackpackIsOpen;

	public static bool BackpackEquipped;

	private static bool _showBackpack;

	private static bool _hasLoggedTextInputError;

	public static bool CheckForTextInput()
	{
		try
		{
			return TextInput.IsVisible();
		}
		catch (Exception arg)
		{
			if (!_hasLoggedTextInputError)
			{
				_hasLoggedTextInputError = true;
				AdventureBackpacks.Log.Error($"Exception in CheckForTextInput: {arg}");
			}
			return false;
		}
	}

	public static void ShowBackpack(Player player, InventoryGui instance)
	{
		if (player == null || instance == null || PlayerExtensions.IsDedicatedOrHeadless())
		{
			return;
		}
		if (ConfigRegistry.OpenWithInventory != null && ConfigRegistry.OpenWithInventory.Value && !BackpackIsOpen && player.CanOpenBackpack())
		{
			_showBackpack = true;
		}
		if (_showBackpack)
		{
			if (!BackpackIsOpen && instance.m_currentContainer != null)
			{
				instance.m_currentContainer.SetInUse(inUse: false);
				instance.m_currentContainer = null;
			}
			_showBackpack = false;
			player.OpenBackpack(instance);
		}
	}

	public static void HideBackpack(InventoryGui instance)
	{
		if (PlayerExtensions.IsDedicatedOrHeadless())
		{
			return;
		}
		try
		{
			if (!BackpackIsOpen)
			{
				return;
			}
			if (instance != null)
			{
				instance.CloseContainer();
				BackpackIsOpen = false;
				if (ConfigRegistry.CloseInventory != null && ConfigRegistry.CloseInventory.Value && (ConfigRegistry.OpenWithHoverInteract == null || !ConfigRegistry.OpenWithHoverInteract.Value))
				{
					instance.Hide();
				}
			}
			else
			{
				BackpackIsOpen = false;
			}
		}
		catch (Exception ex)
		{
			BackpackIsOpen = false;
			AdventureBackpacks.Log?.Warning("Error hiding backpack: " + ex.Message);
		}
	}

	public static bool DetectInputToHide(Player player, InventoryGui instance)
	{
		if (player == null || instance == null || PlayerExtensions.IsDedicatedOrHeadless() || ZInput.instance == null)
		{
			return false;
		}
		KeyCode mainKey = ConfigRegistry.HotKeyOpen.Value.MainKey;
		KeyCode mainKey2 = ConfigRegistry.HotKeyDrop.Value.MainKey;
		bool num = (ZInput.instance != null && ZInput.GetKeyDown(mainKey)) || ConfigRegistry.HotKeyOpen.Value.IsDown() || Input.GetKeyDown(mainKey);
		if (ConfigRegistry.OutwardMode.Value && ((ZInput.instance != null && ZInput.GetKeyDown(mainKey2)) || ConfigRegistry.HotKeyDrop.Value.IsDown() || Input.GetKeyDown(mainKey2)) && !CheckForTextInput())
		{
			player.QuickDropBackpack();
		}
		bool flag = (BackpackIsOpen = BackpackIsOpen || (instance.m_currentContainer != null && instance.m_currentContainer.IsBackpackProxy()));
		if (num && !CheckForTextInput())
		{
			if (ContainerTabs.HasActiveExternalContainer && ConfigRegistry.EnableContainerTabs.Value)
			{
				ContainerTabs.ToggleTab(instance, player);
				return false;
			}
			if (flag)
			{
				instance.CloseContainer();
				BackpackIsOpen = false;
				if (ConfigRegistry.CloseInventory.Value && !ConfigRegistry.OpenWithHoverInteract.Value)
				{
					instance.Hide();
					return true;
				}
				return false;
			}
			if (player.CanOpenBackpack())
			{
				if (ConfigRegistry.OpenWithHoverInteract.Value)
				{
					List<InventoryGrid> list = new List<InventoryGrid>();
					if (instance.m_player != null)
					{
						list.AddRange(instance.m_player.GetComponentsInChildren<InventoryGrid>());
					}
					ItemDrop.ItemData itemData = null;
					foreach (InventoryGrid item in list)
					{
						if (!(item == null) && !(item.GetHoveredElement() == null))
						{
							InventoryElement hoveredElement = item.GetHoveredElement();
							Inventory inventory = item.GetInventory();
							if (inventory != null)
							{
								itemData = inventory.GetItemAt(hoveredElement.Position.x, hoveredElement.Position.y);
							}
						}
					}
					if (ZInput.IsGamepadActive() && itemData == null)
					{
						foreach (InventoryGrid item2 in list)
						{
							if (!(item2 == null) && item2.GetGamepadSelectedItem() != null)
							{
								itemData = item2.GetGamepadSelectedItem();
							}
						}
					}
					if (itemData != null && itemData.IsBackpack() && itemData.m_equipped)
					{
						player.OpenBackpack(instance);
					}
				}
				else
				{
					player.OpenBackpack(instance);
				}
				return false;
			}
		}
		return false;
	}

	public static bool DetectInputToShow(Player player, InventoryGui instance)
	{
		if (player == null || instance == null || PlayerExtensions.IsDedicatedOrHeadless() || ZInput.instance == null)
		{
			return false;
		}
		KeyCode mainKey = ConfigRegistry.HotKeyOpen.Value.MainKey;
		KeyCode mainKey2 = ConfigRegistry.HotKeyDrop.Value.MainKey;
		bool num = (ZInput.instance != null && ZInput.GetKeyDown(mainKey)) || ConfigRegistry.HotKeyOpen.Value.IsDown() || Input.GetKeyDown(mainKey);
		if (ConfigRegistry.OutwardMode.Value && ((ZInput.instance != null && ZInput.GetKeyDown(mainKey2)) || ConfigRegistry.HotKeyDrop.Value.IsDown() || Input.GetKeyDown(mainKey2)) && !CheckForTextInput())
		{
			player.QuickDropBackpack();
		}
		if (num && !ConfigRegistry.OpenWithHoverInteract.Value && !BackpackIsOpen && player.CanOpenBackpack() && !CheckForTextInput())
		{
			_showBackpack = true;
		}
		if (_showBackpack)
		{
			return !CheckForTextInput();
		}
		return false;
	}
}
