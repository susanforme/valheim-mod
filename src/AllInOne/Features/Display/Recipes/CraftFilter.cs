// Adapted from shudnal My Little UI 1.2.35. See Modules.md.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using GUIFramework;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AllInOne.Display;

public static class CraftFilter
{
	[HarmonyPatch(typeof(InventoryGui), "Awake")]
	public static class StoreGui_Awake_InitializePanel
	{
		[HarmonyPriority(800)]
		private static void Postfix()
		{
			InitFilterField();
			UpdateVisibility();
		}
	}

	[HarmonyPatch(typeof(InventoryGui), "Show")]
	public static class InventoryGui_Show_ClearCache
	{
		public static void Postfix()
		{
			ClearText();
		}
	}

	[HarmonyPatch(typeof(InventoryGui), "OnDestroy")]
	public static class InventoryGui_OnDestroy_ClearCache
	{
		public static void Postfix()
		{
			DisplayModule.instance.CancelInvoke("UpdateCraftingPanel");
			recipeCache.Clear();
			playerFilter = null;
			applyFilter = false;
			filterString = Array.Empty<string>();
			listAnchorMin = new Vector2(-1f, -1f);
		}
	}

	[HarmonyPatch(typeof(Chat), "HasFocus")]
	public static class Chat_HasFocus_FocusOverride
	{
		public static void Postfix(ref bool __result)
		{
			__result = __result || (IsCraftingFilterEnabled && (bool)playerFilter && playerFilter.isFocused);
		}
	}

	[HarmonyPatch(typeof(Player), "GetAvailableRecipes")]
	public static class Player_GetAvailableRecipes_FilterRecipeList
	{
		[HarmonyPriority(0)]
		public static void Postfix(ref List<Recipe> available)
		{
			if (IsCraftingFilterEnabled && applyFilter)
			{
				Stopwatch stopwatch = Stopwatch.StartNew();
				available.Do(CacheRecipe);
				DisplayModule.LogInfo($"Recipe cache: verified {recipeCache.Count} in {(double)stopwatch.ElapsedTicks / (double)Stopwatch.Frequency * 1000.0:F2} ms");
				stopwatch.Restart();
				int num = available.RemoveAll((Recipe recipe) => !FitsFilterString(recipe));
				DisplayModule.LogInfo($"Recipe filter: removed {num} in {(double)stopwatch.ElapsedTicks / (double)Stopwatch.Frequency * 1000.0:F2} ms");
				stopwatch.Stop();
			}
		}
	}

	[HarmonyPatch(typeof(InventoryGui), "UpdateRecipe")]
	public static class InventoryGui_UpdateRecipe_HandleFieldFocus
	{
		public static void Postfix()
		{
			if (!IsCraftingFilterEnabled || !playerFilter || !playerFilter.isActiveAndEnabled)
			{
				return;
			}
			bool flag = ZInput.InputLayout == InputLayout.Alternative1;
			bool button = ZInput.GetButton("JoyLBumper");
			bool button2 = ZInput.GetButton("JoyLTrigger");
			if (playerFilter.isFocused)
			{
				if (ZInput.GetButtonDown("Chat") || ZInput.GetButtonDown("Block") || ZInput.GetButtonDown("Console") || ZInput.GetButtonDown("Escape") || ZInput.GetButtonDown("Inventory") || (ZInput.GetButtonDown("JoyChat") && ZInput.GetButton("JoyAltKeys") && !(flag && button2) && !(!flag && button)))
				{
					playerFilter.DeactivateInputField();
				}
			}
			else if (Player.m_localPlayer != null && !Console.IsVisible() && !TextInput.IsVisible() && !Minimap.InTextInput() && !Menu.IsVisible() && (ZInput.GetButtonDown("Chat") || (ZInput.GetButtonDown("JoyChat") && ZInput.GetButton("JoyAltKeys") && !(flag && button2) && !(!flag && button))))
			{
				playerFilter.ActivateInputField();
			}
		}
	}

	private const float fieldHeight = 32f;

	private static Vector2 listAnchorMin = new Vector2(-1f, -1f);

	private static readonly Dictionary<Recipe, string> recipeCache = new Dictionary<Recipe, string>();

	private static GuiInputField playerFilter;

	private static string[] filterString = Array.Empty<string>();

	private static bool applyFilter;

	private static readonly StringBuilder sb = new StringBuilder();

	private static readonly StringBuilder sbItem = new StringBuilder();

	public static bool IsCraftingFilterEnabled => DisplayModule.Enabled && DisplayModule.craftingFilterEnabled.Value && !DisplayModule.AAA_Crafting && !DisplayModule.ZenUI;

