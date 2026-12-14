// Adapted from Azumatt AAA_Crafting 2.1.12. See Modules.md for provenance.
using System;
using System.Collections.Generic;
using System.Linq;
using AzuAntiArthriticCrafting.Patches;
using AzuAntiArthriticCrafting.Patches.Filtering;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace AzuAntiArthriticCrafting.RecipeTracking.Favoriting
{
	public static class FavoriteManager
	{
		public static HashSet<string> favoriteItems = new HashSet<string>();

		public static bool favoritesOnly = false;

		public static readonly Color favoriteColor = Color.yellow;

		public static readonly Color whiteColor = Color.white;

		public static readonly Color nonFavoriteColor = new Color(0f, 0f, 0f, 0.5f);

		public static readonly Color dullButtonColor = new Color(0.33f, 0.33f, 0.33f, 0.85f);

		internal static Button favoritingTogglingButton;

		internal static Button advancedFiltersButton;

		internal static Button deleteFavoritesButton;

		private const int miniButtonSize = 35;

		private const int miniButtonHPadding = 2;

		private const float normalMiniButtonVOffset = -56f;

		private const float lowerMiniButtonVOffset = -75f;

		private const string blackStar = "★";

		private const string whiteStar = "☆";

		private const string blackDel = "⇦";

		private const string whiteDel = "⇦";

		public static Sprite SpriteFavoritesOn = null;

		public static Sprite SpriteFavoritesOff = null;

		internal static RectTransform _filterRow;

		internal static RectTransform _rightFilterRow;

		internal static List<Button> _filterRowButtons = new List<Button>();

		internal static RectTransform _tutorialRow;

		internal static Button? _btnFavOnly = null;

		internal static Button? _btnFavDelete = null;

		internal static Button? _btnUndefined = null;

		internal static Button? _btnAmmo = null;

		internal static Button? _btnWeapon = null;

		internal static Button? _btnFood = null;

		internal static Button? _btnArmor = null;

		internal static Button? _btnTools = null;

		internal static Button? _btnBow = null;

		internal static Button? _btnShield = null;

		internal static Button? _btnMats = null;

		internal static Button? _btnTutorial = null;

		public static void CheckIfFavoriting(GameObject row)
		{
			if (BatchCraftSettings.FavoritingSystem.IsOn() && (BatchCraftSettings.IncrementalModifier.Value.IsKeyHeld() || BatchCraftSettings.MaxCraftModifier.Value.IsKeyHeld() || Input.GetKey(KeyCode.LeftAlt)))
			{
				Transform transform = row.transform.Find("icon/FavoriteButton");
				if ((bool)transform)
				{
					transform.GetComponent<Button>().onClick.Invoke();
				}
			}
		}

		public static void ToggleFavoritesOnlyMode()
		{
			favoritesOnly = !favoritesOnly;
			if (favoritingTogglingButton != null && favoritingTogglingButton.image != null)
			{
				favoritingTogglingButton.image.color = favoritesOnly ? Color.yellow : Color.white;
			}
			PaginatorPatches.CraftingWindowPage = 1;
			InventoryGui.instance.UpdateCraftingPanel(false);
		}

		public static string MakeKey(Recipe r)
		{
			if (r.m_amount <= 1)
			{
				return r.name;
			}
			return $"{r.name}|x{r.m_amount}";
		}

		public static bool IsFavoriteKey(string key)
		{
			return favoriteItems.Contains(key);
		}

		public static bool IsFavorite(Recipe r)
		{
			return IsFavoriteKey(MakeKey(r));
		}

		public static bool IsFavorite(InventoryGui.RecipeDataPair pair)
		{
			return IsFavoriteKey(MakeKey(pair.Recipe));
		}

		public static void ToggleFavorite(string key, bool forceRebuild = false)
		{
			if (!string.IsNullOrEmpty(key))
			{
				if (favoriteItems.Contains(key))
				{
					favoriteItems.Remove(key);
				}
				else
				{
					favoriteItems.Add(key);
				}
				PlayerPrefs.SetString(AllInOne.SaveKeys.CraftFavorites, string.Join(",", favoriteItems));
				PlayerPrefs.Save();
				if (forceRebuild || favoritesOnly)
				{
					InventoryGui.instance?.UpdateCraftingPanel(false);
				}
			}
		}

		public static void LoadFavorites()
		{
			if (PlayerPrefs.HasKey(AllInOne.SaveKeys.CraftFavorites))
			{
				favoriteItems = new HashSet<string>(PlayerPrefs.GetString(AllInOne.SaveKeys.CraftFavorites).Split(new char[1] { ',' }, StringSplitOptions.RemoveEmptyEntries));
			}
		}

		public static void DeleteFavorites()
		{
			PlayerPrefs.SetString(AllInOne.SaveKeys.CraftFavorites, string.Empty);
			PlayerPrefs.Save();
			favoriteItems.Clear();
			InventoryGui.instance.UpdateCraftingPanel(false);
		}

		public static void ModifyDescriptionPanel(InventoryGui __instance)
		{
			RectTransform rectTransform = __instance.m_crafting.transform.Find("Decription") as RectTransform;
			if (!(rectTransform != null))
			{
				return;
			}
			rectTransform.offsetMax += new Vector2(0f, -74f);
			rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, 260f);
			rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 400f);
			RectTransform rectTransform2 = rectTransform.Find("requirements") as RectTransform;
			if (rectTransform2 != null)
			{
				HorizontalLayoutGroup horizontalLayoutGroup = rectTransform2.GetComponent<HorizontalLayoutGroup>();
				if (!horizontalLayoutGroup)
				{
					horizontalLayoutGroup = rectTransform2.gameObject.AddComponent<HorizontalLayoutGroup>();
				}
				horizontalLayoutGroup.spacing = 1f;
				horizontalLayoutGroup.childAlignment = TextAnchor.LowerLeft;
				horizontalLayoutGroup.childControlWidth = false;
				horizontalLayoutGroup.childControlHeight = false;
				horizontalLayoutGroup.childForceExpandWidth = false;
				horizontalLayoutGroup.childForceExpandHeight = false;
				horizontalLayoutGroup.padding = new RectOffset(8, 0, 0, 0);
				rectTransform2.anchorMin = new Vector2(-1.14f, -0.2f);
				rectTransform2.anchorMax = new Vector2(1f, 0f);
				rectTransform2.pivot = new Vector2(0f, 0f);
				rectTransform2.anchoredPosition = new Vector2(0f, 18f);
				rectTransform2.sizeDelta = new Vector2(0f, 48f);
				rectTransform2.localScale = new Vector3(0.85f, 0.85f, 0.85f);
				foreach (Transform item in rectTransform2)
				{
					Image component = item.GetComponent<Image>();
					if ((bool)component)
					{
						component.enabled = true;
					}
				}
				LayoutRebuilder.ForceRebuildLayoutImmediate(rectTransform2);
				__instance.m_minStationLevelIcon.transform.parent.SetAsFirstSibling();
			}
			RectTransform rectTransform3 = rectTransform.Find("Name") as RectTransform;
			if (rectTransform3 != null)
			{
				rectTransform3.SetInsetAndSizeFromParentEdge(RectTransform.Edge.Right, 50f, 150f);
			}
			RectTransform rectTransform4 = rectTransform.Find("Icon") as RectTransform;
			if (rectTransform4 != null)
			{
				rectTransform4.SetInsetAndSizeFromParentEdge(RectTransform.Edge.Top, 5f, 38f);
				rectTransform4.SetInsetAndSizeFromParentEdge(RectTransform.Edge.Left, 10f, 38f);
			}
			RectTransform rectTransform5 = __instance.m_itemCraftType.transform as RectTransform;
			if (rectTransform5 != null)
			{
				rectTransform5.SetInsetAndSizeFromParentEdge(RectTransform.Edge.Bottom, 95f, 18f);
			}
		}

		public static void ModifyRecipeList(InventoryGui __instance)
		{
			RectTransform recipeListRoot = __instance.m_recipeListRoot;
			if (recipeListRoot == null)
			{
				return;
			}
			if (recipeListRoot.GetComponent<GridLayoutGroup>() == null)
			{
				GridLayoutGroup gridLayoutGroup = recipeListRoot.gameObject.AddComponent<GridLayoutGroup>();
				gridLayoutGroup.cellSize = new Vector2(RecipeListFixer.CellSize.x, RecipeListFixer.CellSize.y);
				gridLayoutGroup.spacing = new Vector2(RecipeListFixer.Spacing.x, RecipeListFixer.Spacing.y);
				gridLayoutGroup.startAxis = GridLayoutGroup.Axis.Horizontal;
				gridLayoutGroup.childAlignment = TextAnchor.UpperLeft;
				gridLayoutGroup.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
				gridLayoutGroup.constraintCount = RecipeListFixer.Columns;
			}
			recipeListRoot.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 400f);
			RectTransform rectTransform = __instance.m_crafting.transform.Find("RecipeList") as RectTransform;
			if (rectTransform != null)
			{
				rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 575f);
				rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, 245f);
				rectTransform.offsetMax += new Vector2(0f, -74f);
				rectTransform.offsetMin = new Vector2(10f, -575f);
				RectTransform rectTransform2 = rectTransform.transform.Find("Recipes") as RectTransform;
				if (rectTransform2 != null)
				{
					rectTransform2.sizeDelta = new Vector2(275f, 0f);
					rectTransform2.offsetMin = new Vector2(0f, 20f);
				}
			}
		}

		public static void ModifyRecipeElementPrefab(InventoryGui __instance)
		{
			RectTransform rectTransform = __instance.m_recipeElementPrefab.transform.Find("icon") as RectTransform;
			if (rectTransform == null)
			{
				return;
			}
			if (BatchCraftSettings.VanillaLike.IsOff())
			{
				int item = BatchCraftSettings.GetGridPreset(BatchCraftSettings.GridSizeOption.Value).IconSize;
				rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
				rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
				rectTransform.pivot = new Vector2(0.5f, 0.5f);
				rectTransform.anchoredPosition = Vector2.zero;
				rectTransform.sizeDelta = new Vector2(item, item);
				string[] array = new string[2] { "bkg", "selected" };
				foreach (string n in array)
				{
					RectTransform rectTransform2 = __instance.m_recipeElementPrefab.transform.Find(n) as RectTransform;
					if (!(rectTransform2 == null))
					{
						rectTransform2.anchorMin = Vector2.zero;
						rectTransform2.anchorMax = Vector2.one;
						rectTransform2.offsetMin = Vector2.zero;
						rectTransform2.offsetMax = Vector2.zero;
					}
				}
			}
			else
			{
				rectTransform.anchorMin = new Vector2(0f, 0.5f);
				rectTransform.anchorMax = new Vector2(0f, 0.5f);
				rectTransform.pivot = new Vector2(0f, 0.5f);
				rectTransform.anchoredPosition = new Vector2(3f, 0f);
				rectTransform.sizeDelta = new Vector2(35f, 35f);
			}
			if (BatchCraftSettings.FavoritingSystem.IsOn())
			{
				Transform transform = rectTransform.Find("FavoriteButton");
				if (transform == null)
				{
					GameObject gameObject = new GameObject("FavoriteButton");
					gameObject.transform.SetParent(rectTransform, worldPositionStays: false);
					gameObject.AddComponent<FavoriteStarHider>();
					Image image = gameObject.AddComponent<Image>();
					image.sprite = BatchCraftSettings.loadSprite("AAA_favorite.png", isEmbed: true);
					image.color = nonFavoriteColor;
					image.raycastTarget = true;
					RectTransform component = gameObject.GetComponent<RectTransform>();
					component.anchorMin = new Vector2(0.6f, 0.6f);
					component.anchorMax = new Vector2(1.05f, 1.05f);
					component.offsetMin = Vector2.zero;
					component.offsetMax = Vector2.zero;
					gameObject.gameObject.AddComponent<Button>().interactable = true;
					gameObject.gameObject.AddComponent<FavoriteStar>();
				}
				else
				{
					if (!transform.TryGetComponent<Image>(out var component2))
					{
						component2 = transform.gameObject.AddComponent<Image>();
					}
					component2.color = nonFavoriteColor;
					if (!transform.TryGetComponent<Button>(out var _))
					{
						transform.gameObject.AddComponent<Button>();
					}
					if (!transform.TryGetComponent<FavoriteStar>(out var _))
					{
						transform.gameObject.AddComponent<FavoriteStar>();
					}
				}
			}
			Transform transform2 = __instance.m_recipeElementPrefab.transform.Find("name");
			if (transform2 != null && BatchCraftSettings.VanillaLike.IsOff())
			{
				transform2.gameObject.SetActive(value: false);
			}
			RectTransform rectTransform3 = __instance.m_recipeElementPrefab.transform.Find("QualityLevel") as RectTransform;
			if (rectTransform3 != null)
			{
				rectTransform3.SetInsetAndSizeFromParentEdge(RectTransform.Edge.Right, 0f, 10f);
			}
			RectTransform rectTransform4 = __instance.m_recipeElementPrefab.transform.Find("Durability") as RectTransform;
			if (rectTransform4 != null)
			{
				rectTransform4.SetInsetAndSizeFromParentEdge(RectTransform.Edge.Right, 25f, 10f);
			}
		}

		private static Button CreateMiniButton(InventoryGui instance, string name, bool isCraftButton = true)
		{
			Button button = CreateAbstractButton(instance, name, instance.m_crafting.transform, isCraftButton);
			RectTransform obj = (RectTransform)button.transform;
			obj.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, 35f);
			obj.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 35f);
			return button;
		}

		private static Button CreateAbstractButton(InventoryGui instance, string name, Transform parent, bool isCraftButton = true)
		{
			UIGamePad component = instance.m_craftButton.GetComponent<UIGamePad>();
			bool enabled = component.enabled;
			component.enabled = false;
			Button button = UnityEngine.Object.Instantiate(isCraftButton ? instance.m_craftButton : instance.m_repairButton, parent);
			component.enabled = enabled;
			button.name = name;
			button.onClick.RemoveAllListeners();
			button.gameObject.AddComponent<ButtonSfx>().m_sfxPrefab = InventoryGui.instance.m_tabCraft.GetComponent<ButtonSfx>().m_sfxPrefab;
			if (button.gameObject.TryGetComponent<UIGamePad>(out var component2))
			{
				if ((bool)component2.m_hint)
				{
					UnityEngine.Object.Destroy(component2.m_hint);
				}
				component2.m_hint = null;
				component2.m_keyCode = KeyCode.None;
				component2.m_zinputKey = string.Empty;
			}
			return button;
		}

		public static void BuildFilterRow(InventoryGui instance)
		{
			if (_filterRow == null)
			{
				GameObject gameObject = new GameObject("AAA_FilterRow", typeof(RectTransform));
				_filterRow = gameObject.GetComponent<RectTransform>();
				_filterRow.SetParent(instance.m_crafting.transform, worldPositionStays: false);
				gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
				HorizontalLayoutGroup horizontalLayoutGroup = gameObject.AddComponent<HorizontalLayoutGroup>();
				horizontalLayoutGroup.childAlignment = TextAnchor.UpperRight;
				horizontalLayoutGroup.childControlHeight = false;
				horizontalLayoutGroup.childControlWidth = false;
				horizontalLayoutGroup.childForceExpandWidth = false;
				horizontalLayoutGroup.childForceExpandHeight = false;
				horizontalLayoutGroup.spacing = 5f;
				horizontalLayoutGroup.padding = new RectOffset(6, 6, 6, 6);
				_filterRow.anchorMin = new Vector2(0f, 1f);
				_filterRow.anchorMax = new Vector2(0f, 1f);
				_filterRow.pivot = new Vector2(1f, 1f);
				_filterRow.sizeDelta = new Vector2(300f, 42f);
				_filterRow.anchoredPosition = new Vector2(290f, -135f);
				_filterRow.SetAsLastSibling();
			}
			if ((object)_btnAmmo == null)
			{
				_btnAmmo = CreateIconMiniButton(instance, _filterRow, "AAA_Filter_Ammo", AzuAntiArthriticCrafting.Utilities.Utilities.FindSpriteByName("arrow_fire"), "$aaa_filter_ammo_text", "$aaa_filter_ammo", addEventHandler: true, delegate
				{
					FilterManager.Toggle(ItemTypeMask.Ammo);
					RefreshButtonVisuals();
					AzuAntiArthriticCrafting.Utilities.Utilities.OnFilterChanged();
				});
			}
			if ((object)_btnWeapon == null)
			{
				_btnWeapon = CreateIconMiniButton(instance, _filterRow, "AAA_Filter_Weapons", AzuAntiArthriticCrafting.Utilities.Utilities.FindSpriteByName("MaceSilver"), "$aaa_filter_weapons_text", "$aaa_filter_weapons", addEventHandler: true, delegate
				{
					FilterManager.Toggle(ItemTypeMask.Weapon);
					RefreshButtonVisuals();
					AzuAntiArthriticCrafting.Utilities.Utilities.OnFilterChanged();
				});
			}
			if ((object)_btnBow == null)
			{
				_btnBow = CreateIconMiniButton(instance, _filterRow, "AAA_Filter_Bows", AzuAntiArthriticCrafting.Utilities.Utilities.FindSpriteByName("bow"), "$aaa_filter_bows_text", "$skill_bows", addEventHandler: true, delegate
				{
					FilterManager.Toggle(ItemTypeMask.Bow);
					RefreshButtonVisuals();
					AzuAntiArthriticCrafting.Utilities.Utilities.OnFilterChanged();
				});
			}
			if ((object)_btnArmor == null)
			{
				_btnArmor = CreateIconMiniButton(instance, _filterRow, "AAA_Filter_Armor", AzuAntiArthriticCrafting.Utilities.Utilities.FindSpriteByName("ArmorIronChest"), "$aaa_filter_armor_text", "$item_armor", addEventHandler: true, delegate
				{
					FilterManager.Toggle(ItemTypeMask.Armor);
					RefreshButtonVisuals();
					AzuAntiArthriticCrafting.Utilities.Utilities.OnFilterChanged();
				});
			}
			if ((object)_btnShield == null)
			{
				_btnShield = CreateIconMiniButton(instance, _filterRow, "AAA_Filter_Shields", AzuAntiArthriticCrafting.Utilities.Utilities.FindSpriteByName("shield_banded0"), "$aaa_filter_shields_text", "$skill_shields", addEventHandler: true, delegate
				{
					FilterManager.Toggle(ItemTypeMask.Shield);
					RefreshButtonVisuals();
					AzuAntiArthriticCrafting.Utilities.Utilities.OnFilterChanged();
				});
			}
			if ((object)_btnTools == null)
			{
				_btnTools = CreateIconMiniButton(instance, _filterRow, "AAA_Tools", null, "$aaa_filter_tools_text", "$aaa_filter_tools", addEventHandler: true, delegate
				{
					FilterManager.Toggle(ItemTypeMask.Tools);
					RefreshButtonVisuals();
					AzuAntiArthriticCrafting.Utilities.Utilities.OnFilterChanged();
				});
			}
			if ((object)_btnFood == null)
			{
				_btnFood = CreateIconMiniButton(instance, _filterRow, "AAA_Filter_Food", AzuAntiArthriticCrafting.Utilities.Utilities.FindSpriteByName("deer_meat_cooked"), "$aaa_filter_food_text", "$hud_food", addEventHandler: true, delegate
				{
					FilterManager.Toggle(ItemTypeMask.Food);
					RefreshButtonVisuals();
					AzuAntiArthriticCrafting.Utilities.Utilities.OnFilterChanged();
				});
			}
			if ((object)_btnMats == null)
			{
				_btnMats = CreateIconMiniButton(instance, _filterRow, "AAA_Filter_Mats", AzuAntiArthriticCrafting.Utilities.Utilities.FindSpriteByName("deerhide"), "$aaa_filter_materials_text", "$aaa_filter_materials", addEventHandler: true, delegate
				{
					FilterManager.Toggle(ItemTypeMask.Material);
					RefreshButtonVisuals();
					AzuAntiArthriticCrafting.Utilities.Utilities.OnFilterChanged();
				});
			}
			RefreshButtonVisuals();
		}

		public static void BuildRightFilterRow(InventoryGui instance)
		{
			if (_rightFilterRow == null)
			{
				GameObject gameObject = new GameObject("AAA_RightFilterRow", typeof(RectTransform));
				_rightFilterRow = gameObject.GetComponent<RectTransform>();
				_rightFilterRow.SetParent(instance.m_crafting.transform, worldPositionStays: false);
				gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
				HorizontalLayoutGroup horizontalLayoutGroup = gameObject.AddComponent<HorizontalLayoutGroup>();
				horizontalLayoutGroup.childAlignment = TextAnchor.UpperRight;
				horizontalLayoutGroup.childControlHeight = false;
				horizontalLayoutGroup.childControlWidth = false;
				horizontalLayoutGroup.childForceExpandWidth = false;
				horizontalLayoutGroup.childForceExpandHeight = false;
				horizontalLayoutGroup.spacing = 5f;
				horizontalLayoutGroup.padding = new RectOffset(6, 6, 6, 6);
				_rightFilterRow.anchorMin = new Vector2(0f, 1f);
				_rightFilterRow.anchorMax = new Vector2(0f, 1f);
				_rightFilterRow.pivot = new Vector2(1f, 1f);
				_rightFilterRow.sizeDelta = new Vector2(18f, 42f);
				_rightFilterRow.anchoredPosition = new Vector2(310f, -135f);
				_rightFilterRow.SetAsLastSibling();
			}
			if (advancedFiltersButton == null && (object)advancedFiltersButton == null)
			{
				advancedFiltersButton = CreateIconMiniButton(instance, _rightFilterRow, "AAA_AdvFiltersToggle", BatchCraftSettings.loadSprite("AAA_filter.png", isEmbed: true), "$aaa_advfilters_toggle_text", "$aaa_advfilters_toggle", addEventHandler: false, delegate
				{
					AdvancedFiltersOverlay.Toggle();
					AzuAntiArthriticCrafting.Utilities.Utilities.OnFilterChanged();
				});
			}
			if (favoritingTogglingButton == null && (object)favoritingTogglingButton == null)
			{
				favoritingTogglingButton = CreateIconMiniButton(instance, _rightFilterRow, "AAA_FavToggle", BatchCraftSettings.loadSprite("AAA_favorite.png", isEmbed: true), "$aaa_favorites_toggle_text", "$aaa_favorites_toggle", addEventHandler: false, delegate
				{
					ToggleFavoritesOnlyMode();
					AzuAntiArthriticCrafting.Utilities.Utilities.OnFilterChanged();
				});
			}
			if (deleteFavoritesButton == null && (object)deleteFavoritesButton == null)
			{
				deleteFavoritesButton = CreateIconMiniButton(instance, _rightFilterRow, "AAA_DelFavToggle", AzuAntiArthriticCrafting.Utilities.Utilities.FindSpriteByName("trash_icon"), "$aaa_deletefavorites_toggle_text", "$aaa_deletefavorites_toggle", addEventHandler: false, delegate
				{
					DeleteFavorites();
					AzuAntiArthriticCrafting.Utilities.Utilities.OnFilterChanged();
				}, removeGlow: true);
			}
			RefreshButtonVisuals();
		}

		public static void BuildTutorialRow(InventoryGui instance)
		{
			if (_tutorialRow == null)
			{
				GameObject gameObject = new GameObject("AAA_TutRow", typeof(RectTransform));
				_tutorialRow = gameObject.GetComponent<RectTransform>();
				_tutorialRow.SetParent(instance.m_crafting.transform, worldPositionStays: false);
				gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
				HorizontalLayoutGroup horizontalLayoutGroup = gameObject.AddComponent<HorizontalLayoutGroup>();
				horizontalLayoutGroup.childAlignment = TextAnchor.UpperRight;
				horizontalLayoutGroup.childControlHeight = false;
				horizontalLayoutGroup.childControlWidth = false;
				horizontalLayoutGroup.childForceExpandWidth = false;
				horizontalLayoutGroup.childForceExpandHeight = false;
				horizontalLayoutGroup.spacing = 5f;
				horizontalLayoutGroup.padding = new RectOffset(6, 6, 6, 6);
				_tutorialRow.anchorMin = new Vector2(0f, 1f);
				_tutorialRow.anchorMax = new Vector2(0f, 1f);
				_tutorialRow.pivot = new Vector2(1f, 1f);
				_tutorialRow.sizeDelta = new Vector2(18f, 42f);
				_tutorialRow.anchoredPosition = new Vector2(540f, -135f);
				_tutorialRow.SetAsLastSibling();
			}
			if ((object)_btnTutorial == null)
			{
				_btnTutorial = CreateIconMiniButton(instance, _tutorialRow, "AAA_TutorialButton", AzuAntiArthriticCrafting.Utilities.Utilities.FindSpriteByName("mapicon_hildir1"), "$aaa_tutorial_toggle_text", "$aaa_tutorial_toggle", addEventHandler: false, delegate
				{
					TutorialOverlay.StartCraftingTutorialForced();
					RefreshButtonVisuals();
				}, removeGlow: true);
			}
			RefreshButtonVisuals();
		}

		private static void ApplyIconButtonStyle(Button btn, Sprite icon, string text, string topic)
		{
			RectTransform obj = (RectTransform)btn.transform;
			obj.localScale = Vector3.one;
			obj.anchorMin = new Vector2(0.5f, 0.5f);
			obj.anchorMax = new Vector2(0.5f, 0.5f);
			obj.pivot = new Vector2(0.5f, 0.5f);
			obj.anchoredPosition = Vector2.zero;
			obj.sizeDelta = new Vector2(35f, 35f);
			Transform transform = btn.transform.Find("Text");
			if (transform != null)
			{
				UnityEngine.Object.Destroy(transform.gameObject);
			}
			RectTransform rectTransform = btn.transform.Find("Image") as RectTransform;
			if (!(rectTransform == null))
			{
				rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 18f);
				rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, 18f);
				if (btn.TryGetComponent<UITooltip>(out var component))
				{
					component.m_tooltipPrefab = InventoryGui.instance.m_containerGrid.m_elementPrefab.GetComponent<UITooltip>().m_tooltipPrefab;
					component.m_text = text;
					component.m_topic = topic;
				}
				Image component2 = btn.transform.Find("Image").GetComponent<Image>();
				if (icon != null)
				{
					component2.sprite = icon;
					component2.type = Image.Type.Simple;
					component2.preserveAspect = true;
				}
				component2.raycastTarget = true;
				component2.maskable = true;
				btn.spriteState = default(SpriteState);
				btn.transition = Selectable.Transition.ColorTint;
				ColorBlock colors = btn.colors;
				colors.normalColor = Color.white;
				colors.highlightedColor = new Color(0.78f, 0.78f, 0.78f, 1f);
				colors.pressedColor = new Color(0.6f, 0.6f, 0.6f, 1f);
				colors.selectedColor = colors.highlightedColor;
				colors.disabledColor = new Color(0.4f, 0.4f, 0.4f, 0.6f);
				colors.colorMultiplier = 1f;
				colors.fadeDuration = 0.08f;
				btn.colors = colors;
				btn.navigation = new Navigation
				{
					mode = Navigation.Mode.None
				};
			}
		}

		private static Button CreateIconMiniButton(InventoryGui instance, RectTransform parent, string name, Sprite icon, string buttonTooltipText, string buttonTopic, bool addEventHandler, UnityAction onClick, bool removeGlow = false)
		{
			Button button = CreateMiniButton(instance, name, isCraftButton: false);
			RectTransform obj = (RectTransform)button.transform;
			obj.SetParent(parent, worldPositionStays: false);
			ApplyIconButtonStyle(button, icon, buttonTooltipText, buttonTopic);
			obj.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, 29.75f);
			obj.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 29.75f);
			button.onClick.RemoveAllListeners();
			button.onClick.AddListener(onClick);
			Transform glow = button.transform.Find("Glow");
			if (glow != null)
			{
				glow.gameObject.SetActive(value: false);
				glow.gameObject.transform.localScale += new Vector3(0.25f, 0.25f, 0.25f);
			}
			button.onClick.AddListener(delegate
			{
				if (glow != null)
				{
					glow.gameObject.SetActive(!glow.gameObject.activeSelf);
				}
			});
			if (addEventHandler)
			{
				button.gameObject.AddComponent<PointerHandler>();
			}
			if (!removeGlow)
			{
				return button;
			}
			if (glow != null)
			{
				UnityEngine.Object.Destroy(glow.gameObject);
			}
			return button;
		}

		private static void RefreshButtonVisuals()
		{
			if (_btnFavOnly != null)
			{
				_btnFavOnly.image.sprite = (favoritesOnly ? SpriteFavoritesOn : SpriteFavoritesOff);
				_btnFavOnly.image.color = (favoritesOnly ? favoriteColor : dullButtonColor);
			}
			if (_btnFavDelete != null)
			{
				_btnFavDelete.image.color = favoriteColor;
			}
			if (_btnUndefined != null)
			{
				_btnUndefined.image.color = (FilterManager.IsAllowed(ItemTypeMask.Undefined) ? whiteColor : dullButtonColor);
			}
			if (_btnAmmo != null)
			{
				_btnAmmo.image.color = (FilterManager.IsAllowed(ItemTypeMask.Ammo) ? whiteColor : dullButtonColor);
			}
			if (_btnWeapon != null)
			{
				_btnWeapon.image.color = (FilterManager.IsAllowed(ItemTypeMask.Weapon) ? whiteColor : dullButtonColor);
			}
			if (_btnFood != null)
			{
				_btnFood.image.color = (FilterManager.IsAllowed(ItemTypeMask.Food) ? whiteColor : dullButtonColor);
			}
			if (_btnArmor != null)
			{
				_btnArmor.image.color = (FilterManager.IsAllowed(ItemTypeMask.Armor) ? whiteColor : dullButtonColor);
			}
			if (_btnTools != null)
			{
				_btnTools.image.color = (FilterManager.IsAllowed(ItemTypeMask.Tools) ? whiteColor : dullButtonColor);
			}
			if (_btnBow != null)
			{
				_btnBow.image.color = (FilterManager.IsAllowed(ItemTypeMask.Bow) ? whiteColor : dullButtonColor);
			}
			if (_btnShield != null)
			{
				_btnShield.image.color = (FilterManager.IsAllowed(ItemTypeMask.Shield) ? whiteColor : dullButtonColor);
			}
			if (_btnMats != null)
			{
				_btnMats.image.color = (FilterManager.IsAllowed(ItemTypeMask.Material) ? whiteColor : dullButtonColor);
			}
		}
	}
	public sealed class FavoriteStar : MonoBehaviour
	{
		[SerializeField]
		private string _key = "";

		[SerializeField]
		private Image _img;

		public void Bind(string key, Image img)
		{
			_key = key;
			_img = img;
			Refresh();
		}

		public void Refresh()
		{
			if ((bool)_img)
			{
				_img.color = (FavoriteManager.IsFavoriteKey(_key) ? FavoriteManager.favoriteColor : FavoriteManager.nonFavoriteColor);
			}
		}

		public void Toggle()
		{
			FavoriteManager.ToggleFavorite(_key);
			Refresh();
		}
	}
	public class FavoritingPatches
	{
		[HarmonyPatch(typeof(InventoryGui), "UpdateRecipeList")]
		[HarmonyAfter(new string[] { "kg_SortedCraft" })]
		public static class UpdateRecipeListPatch
		{
			public static void Prefix(ref List<Recipe> recipes)
			{
				if (FavoriteManager.favoritesOnly && recipes != null)
				{
					recipes = recipes.FindAll(FavoriteManager.IsFavorite);
				}
			}
		}

		[HarmonyPatch(typeof(InventoryGui), "OnSelectedRecipe")]
		public static class OnSelectedRecipe_FavoriteClickPatch
		{
			private static void Postfix(GameObject button)
			{
				FavoriteManager.CheckIfFavoriting(button);
			}
		}

		[HarmonyPatch(typeof(InventoryGui), "AddRecipeToList")]
		public static class AddRecipeToList_FavBindPatch
		{
			private static void Postfix(InventoryGui __instance, Player player, Recipe recipe, ItemDrop.ItemData item, bool canCraft)
			{
				if (BatchCraftSettings.FavoritingSystem.IsOff() || __instance.m_availableRecipes == null || __instance.m_availableRecipes.Count == 0)
				{
					return;
				}
				GameObject interfaceElement = __instance.m_availableRecipes.Last().InterfaceElement;
				if (!interfaceElement)
				{
					return;
				}
				Transform transform = interfaceElement.transform.Find("icon/FavoriteButton");
				if ((bool)transform)
				{
					Image component = transform.GetComponent<Image>();
					Button component2 = transform.GetComponent<Button>();
					FavoriteStar component3 = transform.GetComponent<FavoriteStar>();
					if ((bool)component && (bool)component2 && (bool)component3)
					{
						string key = FavoriteManager.MakeKey(recipe);
						component3.Bind(key, component);
						component2.onClick = new Button.ButtonClickedEvent();
						component2.onClick.AddListener(component3.Toggle);
					}
				}
			}
		}
	}
}
