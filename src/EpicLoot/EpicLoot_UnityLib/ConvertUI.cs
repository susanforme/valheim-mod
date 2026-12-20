using System;
using System.Collections.Generic;
using System.Linq;
using EpicLoot.CraftingV2;
using JetBrains.Annotations;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EpicLoot_UnityLib;

public class ConvertUI : EnchantingTableUIPanelBase
{
	public MultiSelectItemList Products;

	public List<Toggle> ModeButtons;

	[Header("Cost")]
	public TMP_Text CostLabel;

	public MultiSelectItemList CostList;

	private TMP_Text _progressLabel;

	private MaterialConversionType _mode;

	public override void Awake()
	{
		base.Awake();
		_progressLabel = ProgressBar.gameObject.GetComponentInChildren<TMP_Text>(includeInactive: true);
		if (ModeButtons.Count > 0)
		{
			ModeButtons[0].group.EnsureValidState();
		}
		for (int i = 0; i < ModeButtons.Count; i++)
		{
			ModeButtons[i].onValueChanged.AddListener((bool isOn) =>
			{
				if (isOn)
				{
					RefreshMode();
				}
			});
		}
	}

	[UsedImplicitly]
	public void OnEnable()
	{
		_mode = MaterialConversionType.Upgrade;
		RefreshMode();
		List<ConversionRecipeUnity> conversionRecipes = EnchantingUIController.GetConversionRecipes(_mode);
		AvailableItems.ClearFilter();
		AvailableItems.SetItems(conversionRecipes.Cast<IListElement>().ToList());
	}

	public override void Update()
	{
		base.Update();
		if (!_locked && ZInput.IsGamepadActive() && ZInput.GetButtonDown("JoyButtonY"))
		{
			int index = (int)(_mode + 1) % ModeButtons.Count;
			ModeButtons[index].isOn = true;
			ZInput.ResetButtonStatus("JoyButtonY");
		}
	}

	public void RefreshMode()
	{
		MaterialConversionType mode = _mode;
		for (int i = 0; i < ModeButtons.Count; i++)
		{
			if (ModeButtons[i].isOn)
			{
				_mode = (MaterialConversionType)i;
			}
		}
		if (mode != _mode)
		{
			OnModeChanged();
		}
	}

	public void OnModeChanged()
	{
		DeselectAll();
		AvailableItems.ClearFilter();
		RefreshAvailableItems();
		switch (_mode)
		{
		case MaterialConversionType.Upgrade:
			CostLabel.text = Localization.instance.Localize("$mod_epicloot_upgradecost");
			_progressLabel.text = Localization.instance.Localize("$mod_epicloot_upgradeprogress");
			_buttonLabel.text = Localization.instance.Localize("$mod_epicloot_upgrade");
			break;
		case MaterialConversionType.Convert:
			CostLabel.text = Localization.instance.Localize("$mod_epicloot_convertcost");
			_progressLabel.text = Localization.instance.Localize("$mod_epicloot_convertprogress");
			_buttonLabel.text = Localization.instance.Localize("$mod_epicloot_convert");
			break;
		case MaterialConversionType.Junk:
			CostLabel.text = Localization.instance.Localize("$mod_epicloot_junkcost");
			_progressLabel.text = Localization.instance.Localize("$mod_epicloot_junkprogress");
			_buttonLabel.text = Localization.instance.Localize("$mod_epicloot_junk");
			break;
		case MaterialConversionType.ShardUpgrade:
			CostLabel.text = Localization.instance.Localize("$mod_epicloot_shardupgradecost");
			_progressLabel.text = Localization.instance.Localize("$mod_epicloot_shardupgradeprogress");
			_buttonLabel.text = Localization.instance.Localize("$mod_epicloot_shardupgrade");
			break;
		default:
			throw new ArgumentOutOfRangeException();
		}
	}

	protected override void DoMainAction()
	{
		List<Tuple<ConversionRecipeUnity, int>> selectedItems = AvailableItems.GetSelectedItems<ConversionRecipeUnity>();
		List<InventoryItemListElement> allProducts = GetConversionProducts(selectedItems);
		List<InventoryItemListElement> conversionCost = GetConversionCost(selectedItems);
		Cancel();
		if (!Player.m_localPlayer.NoCostCheat() && !EnchantingTableUIPanelBase.LocalPlayerCanAffordCost(conversionCost))
		{
			Player.m_localPlayer.Message(MessageHud.MessageType.Center, "$msg_missingrequirement");
			DeselectAll();
			RefreshAvailableItems();
			return;
		}
		PayThen(new InventoryManagement.Payment().Cost(conversionCost), (InventoryManagement.Receipt receipt) =>
		{
			foreach (InventoryItemListElement item in allProducts)
			{
				InventoryManagement.Instance.GiveItem(item.GetItem());
			}
			DeselectAll();
			RefreshAvailableItems();
		}, () =>
		{
			DeselectAll();
			RefreshAvailableItems();
		});
	}

