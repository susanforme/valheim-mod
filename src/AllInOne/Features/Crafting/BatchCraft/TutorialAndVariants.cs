// Adapted from Azumatt AAA_Crafting 2.1.12. See Modules.md for provenance.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using AzuAntiArthriticCrafting.Patches;
using AzuAntiArthriticCrafting.RecipeTracking.Favoriting;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace AzuAntiArthriticCrafting;

[RequireComponent(typeof(Image))]
public class PointerHandler : MonoBehaviour, IPointerDownHandler, IEventSystemHandler, IPointerClickHandler
{
	private Button _button;

	private Graphic _graphic;

	private void Awake()
	{
		_button = GetComponent<Button>();
		_graphic = GetComponent<Graphic>() ?? base.gameObject.AddComponent<Image>();
		_graphic.raycastTarget = true;
		if (_graphic.color.a == 0f)
		{
			Color color = _graphic.color;
			color.a = 0.001f;
			_graphic.color = color;
		}
	}

	private void OnEnable()
	{
		if (_button != null)
		{
			FavoriteManager._filterRowButtons.Add(_button);
		}
	}

	private void OnDisable()
	{
		if (_button != null)
		{
			FavoriteManager._filterRowButtons.Remove(_button);
		}
	}

	public void OnPointerDown(PointerEventData e)
	{
		if (e.button == PointerEventData.InputButton.Right)
		{
			HandleRightClick(e);
		}
	}

	public void OnPointerClick(PointerEventData e)
	{
		if (e.button == PointerEventData.InputButton.Right)
		{
			HandleRightClick(e);
		}
	}

	private void HandleRightClick(PointerEventData e)
	{
		e.Use();
		foreach (Button filterRowButton in FavoriteManager._filterRowButtons)
		{
			if (filterRowButton == null || !filterRowButton.isActiveAndEnabled)
			{
				continue;
			}
			Transform transform = filterRowButton.transform.Find("Glow");
			if (!transform)
			{
				continue;
			}
			bool activeSelf = transform.gameObject.activeSelf;
			if (filterRowButton.gameObject == base.gameObject)
			{
				if (!activeSelf)
				{
					filterRowButton.onClick.Invoke();
				}
			}
			else if (activeSelf)
			{
				filterRowButton.onClick.Invoke();
			}
		}
	}
}
[HarmonyPatch(typeof(Hud), "Awake")]
internal static class HudAwakePatchAddTutOverlay
{
	private static void Postfix(Hud __instance)
	{
		if (GameObject.Find("TutorialOverlay")?.gameObject == null)
		{
			GameObject gameObject = new GameObject("TutorialOverlay");
			gameObject.transform.SetParent(GameObject.Find("_GameMain/LoadingGUI/PixelFix/IngameGui/Tutorial/").transform, worldPositionStays: false);
			gameObject.AddComponent<TutorialOverlay>();
		}
	}
}
public class TutorialOverlay : MonoBehaviour
{
	[Serializable]
	public class TutorialStep
	{
		public string title;

		public string description;

		public TutorialTargetType targetType;
	}

	public enum TutorialTargetType
	{
		CraftingPanel,
		RecipeTrackerIcon,
		Grid,
		CraftAmountInput,
		CraftAmountMinus,
		CraftAmountPlus,
		MaxAmountText,
		FilterRow,
		AdvFilters,
		SearchAndPagination
	}

	public RectTransform? targetUIElement;

	public Color overlayColor = new Color(0f, 0f, 0f, 0.95f);

	private Image overlayImage;

	private Material overlayMaterial;

	private GameObject tutorialTextPanel;

	private int currentStep;

	internal bool tutorialActive;

	private static readonly string TutorialKey = AllInOne.SaveKeys.CraftTutorial;

	internal static TutorialOverlay instance = null;

