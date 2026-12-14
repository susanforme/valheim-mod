// Adapted from shudnal My Little UI 1.2.35. See Modules.md.
using System;
using System.Collections.Generic;
using BepInEx;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MyLittleUI;

public static class MultiCraft
{
	[HarmonyPatch(typeof(InventoryGui), "OnCraftPressed")]
	private static class InventoryGui_OnCraftPressed_StartQueue
	{
		private static void Prefix(InventoryGui __instance, out bool __state)
		{
			__state = IsCrafting(__instance);
		}

		private static void Postfix(InventoryGui __instance, bool __state)
		{
			if (__state || !IsCrafting(__instance) || __instance.m_multiCrafting || !CanQueue(__instance) || __instance.m_craftUpgradeItem != null || __instance.m_craftRecipe != __instance.m_selectedRecipe.Recipe)
			{
				StopQueue();
				return;
			}
			queueGui = __instance;
			queuePlayer = Player.m_localPlayer;
			queueRecipe = __instance.m_craftRecipe;
			queueStation = queuePlayer.GetCurrentCraftingStation();
			queueVariant = __instance.m_craftVariant;
			queueNextCraft = false;
			lastQueueCraftTimer = __instance.m_craftTimer;
			lastQueueCraftDuration = 0f;
		}

		private static void Finalizer(Exception __exception)
		{
			if (__exception != null)
			{
				StopQueue();
			}
		}
	}

	[HarmonyPatch(typeof(InventoryGui), "UpdateRecipe")]
	public static class InventoryGui_UpdateRecipe_MulticraftShowButtons
	{
		internal static bool isCrafting;

		private static void Prefix(InventoryGui __instance, out float __state)
		{
			__state = __instance.m_craftTimer;
		}

		[HarmonyPriority(0)]
		[HarmonyAfter(new string[] { "Azumatt.AzuCraftyBoxes", "aedenthorn.CraftFromContainers", "org.bepinex.plugins.valheim_plus" })]
		public static void Postfix(InventoryGui __instance, float dt, float __state)
		{
			isCrafting = IsCrafting(__instance);
			if ((bool)queueGui && !QueueContextMatches())
			{
				StopQueue();
			}
			if (queueGui == __instance)
			{
				float num = (__instance.m_craftProgressBar ? __instance.m_craftProgressBar.m_maxValue : 0f);
				if (num <= 0f || float.IsNaN(num) || float.IsInfinity(num))
				{
					num = lastQueueCraftDuration;
				}
				if (isCrafting)
				{
					lastQueueCraftTimer = __instance.m_craftTimer;
					if (num > 0f)
					{
						lastQueueCraftDuration = num;
					}
				}
				else if (__state >= 0f || lastQueueCraftTimer >= 0f)
				{
					bool flag = __state >= 0f && num > 0f && __state + dt >= num;
					if (MyLittleUI.stopMulticraftOnCancellation.Value && num > 0f && !flag)
					{
						StopQueue();
					}
					else
					{
						lastQueueCraftTimer = -1f;
						lastQueueCraftDuration = 0f;
						amount = Math.Max(0, amount - 1);
						queueNextCraft = amount > 0;
						cacheUntil = 0f;
						if (!queueNextCraft)
						{
							StopQueue(resetAmount: false);
						}
					}
				}
			}
			UpdateMulticraftPanel();
			if ((bool)textCrafting)
			{
				if (IsMulticraftEnabled && queueGui == __instance && amount > 1)
				{
					textCrafting.SetText(Localization.instance.Localize($"$inventory_craftingprog ({amount})"));
					progressTextChanged = true;
				}
				else if (progressTextChanged)
				{
					textCrafting.SetText(Localization.instance.Localize("$inventory_craftingprog"));
					progressTextChanged = false;
				}
			}
			if (!IsMulticraftEnabled)
			{
				if ((bool)queueGui)
				{
					StopQueue();
				}
				return;
			}
			if (showPanel)
			{
				int maximumCached = GetMaximumCached(__instance.m_selectedRecipe.Recipe, Player.m_localPlayer);
				amount = Mathf.Clamp(amount, 1, Math.Max(1, maximumCached));
				if (AmountScrollHandler.hovered && panel.gameObject.activeInHierarchy && Time.frameCount - lastScrollTriggerFrame > 2)
				{
					float mouseScrollWheel = ZInput.GetMouseScrollWheel();
					if (mouseScrollWheel != 0f)
					{
						Button button = ((mouseScrollWheel > 0f) ? buttonIncrease : buttonDecrease);
						if (((mouseScrollWheel > 0f) ? (amount < maximumCached) : (amount > 1)) && __instance.m_craftButton.interactable && (bool)button && button.isActiveAndEnabled)
						{
							button.onClick.Invoke();
						}
						lastScrollTriggerFrame = Time.frameCount;
					}
				}
				if ((bool)textAmount)
				{
					textAmount.SetText((maximumCached > 0) ? amount.ToString() : "0");
				}
				if ((bool)buttonIncrease)
				{
					buttonIncrease.interactable = __instance.m_craftButton.interactable && amount < maximumCached;
				}
				if ((bool)buttonDecrease)
				{
					buttonDecrease.interactable = __instance.m_craftButton.interactable && amount > 1;
				}
			}
			if (queueNextCraft && !isCrafting)
			{
				if (!QueueContextMatches() || GetMaximumAmount(queueRecipe, queuePlayer) < 1)
				{
					StopQueue();
				}
				else if ((bool)__instance.m_craftButton && __instance.m_craftButton.isActiveAndEnabled && __instance.m_craftButton.interactable)
				{
					queueNextCraft = false;
					__instance.m_craftButton.onClick.Invoke();
				}
			}
		}
	}

