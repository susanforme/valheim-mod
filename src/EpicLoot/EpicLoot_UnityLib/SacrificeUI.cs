using System;
using System.Collections.Generic;
using System.Linq;
using EpicLoot;
using EpicLoot.Compatibility;
using EpicLoot.Crafting;
using EpicLoot.CraftingV2;
using JetBrains.Annotations;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EpicLoot_UnityLib;

public class SacrificeUI : EnchantingTableUIPanelBase
{
	private enum SacrificeMode
	{
		Sacrifice,
		Identify
	}

	public Toggle SacrificeToggle;

	public Toggle IdentifyToggle;

	public GameObject IdentifyStylePanel;

	public MultiSelectItemList CostList;

	public TMP_Dropdown IdentifyStyle;

	public GameObject SacrificeCategoryPanel;

	public TMP_Dropdown SacrificeCategory;

	public MultiSelectItemList SacrificeProducts;

	public EnchantBonus BonusPanel;

	public TMP_Text Warning;

	public TMP_Text Explainer;

	private SacrificeMode _sacrificeMode;

	private EnchantingUIController.SacrificeCategory CurrentSacrificeCategory
	{
		get
		{
			EnchantingUIController.SacrificeCategory[] sacrificeCategoryOptions = EnchantingUIController.SacrificeCategoryOptions;
			int value = SacrificeCategory.value;
			if (value < 0 || value >= sacrificeCategoryOptions.Length)
			{
				return EnchantingUIController.SacrificeCategory.All;
			}
			return sacrificeCategoryOptions[value];
		}
	}

	public override void Awake()
	{
		base.Awake();
		SacrificeCategory.ClearOptions();
		EnchantingUIController.SacrificeCategory[] sacrificeCategoryOptions = EnchantingUIController.SacrificeCategoryOptions;
		foreach (EnchantingUIController.SacrificeCategory key in sacrificeCategoryOptions)
		{
			string text = EnchantingUIController.SacrificeCategoryLabels[key];
			SacrificeCategory.options.Add(new TMP_Dropdown.OptionData(Localization.instance.Localize(text)));
		}
		SacrificeCategory.SetValueWithoutNotify(0);
		SacrificeCategory.RefreshShownValue();
		SacrificeCategory.onValueChanged.AddListener((int _) =>
		{
			if (_sacrificeMode == SacrificeMode.Sacrifice && !_locked)
			{
				RefreshAvailableItems();
			}
		});
		SacrificeToggle.onValueChanged.AddListener((bool isOn) =>
		{
			SacrificeModeSelected(isOn);
		});
		IdentifyToggle.onValueChanged.AddListener((bool isOn) =>
		{
			IdentifyModeSelected(isOn);
		});
		IdentifyStyle.ClearOptions();
		foreach (KeyValuePair<string, string> identificationCategory in EnchantCostsHelper.GetIdentificationCategories())
		{
			IdentifyStyle.options.Add(new TMP_Dropdown.OptionData(Localization.instance.Localize(identificationCategory.Value)));
		}
		IdentifyStyle.onValueChanged.AddListener((int value) =>
		{
			OnSelectedItemsChanged();
		});
	}

	[UsedImplicitly]
	public void OnEnable()
	{
		IdentifyToggle.SetIsOnWithoutNotify(value: false);
		SacrificeToggle.SetIsOnWithoutNotify(value: true);
		SacrificeCategory.SetValueWithoutNotify(0);
		SacrificeModeSelected(isOn: true);
	}

	protected override void OnDPadHorizontal(int direction)
	{
		if (!_locked)
		{
			TMP_Dropdown tMP_Dropdown = ((_sacrificeMode == SacrificeMode.Identify) ? IdentifyStyle : SacrificeCategory);
			int num = ((!(tMP_Dropdown == null)) ? tMP_Dropdown.options.Count : 0);
			if (num != 0)
			{
				tMP_Dropdown.value = (tMP_Dropdown.value + direction + num) % num;
			}
		}
	}