	private readonly TutorialStep[] tutorialSteps = new TutorialStep[6]
	{
		new TutorialStep
		{
			title = "$aaa_tutorial_welcome",
			description = "$aaa_welcome_message",
			targetType = TutorialTargetType.CraftingPanel
		},
		new TutorialStep
		{
			title = "$aaa_craftinggrid_title",
			description = "$aaa_craftinggrid_message",
			targetType = TutorialTargetType.Grid
		},
		new TutorialStep
		{
			title = "$aaa_searchfilters_title",
			description = "$aaa_searchfilters_message",
			targetType = TutorialTargetType.SearchAndPagination
		},
		new TutorialStep
		{
			title = "$aaa_recipetracker_title",
			description = "$aaa_recipetracker_message",
			targetType = TutorialTargetType.RecipeTrackerIcon
		},
		new TutorialStep
		{
			title = "$aaa_multicrafting_title",
			description = "$aaa_multicrafting_message",
			targetType = TutorialTargetType.CraftAmountInput
		},
		new TutorialStep
		{
			title = "$aaa_multicrafting_title",
			description = "$aaa_multicrafting_message",
			targetType = TutorialTargetType.CraftAmountInput
		}
	};

	private void OnEnable()
	{
		Canvas canvas = base.transform.parent.GetComponent<Canvas>();
		if (canvas == null)
		{
			GameObject obj = new GameObject("TutorialOverlayCanvas");
			canvas = obj.AddComponent<Canvas>();
			canvas.renderMode = RenderMode.ScreenSpaceOverlay;
			obj.AddComponent<CanvasScaler>();
			obj.AddComponent<GraphicRaycaster>();
			canvas.sortingOrder = 99999;
		}
		GameObject gameObject = new GameObject("TutorialOverlayImage");
		gameObject.transform.SetParent(canvas.transform, worldPositionStays: false);
		overlayImage = gameObject.AddComponent<Image>();
		RectTransform component = gameObject.GetComponent<RectTransform>();
		component.anchorMin = Vector2.zero;
		component.anchorMax = Vector2.one;
		component.offsetMin = Vector2.zero;
		component.offsetMax = Vector2.zero;
		overlayMaterial = new Material(BatchCraftSettings.overlayShader);
		overlayMaterial.SetColor("_Color", overlayColor);
		overlayImage.material = overlayMaterial;
		overlayImage.raycastTarget = false;
		instance = this;
		CreateTutorialTextPanel(canvas.transform);
		overlayImage.enabled = false;
		tutorialTextPanel.SetActive(value: false);
	}

	private void UpdateHole()
	{
		if (!InventoryGui.IsVisible())
		{
			overlayImage.enabled = false;
			return;
		}
		Rect worldRect = UiFinder.GetWorldRect(targetUIElement);
		bool flag = worldRect.width > 1f && worldRect.height > 1f;
		overlayImage.enabled = flag;
		if (flag)
		{
			float num = Screen.width;
			float num2 = Screen.height;
			Vector2 vector = new Vector2(worldRect.xMin / num, worldRect.yMin / num2);
			Vector2 vector2 = new Vector2(worldRect.xMax / num, worldRect.yMax / num2);
			Vector2 vector3 = (vector + vector2) * 0.5f;
			Vector2 vector4 = vector2 - vector;
			vector4.x = Mathf.Clamp01(vector4.x);
			vector4.y = Mathf.Clamp01(vector4.y);
			vector3.x = Mathf.Clamp01(vector3.x);
			vector3.y = Mathf.Clamp01(vector3.y);
			overlayMaterial.SetVector("_HoleRect", new Vector4(vector3.x, vector3.y, vector4.x, vector4.y));
		}
	}

