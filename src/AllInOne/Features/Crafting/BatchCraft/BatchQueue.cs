// Adapted from Azumatt AAA_Crafting 2.1.12. See Modules.md for provenance.
using System;
using System.Collections.Generic;
using System.Globalization;
using AzuAntiArthriticCrafting.Compatibility;
using AzuAntiArthriticCrafting.Patches.Filtering;
using AzuAntiArthriticCrafting.RecipeTracking.Favoriting;
using BepInEx;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AzuAntiArthriticCrafting.Patches
{
	public static class AAACraft
	{
		[HarmonyPatch(typeof(InventoryGui), "Awake")]
		public static class InventoryGui_Awake_AAACraftInit
		{
			public static void Postfix(InventoryGui __instance)
			{
				craftButton = __instance.m_craftButton;
				craftButtonRT = (craftButton ? craftButton.GetComponent<RectTransform>() : null);
				craftProgressText = __instance.m_craftProgressPanel?.Find("Text")?.GetComponent<TMP_Text>();
				BuildUi(__instance);
				ControlLayout(__instance);
			}
		}

		[HarmonyPatch(typeof(InventoryGui), "OnDestroy")]
		public static class InventoryGui_OnDestroy_AAACraftCleanup
		{
			public static void Postfix()
			{
				panelRT = null;
				amountGroupRT = null;
				btnPlus = null;
				btnMinus = null;
				inputAmount = null;
				inputText = null;
				inputPlaceholder = null;
				craftButton = null;
				craftButtonRT = null;
				craftProgressText = null;
				FavoriteManager._filterRow = null;
				FavoriteManager._rightFilterRow = null;
				FavoriteManager._tutorialRow = null;
				FavoriteManager._btnFavOnly = null;
				FavoriteManager._btnFavDelete = null;
				FavoriteManager._btnUndefined = null;
				FavoriteManager._btnAmmo = null;
				FavoriteManager._btnWeapon = null;
				FavoriteManager._btnFood = null;
				FavoriteManager._btnArmor = null;
				FavoriteManager._btnTools = null;
				FavoriteManager._btnBow = null;
				FavoriteManager._btnShield = null;
				FavoriteManager._btnMats = null;
				FavoriteManager._btnTutorial = null;
				FavoriteManager.advancedFiltersButton = null;
				FavoriteManager.favoritingTogglingButton = null;
				FavoriteManager.deleteFavoritesButton = null;
				AdvancedFiltersOverlay.Reset();
				amount = 1;
				queued = 0;
				lastRecipe = null;
				SequentialSkillBonus.Reset();
				AzuAntiArthriticCrafting.Utilities.Utilities.SpriteCache.Clear();
				craftParentOffsetApplied = false;
			}
		}

		private static Recipe lastRecipe;
		private static int queued;

		internal static void Cancel()
		{
			queued = 0;
			if (BatchCraftSettings.ResetCraftingValueOnRecChange.IsOn())
				amount = 1;
			if (inputAmount)
				inputAmount.SetTextWithoutNotify(amount.ToString(CultureInfo.InvariantCulture));
		}

		// Only one controller may advance the native crafting button for a recipe.
		private static bool LittleQueue(InventoryGui gui) => gui.InCraftTab() && global::MyLittleUI.MultiCraft.IsMulticraftEnabled;
		private static bool CanBatch(InventoryGui gui) => !LittleQueue(gui) && (gui.InCraftTab() || gui.InUpradeTab());

		[HarmonyPatch(typeof(InventoryGui), "OnCraftCancelPressed")]
		private static class CancelBatch
		{
			private static void Postfix() => Cancel();
		}

		[HarmonyPatch(typeof(InventoryGui), "UpdateRecipe")]
		public static class InventoryGui_UpdateRecipe_AAACraft
		{
			public static void Prefix(InventoryGui __instance, out bool __state)
			{
				if (LittleQueue(__instance))
				{
					if (queued > 0) Cancel();
					__state = false;
					return;
				}
				var recipe = __instance.m_selectedRecipe.Recipe;
				if (recipe != lastRecipe && __instance.m_craftTimer < 0f)
				{
					lastRecipe = recipe;
					Cancel();
				}
				__state = __instance.m_craftTimer >= 0f;
				if (__state && queued == 0 && CanBatch(__instance) && AllInOne.Settings.Ready)
					queued = amount;
			}

			private static bool CanCraftNext(InventoryGui gui)
			{
				var selected = gui.m_selectedRecipe;
				var player = Player.m_localPlayer;
				if (!AllInOne.Settings.Ready || !player || player.IsDead() || !CanBatch(gui) ||
					!selected.Recipe || selected.Recipe != lastRecipe || selected.ItemData != gui.m_craftUpgradeItem)
					return false;
				var item = selected.ItemData;
				if (item != null && item.m_quality >= item.m_shared.m_maxQuality) return false;
				return player.NoCostCheat() || ZoneSystem.instance.GetGlobalKey(GlobalKeys.NoCraftCost) ||
					player.HaveRequirements(selected.Recipe, false, item == null ? 1 : item.m_quality + 1);
			}

			[HarmonyPriority(0)]
			[HarmonyAfter(new string[] { "Azumatt.AzuCraftyBoxes", "aedenthorn.CraftFromContainers", "org.bepinex.plugins.valheim_plus" })]
			public static void Postfix(InventoryGui __instance, bool __state)
			{
				ControlLayout(__instance);
				if (LittleQueue(__instance)) return;
				bool crafting = __instance.m_craftTimer >= 0f;
				bool canUse = AllInOne.Settings.Ready && showPanel && CanBatch(__instance) &&
					__instance.m_craftButton && __instance.m_craftButton.isActiveAndEnabled;
				if (__state && !crafting && queued > 0)
				{
					--queued;
					// Continue only the same recipe and let vanilla perform each inventory mutation.
					if (queued > 0 && canUse && CanCraftNext(__instance))
					{
						__instance.m_craftButton.onClick.Invoke();
						crafting = __instance.m_craftTimer >= 0f;
					}
					if (!crafting) Cancel();
				}
				bool interact = !crafting && canUse && __instance.m_craftButton.interactable;
				if (btnPlus) btnPlus.interactable = interact && amount < MaxUiAmount;
				if (btnMinus) btnMinus.interactable = interact && amount > 1;
				if (inputAmount)
				{
					inputAmount.interactable = interact;
					if (!inputAmount.isFocused)
					{
						var text = (crafting ? Math.Max(1, queued) : amount).ToString(CultureInfo.InvariantCulture);
						if (inputAmount.text != text) inputAmount.SetTextWithoutNotify(text);
					}
				}
				SetProgressText(crafting ? Math.Max(1, queued) : amount);
			}
		}

		private const string PanelName = "AAA_CraftPanel";

		private const string AmountGroupName = "AAA_AmountGroup";

		private const string InputName = "AAA_AmountInput";

		private const string ButtonPlusName = "AAA_AmountPlus";

		private const string ButtonMinusName = "AAA_AmountMinus";

		private const int MaxUiAmount = 100;

		private static RectTransform craftButtonRT;

		private static Button craftButton;

		private static TMP_Text craftProgressText;

		private static RectTransform panelRT;

		private static RectTransform amountGroupRT;

		private static Button btnPlus;

		private static Button btnMinus;

		internal static TMP_InputField inputAmount;

		private static TextMeshProUGUI inputText;

		private static TextMeshProUGUI inputPlaceholder;

		private static int amount = 1;

		internal static int SelectedAmount => InventoryGui.instance && LittleQueue(InventoryGui.instance)
			? global::MyLittleUI.MultiCraft.SelectedAmount : Math.Max(1, amount);

		private static bool showPanel;

		private static bool showSearch;

		public static int lastScrollTriggerFrame;

		public const int minScrollDeltaFrames = 2;

		private static bool craftParentOffsetApplied = false;

		private static LayoutElement GetOrAddLE(UnityEngine.Component c)
		{
			LayoutElement layoutElement = c.GetComponent<LayoutElement>();
			if (!layoutElement)
			{
				layoutElement = c.gameObject.AddComponent<LayoutElement>();
			}
			return layoutElement;
		}

		private static void BuildUi(InventoryGui gui)
		{
			if ((bool)craftButtonRT && (bool)craftButton)
			{
				craftButtonRT.sizeDelta += new Vector2(20f, -15f);
				RectTransform rectTransform = craftButtonRT.parent as RectTransform;
				if ((bool)rectTransform && !craftParentOffsetApplied)
				{
					rectTransform.anchoredPosition += new Vector2(0f, -65f);
					craftParentOffsetApplied = true;
				}
				if (!panelRT)
				{
					RectTransform parent = craftButtonRT.parent as RectTransform;
					panelRT = new GameObject("AAA_CraftPanel", typeof(RectTransform)).GetComponent<RectTransform>();
					panelRT.SetParent(parent, worldPositionStays: false);
					panelRT.anchorMin = craftButtonRT.anchorMin;
					panelRT.anchorMax = craftButtonRT.anchorMax;
					panelRT.pivot = new Vector2(0.5f, 0f);
					float y = Mathf.Max(32f, craftButtonRT.sizeDelta.y * 0.9f);
					float num = 86f;
					float x = 42f + num + 6f + 36f;
					panelRT.sizeDelta = new Vector2(x, y);
					float num2 = 16f;
					Vector2 anchoredPosition = craftButtonRT.anchoredPosition;
					float num3 = craftButtonRT.sizeDelta.y * 0.5f;
					panelRT.anchoredPosition = new Vector2(anchoredPosition.x, anchoredPosition.y + num3 + num2);
					panelRT.SetSiblingIndex(Mathf.Max(0, craftButtonRT.GetSiblingIndex() - 1));
				}
				if (!amountGroupRT)
				{
					amountGroupRT = new GameObject("AAA_AmountGroup", typeof(RectTransform)).GetComponent<RectTransform>();
					amountGroupRT.SetParent(panelRT, worldPositionStays: false);
					amountGroupRT.anchorMin = new Vector2(0.5f, 0.5f);
					amountGroupRT.anchorMax = new Vector2(0.5f, 0.5f);
					amountGroupRT.pivot = new Vector2(0.5f, 0.5f);
					_ = craftButtonRT.sizeDelta;
					amountGroupRT.anchoredPosition = new Vector2(0f, 45f);
					amountGroupRT.sizeDelta = panelRT.sizeDelta;
				}
				if (!btnMinus)
				{
					btnMinus = BuildTinyButton(amountGroupRT, "AAA_AmountMinus", "-");
				}
				if (!inputAmount)
				{
					BuildInput(gui);
				}
				if (!btnPlus)
				{
					btnPlus = BuildTinyButton(amountGroupRT, "AAA_AmountPlus", "+");
				}
				float num4 = 86f;
				float y2 = amountGroupRT.sizeDelta.y;
				float num5 = (0f - (42f + num4 + 6f + 36f)) * 0.5f;
				RectTransform component = btnMinus.GetComponent<RectTransform>();
				Vector2 anchorMin = (component.anchorMax = new Vector2(0.5f, 0.5f));
				component.anchorMin = anchorMin;
				component.pivot = new Vector2(0f, 0.5f);
				component.sizeDelta = new Vector2(36f, y2);
				component.anchoredPosition = new Vector2(num5, 0f);
				RectTransform component2 = inputAmount.GetComponent<RectTransform>();
				anchorMin = (component2.anchorMax = new Vector2(0.5f, 0.5f));
				component2.anchorMin = anchorMin;
				component2.pivot = new Vector2(0f, 0.5f);
				component2.sizeDelta = new Vector2(num4, y2);
				component2.anchoredPosition = new Vector2(num5 + 36f + 6f, 0f);
				RectTransform component3 = btnPlus.GetComponent<RectTransform>();
				anchorMin = (component3.anchorMax = new Vector2(0.5f, 0.5f));
				component3.anchorMin = anchorMin;
				component3.pivot = new Vector2(0f, 0.5f);
				component3.sizeDelta = new Vector2(36f, y2);
				component3.anchoredPosition = new Vector2(num5 + 36f + 6f + num4 + 6f, 0f);
				LayoutElement orAddLE = GetOrAddLE(panelRT);
				orAddLE.preferredWidth = panelRT.sizeDelta.x;
				orAddLE.preferredHeight = panelRT.sizeDelta.y;
				orAddLE.flexibleWidth = 0f;
				orAddLE.flexibleHeight = 0f;
				LayoutElement orAddLE2 = GetOrAddLE(amountGroupRT);
				orAddLE2.preferredWidth = amountGroupRT.sizeDelta.x;
				orAddLE2.preferredHeight = amountGroupRT.sizeDelta.y;
				orAddLE2.flexibleWidth = 0f;
				orAddLE2.flexibleHeight = 0f;
				RectTransform rectTransform2 = gui.m_craftProgressBar.gameObject.transform as RectTransform;
				if ((bool)rectTransform2)
				{
					rectTransform2.sizeDelta = new Vector2(-65f, 0f);
				}
			}
		}

		private static Button BuildTinyButton(Transform parent, string name, string label)
		{
			GameObject gameObject = UnityEngine.Object.Instantiate(craftButton.gameObject, parent);
			gameObject.name = name;
			LayoutGroup[] components = gameObject.GetComponents<LayoutGroup>();
			for (int i = 0; i < components.Length; i++)
			{
				UnityEngine.Object.Destroy(components[i]);
			}
			ContentSizeFitter component = gameObject.GetComponent<ContentSizeFitter>();
			if ((bool)component)
			{
				UnityEngine.Object.Destroy(component);
			}
			Button component2 = gameObject.GetComponent<Button>();
			component2.onClick.RemoveAllListeners();
			if (label == "+")
			{
				component2.onClick.AddListener(OnPlus);
			}
			else
			{
				component2.onClick.AddListener(OnMinus);
			}
			component2.gameObject.AddComponent<ButtonSfx>().m_sfxPrefab = InventoryGui.instance.m_tabCraft.GetComponent<ButtonSfx>().m_sfxPrefab;
			if (gameObject.TryGetComponent<UIGamePad>(out var component3))
			{
				if ((bool)component3.m_hint)
				{
					UnityEngine.Object.Destroy(component3.m_hint);
				}
				component3.m_hint = null;
				if (!(label == "+"))
				{
					if (label == "-")
					{
						component3.m_zinputKey = "JoyRStickDown";
						component3.m_keyCode = KeyCode.DownArrow;
					}
					else
					{
						component3.m_keyCode = KeyCode.None;
						component3.m_zinputKey = string.Empty;
					}
				}
				else
				{
					component3.m_zinputKey = "JoyRStickUp";
					component3.m_keyCode = KeyCode.UpArrow;
				}
			}
			RectTransform component4 = gameObject.GetComponent<RectTransform>();
			Vector2 anchorMin = (component4.anchorMax = new Vector2(0f, 0.5f));
			component4.anchorMin = anchorMin;
			component4.pivot = new Vector2(0f, 0.5f);
			component4.sizeDelta = new Vector2(36f, Mathf.Max(32f, craftButtonRT.sizeDelta.y * 0.9f));
			TMP_Text tMP_Text = component4.Find("Text")?.GetComponentInChildren<TMP_Text>();
			if ((bool)tMP_Text)
			{
				tMP_Text.enableAutoSizing = true;
				tMP_Text.autoSizeTextContainer = true;
				tMP_Text.fontSize = 28f;
				tMP_Text.text = label;
				tMP_Text.alignment = TextAlignmentOptions.Center;
				tMP_Text.margin = Vector4.zero;
			}
			LayoutElement orAddLE = GetOrAddLE(component4);
			orAddLE.preferredWidth = component4.sizeDelta.x;
			orAddLE.preferredHeight = component4.sizeDelta.y;
			orAddLE.flexibleWidth = 0f;
			orAddLE.flexibleHeight = 0f;
			return component2;
		}

		private static void BuildInput(InventoryGui gui)
		{
			GameObject gameObject = new GameObject("AAA_AmountInput", typeof(RectTransform), typeof(Image));
			gameObject.transform.SetParent(amountGroupRT, worldPositionStays: false);
			Image component = gameObject.GetComponent<Image>();
			component.type = Image.Type.Sliced;
			Image component2 = craftButton.GetComponent<Image>();
			if ((bool)component2)
			{
				component.sprite = component2.sprite;
			}
			component.color = new Color(0f, 0f, 0f, 0.35f);
			RectTransform component3 = gameObject.GetComponent<RectTransform>();
			Vector2 anchorMin = (component3.anchorMax = new Vector2(0f, 0.5f));
			component3.anchorMin = anchorMin;
			component3.pivot = new Vector2(0f, 0.5f);
			component3.sizeDelta = new Vector2(86f, Mathf.Max(32f, craftButtonRT.sizeDelta.y * 0.9f));
			inputAmount = gameObject.AddComponent<TMP_InputField>();
			inputAmount.contentType = TMP_InputField.ContentType.IntegerNumber;
			inputAmount.characterLimit = 3;
			inputAmount.lineType = TMP_InputField.LineType.SingleLine;
			AzuAntiArthriticCrafting.Utilities.Utilities.AddToUIGroupHandlers(gameObject.AddComponent<UIGroupHandler>());
			GameObject gameObject2 = new GameObject("Text", typeof(RectTransform));
			gameObject2.transform.SetParent(gameObject.transform, worldPositionStays: false);
			gameObject2.SetActive(value: false);
			inputText = gameObject2.AddComponent<TextMeshProUGUI>();
			ApplyFontFrom(gui, inputText);
			inputText.enableAutoSizing = false;
			inputText.fontSize = 26f;
			inputText.alignment = TextAlignmentOptions.Center;
			inputText.margin = Vector4.zero;
			inputText.color = BatchCraftSettings.InputTextColor.Value;
			gameObject2.SetActive(value: true);
			GameObject gameObject3 = new GameObject("Placeholder", typeof(RectTransform));
			gameObject3.transform.SetParent(gameObject.transform, worldPositionStays: false);
			gameObject3.SetActive(value: false);
			inputPlaceholder = gameObject3.AddComponent<TextMeshProUGUI>();
			ApplyFontFrom(gui, inputPlaceholder);
			inputPlaceholder.enableAutoSizing = false;
			inputPlaceholder.fontSize = 22f;
			inputPlaceholder.alignment = TextAlignmentOptions.Center;
			inputPlaceholder.margin = Vector4.zero;
			inputPlaceholder.color = new Color(1f, 1f, 1f, 0.35f);
			inputPlaceholder.text = "1";
			gameObject3.SetActive(value: true);
			RectTransform component4 = gameObject2.GetComponent<RectTransform>();
			RectTransform component5 = gameObject3.GetComponent<RectTransform>();
			Vector2 vector2 = (component5.anchorMax = new Vector2(0.5f, 0.5f));
			Vector2 vector4 = (component5.anchorMin = vector2);
			anchorMin = (component4.anchorMax = vector4);
			component4.anchorMin = anchorMin;
			anchorMin = (component5.sizeDelta = new Vector2(component3.sizeDelta.x - 10f, component3.sizeDelta.y - 6f));
			component4.sizeDelta = anchorMin;
			inputAmount.textComponent = inputText;
			inputAmount.placeholder = inputPlaceholder;
			inputAmount.textViewport = component3;
			gameObject.AddComponent<ScrollableInputField>();
			inputAmount.SetTextWithoutNotify(amount.ToString());
			inputAmount.onValueChanged.AddListener(OnInputChanged);
			inputAmount.onEndEdit.AddListener(OnInputEndEdit);
			LayoutElement orAddLE = GetOrAddLE(component3);
			orAddLE.preferredWidth = component3.sizeDelta.x;
			orAddLE.preferredHeight = component3.sizeDelta.y;
			orAddLE.flexibleWidth = 0f;
			orAddLE.flexibleHeight = 0f;
		}

		private static void ApplyFontFrom(InventoryGui gui, TextMeshProUGUI dst)
		{
			TextMeshProUGUI textMeshProUGUI = craftButtonRT.Find("Text")?.GetComponent<TextMeshProUGUI>();
			if ((bool)textMeshProUGUI)
			{
				dst.font = textMeshProUGUI.font;
				dst.gameObject.SetActive(value: true);
				dst.outlineWidth = textMeshProUGUI.outlineWidth;
				dst.outlineColor = textMeshProUGUI.outlineColor;
				dst.fontStyle = textMeshProUGUI.fontStyle;
				dst.fontSharedMaterial = textMeshProUGUI.fontSharedMaterial;
				dst.fontSharedMaterials = textMeshProUGUI.fontSharedMaterials;
				dst.fontWeight = textMeshProUGUI.fontWeight;
			}
		}

		private static void ControlLayout(InventoryGui gui)
		{
			if (!gui || !craftButtonRT)
			{
				return;
			}
			showPanel = AllInOne.Settings.Ready && gui.m_selectedRecipe.Recipe != null && (gui.m_selectedRecipe.CanCraft || (Player.m_localPlayer && Player.m_localPlayer.NoCostCheat()));
			showSearch = gui.InCraftTab() || gui.InUpradeTab() || AzuAntiArthriticCrafting.Compatibility.Jewelcrafting.TabOpen() || RnR.InRecycleTab();
			if ((bool)panelRT)
			{
				panelRT.gameObject.SetActive(!LittleQueue(gui) && ((showPanel && (bool)craftButton && craftButton.isActiveAndEnabled) || ((bool)TutorialOverlay.instance && TutorialOverlay.instance.tutorialActive)));
				// Keep pagination and favorites, but never apply two text queries.
				var search = PaginatorPatches.CraftingWindowInputField;
				if (search)
				{
					bool useBatchSearch = !global::MyLittleUI.CraftFilter.IsCraftingFilterEnabled;
					if (search.gameObject.activeSelf != useBatchSearch)
					{
						if (!useBatchSearch)
						{
							search.DeactivateInputField();
							search.SetTextWithoutNotify(string.Empty);
						}
						search.gameObject.SetActive(useBatchSearch);
					}
				}
				if (PaginatorPatches.CraftingWindowPaginator != null)
				{
					PaginatorPatches.CraftingWindowPaginator.SetActive(showSearch && BatchCraftSettings.Paginator.IsOn());
				}
				if ((bool)FavoriteManager._filterRow)
				{
					FavoriteManager._filterRow?.gameObject?.SetActive(showSearch);
				}
				if ((bool)FavoriteManager._rightFilterRow)
				{
					FavoriteManager._rightFilterRow?.gameObject?.SetActive(showSearch);
				}
				if ((bool)FavoriteManager._tutorialRow)
				{
					FavoriteManager._tutorialRow?.gameObject?.SetActive(showSearch);
				}
				float y = Mathf.Max(32f, craftButtonRT.sizeDelta.y * 0.9f);
				panelRT.sizeDelta = new Vector2(panelRT.sizeDelta.x, y);
				if ((bool)amountGroupRT)
				{
					amountGroupRT.sizeDelta = panelRT.sizeDelta;
				}
				Vector2 anchoredPosition = craftButtonRT.anchoredPosition;
				float num = craftButtonRT.sizeDelta.y * 0.5f;
				panelRT.anchoredPosition = new Vector2(anchoredPosition.x, anchoredPosition.y + num + 6f);
			}
			gui.m_craftProgressBar.SetWidth(255f);
		}

		private static void SetProgressText(int craftAmount)
		{
			if ((bool)craftProgressText)
			{
				craftProgressText.text = Localization.instance.Localize((craftAmount > 1) ? $"$inventory_craftingprog [{craftAmount}]" : "$inventory_craftingprog");
			}
		}

		private static void OnPlus()
		{
			Step(1);
		}

		private static void OnMinus()
		{
			Step(-1);
		}

		private static void Step(int dir)
		{
			if (BatchCraftSettings.MaxCraftModifier.Value.IsKeyHeld())
			{
				amount = dir <= 0 ? 1 : Math.Max(1, GetMaxAmountCached());
			}
			else
			{
				int num = (BatchCraftSettings.IncrementalModifier.Value.IsKeyHeld() ? BatchCraftSettings.IncrementalAmount.Value : 1);
				amount += dir * num;
				amount = Mathf.Clamp(amount, 1, 100);
			}
			if ((bool)InventoryGui.instance)
			{
				ItemDrop.ItemData itemData = InventoryGui.instance.m_selectedRecipe.ItemData;
				if (itemData != null)
				{
					int maxQuality = itemData.m_shared.m_maxQuality;
					int quality = itemData.m_quality;
					if (maxQuality > 0)
					{
						amount = Mathf.Clamp(amount, 1, maxQuality - quality);
					}
				}
			}
			if ((bool)inputAmount && inputAmount.text != amount.ToString())
			{
				inputAmount.SetTextWithoutNotify(amount.ToString());
			}
		}

		private static void OnInputChanged(string s)
		{
			if (!string.IsNullOrWhiteSpace(s) && int.TryParse(s, out var result))
			{
				result = Mathf.Clamp(result, 1, 100);
				if (result != amount)
				{
					amount = result;
				}
			}
		}

		private static void OnInputEndEdit(string s)
		{
			if ((UnityInput.Current.GetKeyDown(KeyCode.Return) || UnityInput.Current.GetKeyDown(KeyCode.KeypadEnter)) && (bool)craftButton && craftButton.interactable)
			{
				craftButton.onClick.Invoke();
			}
			if (!int.TryParse(s, out var result))
			{
				result = 1;
			}
			result = Mathf.Clamp(result, 1, 100);
			amount = result;
			if ((bool)inputAmount && inputAmount.text != amount.ToString())
			{
				inputAmount.SetTextWithoutNotify(amount.ToString());
			}
		}

		internal static int GetMaxAmountCached()
		{
			return CalculateMaxCraftAmount();
		}

		public static int CalculateMaxCraftAmount()
		{
			InventoryGui instance = InventoryGui.instance;
			Player localPlayer = Player.m_localPlayer;
			if (!instance || !localPlayer)
			{
				return 0;
			}
			Recipe recipe = instance.m_selectedRecipe.Recipe;
			if (!recipe)
			{
				return 0;
			}
			using var context = AdventureBackpacks.Features.CraftingContext.Enter();
			List<Container> boxes = null;
			if (instance.m_selectedRecipe.ItemData is { } upgrade)
			{
				int levels = 0;
				var remaining = new Dictionary<string, int>();
				for (int quality = upgrade.m_quality + 1; quality <= upgrade.m_shared.m_maxQuality && levels < MaxUiAmount; quality++)
				{
					if (!localPlayer.NoCostCheat() && !ZoneSystem.instance.GetGlobalKey(GlobalKeys.NoCraftCost))
					{
						if (!localPlayer.HaveRequirements(recipe, false, quality)) break;
						foreach (var req in recipe.m_resources)
						{
							if (!ImpactfulSkills.IngredientQuality.IsSpentAt(req, localPlayer.GetCurrentCraftingStation())) continue;
							string key = req.m_resItem.m_itemData.m_shared.m_name;
							if (!remaining.TryGetValue(key, out int available))
								available = AzuAntiArthriticCrafting.Utilities.Utilities.GetAvailableItems(key, boxes ??= AzuAntiArthriticCrafting.Utilities.Utilities.Sources(localPlayer));
							remaining[key] = available - req.GetAmount(quality);
							if (remaining[key] < 0) return levels;
						}
					}
					levels++;
				}
				return levels;
			}
			if (localPlayer.NoCostCheat() || ((bool)ZoneSystem.instance && ZoneSystem.instance.GetGlobalKey(GlobalKeys.NoCraftCost)))
			{
				return 100;
			}
			if ((bool)recipe.GetRequiredStation(1))
			{
				CraftingStation currentCraftingStation = localPlayer.GetCurrentCraftingStation();
				if (!currentCraftingStation || !currentCraftingStation.CheckUsable(localPlayer, showMessage: false))
				{
					return 0;
				}
				if (currentCraftingStation.GetLevel() < Mathf.Max(1, recipe.m_minStationLevel))
				{
					return 0;
				}
			}
			int value;
			if (recipe.m_requireOnlyOneIngredient)
			{
				int num = 0;
				Piece.Requirement[] resources = recipe.m_resources;
				foreach (Piece.Requirement requirement in resources)
				{
					if (!ImpactfulSkills.IngredientQuality.IsSpentAt(requirement, localPlayer.GetCurrentCraftingStation()) || requirement.m_amount < 1)
					{
						continue;
					}
					string text = requirement.m_resItem.m_itemData?.m_shared?.m_name ?? "";
					if (!string.IsNullOrEmpty(text) && localPlayer.IsKnownMaterial(text))
					{
						num += AzuAntiArthriticCrafting.Utilities.Utilities.Batches(requirement, boxes ??= AzuAntiArthriticCrafting.Utilities.Utilities.Sources(localPlayer));
						if (num >= 100)
						{
							num = 100;
							break;
						}
					}
				}
				value = num;
			}
			else
			{
				int num2 = int.MaxValue;
				bool flag = false;
				Piece.Requirement[] resources2 = recipe.m_resources;
				foreach (Piece.Requirement requirement2 in resources2)
				{
					if (ImpactfulSkills.IngredientQuality.IsSpentAt(requirement2, localPlayer.GetCurrentCraftingStation()) && requirement2.m_amount >= 1)
					{
						flag = true;
						string text2 = requirement2.m_resItem.m_itemData?.m_shared?.m_name ?? "";
						if (string.IsNullOrEmpty(text2))
						{
							num2 = 0;
							break;
						}
						int num3 = AzuAntiArthriticCrafting.Utilities.Utilities.Batches(requirement2, boxes ??= AzuAntiArthriticCrafting.Utilities.Utilities.Sources(localPlayer));
						if (num3 < num2)
						{
							num2 = num3;
						}
						if (num2 == 0)
						{
							break;
						}
					}
				}
				value = (flag ? num2 : 0);
			}
			return Mathf.Clamp(value, 0, MaxUiAmount);
		}

	}
}