	private static void InitFilterField()
	{
		if (DisplayModule.AAA_Crafting || DisplayModule.ZenUI || (bool)playerFilter)
		{
			return;
		}
		InventoryGui instance = InventoryGui.instance;
		if (!instance || !instance.m_recipeListScroll || !TextInput.instance || !TextInput.instance.m_inputField || !instance.m_splitDialog || !instance.m_splitDialog.m_splitOkButton)
		{
			return;
		}
		RectTransform rectTransform = instance.m_recipeListScroll.transform.parent as RectTransform;
		if (!rectTransform)
		{
			return;
		}
		GameObject gameObject = UnityEngine.Object.Instantiate(TextInput.instance.m_inputField.gameObject, rectTransform.parent);
		gameObject.name = "MLUI_FilterField";
		gameObject.transform.SetSiblingIndex(rectTransform.GetSiblingIndex() + 1);
		RectTransform component = gameObject.GetComponent<RectTransform>();
		component.anchorMin = Vector2.zero;
		component.anchorMax = Vector2.zero;
		component.sizeDelta = new Vector2(rectTransform.rect.width, 32f);
		component.anchoredPosition = new Vector2(rectTransform.anchoredPosition.x, 4f);
		component.pivot = Vector2.zero;
		playerFilter = gameObject.GetComponent<GuiInputField>();
		playerFilter.VirtualKeyboardTitle = "$menu_filter";
		playerFilter.transform.Find("Text Area/Placeholder")?.GetComponent<TMP_Text>()?.SetText(Localization.instance.Localize("$menu_filter"));
		playerFilter.restoreOriginalTextOnEscape = false;
		Button button = UnityEngine.Object.Instantiate(instance.m_splitDialog.m_splitOkButton, gameObject.transform);
		button.name = "ClearTextButton";
		button.onClick = new Button.ButtonClickedEvent();
		button.onClick.AddListener(ClearText);
		RectTransform component2 = button.GetComponent<RectTransform>();
		component2.anchorMin = new Vector2(1f, 0.5f);
		component2.anchorMax = new Vector2(1f, 0.5f);
		component2.sizeDelta = Vector2.one * 28f;
		component2.anchoredPosition = new Vector2(-16f, 0f);
		TMP_Text componentInChildren = button.GetComponentInChildren<TMP_Text>(includeInactive: true);
		if ((bool)componentInChildren)
		{
			componentInChildren.SetText("✖");
			componentInChildren.margin = Vector4.one * -2f;
		}
		UIGamePad component3 = button.GetComponent<UIGamePad>();
		if ((bool)component3)
		{
			component3.m_zinputKey = "";
			component3.m_keyCode = KeyCode.None;
			component3.enabled = false;
			if ((bool)component3.m_hint && component3.m_hint.transform.IsChildOf(button.transform))
			{
				component3.m_hint.SetActive(value: false);
			}
			component3.m_hint = null;
		}
		playerFilter.onValueChanged.AddListener(delegate
		{
			UpdateFilterString();
			StartPanelUpdate();
		});
	}

	public static void UpdateVisibility()
	{
		if (DisplayModule.AAA_Crafting || DisplayModule.ZenUI || !InventoryGui.instance)
		{
			return;
		}
		if ((bool)playerFilter)
		{
			if (!IsCraftingFilterEnabled && playerFilter.isFocused)
			{
				playerFilter.DeactivateInputField();
			}
			playerFilter.gameObject.SetActive(IsCraftingFilterEnabled);
		}
		if (!InventoryGui.instance.m_recipeListScroll)
		{
			return;
		}
		RectTransform rectTransform = InventoryGui.instance.m_recipeListScroll.transform.parent as RectTransform;
		if ((bool)rectTransform)
		{
			if (listAnchorMin.x == -1f)
			{
				listAnchorMin = rectTransform.anchorMin;
			}
			rectTransform.anchorMin = (((bool)playerFilter && playerFilter.isActiveAndEnabled) ? (listAnchorMin + new Vector2(0f, 0.05f)) : listAnchorMin);
		}
	}

	public static void UpdateFilterString()
	{
		applyFilter = !string.IsNullOrWhiteSpace(playerFilter?.text);
		filterString = (applyFilter ? playerFilter.text.ToLowerInvariant().Split(new char[1] { ' ' }, StringSplitOptions.RemoveEmptyEntries) : Array.Empty<string>());
	}

	public static void ClearText()
	{
		applyFilter = false;
		filterString = Array.Empty<string>();
		if ((bool)playerFilter)
		{
			playerFilter.text = "";
		}
	}

	private static string GetItemFullString(ItemDrop itemDrop)
	{
		if (!itemDrop)
		{
			return "";
		}
		sbItem.Clear();
		sbItem.Append(itemDrop.name);
		sbItem.Append(' ');
		sbItem.Append(itemDrop.m_itemData.m_shared.m_itemType);
		sbItem.Append(' ');
		sbItem.Append(itemDrop.m_itemData.m_shared.m_setName);
		sbItem.Append(' ');
		sbItem.Append(itemDrop.m_itemData.m_shared.m_name);
		sbItem.Append(' ');
		sbItem.Append(Localization.instance.Localize(itemDrop.m_itemData.m_shared.m_name));
		sbItem.Append(' ');
		sbItem.Append(itemDrop.m_itemData.GetTooltip());
		return sbItem.ToString();
	}

	private static void CacheRecipe(Recipe recipe)
	{
		if (!recipe || recipeCache.ContainsKey(recipe))
		{
			return;
		}
		sb.Clear();
		sb.Append(recipe.name);
		sb.Append(' ');
		sb.Append(GetItemFullString(recipe.m_item));
		sb.Append(' ');
		Piece.Requirement[] resources = recipe.m_resources;
		foreach (Piece.Requirement requirement in resources)
		{
			if (requirement != null)
			{
				sb.Append(GetItemFullString(requirement.m_resItem));
				sb.Append(' ');
			}
		}
		recipeCache[recipe] = sb.ToString().ToLowerInvariant();
	}

	private static bool FitsFilterString(Recipe recipe)
	{
		return (bool)recipe && recipeCache.ContainsKey(recipe) && filterString.All((string substr) => recipeCache[recipe].Contains(substr));
	}

	private static void StartPanelUpdate()
	{
		DisplayModule.instance.CancelInvoke("UpdateCraftingPanel");
		DisplayModule.instance.Invoke("UpdateCraftingPanel", (recipeCache.Count == 0) ? 0.4f : 0.2f);
	}

	public static void UpdateCraftingPanel()
	{
		if ((bool)InventoryGui.instance && (bool)Player.m_localPlayer)
		{
			InventoryGui.instance.UpdateCraftingPanel(focusView: true);
			InventoryGui.instance.m_moveItemEffects.Create(Player.m_localPlayer.transform.position, Quaternion.identity);
		}
	}
}