	private void CreateTutorialTextPanel(Transform canvasTransform)
	{
		tutorialTextPanel = new GameObject("TutorialTextPanel", typeof(RectTransform), typeof(Image));
		tutorialTextPanel.transform.SetParent(canvasTransform, worldPositionStays: false);
		tutorialTextPanel.GetComponent<Image>().color = new Color(0.1f, 0.08f, 0.06f, 0.95f);
		tutorialTextPanel.transform.SetParent(canvasTransform, worldPositionStays: false);
		tutorialTextPanel.transform.SetAsLastSibling();
		if (!tutorialTextPanel.GetComponent<GraphicRaycaster>())
		{
			tutorialTextPanel.AddComponent<GraphicRaycaster>();
		}
		RectTransform component = tutorialTextPanel.GetComponent<RectTransform>();
		component.anchorMin = new Vector2(0.25f, 0.08f);
		component.anchorMax = new Vector2(0.75f, 0.32f);
		component.offsetMin = Vector2.zero;
		component.offsetMax = Vector2.zero;
		VerticalLayoutGroup verticalLayoutGroup = tutorialTextPanel.GetComponent<VerticalLayoutGroup>();
		if (!verticalLayoutGroup)
		{
			verticalLayoutGroup = tutorialTextPanel.AddComponent<VerticalLayoutGroup>();
		}
		verticalLayoutGroup.spacing = 8f;
		verticalLayoutGroup.padding = new RectOffset(20, 20, 16, 16);
		verticalLayoutGroup.childControlWidth = true;
		verticalLayoutGroup.childControlHeight = true;
		verticalLayoutGroup.childAlignment = TextAnchor.MiddleCenter;
		CreateTutorialText("TitleText", "", 20, FontStyles.Bold, new Color(1f, 0.85f, 0.5f));
		CreateTutorialText("DescriptionText", "", 16, FontStyles.Normal, new Color(0.9f, 0.88f, 0.82f));
		GameObject gameObject = new GameObject("ButtonContainer", typeof(RectTransform), typeof(HorizontalLayoutGroup));
		gameObject.transform.SetParent(tutorialTextPanel.transform, worldPositionStays: false);
		HorizontalLayoutGroup component2 = gameObject.GetComponent<HorizontalLayoutGroup>();
		component2.spacing = 12f;
		component2.childAlignment = TextAnchor.MiddleCenter;
		component2.childControlWidth = false;
		component2.childControlHeight = false;
		CreateVanillaButton(gameObject.transform, "PrevButton", "$aaa_btn_prev", delegate
		{
			PreviousStep();
		});
		CreateVanillaButton(gameObject.transform, "NextButton", "$aaa_btn_next", delegate
		{
			NextStep();
		});
		CreateVanillaButton(gameObject.transform, "SkipButton", "$aaa_btn_skip", delegate
		{
			EndTutorial(skipped: true);
		});
		CreateTutorialText("StepCounter", "", 13, FontStyles.Normal, new Color(0.6f, 0.55f, 0.45f));
	}

	private void CreateVanillaButton(Transform parent, string name, string text, Action onClick)
	{
		Button button = InventoryGui.instance?.m_craftButton;
		if (!(button == null))
		{
			GameObject gameObject = UnityEngine.Object.Instantiate(button.gameObject, parent);
			gameObject.name = name;
			if (gameObject.TryGetComponent<MaxCraftAmount>(out var component))
			{
				UnityEngine.Object.DestroyImmediate(component);
			}
			Transform transform = gameObject.transform.Find("AAAMaxCraftAmountText");
			if ((bool)transform)
			{
				UnityEngine.Object.DestroyImmediate(transform.gameObject);
			}
			if (gameObject.TryGetComponent<UIGamePad>(out var component2))
			{
				UnityEngine.Object.Destroy(component2);
			}
			LayoutGroup[] components = gameObject.GetComponents<LayoutGroup>();
			for (int i = 0; i < components.Length; i++)
			{
				UnityEngine.Object.Destroy(components[i]);
			}
			ContentSizeFitter component3 = gameObject.GetComponent<ContentSizeFitter>();
			if ((bool)component3)
			{
				UnityEngine.Object.Destroy(component3);
			}
			Button component4 = gameObject.GetComponent<Button>();
			component4.onClick.RemoveAllListeners();
			component4.onClick.AddListener(delegate
			{
				onClick?.Invoke();
			});
			gameObject.GetComponent<RectTransform>().sizeDelta = new Vector2(90f, 35f);
			TMP_Text componentInChildren = gameObject.GetComponentInChildren<TMP_Text>();
			if ((bool)componentInChildren)
			{
				componentInChildren.text = Localization.instance.Localize(text);
				componentInChildren.fontSize = 14f;
			}
		}
	}