	[HarmonyPatch(typeof(InventoryGui), "OnCraftCancelPressed")]
	private static class InventoryGui_Cancel_StopQueue
	{
		private static void Prefix()
		{
			StopQueue();
		}
	}

	[HarmonyPatch(typeof(InventoryGui), "Hide")]
	private static class InventoryGui_Hide_StopQueue
	{
		private static void Prefix()
		{
			StopQueue();
		}
	}

	[HarmonyPatch(typeof(InventoryGui), "SetRecipe")]
	private static class InventoryGui_SetRecipe_ValidateQueue
	{
		private static void Postfix()
		{
			cacheUntil = 0f;
			if ((bool)queueGui && !IsCrafting(queueGui) && !QueueContextMatches())
			{
				StopQueue();
			}
		}
	}

	[HarmonyPatch(typeof(Inventory), "Changed")]
	private static class Inventory_Changed_InvalidateAmount
	{
		private static void Postfix(Inventory __instance)
		{
			if (!__instance.m_temoraryInventory && (bool)Player.m_localPlayer && __instance == Player.m_localPlayer.GetInventory())
			{
				cacheUntil = 0f;
			}
		}
	}

	[HarmonyPatch(typeof(Player), "ToggleNoPlacementCost")]
	private static class Player_ToggleNoPlacementCost_InvalidateAmount
	{
		private static void Postfix()
		{
			cacheUntil = 0f;
		}
	}

	[HarmonyPatch(typeof(InventoryGui), "Awake")]
	private static class InventoryGui_Awake_CreateButtons
	{
		private static void Postfix(InventoryGui __instance)
		{
			if (!MyLittleUI.AAA_Crafting)
			{
				craftButton = (__instance.m_craftButton ? __instance.m_craftButton.GetComponent<RectTransform>() : null);
				if ((bool)craftButton)
				{
					craftButtonAnchorMax = craftButton.anchorMax;
				}
				CreateMulticraftPanel();
				UpdateMulticraftPanel();
			}
		}
	}

	[HarmonyPatch(typeof(InventoryGui), "OnDestroy")]
	private static class InventoryGui_OnDestroy_ClearState
	{
		private static void Postfix()
		{
			StopQueue();
			panel = (craftButton = null);
			buttonIncrease = (buttonDecrease = null);
			textAmount = (textCrafting = null);
			cachedRecipe = (tempRecipeSource = null);
			cachedPlayer = null;
			cachedStation = null;
			cacheUntil = 0f;
			showPanel = false;
			progressTextChanged = false;
			AmountScrollHandler.hovered = false;
			InventoryGui_UpdateRecipe_MulticraftShowButtons.isCrafting = false;
			if ((bool)tempRecipe)
			{
				UnityEngine.Object.Destroy(tempRecipe);
			}
			tempRecipe = null;
		}
	}

	public const string panelName = "MLUI_Multicraft";

