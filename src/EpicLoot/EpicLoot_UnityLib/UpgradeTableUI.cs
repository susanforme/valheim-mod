using System.Collections.Generic;
using System.Linq;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EpicLoot_UnityLib;

public class UpgradeTableUI : EnchantingTableUIPanelBase
{
	private class FeatureColumn : IGamepadFocusPane
	{
		private readonly UpgradeTableUI _owner;

		public bool ShowSortHint => false;

		public bool ShowSelectAllHint => false;

		public bool ShowSelectHint => GetFocusedIndex() >= 0;

		public FeatureColumn(UpgradeTableUI owner)
		{
			_owner = owner;
		}

		public int GetItemCount()
		{
			return _owner.GetAvailableButtons().Count;
		}

		public int GetFocusedIndex()
		{
			return _owner.GetAvailableButtons().FindIndex((MultiSelectItemListElement x) => x.HasGamepadFocus());
		}

		public bool IsGrid()
		{
			return false;
		}

		public void GiveFocus(bool focused, int tryFocusIndex)
		{
			_owner.SetFeaturesFocused(focused);
		}
	}

	public Transform ListContainer;

	public TMP_Text SelectedFeatureText;

	public Image SelectedFeatureImage;

	public FeatureStatus SelectedFeatureStatus;

	public TMP_Text SelectedFeatureInfoText;

	public TMP_Text CostLabel;

	public MultiSelectItemList CostList;

	private readonly List<MultiSelectItemListElement> _featureButtons = new List<MultiSelectItemListElement>();

	private int _selectedFeature = -1;

	private bool _featuresFocused = true;

	private EnchantingTable _subscribedTable;

	protected override void OnSelectedItemsChanged()
	{
	}

	public override void Awake()
	{
		base.Awake();
		_featureButtons.Clear();
		MultiSelectItemListElement[] componentsInChildren = ListContainer.GetComponentsInChildren<MultiSelectItemListElement>(includeInactive: true);
		foreach (MultiSelectItemListElement multiSelectItemListElement in componentsInChildren)
		{
			_featureButtons.Add(multiSelectItemListElement);
			multiSelectItemListElement.OnSelectionChanged += OnButtonSelected;
			multiSelectItemListElement.SelectMaxQuantity(noSound: true);
		}
		MultiSelectListFocusController component = GetComponent<MultiSelectListFocusController>();
		if (component != null)
		{
			component.SetPanes(new IGamepadFocusPane[2]
			{
				new FeatureColumn(this),
				CostList
			});
		}
	}

	public override void Update()
	{
		base.Update();
		if (_locked || !_featuresFocused || !ZInput.IsGamepadActive())
		{
			return;
		}
		int num;
		if (ZInput.GetButtonDown("JoyLStickUp"))
		{
			num = -1;
		}
		else
		{
			if (!ZInput.GetButtonDown("JoyLStickDown"))
			{
				return;
			}
			num = 1;
		}
		List<MultiSelectItemListElement> availableButtons = GetAvailableButtons();
		if (availableButtons.Count != 0)
		{
			int num2 = availableButtons.FindIndex((MultiSelectItemListElement x) => x.HasGamepadFocus());
			int num3 = ((num2 >= 0) ? Mathf.Clamp(num2 + num, 0, availableButtons.Count - 1) : 0);
			if (num3 != num2)
			{
				FocusButton(availableButtons[num3]);
			}
		}
	}

	public void OnEnable()
	{
		UnsubscribeFromTable();
		if (EnchantingTableUI.instance.SourceTable != null)
		{
			_subscribedTable = EnchantingTableUI.instance.SourceTable;
			_subscribedTable.OnAnyFeatureLevelChanged += Refresh;
		}
		Refresh();
	}

	public void OnDisable()
	{
		UnsubscribeFromTable();
	}

	private void UnsubscribeFromTable()
	{
		if ((object)_subscribedTable != null)
		{
			_subscribedTable.OnAnyFeatureLevelChanged -= Refresh;
			_subscribedTable = null;
		}
	}

	private void OnButtonSelected(MultiSelectItemListElement selectedButton, bool selected, int _)
	{
		if (_inProgress)
		{
			return;
		}
		bool flag = !_featureButtons.Any((MultiSelectItemListElement x) => x.IsSelected());
		_selectedFeature = -1;
		if (!flag)
		{
			for (int num = 0; num < _featureButtons.Count; num++)
			{
				MultiSelectItemListElement multiSelectItemListElement = _featureButtons[num];
				if (multiSelectItemListElement == selectedButton)
				{
					_selectedFeature = num;
					continue;
				}
				multiSelectItemListElement.SuppressEvents = true;
				multiSelectItemListElement.Deselect(noSound: true);
				multiSelectItemListElement.SuppressEvents = false;
			}
		}
		Refresh();
	}