	private void CreateTutorialText(string name, string text, int fontSize, FontStyles fontStyle, Color color)
	{
		GameObject obj = new GameObject(name, typeof(RectTransform));
		obj.transform.SetParent(tutorialTextPanel.transform, worldPositionStays: false);
		obj.SetActive(value: false);
		TextMeshProUGUI textMeshProUGUI = obj.AddComponent<TextMeshProUGUI>();
		textMeshProUGUI.text = text;
		if (InventoryGui.instance != null)
		{
			textMeshProUGUI.font = InventoryGui.instance.m_armor.font;
		}
		else
		{
			textMeshProUGUI.font = ResolveSafeFont() ?? TMP_Settings.defaultFontAsset;
			if (textMeshProUGUI.font == null)
			{
				BatchCraftSettings.Log.LogWarning("Warning: No TMP font available for tutorial text!");
				textMeshProUGUI.font = TMP_Settings.defaultFontAsset;
			}
		}
		textMeshProUGUI.fontSize = fontSize;
		textMeshProUGUI.fontStyle = fontStyle;
		textMeshProUGUI.color = color;
		textMeshProUGUI.alignment = TextAlignmentOptions.TopLeft;
		textMeshProUGUI.raycastTarget = false;
		textMeshProUGUI.textWrappingMode = TextWrappingModes.Normal;
		textMeshProUGUI.gameObject.SetActive(value: true);
	}

	private static TMP_FontAsset ResolveSafeFont()
	{
		InventoryGui inventoryGui = InventoryGui.instance;
		if (inventoryGui != null && (bool)inventoryGui.m_armor && (bool)inventoryGui.m_armor.font)
		{
			return inventoryGui.m_armor.font;
		}
		if ((bool)TMP_Settings.defaultFontAsset)
		{
			return TMP_Settings.defaultFontAsset;
		}
		return Resources.FindObjectsOfTypeAll<TMP_FontAsset>().FirstOrDefault();
	}

	public static void StartCraftingTutorial()
	{
		if (!(instance == null) && PlayerPrefs.GetInt(TutorialKey, 0) != 1)
		{
			instance.StartTutorial();
		}
	}

	public static void StartCraftingTutorialForced()
	{
		if (!(instance == null))
		{
			instance.StartTutorial();
		}
	}

	private void StartTutorial()
	{
		currentStep = 0;
		tutorialActive = true;
		UpdateTutorialStep();
	}

	private void UpdateTutorialStep()
	{
		if (currentStep >= tutorialSteps.Length)
		{
			return;
		}
		TutorialStep tutorialStep = tutorialSteps[currentStep];
		SetTargetForStep(tutorialStep.targetType);
		Transform transform = tutorialTextPanel.transform.Find("TitleText");
		if (transform != null)
		{
			transform.GetComponent<TextMeshProUGUI>().text = Localization.instance.Localize(tutorialStep.title);
		}
		Transform transform2 = tutorialTextPanel.transform.Find("DescriptionText");
		if (transform2 != null)
		{
			transform2.GetComponent<TextMeshProUGUI>().text = Localization.instance.Localize(tutorialStep.description);
		}
		Transform transform3 = tutorialTextPanel.transform.Find("StepCounter");
		if (transform3 != null)
		{
			transform3.GetComponent<TextMeshProUGUI>().text = string.Format(Localization.instance.Localize("$aaa_stepcounter"), currentStep + 1, tutorialSteps.Length);
		}
		Transform transform4 = tutorialTextPanel.transform.Find("ButtonContainer");
		if (transform4 != null)
		{
			Transform transform5 = transform4.Find("PrevButton");
			if (transform5 != null)
			{
				transform5.GetComponent<Button>().interactable = currentStep > 0;
			}
		}
		UpdateHole();
		overlayImage.enabled = true;
		tutorialTextPanel.SetActive(value: true);
	}