	public const string buttonIncreaseName = "Increase";

	public const string buttonDecreaseName = "Decrease";

	public const string textAmountName = "Amount";

	private const int maximumAmount = 99;

	private static Recipe tempRecipe;

	private static Recipe tempRecipeSource;

	private static Recipe cachedRecipe;

	private static Player cachedPlayer;

	private static CraftingStation cachedStation;

	private static bool cachedNoCost;

	private static int cachedMaximum;

	private static float cacheUntil;

	private static RectTransform panel;

	private static RectTransform craftButton;

	private static Vector2 craftButtonAnchorMax;

	private static Button buttonIncrease;

	private static Button buttonDecrease;

	private static TMP_Text textAmount;

	private static TMP_Text textCrafting;

	private static int amount = 1;
	internal static int SelectedAmount => showPanel ? Math.Max(1, amount) : 1;

	private static bool showPanel;

	private static bool progressTextChanged;

	private static InventoryGui queueGui;

	private static Player queuePlayer;

	private static Recipe queueRecipe;

	private static CraftingStation queueStation;

	private static int queueVariant;

	private static bool queueNextCraft;

	private static float lastQueueCraftTimer = -1f;

	private static float lastQueueCraftDuration;

	public static int lastScrollTriggerFrame;

	public const int minScrollDeltaFrames = 2;

	public static bool IsMulticraftEnabled => MyLittleUI.Enabled && MyLittleUI.showMulticraftButtons.Value && !MyLittleUI.AAA_Crafting;

	private static bool IsCrafting(InventoryGui gui)
	{
		return (bool)gui && gui.m_craftTimer >= 0f;
	}

	private static bool NativeBatchRequested(InventoryGui gui)
	{
		return (bool)gui && (ZInput.GetButton("AltPlace") || ZInput.GetButton("JoyLStick") || gui.m_touchMultiCrafting);
	}

	private static bool CanQueue(InventoryGui gui)
	{
		return IsMulticraftEnabled && (bool)gui && gui == InventoryGui.instance && (bool)Player.m_localPlayer && !Player.m_localPlayer.IsDead() && InventoryGui.IsVisible() && gui.InCraftTab() && (bool)gui.m_selectedRecipe.Recipe && gui.m_selectedRecipe.ItemData == null && !NativeBatchRequested(gui) && (!IsCrafting(gui) || !gui.m_multiCrafting);
	}

	private static bool QueueContextMatches()
	{
		return (bool)queueGui && (bool)queuePlayer && queuePlayer == Player.m_localPlayer && CanQueue(queueGui) && queueGui.m_selectedRecipe.Recipe == queueRecipe && queuePlayer.GetCurrentCraftingStation() == queueStation && queueGui.m_selectedVariant == queueVariant && (!IsCrafting(queueGui) || (queueGui.m_craftRecipe == queueRecipe && queueGui.m_craftUpgradeItem == null && queueGui.m_craftVariant == queueVariant));
	}

	private static void StopQueue(bool resetAmount = true)
	{
		queueGui = null;
		queuePlayer = null;
		queueRecipe = null;
		queueStation = null;
		queueNextCraft = false;
		lastQueueCraftTimer = -1f;
		lastQueueCraftDuration = 0f;
		amount = (resetAmount ? 1 : Mathf.Clamp(amount, 1, 99));
	}

	private static int GetMaximumAmount(Recipe recipe, Player player)
	{
		if (!recipe || !recipe.m_item || !player)
		{
			return 0;
		}
		if (player.NoCostCheat())
		{
			return 99;
		}
		CraftingStation currentCraftingStation = player.GetCurrentCraftingStation();
		if ((bool)recipe.GetRequiredStation(1) && (!currentCraftingStation || !currentCraftingStation.CheckUsable(player, showMessage: false)))
		{
			return 0;
		}
		if ((bool)ZoneSystem.instance && ZoneSystem.instance.GetGlobalKey(GlobalKeys.NoCraftCost))
		{
			return 99;
		}
		if (!recipe.m_requireOnlyOneIngredient)
		{
			return GetMaxCraftAmount(player, recipe);
		}
		if (!tempRecipe || tempRecipeSource != recipe)
		{
			if ((bool)tempRecipe)
			{
				UnityEngine.Object.Destroy(tempRecipe);
			}
			tempRecipe = UnityEngine.Object.Instantiate(recipe);
			tempRecipeSource = recipe;
			tempRecipe.m_requireOnlyOneIngredient = false;
			tempRecipe.m_resources = new Piece.Requirement[1];
		}
		int num = 0;
		Piece.Requirement[] resources = recipe.m_resources;
		foreach (Piece.Requirement requirement in resources)
		{
			if (!(requirement?.m_resItem == null) && requirement.GetAmount(1) >= 1 && player.IsKnownMaterial(requirement.m_resItem.m_itemData.m_shared.m_name))
			{
				tempRecipe.m_resources[0] = requirement;
				num = Math.Min(99, num + GetMaxCraftAmount(player, tempRecipe));
				if (num == 99)
				{
					break;
				}
			}
		}
		return num;
	}