	public static List<InventoryItemListElement> GetConversionProducts(List<Tuple<ConversionRecipeUnity, int>> selectedRecipes)
	{
		Dictionary<string, ItemDrop.ItemData> dictionary = new Dictionary<string, ItemDrop.ItemData>();
		foreach (Tuple<ConversionRecipeUnity, int> selectedRecipe in selectedRecipes)
		{
			ConversionRecipeUnity item = selectedRecipe.Item1;
			int item2 = selectedRecipe.Item2;
			string key = item.Product.m_shared.m_name;
			if (dictionary.TryGetValue(key, out var value))
			{
				value.m_stack += item.Amount * item2;
				continue;
			}
			value = item.Product.Clone();
			value.m_stack = item.Amount * item2;
			dictionary.Add(key, value);
		}
		return (from x in dictionary.Values
			orderby Localization.instance.Localize(x.m_shared.m_name)
			select new InventoryItemListElement
			{
				Item = x
			}).ToList();
	}

	public static List<InventoryItemListElement> GetConversionCost(List<Tuple<ConversionRecipeUnity, int>> selectedRecipes)
	{
		Dictionary<string, ItemDrop.ItemData> dictionary = new Dictionary<string, ItemDrop.ItemData>();
		foreach (Tuple<ConversionRecipeUnity, int> selectedRecipe in selectedRecipes)
		{
			ConversionRecipeUnity item = selectedRecipe.Item1;
			int item2 = selectedRecipe.Item2;
			foreach (ConversionRecipeCostUnity item3 in item.Cost)
			{
				string key = item3.Item.m_shared.m_name;
				if (dictionary.TryGetValue(key, out var value))
				{
					value.m_stack += item3.Amount * item2;
					continue;
				}
				value = item3.Item.Clone();
				value.m_stack = item3.Amount * item2;
				dictionary.Add(key, value);
			}
		}
		return (from x in dictionary.Values
			orderby Localization.instance.Localize(x.m_shared.m_name)
			select new InventoryItemListElement
			{
				Item = x
			}).ToList();
	}

	public void RefreshAvailableItems()
	{
		List<ConversionRecipeUnity> conversionRecipes = EnchantingUIController.GetConversionRecipes(_mode);
		AvailableItems.SetItemsAndDeselect(conversionRecipes.Cast<IListElement>().ToList());
	}

	protected override void OnSelectedItemsChanged()
	{
		List<Tuple<ConversionRecipeUnity, int>> selectedItems = AvailableItems.GetSelectedItems<ConversionRecipeUnity>();
		List<InventoryItemListElement> conversionProducts = GetConversionProducts(selectedItems);
		Products.SetItems(conversionProducts.Cast<IListElement>().ToList());
		List<InventoryItemListElement> conversionCost = GetConversionCost(selectedItems);
		CostList.SetItems(conversionCost.Cast<IListElement>().ToList());
		Tuple<float, float> featureValue = EnchantingTableUI.instance.SourceTable.GetFeatureValue(EnchantingFeature.ConvertMaterials, 0);
		Tuple<float, float> featureCurrentValue = EnchantingTableUI.instance.SourceTable.GetFeatureCurrentValue(EnchantingFeature.ConvertMaterials);
		bool flag = false;
		if (_mode == MaterialConversionType.Upgrade)
		{
			if (featureCurrentValue.Item1 < featureValue.Item1 && conversionProducts.Any((InventoryItemListElement x) => x.Item.m_shared.m_ammoType.EndsWith("MagicCraftingMaterial")))
			{
				flag = true;
			}
			if (featureCurrentValue.Item2 < featureValue.Item2 && conversionProducts.Any((InventoryItemListElement x) => x.Item.m_shared.m_ammoType.EndsWith("Runestone")))
			{
				flag = true;
			}
			if (flag && conversionCost.Count > 0)
			{
				CostLabel.text = Localization.instance.Localize("<color=#EAA800>($mod_epicloot_bonus)</color> $mod_epicloot_upgradecost");
			}
			else
			{
				CostLabel.text = Localization.instance.Localize("$mod_epicloot_upgradecost");
			}
		}
		bool flag2 = EnchantingTableUIPanelBase.LocalPlayerCanAffordCost(conversionCost);
		bool flag3 = EnchantingTableUI.instance.SourceTable.IsFeatureUnlocked(EnchantingFeature.ConvertMaterials);
		MainButton.interactable = (flag3 & flag2) && selectedItems.Count > 0;
	}

	public override void Cancel()
	{
		base.Cancel();
		OnModeChanged();
	}

	public override void Lock()
	{
		base.Lock();
		SetModeButtonsInteractable(interactable: false);
	}

	public override void Unlock()
	{
		base.Unlock();
		SetModeButtonsInteractable(interactable: true);
	}

	private void SetModeButtonsInteractable(bool interactable)
	{
		foreach (Toggle modeButton in ModeButtons)
		{
			if (modeButton != null)
			{
				modeButton.interactable = interactable;
			}
		}
	}
}