	private void SetTargetForStep(TutorialTargetType targetType)
	{
		RectTransform rectTransform = null;
		switch (targetType)
		{
		case TutorialTargetType.CraftingPanel:
			rectTransform = UiFinder.TryMany("_GameMain/LoadingGUI/PixelFix/IngameGui/Inventory_screen/root/Crafting/", "Crafting");
			break;
		case TutorialTargetType.RecipeTrackerIcon:
			rectTransform = (InventoryGui.instance ? (InventoryGui.instance.m_recipeIcon.transform as RectTransform) : UiFinder.TryMany("_GameMain/LoadingGUI/PixelFix/IngameGui/Inventory_screen/root/Crafting/Decription/_GameMain/LoadingGUI/PixelFix/IngameGui/Inventory_screen/root/Crafting/Decription/Icon"));
			break;
		case TutorialTargetType.AdvFilters:
			if ((bool)FavoriteManager._rightFilterRow)
			{
				rectTransform = FavoriteManager._rightFilterRow.GetComponent<RectTransform>();
			}
			if (!rectTransform)
			{
				rectTransform = UiFinder.TryMany("AAA_FilterRow");
			}
			break;
		case TutorialTargetType.CraftAmountInput:
			rectTransform = UiFinder.TryMany("AAA_AmountInput");
			break;
		case TutorialTargetType.CraftAmountMinus:
			rectTransform = UiFinder.TryMany("AAA_AmountMinus");
			break;
		case TutorialTargetType.CraftAmountPlus:
			rectTransform = UiFinder.TryMany("AAA_AmountPlus");
			break;
		case TutorialTargetType.MaxAmountText:
			rectTransform = UiFinder.TryMany("AAAMaxCraftAmountText");
			if (!rectTransform && (bool)InventoryGui.instance && (bool)InventoryGui.instance.m_craftButton)
			{
				rectTransform = InventoryGui.instance.m_craftButton.GetComponent<RectTransform>();
			}
			break;
		case TutorialTargetType.Grid:
			rectTransform = UiFinder.TryMany("RecipeList/Recipes", "_GameMain/LoadingGUI/PixelFix/IngameGui/Inventory_screen/root/Crafting/RecipeList/Recipes");
			break;
		case TutorialTargetType.FilterRow:
			rectTransform = UiFinder.TryMany("AAA_FilterRow");
			break;
		case TutorialTargetType.SearchAndPagination:
			if ((bool)PaginatorPatches.CraftingWindowPaginator)
			{
				rectTransform = PaginatorPatches.CraftingWindowPaginator.GetComponent<RectTransform>();
			}
			if (!rectTransform)
			{
				rectTransform = UiFinder.TryMany("Pagination_Horizontal(Clone)", "Pagination_Horizontal");
			}
			break;
		}
		targetUIElement = rectTransform;
	}

	private void NextStep()
	{
		currentStep++;
		if (currentStep >= tutorialSteps.Length)
		{
			EndTutorial(skipped: false);
		}
		else
		{
			UpdateTutorialStep();
		}
	}

	private void PreviousStep()
	{
		if (currentStep > 0)
		{
			currentStep--;
			UpdateTutorialStep();
		}
	}

	private void EndTutorial(bool skipped)
	{
		tutorialActive = false;
		overlayImage.enabled = false;
		tutorialTextPanel.SetActive(value: false);
		Time.timeScale = 1f;
		PlayerPrefs.SetInt(TutorialKey, 1);
		PlayerPrefs.Save();
	}

	private void Update()
	{
		if (tutorialActive)
		{
			if (Input.GetKeyDown(KeyCode.Escape))
			{
				EndTutorial(skipped: true);
			}
			if (currentStep < tutorialSteps.Length)
			{
				UpdateHole();
			}
		}
	}

	public static void ResetTutorial()
	{
		PlayerPrefs.SetInt(TutorialKey, 0);
	}
}
public sealed class VariantTag : MonoBehaviour
{
	public int Variant;
}
[HarmonyPatch(typeof(ObjectDB), "Awake")]
internal static class AddVariantsToObjectDBAwakePatch
{
	[HarmonyPriority(0)]
	private static void Postfix(ObjectDB __instance)
	{
		List<GameObject> items = __instance.m_items;
		if (items == null || __instance.m_recipes == null)
		{
			return;
		}
		List<Recipe> list = new List<Recipe>();
		foreach (GameObject item in items)
		{
			ItemDrop drop = (item ? item.GetComponent<ItemDrop>() : null);
			ItemDrop.ItemData.SharedData sharedData = ((!drop) ? null : drop.m_itemData?.m_shared);
			if (sharedData == null)
			{
				continue;
			}
			int variants = sharedData.m_variants;
			if (variants <= 1)
			{
				continue;
			}
			Recipe recipe = __instance.m_recipes.FirstOrDefault(delegate(Recipe r)
			{
				if ((bool)r && r.m_item == drop && !r.m_noCraftOnlyUpgrade)
				{
					Piece.Requirement[] resources = r.m_resources;
					if (resources != null)
					{
						return resources.Length > 0;
					}
					return false;
				}
				return false;
			});
			if (!recipe || recipe.m_item == null || recipe.m_item.m_itemData.GetIcon() == null || recipe.m_item.m_itemData == null || recipe.m_item.m_itemData.m_shared == null)
			{
				continue;
			}
			for (int num = 1; num < variants; num++)
			{
				Sprite[] array = recipe.m_item?.m_itemData?.m_shared?.m_icons;
				if (array != null && num < array.Length && array[num] != null)
				{
					CreateVariantRecipe(recipe, num, out Recipe clone);
					list.Add(clone);
				}
			}
		}
		if (list.Count > 0)
		{
			list.Sort(delegate(Recipe a, Recipe b)
			{
				Utilities.Utilities.TryGetVariantFromRecipeName(a.name, out var variant);
				Utilities.Utilities.TryGetVariantFromRecipeName(b.name, out var variant2);
				return variant.CompareTo(variant2);
			});
			__instance.m_recipes.AddRange(list);
			__instance.UpdateRegisters();
		}
	}