	private static int GetMaxCraftAmount(Player player, Recipe recipe)
	{
		if (!HaveRequirements(1))
		{
			return 0;
		}
		int num = 1;
		int num2 = 99;
		while (num < num2)
		{
			int num3 = (num + num2 + 1) / 2;
			if (HaveRequirements(num3))
			{
				num = num3;
			}
			else
			{
				num2 = num3 - 1;
			}
		}
		return num;
		bool HaveRequirements(int count)
		{
			return player.HaveRequirements(recipe, discover: false, 1, count);
		}
	}

	private static int GetMaximumCached(Recipe recipe, Player player)
	{
		if (!recipe || !player)
		{
			return 0;
		}
		CraftingStation currentCraftingStation = player.GetCurrentCraftingStation();
		bool flag = player.NoCostCheat() || ((bool)ZoneSystem.instance && ZoneSystem.instance.GetGlobalKey(GlobalKeys.NoCraftCost));
		if (cachedRecipe != recipe || cachedPlayer != player || cachedStation != currentCraftingStation || cachedNoCost != flag || Time.unscaledTime >= cacheUntil)
		{
			cachedRecipe = recipe;
			cachedPlayer = player;
			cachedStation = currentCraftingStation;
			cachedNoCost = flag;
			cachedMaximum = GetMaximumAmount(recipe, player);
			cacheUntil = Time.unscaledTime + 0.2f;
		}
		return cachedMaximum;
	}

	private static Button CreateAmountButton(string name, string label, bool increase)
	{
		GameObject gameObject = UnityEngine.Object.Instantiate(craftButton.gameObject, panel);
		gameObject.name = name;
		Button component = gameObject.GetComponent<Button>();
		ButtonSfx buttonSfx = gameObject.GetComponent<ButtonSfx>();
		if ((bool)buttonSfx)
		{
			buttonSfx.enabled = false;
		}
		component.onClick = new Button.ButtonClickedEvent();
		component.onClick.AddListener(delegate
		{
			ChangeAmount(increase ? 1 : (-1));
		});
		if (!buttonSfx)
		{
			buttonSfx = gameObject.AddComponent<ButtonSfx>();
		}
		ButtonSfx buttonSfx2 = (InventoryGui.instance.m_tabCraft ? InventoryGui.instance.m_tabCraft.GetComponent<ButtonSfx>() : null);
		if ((bool)buttonSfx2 && (bool)buttonSfx2.m_sfxPrefab)
		{
			buttonSfx.m_sfxPrefab = buttonSfx2.m_sfxPrefab;
		}
		buttonSfx.enabled = MyLittleUI.multicraftButtonSounds.Value;
		EventTrigger[] componentsInChildren = gameObject.GetComponentsInChildren<EventTrigger>(includeInactive: true);
		foreach (EventTrigger eventTrigger in componentsInChildren)
		{
			eventTrigger.triggers = new List<EventTrigger.Entry>();
		}
		UIGamePad component2 = gameObject.GetComponent<UIGamePad>();
		if ((bool)component2)
		{
			component2.m_zinputKey = (increase ? "JoyRStickUp" : "JoyRStickDown");
			component2.m_keyCode = (increase ? KeyCode.UpArrow : KeyCode.DownArrow);
			if ((bool)component2.m_hint && component2.m_hint.transform.IsChildOf(gameObject.transform))
			{
				UnityEngine.Object.Destroy(component2.m_hint);
			}
			component2.m_hint = null;
		}
		RectTransform component3 = gameObject.GetComponent<RectTransform>();
		component3.anchorMin = new Vector2(0.5f, increase ? 0.5f : 0f);
		component3.anchorMax = new Vector2(1f, increase ? 1f : 0.5f);
		Vector2 offsetMin = (component3.offsetMax = Vector2.zero);
		component3.offsetMin = offsetMin;
		TMP_Text componentInChildren = gameObject.GetComponentInChildren<TMP_Text>(includeInactive: true);
		if ((bool)componentInChildren)
		{
			componentInChildren.SetText(label);
			componentInChildren.rectTransform.offsetMin = new Vector2(0f, 2f);
			componentInChildren.rectTransform.offsetMax = Vector2.zero;
		}
		return component;
	}