	public override void Update()
	{
		base.Update();
		if (_locked || !ZInput.IsGamepadActive())
		{
			return;
		}
		SacrificeProducts.ScrollWithRightStick();
		if (ZInput.GetButtonDown("JoyButtonY"))
		{
			ZInput.ResetButtonStatus("JoyButtonY");
			if (_sacrificeMode == SacrificeMode.Sacrifice)
			{
				IdentifyToggle.isOn = true;
			}
			else
			{
				SacrificeToggle.isOn = true;
			}
		}
	}

	protected override void DoMainAction()
	{
		if (_sacrificeMode == SacrificeMode.Identify)
		{
			IdentifyItems();
		}
		else if (_sacrificeMode == SacrificeMode.Sacrifice)
		{
			SacrificeItems();
		}
		if (!_awaitingPayment)
		{
			Unlock();
		}
	}

	private void IdentifyItems()
	{
		List<Tuple<IListElement, int>> selectedItems = AvailableItems.GetSelectedItems<IListElement>();
		List<Tuple<ItemDrop.ItemData, int>> unidentifiedItems = (from x in selectedItems
			where !ItemFavorites.IsProtected(x.Item1.GetItem())
			select new Tuple<ItemDrop.ItemData, int>(x.Item1.GetItem(), x.Item2)).ToList();
		string text = IdentifyStyle.options[IdentifyStyle.value].text;
		Tuple<float, float> featureCurrentValue = EnchantingTableUI.instance.SourceTable.GetFeatureCurrentValue(EnchantingFeature.Sacrifice);
		float costReduction = EnchantingTableUIPanelBase.GetCostReduction(featureCurrentValue.Item1);
		float powerModifier = EnchantingTableUIPanelBase.GetPowerModifier(featureCurrentValue.Item2);
		if (!EnchantingTableUIPanelBase.LocalPlayerCanAffordCost(EnchantingUIController.GetIdentifyCostForCategory(text, unidentifiedItems, costReduction)))
		{
			Player.m_localPlayer.Message(MessageHud.MessageType.Center, "$msg_missingrequirement");
			Cancel();
			RefreshAvailableItems();
			return;
		}
		EnchantingUIController.PreparedIdentify prepared = EnchantingUIController.PrepareIdentify(text, unidentifiedItems, costReduction, powerModifier);
		Cancel();
		if (prepared == null)
		{
			RefreshAvailableItems();
			return;
		}
		PayThen(prepared.Payment, (InventoryManagement.Receipt receipt) =>
		{
			foreach (ItemDrop.ItemData result in prepared.Results)
			{
				InventoryManagement.Instance.GiveItem(result);
			}
			if (Player.m_localPlayer != null)
			{
				EquipmentEffectCache.Reset(Player.m_localPlayer);
			}
			RefreshAvailableItems();
			AvailableItems.GiveFocus(focused: true, 0);
		}, () =>
		{
			EnchantingTableUIPanelBase.NotifyItemsUnavailable(unidentifiedItems.Select((Tuple<ItemDrop.ItemData, int> x) => x.Item1).ToArray());
			RefreshAvailableItems();
		});
	}