	public static void CreateVariantRecipe(Recipe recipe, int variant, out Recipe clone)
	{
		clone = UnityEngine.Object.Instantiate(recipe);
		clone.name = $"{recipe.name}_var{variant}";
	}
}
[HarmonyPatch(typeof(InventoryGui), "SetRecipe")]
internal static class SetRecipe_ApplyVariantFromName
{
	private static void Postfix(InventoryGui __instance, int index, ref bool center)
	{
		if (index < 0 || index >= __instance.m_availableRecipes.Count)
		{
			return;
		}
		Recipe recipe = __instance.m_availableRecipes[index].Recipe;
		if (!recipe || !Utilities.Utilities.TryGetVariantFromRecipeName(recipe.name, out var variant))
		{
			return;
		}
		__instance.m_selectedVariant = variant;
		TMP_Text recipeName = __instance.m_recipeName;
		if ((bool)recipeName)
		{
			string text = recipeName.text;
			int num = text.IndexOf(" #", StringComparison.Ordinal);
			if (num >= 0)
			{
				text = text.Substring(0, num);
			}
			recipeName.text = $"{text} #{variant + 1}";
		}
		if ((bool)DescriptionExpander.scrollRect)
		{
			DescriptionExpander.scrollRect.verticalNormalizedPosition = 1f;
		}
		center = false;
	}
}
[HarmonyPatch(typeof(InventoryGui), "AddRecipeToList")]
internal static class AddRecipeToList_VariantIcon
{
	[ThreadStatic]
	private static int _prevCount;

	[ThreadStatic]
	private static bool _wasCraftTab;

	private static bool Prefix(InventoryGui __instance, Player player, Recipe recipe, ItemDrop.ItemData item, bool canCraft)
	{
		_wasCraftTab = __instance.InCraftTab();
		_prevCount = __instance.m_availableRecipes?.Count ?? 0;
		if (!_wasCraftTab && item != null && Utilities.Utilities.TryGetVariantFromRecipeName(recipe.name, out var _))
		{
			return false;
		}
		return true;
	}