	private static void CreateMulticraftPanel()
	{
		if ((bool)craftButton && !panel && (bool)InventoryGui.instance.m_craftButton)
		{
			TMP_Text componentInChildren = craftButton.GetComponentInChildren<TMP_Text>(includeInactive: true);
			if ((bool)componentInChildren)
			{
				textCrafting = InventoryGui.instance.m_craftProgressPanel?.Find("Text")?.GetComponent<TMP_Text>();
				panel = new GameObject("MLUI_Multicraft", typeof(RectTransform)).GetComponent<RectTransform>();
				panel.SetParent(craftButton.parent, worldPositionStays: false);
				panel.anchorMin = new Vector2(0.75f, 0f);
				panel.anchorMax = Vector2.one;
				panel.offsetMin = Vector2.zero;
				panel.offsetMax = new Vector2(0f, -5f);
				panel.gameObject.AddComponent<AmountScrollHandler>();
				buttonIncrease = CreateAmountButton("Increase", "+", increase: true);
				buttonDecrease = CreateAmountButton("Decrease", "-", increase: false);
				textAmount = UnityEngine.Object.Instantiate(componentInChildren, panel);
				textAmount.name = "Amount";
				RectTransform rectTransform = textAmount.rectTransform;
				rectTransform.anchorMin = Vector2.zero;
				rectTransform.anchorMax = new Vector2(0.5f, 1f);
				Vector2 offsetMin = (rectTransform.offsetMax = Vector2.zero);
				rectTransform.offsetMin = offsetMin;
				rectTransform.sizeDelta = new Vector2(-4f, 0f);
				textAmount.fontSizeMax = 32f;
				textAmount.SetText("1");
			}
		}
	}

	internal static void UpdateMulticraftButtonSounds()
	{
		bool enabled = MyLittleUI.multicraftButtonSounds?.Value ?? true;
		if ((bool)buttonIncrease)
		{
			ButtonSfx component = buttonIncrease.GetComponent<ButtonSfx>();
			if ((bool)component)
			{
				component.enabled = enabled;
			}
		}
		if ((bool)buttonDecrease)
		{
			ButtonSfx component2 = buttonDecrease.GetComponent<ButtonSfx>();
			if ((bool)component2)
			{
				component2.enabled = enabled;
			}
		}
	}

	internal static void UpdateMulticraftPanel()
	{
		InventoryGui instance = InventoryGui.instance;
		showPanel = (bool)panel && CanQueue(instance) && (instance.m_selectedRecipe.CanCraft || Player.m_localPlayer.NoCostCheat());
		if ((bool)panel)
		{
			panel.gameObject.SetActive(showPanel && (bool)instance.m_craftButton && instance.m_craftButton.isActiveAndEnabled);
		}
		if ((bool)craftButton)
		{
			craftButton.anchorMax = (showPanel ? new Vector2(0.75f, craftButtonAnchorMax.y) : craftButtonAnchorMax);
		}
	}

	private static void ChangeAmount(int direction)
	{
		InventoryGui instance = InventoryGui.instance;
		if (showPanel && CanQueue(instance))
		{
			int num = ((!UnityInput.Current.GetKey(KeyCode.LeftControl) && !UnityInput.Current.GetKey(KeyCode.RightControl)) ? 1 : Mathf.Max(1, instance.m_multiCraftAmount));
			int maximumCached = GetMaximumCached(instance.m_selectedRecipe.Recipe, Player.m_localPlayer);
			amount = Mathf.Clamp(amount + direction * num, 1, Math.Max(1, maximumCached));
		}
	}
}