	public void Refresh()
	{
		if (EnchantingTableUI.instance.SourceTable == null)
		{
			return;
		}
		for (int i = 0; i < _featureButtons.Count; i++)
		{
			MultiSelectItemListElement multiSelectItemListElement = _featureButtons[i];
			bool active = EnchantingTableUI.instance.SourceTable.IsFeatureAvailable((EnchantingFeature)i);
			multiSelectItemListElement.gameObject.SetActive(active);
		}
		if (_selectedFeature >= 0 && !_featureButtons[_selectedFeature].gameObject.activeSelf)
		{
			List<MultiSelectItemListElement> availableButtons = GetAvailableButtons();
			MultiSelectItemListElement multiSelectItemListElement2 = ((availableButtons.Count > 0) ? availableButtons[availableButtons.Count - 1] : null);
			_selectedFeature = ((multiSelectItemListElement2 != null) ? _featureButtons.IndexOf(multiSelectItemListElement2) : (-1));
			foreach (MultiSelectItemListElement featureButton in _featureButtons)
			{
				featureButton.SuppressEvents = true;
				if (featureButton == multiSelectItemListElement2)
				{
					featureButton.SelectMaxQuantity(noSound: true);
				}
				else
				{
					featureButton.Deselect(noSound: true);
				}
				featureButton.SuppressEvents = false;
			}
		}
		RefreshGamepadFocus();
		if (_selectedFeature >= 0)
		{
			MultiSelectItemListElement multiSelectItemListElement3 = _featureButtons[_selectedFeature];
			SelectedFeatureText.enabled = true;
			SelectedFeatureText.text = multiSelectItemListElement3.ItemName.text;
			SelectedFeatureImage.enabled = true;
			SelectedFeatureImage.sprite = multiSelectItemListElement3.ItemIcon.sprite;
			EnchantingFeature selectedFeature = (EnchantingFeature)_selectedFeature;
			SelectedFeatureStatus.gameObject.SetActive(value: true);
			SelectedFeatureStatus.SetFeature(selectedFeature);
		}
		else
		{
			SelectedFeatureText.enabled = false;
			SelectedFeatureImage.enabled = false;
			SelectedFeatureStatus.gameObject.SetActive(value: false);
		}
		SelectedFeatureInfoText.text = GenerateFeatureInfoText();
		if (_selectedFeature < 0)
		{
			CostLabel.enabled = false;
			CostList.SetItems(new List<IListElement>());
			CostList.gameObject.SetActive(value: false);
			MainButton.interactable = false;
			return;
		}
		EnchantingFeature selectedFeature2 = (EnchantingFeature)_selectedFeature;
		CostLabel.enabled = true;
		bool flag = EnchantingTableUI.instance.SourceTable.IsFeatureMaxLevel(selectedFeature2);
		bool flag2 = true;
		if (flag)
		{
			CostLabel.text = Localization.instance.Localize("$mod_epicloot_featuremaxlevel");
			CostList.SetItems(new List<IListElement>());
		}
		else if (EnchantingTableUI.instance.SourceTable.IsFeatureLocked(selectedFeature2))
		{
			List<InventoryItemListElement> featureUnlockCost = EnchantingTableUI.instance.SourceTable.GetFeatureUnlockCost(selectedFeature2);
			CostLabel.text = Localization.instance.Localize("$mod_epicloot_unlockcost");
			CostList.SetItems(featureUnlockCost.Cast<IListElement>().ToList());
			flag2 = EnchantingTableUIPanelBase.LocalPlayerCanAffordCost(featureUnlockCost);
			string text = Localization.instance.Localize("$mod_epicloot_featureunlock");
			_buttonLabel.text = text;
		}
		else
		{
			List<InventoryItemListElement> featureUpgradeCost = EnchantingTableUI.instance.SourceTable.GetFeatureUpgradeCost(selectedFeature2);
			CostLabel.text = Localization.instance.Localize("$mod_epicloot_upgradecost");
			CostList.SetItems(featureUpgradeCost.Cast<IListElement>().ToList());
			flag2 = EnchantingTableUIPanelBase.LocalPlayerCanAffordCost(featureUpgradeCost);
			string text2 = Localization.instance.Localize("$mod_epicloot_upgrade");
			_buttonLabel.text = text2;
		}
		CostList.gameObject.SetActive(!flag && _selectedFeature >= 0);
		MainButton.interactable = !flag & flag2;
	}

	private List<MultiSelectItemListElement> GetAvailableButtons()
	{
		return _featureButtons.Where((MultiSelectItemListElement x) => x.gameObject.activeSelf).ToList();
	}

	private void SetFeaturesFocused(bool focused)
	{
		_featuresFocused = focused;
		if (focused)
		{
			RefreshGamepadFocus();
		}
		else
		{
			FocusButton(null);
		}
	}

