using System;
using System.Collections.Generic;
using Auga;
using Common;
using EpicLoot.Compendium;
using EpicLoot_UnityLib;
using Jotunn.Managers;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore;
using UnityEngine.UI;

namespace EpicLoot.Crafting;

public class AugmentHelper
{
	public class AugmentRecipe
	{
		public ItemDrop.ItemData FromItem;

		public int EffectIndex = -1;
	}

	public static AugmentChoiceDialog CreateAugmentChoiceDialog(bool useEnchantingUpgrades)
	{
		int num = 3;
		if (useEnchantingUpgrades && (bool)EnchantingTableUI.instance && (bool)EnchantingTableUI.instance.SourceTable)
		{
			Tuple<float, float> featureCurrentValue = EnchantingTableUI.instance.SourceTable.GetFeatureCurrentValue(EnchantingFeature.Augment);
			if (!float.IsNaN(featureCurrentValue.Item1))
			{
				num = (int)featureCurrentValue.Item1 + 1;
			}
		}
		InventoryGui instance = InventoryGui.instance;
		AugmentChoiceDialog augmentChoiceDialog = (EpicLoot.HasAuga ? CreateAugaAugmentChoiceDialog(num) : null);
		if (augmentChoiceDialog != null)
		{
			return augmentChoiceDialog;
		}
		float num2 = 550f;
		if (num > 3)
		{
			int num3 = num - 3;
			num2 += (float)(num3 * 45);
		}
		augmentChoiceDialog = CreateDialog<AugmentChoiceDialog>(instance, "AugmentChoiceDialog", num2);
		RectTransform rectTransform = augmentChoiceDialog.gameObject.transform.Find("Frame").gameObject.RectTransform();
		augmentChoiceDialog.MagicBG = UnityEngine.Object.Instantiate(instance.m_recipeIcon, rectTransform);
		augmentChoiceDialog.MagicBG.name = "MagicItemBG";
		augmentChoiceDialog.MagicBG.sprite = EpicLoot.GetMagicItemBgSprite();
		augmentChoiceDialog.MagicBG.color = Color.white;
		augmentChoiceDialog.NameText = UnityEngine.Object.Instantiate(instance.m_recipeName, rectTransform);
		augmentChoiceDialog.Description = UnityEngine.Object.Instantiate(instance.m_recipeDecription, rectTransform);
		augmentChoiceDialog.Description.rectTransform.anchoredPosition += new Vector2(0f, -47f);
		augmentChoiceDialog.Description.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 340f);
		augmentChoiceDialog.Icon = UnityEngine.Object.Instantiate(instance.m_recipeIcon, rectTransform);
		RectTransform rectTransform2 = (RectTransform)CraftSuccessDialog.ConvertToScrollingDescription(augmentChoiceDialog.Description, rectTransform).transform;
		rectTransform2.SetSiblingIndex(1);
		rectTransform2.anchorMin = new Vector2(0f, 0f);
		rectTransform2.anchorMax = new Vector2(1f, 1f);
		rectTransform2.pivot = new Vector2(0.5f, 0.5f);
		rectTransform2.anchoredPosition = new Vector2(0f, 50f);
		rectTransform2.sizeDelta = new Vector2(-20f, -300f);
		rectTransform2.SetInsetAndSizeFromParentEdge(RectTransform.Edge.Top, 74f, 300f);
		UnityEngine.Object.Destroy(augmentChoiceDialog.gameObject.GetComponentInChildren<Button>().gameObject);
		for (int i = 0; i < num; i++)
		{
			Button component = GUIManager.Instance.CreateButton("Augment", rectTransform.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 55 + (num - 1 - i) * 45), 300f, 40f).GetComponent<Button>();
			component.interactable = true;
			ConvertLabelToTmp(component);
			GameObject gameObject = UnityEngine.Object.Instantiate(EpicLoot.LoadAsset<GameObject>("ButtonFocus"), component.transform);
			gameObject.SetActive(value: false);
			gameObject.name = "ButtonFocus";
			RectTransform rectTransform3 = component.gameObject.RectTransform();
			rectTransform3.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, 300f);
			rectTransform3.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 40f);
			augmentChoiceDialog.EffectChoiceButtons.Add(component);
		}
		return augmentChoiceDialog;
	}

	private static AugmentChoiceDialog CreateAugaAugmentChoiceDialog(int augmentChoices)
	{
		GameObject gameObject = Auga.API.Workbench_CreateNewResultsPanel();
		if (gameObject == null)
		{
			return null;
		}
		gameObject.SetActive(value: false);
		gameObject.name = "AugmentChoiceDialog";
		if (EnchantingTableUI.instance != null)
		{
			gameObject.transform.SetParent(EnchantingTableUI.instance.transform, worldPositionStays: false);
		}
		AugmentChoiceDialog augmentChoiceDialog = gameObject.AddComponent<AugmentChoiceDialog>();
		augmentChoiceDialog.IsAugaPanel = true;
		augmentChoiceDialog.NameText = gameObject.transform.Find("Topic")?.GetComponent<TMP_Text>();
		Transform transform = gameObject.transform.Find("CloseButton");
		if (transform != null)
		{
			UnityEngine.Object.Destroy(transform.gameObject);
		}
		float num = 360f;
		float num2 = -220f;
		if (augmentChoices > 3)
		{
			int num3 = augmentChoices - 3;
			num -= (float)(num3 * 40);
			num2 += (float)(num3 * 40);
		}
		if (gameObject.transform.Find("TooltipScrollContainer") is RectTransform rectTransform)
		{
			rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, num);
		}
		if (gameObject.transform.Find("ScrollBar") is RectTransform rectTransform2)
		{
			rectTransform2.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, num);
		}
		for (int i = 0; i < augmentChoices; i++)
		{
			Button button = Auga.API.MediumButton_Create(gameObject.transform, $"AugmentButton{i}", string.Empty);
			if (button == null)
			{
				UnityEngine.Object.Destroy(gameObject);
				return null;
			}
			Auga.API.Button_SetTextColors(button, Color.white, Color.white, Color.white, Color.white, Color.white, Color.white);
			button.navigation = new Navigation
			{
				mode = Navigation.Mode.None
			};
			if (button.transform.Find("ButtonFocus") == null)
			{
				GameObject gameObject2 = UnityEngine.Object.Instantiate(EpicLoot.LoadAsset<GameObject>("ButtonFocusAuga"), button.transform);
				gameObject2.SetActive(value: false);
				gameObject2.name = "ButtonFocus";
			}
			RectTransform rectTransform3 = (RectTransform)button.transform;
			rectTransform3.anchoredPosition = new Vector2(0f, num2 - (float)(i * 40));
			rectTransform3.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, 295f);
			augmentChoiceDialog.EffectChoiceButtons.Add(button);
		}
		return augmentChoiceDialog;
	}

	private static void ConvertLabelToTmp(Button button)
	{
		GameObject gameObject = button.GetComponentInChildren<Text>(includeInactive: true).gameObject;
		BaseMeshEffect[] components = gameObject.GetComponents<BaseMeshEffect>();
		for (int i = 0; i < components.Length; i++)
		{
			UnityEngine.Object.DestroyImmediate(components[i]);
		}
		UnityEngine.Object.DestroyImmediate(gameObject.GetComponent<Text>());
		TextMeshProUGUI textMeshProUGUI = gameObject.AddComponent<TextMeshProUGUI>();
		MagicFontManager.Apply(textMeshProUGUI, MagicFontManager.TMP_FontOptions.AveriaSerifLibreOutline);
		textMeshProUGUI.fontStyle = FontStyles.Bold;
		textMeshProUGUI.alignment = TextAlignmentOptions.Center;
		textMeshProUGUI.textWrappingMode = TextWrappingModes.Normal;
		textMeshProUGUI.enableAutoSizing = true;
		textMeshProUGUI.fontSizeMin = 12f;
		textMeshProUGUI.fontSizeMax = 21f;
		textMeshProUGUI.fontSize = 21f;
		textMeshProUGUI.fontFeatures = new List<OTL_FeatureTag>(TMP_Settings.fontFeatures);
		textMeshProUGUI.margin = new Vector4(8f, 2f, 8f, 2f);
		textMeshProUGUI.overflowMode = TextOverflowModes.Truncate;
		textMeshProUGUI.raycastTarget = false;
		MagicTextShimmer.Ensure(textMeshProUGUI);
	}

	public static T CreateDialog<T>(InventoryGui inventoryGui, string name, float height = 550f) where T : Component
	{
		VariantDialog variantDialog = UnityEngine.Object.Instantiate(inventoryGui.m_variantDialog, inventoryGui.m_variantDialog.transform.parent);
		T val = variantDialog.gameObject.AddComponent<T>();
		UnityEngine.Object.Destroy(variantDialog);
		val.gameObject.name = name;
		RectTransform rectTransform = val.gameObject.transform.Find("VariantFrame").gameObject.RectTransform();
		rectTransform.gameObject.name = "Frame";
		for (int i = 1; i < rectTransform.transform.childCount; i++)
		{
			UnityEngine.Object.Destroy(rectTransform.transform.GetChild(i).gameObject);
		}
		rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, 380f);
		rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
		rectTransform.anchoredPosition += new Vector2(20f, -270f);
		return val;
	}

	public static List<MagicItemEffectDefinition> GetAvailableAugments(AugmentRecipe recipe, ItemDrop.ItemData item, MagicItem magicItem, ItemRarity rarity)
	{
		return MagicItemEffectDefinitions.GetAvailableEffects(item, item.GetMagicItem(), recipe.EffectIndex, checklootroll: true, checkaugment: true);
	}

	public static string GetAugmentSelectorText(MagicItem magicItem, int i, IReadOnlyList<MagicItemEffect> augmentableEffects, ItemRarity rarity)
	{
		string magicEffectPip = EpicLoot.GetMagicEffectPip(magicItem.IsEffectAugmented(i));
		bool flag = EnchantCostsHelper.EffectIsDeprecated(augmentableEffects[i].EffectType);
		string text = MagicEffectRarity.Decorate(augmentableEffects[i].EffectType, Localization.instance.Localize(MagicItem.GetEffectText(augmentableEffects[i], rarity, showRange: true, magicItem.LegendaryID)), allowAnimation: true);
		return magicEffectPip + " " + text + (flag ? " [<color=yellow>*" + EpicText.Word("mod_epicloot_augment_free") + "</color>]" : "");
	}

	public static List<KeyValuePair<ItemDrop, int>> GetAugmentCosts(ItemDrop.ItemData item, int recipeEffectIndex)
	{
		List<KeyValuePair<ItemDrop, int>> list = new List<KeyValuePair<ItemDrop, int>>();
		ItemRarity rarity = item.GetRarity();
		List<ItemAmountConfig> augmentCost = EnchantCostsHelper.GetAugmentCost(item, rarity, recipeEffectIndex);
		if (augmentCost == null)
		{
			return list;
		}
		foreach (ItemAmountConfig item2 in augmentCost)
		{
			GameObject itemPrefab = ObjectDB.instance.GetItemPrefab(item2.Item);
			if (itemPrefab == null)
			{
				EpicLoot.LogWarning("Tried to add unknown item (" + item2.Item + ") to augment cost for item (" + item.m_shared.m_name + ")");
				continue;
			}
			ItemDrop component = itemPrefab.GetComponent<ItemDrop>();
			if (component == null)
			{
				EpicLoot.LogWarning("Tried to add item without ItemDrop (" + item2.Item + ") to augment cost for item (" + item.m_shared.m_name + ")");
			}
			else
			{
				list.Add(new KeyValuePair<ItemDrop, int>(component, item2.Amount));
			}
		}
		return list;
	}
}
