using System;
using System.Collections.Generic;
using Auga;
using EpicLoot_UnityLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EpicLoot.CraftingV2;

public static class EnchantingUIAugaFixup
{
	private static readonly HashSet<GameObject> _hasBeenFixedUp = new HashSet<GameObject>();

	public static void AugaFixup(EnchantingTableUI ui)
	{
		if (!EpicLoot.HasAuga || _hasBeenFixedUp.Contains(ui.gameObject))
		{
			return;
		}
		EpicLootAuga.ReplaceBackground(ui.Root, withCornerDecoration: true);
		foreach (TabHandler.Tab tab in ui.TabHandler.m_tabs)
		{
			Button button = EpicLootAuga.ReplaceVerticalLargeTab(tab.m_button);
			tab.m_button = button;
		}
		EnchantingTableUIPanelBase[] panels = ui.Panels;
		foreach (EnchantingTableUIPanelBase enchantingTableUIPanelBase in panels)
		{
			EpicLootAuga.FixFonts(enchantingTableUIPanelBase.gameObject);
			Tuple<GameObject, GameObject> tuple = Auga.API.Divider_CreateLarge(enchantingTableUIPanelBase.transform, "TitleDivider");
			if (tuple != null)
			{
				RectTransform rectTransform = (RectTransform)tuple.Item1.transform;
				rectTransform.SetSiblingIndex(0);
				rectTransform.anchoredPosition = new Vector2(0f, 295f);
				rectTransform.sizeDelta = new Vector2(910f, 40f);
				UnityEngine.Object.Destroy(tuple.Item2.GetComponent<ContentSizeFitter>());
				((RectTransform)tuple.Item2.transform).SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, 300f);
			}
			enchantingTableUIPanelBase.ReplaceMainButton(EpicLootAuga.ReplaceButtonFancy(enchantingTableUIPanelBase.MainButton, icon: false, keepListeners: true));
			if (enchantingTableUIPanelBase.AvailableItems != null)
			{
				AugaFixupMultiselectPrefab(enchantingTableUIPanelBase.AvailableItems.ElementPrefab.gameObject);
			}
			MultiSelectItemListElement[] componentsInChildren = enchantingTableUIPanelBase.GetComponentsInChildren<MultiSelectItemListElement>();
			for (int j = 0; j < componentsInChildren.Length; j++)
			{
				AugaFixupMultiselectPrefab(componentsInChildren[j].gameObject);
			}
			RectTransform rectTransform2 = (RectTransform)enchantingTableUIPanelBase.transform.Find("GamepadHints/BottomRow");
			if ((bool)rectTransform2)
			{
				rectTransform2.anchoredPosition = new Vector2(rectTransform2.anchoredPosition.x, 8f);
			}
			Scrollbar[] componentsInChildren2 = enchantingTableUIPanelBase.GetComponentsInChildren<Scrollbar>();
			for (int j = 0; j < componentsInChildren2.Length; j++)
			{
				EpicLootAuga.FixupScrollbar(componentsInChildren2[j]);
			}
			if (enchantingTableUIPanelBase is SacrificeUI sacrificeUI)
			{
				AugaFixupMultiselectPrefab(sacrificeUI.SacrificeProducts.ElementPrefab.gameObject);
			}
			else if (enchantingTableUIPanelBase is ConvertUI convertUI)
			{
				AugaFixupMultiselectPrefab(convertUI.Products.ElementPrefab.gameObject);
				AugaFixupMultiselectPrefab(convertUI.CostList.ElementPrefab.gameObject);
				foreach (Toggle modeButton in convertUI.ModeButtons)
				{
					AugaFixupModeSelectButton(modeButton);
				}
				RectTransform rectTransform3 = (RectTransform)convertUI.ModeButtons[0].transform.parent;
				rectTransform3.anchoredPosition = new Vector2(-20f, rectTransform3.anchoredPosition.y);
			}
			else if (enchantingTableUIPanelBase is EnchantUI enchantUI)
			{
				AugaFixupMultiselectPrefab(enchantUI.CostList.ElementPrefab.gameObject);
				foreach (Toggle rarityButton in enchantUI.RarityButtons)
				{
					AugaFixupRaritySelectButton(rarityButton);
				}
			}
			else if (enchantingTableUIPanelBase is AugmentUI augmentUI)
			{
				AugaFixupMultiselectPrefab(augmentUI.CostList.ElementPrefab.gameObject);
			}
			else if (enchantingTableUIPanelBase is StashUI stashUI)
			{
				AugaFixupMultiselectPrefab(stashUI.MaterialsList.ElementPrefab.gameObject);
				AugaFixupMultiselectPrefab(stashUI.ShardstonesList.ElementPrefab.gameObject);
				if (stashUI.TakeAllMaterialsButton != null)
				{
					stashUI.TakeAllMaterialsButton = EpicLootAuga.ReplaceButton(stashUI.TakeAllMaterialsButton, icon: false, keepListeners: true);
				}
				if (stashUI.TakeAllShardstonesButton != null)
				{
					stashUI.TakeAllShardstonesButton = EpicLootAuga.ReplaceButton(stashUI.TakeAllShardstonesButton, icon: false, keepListeners: true);
				}
			}
		}
		_hasBeenFixedUp.Add(ui.gameObject);
	}

	public static void AugaFixupMultiselectPrefab(GameObject prefab)
	{
		if (EpicLoot.HasAuga && !_hasBeenFixedUp.Contains(prefab))
		{
			EpicLootAuga.FixItemBG(prefab);
			EpicLootAuga.FixListElementColors(prefab);
			EpicLootAuga.FixFonts(prefab);
			_hasBeenFixedUp.Add(prefab);
		}
	}

	public static void AugaFixupModeSelectButton(Toggle modeButton)
	{
		Button button = ReplaceToggleWithAugaButton(modeButton);
		if (!(button == null))
		{
			RectTransform rectTransform = (RectTransform)button.transform;
			rectTransform.anchoredPosition = new Vector2(34f, 0f);
			rectTransform.sizeDelta = new Vector2(0f, -10f);
		}
	}

	public static void AugaFixupRaritySelectButton(Toggle rarityButton)
	{
		Graphic oldGraphic = rarityButton.transform.Find("Text")?.GetComponent<Graphic>();
		Button button = ReplaceToggleWithAugaButton(rarityButton);
		if (!(button == null))
		{
			RectTransform rectTransform = (RectTransform)button.transform;
			rectTransform.anchoredPosition = Vector2.zero;
			rectTransform.sizeDelta = Vector2.zero;
			SetRarityColor component = rarityButton.GetComponent<SetRarityColor>();
			TMP_Text componentInChildren = button.GetComponentInChildren<TMP_Text>();
			if (component != null && componentInChildren != null)
			{
				Auga.API.Button_OverrideTextColor(button, componentInChildren.color);
				component.ReplaceGraphic(oldGraphic, componentInChildren);
			}
			Image image = rarityButton.transform.Find("Border")?.GetComponent<Image>();
			GameObject gameObject = EpicLoot.LoadAsset<GameObject>("ButtonFocusAuga");
			Image image2 = ((gameObject != null) ? gameObject.GetComponent<Image>() : null);
			if (image != null && image2 != null)
			{
				image.raycastTarget = false;
				image.sprite = image2.sprite;
				image.pixelsPerUnitMultiplier = image2.pixelsPerUnitMultiplier;
			}
		}
	}

	private static Button ReplaceToggleWithAugaButton(Toggle toggle)
	{
		Transform transform = toggle.transform.Find("Text");
		string labelText = ((transform != null) ? EpicLootAuga.GetLabel(transform) : string.Empty);
		Button button = Auga.API.MediumButton_Create(toggle.transform, toggle.name, labelText);
		if (button == null)
		{
			return null;
		}
		Image component = toggle.GetComponent<Image>();
		if (component != null)
		{
			UnityEngine.Object.Destroy(component);
		}
		toggle.toggleTransition = Toggle.ToggleTransition.None;
		button.transform.SetSiblingIndex(0);
		if (transform != null)
		{
			UnityEngine.Object.Destroy(transform.gameObject);
		}
		RectTransform rectTransform = (RectTransform)button.transform;
		rectTransform.anchorMin = Vector2.zero;
		rectTransform.anchorMax = Vector2.one;
		button.onClick = new Button.ButtonClickedEvent();
		button.onClick.AddListener(() =>
		{
			toggle.OnSubmit(null);
		});
		UnityEngine.Object.Destroy(button.GetComponent<ButtonSfx>());
		UnityEngine.Object.Destroy(button.GetComponent<UITooltip>());
		return button;
	}
}