	private void SacrificeItems()
	{
		List<Tuple<IListElement, int>> selectedItems = AvailableItems.GetSelectedItems<IListElement>();
		Cancel();
		Player localPlayer = Player.m_localPlayer;
		List<Tuple<ItemDrop.ItemData, int>> sacrificedItems = new List<Tuple<ItemDrop.ItemData, int>>();
		List<InventoryItemListElement> reclaimedSockets = new List<InventoryItemListElement>();
		InventoryManagement.Payment payment = new InventoryManagement.Payment();
		foreach (Tuple<IListElement, int> item3 in selectedItems)
		{
			ItemDrop.ItemData item = item3.Item1.GetItem();
			int item2 = item3.Item2;
			if (item != null && item2 > 0 && EnchantCostsHelper.GetSacrificeProducts(item) != null && !ItemFavorites.IsProtected(item))
			{
				if (item.IsMagic(out var magicItem) && magicItem.Sockets.Count > 0)
				{
					reclaimedSockets.AddRange(EnchantingUIController.ReclaimSockets(magicItem));
				}
				if (localPlayer != null && localPlayer.IsItemEquiped(item))
				{
					localPlayer.UnequipItem(item, triggerEquipEffects: false);
				}
				payment.Exact(item, item2);
				sacrificedItems.Add(new Tuple<ItemDrop.ItemData, int>(item, item2));
			}
		}
		if (sacrificedItems.Count == 0)
		{
			RefreshAvailableItems();
			return;
		}
		List<InventoryItemListElement> sacrificeProducts = EnchantingUIController.GetSacrificeProducts(sacrificedItems);
		Tuple<float, float> featureCurrentValue = EnchantingTableUI.instance.SourceTable.GetFeatureCurrentValue(EnchantingFeature.Sacrifice);
		float chanceToDouble = (float.IsNaN(featureCurrentValue.Item1) ? 0f : (featureCurrentValue.Item1 / 100f));
		PayThen(payment, (InventoryManagement.Receipt receipt) =>
		{
			if (sacrificeProducts.Count > 0 && UnityEngine.Random.Range(0f, 1f) < chanceToDouble)
			{
				EnchantingTableUI.instance.PlayEnchantBonusSFX();
				BonusPanel.Show();
				foreach (InventoryItemListElement item4 in sacrificeProducts)
				{
					item4.Item.m_stack *= 2;
				}
			}
			EnchantingTableUIPanelBase.GiveItemsToPlayer(reclaimedSockets);
			EnchantingTableUIPanelBase.GiveItemsToPlayer(sacrificeProducts);
			RefreshAvailableItems();
			AvailableItems.GiveFocus(focused: true, 0);
		}, () =>
		{
			EnchantingTableUIPanelBase.NotifyItemsUnavailable(sacrificedItems.Select((Tuple<ItemDrop.ItemData, int> x) => x.Item1).ToArray());
			RefreshAvailableItems();
		});
	}

	private void SacrificeModeSelected(bool isOn)
	{
		if (isOn)
		{
			_sacrificeMode = SacrificeMode.Sacrifice;
			List<InventoryItemListElement> sacrificeItems = EnchantingUIController.GetSacrificeItems(CurrentSacrificeCategory);
			AvailableItems.ClearFilter();
			AvailableItems.SetItemsAndDeselect(sacrificeItems.Cast<IListElement>().ToList());
			Warning.text = Localization.instance.Localize("$mod_epicloot_sacrifice_warning");
			Warning.color = Color.red;
			Explainer.text = Localization.instance.Localize("$mod_epicloot_sacrifice_productsexplainer");
			SetMainButtonLabel("$mod_epicloot_sacrifice");
			OnSelectedItemsChanged();
			IdentifyStylePanel.SetActive(value: false);
			SacrificeCategoryPanel.SetActive(value: true);
			CostList.gameObject.SetActive(value: false);
		}
	}

	private void IdentifyModeSelected(bool isOn)
	{
		if (isOn)
		{
			_sacrificeMode = SacrificeMode.Identify;
			List<InventoryItemListElement> unidentifiedItems = EnchantingUIController.GetUnidentifiedItems();
			AvailableItems.ClearFilter();
			AvailableItems.SetItemsAndDeselect(unidentifiedItems.Cast<IListElement>().ToList());
			Explainer.text = Localization.instance.Localize("$mod_epicloot_identify_productsexplainer");
			OnSelectedItemsChanged();
			Warning.text = Localization.instance.Localize("$mod_epicloot_identify_explain");
			Warning.color = new Color(1f, 0.631f, 0.235f);
			SetMainButtonLabel("$mod_epicloot_identify");
			IdentifyStylePanel.SetActive(value: true);
			SacrificeCategoryPanel.SetActive(value: false);
			CostList.gameObject.SetActive(value: true);
		}
	}

	private void RefreshAvailableItems()
	{
		if (_sacrificeMode == SacrificeMode.Identify)
		{
			List<InventoryItemListElement> unidentifiedItems = EnchantingUIController.GetUnidentifiedItems();
			AvailableItems.SetItems(unidentifiedItems.Cast<IListElement>().ToList());
		}
		else if (_sacrificeMode == SacrificeMode.Sacrifice)
		{
			List<InventoryItemListElement> sacrificeItems = EnchantingUIController.GetSacrificeItems(CurrentSacrificeCategory);
			AvailableItems.SetItems(sacrificeItems.Cast<IListElement>().ToList());
		}
		AvailableItems.DeselectAll();
		OnSelectedItemsChanged();
	}