	private void RefreshGamepadFocus()
	{
		if (_featuresFocused)
		{
			List<MultiSelectItemListElement> availableButtons = GetAvailableButtons();
			if (availableButtons.Count != 0 && !availableButtons.Any((MultiSelectItemListElement x) => x.HasGamepadFocus()))
			{
				MultiSelectItemListElement multiSelectItemListElement = ((_selectedFeature >= 0) ? _featureButtons[_selectedFeature] : null);
				FocusButton((multiSelectItemListElement != null && availableButtons.Contains(multiSelectItemListElement)) ? multiSelectItemListElement : availableButtons[0]);
			}
		}
	}

	private void FocusButton(MultiSelectItemListElement button)
	{
		foreach (MultiSelectItemListElement featureButton in _featureButtons)
		{
			featureButton.GiveFocus(featureButton == button);
		}
	}

	private string GenerateFeatureInfoText()
	{
		if (_selectedFeature < 0)
		{
			return Localization.instance.Localize("$mod_epicloot_featureinfo_none");
		}
		StringBuilder stringBuilder = new StringBuilder();
		EnchantingFeature selectedFeature = (EnchantingFeature)_selectedFeature;
		bool flag = EnchantingTableUI.instance.SourceTable.IsFeatureLocked(selectedFeature);
		int featureLevel = EnchantingTableUI.instance.SourceTable.GetFeatureLevel(selectedFeature);
		int featureMaxLevel = EnchantingTableUpgrades.GetFeatureMaxLevel(selectedFeature);
		stringBuilder.AppendLine(Localization.instance.Localize("<size=26>" + EnchantingTableUpgrades.GetFeatureName(selectedFeature) + "</size>"));
		stringBuilder.AppendLine();
		if (flag)
		{
			stringBuilder.AppendLine(Localization.instance.Localize("$mod_epicloot_currentlevel: <color=#AD1616><b>$mod_epicloot_featurelocked</b></color>"));
		}
		else if (featureLevel == 0)
		{
			stringBuilder.AppendLine(Localization.instance.Localize($"$mod_epicloot_currentlevel: <color=#1AACEF><b>$mod_epicloot_featureunlocked</b></color> / {featureMaxLevel}"));
		}
		else
		{
			stringBuilder.AppendLine(Localization.instance.Localize($"$mod_epicloot_currentlevel: <color=#EAA800><b>{featureLevel}</b></color> / {featureMaxLevel}"));
		}
		stringBuilder.AppendLine();
		stringBuilder.AppendLine(Localization.instance.Localize(EnchantingTableUpgrades.GetFeatureDescription(selectedFeature)));
		stringBuilder.AppendLine();
		stringBuilder.AppendLine(Localization.instance.Localize("$mod_epicloot_effectsperlevel"));
		for (int i = 1; i <= featureMaxLevel; i++)
		{
			string featureUpgradeLevelDescription = EnchantingTableUpgrades.GetFeatureUpgradeLevelDescription(EnchantingTableUI.instance.SourceTable, selectedFeature, i);
			stringBuilder.AppendLine($"<color=#808080ff>{i}:</color> " + ((i == featureLevel) ? ("<color=#EAA800>" + featureUpgradeLevelDescription + "</color>") : featureUpgradeLevelDescription));
		}
		return stringBuilder.ToString();
	}

	protected override void DoMainAction()
	{
		Cancel();
		if (_selectedFeature < 0)
		{
			return;
		}
		EnchantingFeature feature = (EnchantingFeature)_selectedFeature;
		if (EnchantingTableUI.instance.SourceTable.IsFeatureMaxLevel(feature))
		{
			return;
		}
		List<InventoryItemListElement> cost = (EnchantingTableUI.instance.SourceTable.IsFeatureLocked(feature) ? EnchantingTableUI.instance.SourceTable.GetFeatureUnlockCost(feature) : EnchantingTableUI.instance.SourceTable.GetFeatureUpgradeCost(feature));
		if (!EnchantingTableUIPanelBase.LocalPlayerCanAffordCost(cost))
		{
			Player.m_localPlayer.Message(MessageHud.MessageType.Center, "$msg_missingrequirement");
			Refresh();
			return;
		}
		EnchantingTable table = EnchantingTableUI.instance.SourceTable;
		int currentLevel = table.GetFeatureLevel(feature);
		PayThen(new InventoryManagement.Payment().Cost(cost), (InventoryManagement.Receipt receipt) =>
		{
			table.RequestTableUpgrade(feature, currentLevel + 1, (bool success) =>
			{
				if (!success)
				{
					Debug.LogError("[Enchanting Upgrade] ERROR: " + $"Tried to upgrade ({feature}) to level ({currentLevel + 1}) but it failed!");
					receipt.Refund();
				}
				Refresh();
			});
		}, Refresh);
	}

	public override void Lock()
	{
		base.Lock();
		foreach (MultiSelectItemListElement featureButton in _featureButtons)
		{
			featureButton.Lock();
		}
	}

	public override void Unlock()
	{
		base.Unlock();
		foreach (MultiSelectItemListElement featureButton in _featureButtons)
		{
			featureButton.Unlock();
		}
	}
}