	private static void Postfix(InventoryGui __instance, Player player, Recipe recipe, ItemDrop.ItemData item, bool canCraft)
	{
		List<InventoryGui.RecipeDataPair> availableRecipes = __instance.m_availableRecipes;
		if (availableRecipes == null || availableRecipes.Count == 0)
		{
			return;
		}
		int prevCount = _prevCount;
		if (prevCount < 0 || prevCount >= availableRecipes.Count)
		{
			return;
		}
		InventoryGui.RecipeDataPair recipeDataPair = availableRecipes[prevCount];
		if (!recipeDataPair.Recipe || recipeDataPair.Recipe != recipe)
		{
			bool flag = false;
			for (int num = availableRecipes.Count - 1; num >= 0; num--)
			{
				if (availableRecipes[num].Recipe == recipe)
				{
					recipeDataPair = availableRecipes[num];
					prevCount = num;
					flag = true;
					break;
				}
			}
			if (!flag)
			{
				return;
			}
		}
		GameObject interfaceElement = recipeDataPair.InterfaceElement;
		if (!interfaceElement)
		{
			return;
		}
		Transform transform = interfaceElement.transform.Find("icon");
		if (!transform)
		{
			return;
		}
		Image component = transform.GetComponent<Image>();
		if (!component)
		{
			return;
		}
		int variant = 0;
		Sprite[] array = null;
		if (_wasCraftTab)
		{
			if (!Utilities.Utilities.TryGetVariantFromRecipeName(recipe.name, out variant))
			{
				return;
			}
			array = ((!recipe.m_item) ? null : recipe.m_item.m_itemData?.m_shared)?.m_icons;
		}
		else
		{
			if (item == null)
			{
				return;
			}
			array = item.m_shared?.m_icons;
			variant = Mathf.Clamp(item.m_variant, 0, ((array == null) ? 1 : array.Length) - 1);
		}
		if (array == null || variant < 0 || variant >= array.Length || array[variant] == null)
		{
			return;
		}
		component.sprite = array[variant];
		(interfaceElement.GetComponent<VariantTag>() ?? interfaceElement.AddComponent<VariantTag>()).Variant = variant;
		Transform transform2 = interfaceElement.transform.Find("name");
		if (!transform2)
		{
			return;
		}
		TextMeshProUGUI component2 = transform2.GetComponent<TextMeshProUGUI>();
		if ((bool)component2)
		{
			string text = component2.text;
			int num2 = text.IndexOf(" #", StringComparison.Ordinal);
			if (num2 >= 0)
			{
				text = text.Substring(0, num2);
			}
			component2.text = $"{text} #{variant + 1}";
		}
	}
}
public static class RecipeNameHelper
{
	private static readonly Regex TagRegex = new Regex("<.*?>", RegexOptions.Compiled);

	public static string GetCleanName(Recipe r)
	{
		string text = r?.m_item?.m_itemData?.m_shared?.m_name ?? "";
		if (string.IsNullOrWhiteSpace(text))
		{
			return "";
		}
		return Regex.Replace(new string((from c in TagRegex.Replace(text, "").Replace("$", "").Normalize(NormalizationForm.FormKD)
			where !char.IsControl(c)
			select c).ToArray()), "\\s+", " ").Trim().ToLowerInvariant();
	}

	public static string CleanString(string raw)
	{
		if (string.IsNullOrWhiteSpace(raw))
		{
			return "";
		}
		return Regex.Replace(new string((from c in TagRegex.Replace(raw, "").Normalize(NormalizationForm.FormKD)
			where !char.IsControl(c)
			select c).ToArray()), "\\s+", " ").Trim().ToLowerInvariant();
	}
}
internal static class UiFinder
{
	public static bool TryFindRect(string pathOrName, out RectTransform rt)
	{
		rt = null;
		GameObject gameObject = GameObject.Find(pathOrName);
		if ((bool)gameObject && gameObject.TryGetComponent<RectTransform>(out rt))
		{
			return true;
		}
		if ((bool)gameObject)
		{
			rt = gameObject.GetComponent<RectTransform>();
			if ((bool)rt)
			{
				return true;
			}
		}
		RectTransform[] source = Resources.FindObjectsOfTypeAll<RectTransform>();
		rt = source.FirstOrDefault((RectTransform r) => (bool)r && r.name == pathOrName);
		return rt != null;
	}

	public static RectTransform TryMany(params string[] candidates)
	{
		for (int i = 0; i < candidates.Length; i++)
		{
			if (TryFindRect(candidates[i], out RectTransform rt))
			{
				return rt;
			}
		}
		return null;
	}

	public static Rect GetWorldRect(RectTransform target)
	{
		if (!target)
		{
			return Rect.zero;
		}
		Vector3[] array = new Vector3[4];
		target.GetWorldCorners(array);
		float xmin = Mathf.Min(Mathf.Min(array[0].x, array[1].x), Mathf.Min(array[2].x, array[3].x));
		float xmax = Mathf.Max(Mathf.Max(array[0].x, array[1].x), Mathf.Max(array[2].x, array[3].x));
		float ymin = Mathf.Min(Mathf.Min(array[0].y, array[1].y), Mathf.Min(array[2].y, array[3].y));
		float ymax = Mathf.Max(Mathf.Max(array[0].y, array[1].y), Mathf.Max(array[2].y, array[3].y));
		return Rect.MinMaxRect(xmin, ymin, xmax, ymax);
	}
}