	protected override void OnSelectedItemsChanged()
	{
		List<Tuple<IListElement, int>> selectedItems = AvailableItems.GetSelectedItems<IListElement>();
		bool flag = true;
		if (_sacrificeMode == SacrificeMode.Sacrifice)
		{
			List<InventoryItemListElement> sacrificeProducts = EnchantingUIController.GetSacrificeProducts(selectedItems.Select((Tuple<IListElement, int> x) => new Tuple<ItemDrop.ItemData, int>(x.Item1.GetItem(), x.Item2)).ToList());
			SacrificeProducts.SetItems(sacrificeProducts.Cast<IListElement>().ToList());
		}
		else if (_sacrificeMode == SacrificeMode.Identify)
		{
			string text = IdentifyStyle.options[IdentifyStyle.value].text;
			List<InventoryItemListElement> potentialItemRollsByCategory = EnchantingUIController.GetPotentialItemRollsByCategory(text, selectedItems.Select((Tuple<IListElement, int> x) => x.Item1.GetItem()).ToList(), out var hasLoot);
			SacrificeProducts.SetItems(potentialItemRollsByCategory.Cast<IListElement>().ToList());
			bool flag2 = EnchantingUIController.IsIdentifyGated(selectedItems.Select((Tuple<IListElement, int> x) => x.Item1.GetItem()).ToList());
			Explainer.text = Localization.instance.Localize(flag2 ? "$mod_epicloot_identify_productsexplainer $mod_epicloot_identify_progressgated" : "$mod_epicloot_identify_productsexplainer");
			List<Tuple<ItemDrop.ItemData, int>> items = selectedItems.Select((Tuple<IListElement, int> x) => new Tuple<ItemDrop.ItemData, int>(x.Item1.GetItem(), x.Item2)).ToList();
			float costReduction = EnchantingTableUIPanelBase.GetCostReduction(EnchantingTableUI.instance.SourceTable.GetFeatureCurrentValue(EnchantingFeature.Sacrifice).Item1);
			List<InventoryItemListElement> identifyCostForCategory = EnchantingUIController.GetIdentifyCostForCategory(text, items, costReduction);
			CostList.SetItems(identifyCostForCategory.Cast<IListElement>().ToList());
			flag = LocalPlayerCanAffordIdentifyCost(identifyCostForCategory);
			if (!hasLoot)
			{
				flag = false;
			}
		}
		bool flag3 = EnchantingTableUI.instance != null && EnchantingTableUI.instance.SourceTable != null && EnchantingTableUI.instance.SourceTable.IsFeatureUnlocked(EnchantingFeature.Sacrifice);
		MainButton.interactable = (flag3 && selectedItems.Count > 0) & flag;
	}

	private bool LocalPlayerCanAffordIdentifyCost(List<InventoryItemListElement> cost)
	{
		return EnchantingTableUIPanelBase.LocalPlayerCanAffordCostOrNone(cost);
	}

	public override void Cancel()
	{
		base.Cancel();
		RefreshMainButtonLabel();
	}

	private void RefreshMainButtonLabel()
	{
		SetMainButtonLabel((_sacrificeMode == SacrificeMode.Identify) ? "$mod_epicloot_identify" : "$mod_epicloot_sacrifice");
	}

	private void SetMainButtonLabel(string token)
	{
		string text = Localization.instance.Localize(token);
		if (_buttonLabel != null)
		{
			_buttonLabel.text = text;
		}
	}

	public override void Lock()
	{
		base.Lock();
		SacrificeToggle.interactable = false;
		IdentifyToggle.interactable = false;
		if (SacrificeCategory != null)
		{
			SacrificeCategory.interactable = false;
		}
	}

	public override void Unlock()
	{
		base.Unlock();
		SacrificeToggle.interactable = true;
		IdentifyToggle.interactable = true;
		if (SacrificeCategory != null)
		{
			SacrificeCategory.interactable = true;
		}
	}
}
