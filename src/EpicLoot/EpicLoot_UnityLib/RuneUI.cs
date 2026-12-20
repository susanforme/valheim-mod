using System;
using System.Collections.Generic;
using System.Linq;
using EpicLoot;
using EpicLoot.Compatibility;
using EpicLoot.CraftingV2;
using EpicLoot.LegendarySystem;
using JetBrains.Annotations;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace EpicLoot_UnityLib;

public class RuneUI : EnchantingTableUIPanelBase
{
	private struct ModeToggle
	{
		public Toggle Toggle;

		public RuneActions Action;
	}

	private class EnchantmentRow
	{
		public Toggle Toggle;

		public EffectRowFocus Focus;

		public bool Selectable;
	}

	private class EnchantmentColumn : IGamepadFocusPane
	{
		private readonly RuneUI _owner;

		private bool _focused;

		private int _focusIndex = -1;

		public bool ShowSortHint => false;

		public bool ShowSelectAllHint => false;

		public bool ShowSelectHint => _focusIndex >= 0;

		public EnchantmentColumn(RuneUI owner)
		{
			_owner = owner;
		}

		public int GetItemCount()
		{
			return _owner._enchantmentRows.Count;
		}

		public int GetFocusedIndex()
		{
			return _focusIndex;
		}

		public bool IsGrid()
		{
			return false;
		}

		public void GiveFocus(bool focused, int tryFocusIndex)
		{
			_focused = focused;
			int itemCount = GetItemCount();
			_focusIndex = ((focused && itemCount > 0) ? Mathf.Clamp(tryFocusIndex, 0, itemCount - 1) : (-1));
			_owner.RefreshEnchantmentFocus();
			_owner.ScrollToFocusedRow();
		}

		public void ClampFocus()
		{
			int itemCount = GetItemCount();
			_focusIndex = ((_focused && itemCount > 0) ? Mathf.Clamp(Mathf.Max(_focusIndex, 0), 0, itemCount - 1) : (-1));
		}

		public void MoveFocus(int step)
		{
			int itemCount = GetItemCount();
			if (_focusIndex >= 0 && itemCount != 0)
			{
				_focusIndex = Mathf.Clamp(_focusIndex + step, 0, itemCount - 1);
				_owner.RefreshEnchantmentFocus();
				_owner.ScrollToFocusedRow();
			}
		}

		public void SubmitFocused()
		{
			if (_focusIndex >= 0 && _focusIndex < GetItemCount())
			{
				Toggle toggle = _owner._enchantmentRows[_focusIndex].Toggle;
				if (toggle != null && toggle.isActiveAndEnabled && toggle.interactable)
				{
					toggle.isOn = !toggle.isOn;
				}
			}
		}
	}

	public Toggle RuneExtractButton;

	public Toggle RuneEtchButton;

	[Header("Cost")]
	public TMP_Text CostLabel;

	public MultiSelectItemList CostList;

	[Header("Rune Selector")]
	public RectTransform EnchantList;

	public GameObject EnchantmentListPrefab;

	public GameObject AvailableRunesWindow;

	public MultiSelectItemList AvailableRunes;

	public TMP_Text Warning;

	public AudioClip RunicActionCompleted;

	public Toggle SetEtchButton;

	public Toggle SetExtractButton;

	public TMP_Text EnchantHeader;

	public TMP_Text RunesHeader;

	public ScrollRectEnsureVisible EnchantListEnsureVisible;

	public GameObject InfoRowPrefab;

	private readonly List<EnchantmentRow> _enchantmentRows = new List<EnchantmentRow>();

	private EnchantmentColumn _enchantmentColumn;

	private int _focusScrollRequestFrame = -1;

	private RuneActions _runeAction;

	private GameObject _successDialog;

	private ItemDrop.ItemData _selectedItem;

	private ItemRarity _selectedRarity;

	private int _selectedEnchantmentIndex = -1;

	private readonly List<ModeToggle> _modes = new List<ModeToggle>();

	private string _enchantHeaderDefault;

	private string _runesHeaderDefault;

	private bool IsSetMode
	{
		get
		{
			if (_runeAction != RuneActions.SetExtract)
			{
				return _runeAction == RuneActions.SetEtch;
			}
			return true;
		}
	}

	private bool EditsSelectedItem()
	{
		return _runeAction switch
		{
			RuneActions.Extract => EnchantingUIController.RuneExtractEditsItem(),
			RuneActions.SetExtract => EnchantingUIController.SetExtractEditsItem(),
			_ => true,
		};
	}

	public override void Awake()
	{
		_enchantmentColumn = new EnchantmentColumn(this);
		base.Awake();
		RegisterMode(RuneEtchButton, RuneActions.Etch);
		RegisterMode(RuneExtractButton, RuneActions.Extract);
		RegisterMode(SetEtchButton, RuneActions.SetEtch);
		RegisterMode(SetExtractButton, RuneActions.SetExtract);
		_modes.Sort((ModeToggle a, ModeToggle b) => a.Toggle.transform.GetSiblingIndex().CompareTo(b.Toggle.transform.GetSiblingIndex()));
		_enchantHeaderDefault = EnchantHeader.text;
		_runesHeaderDefault = RunesHeader.text;
		AvailableRunes.OnSelectedItemsChanged += OnSelectedOverrideRuneChanged;
		MultiSelectListFocusController component = GetComponent<MultiSelectListFocusController>();
		if (component != null)
		{
			component.SetPanes(new IGamepadFocusPane[3] { AvailableItems, _enchantmentColumn, AvailableRunes });
		}
	}

	private void ScrollToFocusedRow()
	{
		int focusedIndex = _enchantmentColumn.GetFocusedIndex();
		if (ZInput.IsGamepadActive() && focusedIndex >= 0 && focusedIndex < _enchantmentRows.Count)
		{
			Toggle toggle = _enchantmentRows[focusedIndex].Toggle;
			if (toggle != null)
			{
				EnchantListEnsureVisible.CenterOnItem((RectTransform)toggle.transform);
			}
		}
	}

	private void RegisterMode(Toggle toggle, RuneActions action)
	{
		if (toggle == null)
		{
			return;
		}
		toggle.onValueChanged.AddListener((bool isOn) =>
		{
			if (isOn)
			{
				SelectMode(action);
			}
		});
		_modes.Add(new ModeToggle
		{
			Toggle = toggle,
			Action = action
		});
	}

	[UsedImplicitly]
	public void OnEnable()
	{
		bool active = UniqueLegendaryHelper.AllSets.Count > 0;
		if (SetEtchButton != null)
		{
			SetEtchButton.gameObject.SetActive(active);
		}
		if (SetExtractButton != null)
		{
			SetExtractButton.gameObject.SetActive(active);
		}
		foreach (ModeToggle mode in _modes)
		{
			mode.Toggle.SetIsOnWithoutNotify(mode.Toggle == RuneEtchButton);
		}
		SelectMode(RuneActions.Etch);
	}

	public override void Update()
	{
		base.Update();
		if (!(Player.m_localPlayer == null) && !(EnchantingTableUI.instance == null) && !(EnchantingTableUI.instance.SourceTable == null) && (EnchantingTableUI.instance.SourceTable.IsFeatureUnlocked(EnchantingFeature.Rune) || Player.m_localPlayer.NoCostCheat()))
		{
			if (_successDialog != null && !_successDialog.activeSelf)
			{
				Unlock();
				UnityEngine.Object.Destroy(_successDialog);
				_successDialog = null;
			}
			if (ZInput.IsGamepadActive())
			{
				ClearToggleUISelection();
			}
			if (!_locked && ZInput.IsGamepadActive())
			{
				UpdateEnchantmentColumnInput();
			}
			RefreshEnchantmentFocus();
			if (_focusScrollRequestFrame >= 0 && Time.frameCount > _focusScrollRequestFrame)
			{
				_focusScrollRequestFrame = -1;
				ScrollToFocusedRow();
			}
			if (!_locked && ZInput.IsGamepadActive() && ZInput.GetButtonDown("JoyButtonY"))
			{
				ZInput.ResetButtonStatus("JoyButtonY");
				CycleMode();
			}
		}
	}

	private void CycleMode()
	{
		List<ModeToggle> list = _modes.Where((ModeToggle x) => x.Toggle.gameObject.activeInHierarchy && x.Toggle.interactable).ToList();
		if (list.Count != 0)
		{
			int num = list.FindIndex((ModeToggle x) => x.Action == _runeAction);
			list[(num + 1) % list.Count].Toggle.isOn = true;
		}
	}

	private void ClearToggleUISelection()
	{
		EventSystem current = EventSystem.current;
		if (!(current == null))
		{
			GameObject currentSelectedGameObject = current.currentSelectedGameObject;
			if (currentSelectedGameObject != null && currentSelectedGameObject.transform.IsChildOf(transform) && currentSelectedGameObject.GetComponent<Toggle>() != null)
			{
				current.SetSelectedGameObject(null);
			}
		}
	}

	private void UpdateEnchantmentColumnInput()
	{
		if (_enchantmentColumn.GetFocusedIndex() >= 0)
		{
			if (ZInput.GetButtonDown("JoyLStickUp"))
			{
				_enchantmentColumn.MoveFocus(-1);
			}
			else if (ZInput.GetButtonDown("JoyLStickDown"))
			{
				_enchantmentColumn.MoveFocus(1);
			}
			else if (ZInput.GetButtonDown("JoyButtonA"))
			{
				ZInput.ResetButtonStatus("JoyButtonA");
				_enchantmentColumn.SubmitFocused();
			}
		}
	}

	private void RefreshEnchantmentFocus()
	{
		int focusedIndex = _enchantmentColumn.GetFocusedIndex();
		bool flag = ZInput.IsGamepadActive();
		for (int i = 0; i < _enchantmentRows.Count; i++)
		{
			EnchantmentRow enchantmentRow = _enchantmentRows[i];
			enchantmentRow.Focus.SetGlow(flag ? (i == focusedIndex) : enchantmentRow.Focus.Hovered);
		}
	}

	public void UpdateDisplaySelectedItemEnchantments()
	{
		if (_selectedItem == null)
		{
			MainButton.interactable = false;
			return;
		}
		if (IsSetMode)
		{
			if (_runeAction == RuneActions.SetEtch)
			{
				RefreshSetRunes();
			}
			RefreshSetPreview();
		}
		else
		{
			RefreshSelectableEnchantments();
			UpdateDisplayAvailableOverwriteEnchantments();
		}
		CostLabel.enabled = true;
		CostList.SetItems(GetCostDisplay(GetCurrentCost(_selectedItem)));
		CheckIfActionDoable();
	}

	private float GetCurrentCostReduction()
	{
		return EnchantingTableUIPanelBase.GetCostReduction(EnchantingTableUI.instance.SourceTable.GetFeatureCurrentValue(EnchantingFeature.Rune).Item1);
	}

	private float GetCurrentPowerModifier()
	{
		return EnchantingTableUIPanelBase.GetPowerModifier(EnchantingTableUI.instance.SourceTable.GetFeatureCurrentValue(EnchantingFeature.Rune).Item2);
	}

	private List<InventoryItemListElement> GetCurrentCost(ItemDrop.ItemData item)
	{
		float currentCostReduction = GetCurrentCostReduction();
		return _runeAction switch
		{
			RuneActions.Extract => EnchantingUIController.GetRuneExtractCost(item, _selectedRarity, currentCostReduction),
			RuneActions.Etch => EnchantingUIController.GetRuneEtchCost(item, _selectedRarity, currentCostReduction),
			RuneActions.SetExtract => EnchantingUIController.GetRuneSetExtractCost(item, _selectedRarity, currentCostReduction),
			RuneActions.SetEtch => EnchantingUIController.GetRuneSetEtchCost(item, _selectedRarity, currentCostReduction),
			_ => new List<InventoryItemListElement>(),
		};
	}

	private List<IListElement> GetCostDisplay(List<InventoryItemListElement> cost)
	{
		List<IListElement> list = new List<IListElement>();
		ItemDrop.ItemData itemData = ((_runeAction == RuneActions.SetEtch) ? GetSelectedRune() : null);
		if (itemData != null)
		{
			ItemDrop.ItemData itemData2 = itemData.Clone();
			itemData2.m_stack = 1;
			list.Add(new InventoryItemListElement
			{
				Item = itemData2
			});
		}
		list.AddRange(cost);
		return list;
	}

	private ItemDrop.ItemData GetSelectedRune()
	{
		return AvailableRunes.GetSingleSelectedItem<InventoryItemListElement>()?.Item1.GetItem();
	}

	private void RefreshSetRunes()
	{
		List<InventoryItemListElement> source = ((_selectedItem != null) ? EnchantingUIController.GetApplyableSetRunesForItem(_selectedItem) : new List<InventoryItemListElement>());
		AvailableRunes.SetItems(source.Cast<IListElement>().ToList());
	}

	private void RefreshSetPreview()
	{
		ClearEnchantmentList();
		if (_selectedItem == null)
		{
			return;
		}
		string setItemColor = global::EpicLoot.EpicLoot.GetSetItemColor();
		if (_runeAction == RuneActions.SetExtract)
		{
			if (EnchantingUIController.TryGetSetExtractSource(_selectedItem, out var set))
			{
				MagicItem magicItem = _selectedItem.GetMagicItem();
				AddInfoRow("<color=" + setItemColor + ">" + set.Name + "</color>");
				AddInfoRow("<color=" + magicItem.GetColorString() + ">" + _selectedItem.GetDisplayName() + "</color>");
			}
		}
		else if (_runeAction == RuneActions.SetEtch)
		{
			ItemDrop.ItemData selectedRune = GetSelectedRune();
			if (selectedRune == null || !EnchantingUIController.TryResolveSetEtch(_selectedItem, selectedRune, out var set2, out var piece))
			{
				AddInfoRow("<color=#c0c0c0ff>$mod_epicloot_rune_set_selectrune</color>");
				return;
			}
			AddInfoRow("<color=" + setItemColor + ">" + set2.Name + "</color>");
			AddInfoRow(Localization.instance.Localize("$mod_epicloot_rune_set_becomes", "<color=" + global::EpicLoot.EpicLoot.GetRarityColor(_selectedRarity) + ">" + Localization.instance.Localize(piece.Name) + "</color>"));
		}
	}

	private void AddInfoRow(string text)
	{
		GameObject gameObject = UnityEngine.Object.Instantiate(InfoRowPrefab, EnchantList);
		gameObject.GetComponentInChildren<TMP_Text>(includeInactive: true).text = Localization.instance.Localize(text);
		gameObject.SetActive(value: true);
	}

	public void UpdateDisplayAvailableOverwriteEnchantments()
	{
		if (_selectedItem == null || _runeAction != RuneActions.Etch || _selectedEnchantmentIndex <= -1)
		{
			AvailableRunes.SetItems(new List<IListElement>());
			MainButton.interactable = false;
			return;
		}
		string selectedEnchantmentNameByIndex = EnchantingUIController.GetSelectedEnchantmentNameByIndex(_selectedItem, _selectedEnchantmentIndex);
		List<InventoryItemListElement> applyableRunesforItem = EnchantingUIController.GetApplyableRunesforItem(_selectedItem, selectedEnchantmentNameByIndex);
		applyableRunesforItem.AddRange(EnchantingUIController.GetBlockedRunesForItem(_selectedItem, selectedEnchantmentNameByIndex, applyableRunesforItem));
		AvailableRunes.SetItems(applyableRunesforItem.Cast<IListElement>().ToList());
	}

	private void ClearEnchantmentList()
	{
		if (EnchantList.childCount > 0)
		{
			foreach (Transform enchant in EnchantList)
			{
				UnityEngine.Object.Destroy(enchant.gameObject);
			}
		}
		_enchantmentRows.Clear();
		_enchantmentColumn.ClampFocus();
		_selectedEnchantmentIndex = -1;
		EnchantList.anchoredPosition = new Vector2(EnchantList.anchoredPosition.x, 0f);
	}

	private void RefreshSelectableEnchantments()
	{
		ItemDrop.ItemData itemData = AvailableItems.GetSingleSelectedItem<InventoryItemListElement>()?.Item1.GetItem();
		List<Tuple<string, bool>> enchantmentEffects = EnchantingUIController.GetEnchantmentEffects(itemData, runecheck: true);
		ClearEnchantmentList();
		float powerModifier = ((_runeAction == RuneActions.Extract) ? GetCurrentPowerModifier() : 1f);
		for (int i = 0; i < enchantmentEffects.Count; i++)
		{
			Tuple<string, bool> tuple = enchantmentEffects[i];
			GameObject gameObject = UnityEngine.Object.Instantiate(EnchantmentListPrefab, EnchantList);
			TMP_Text componentInChildren = gameObject.GetComponentInChildren<TMP_Text>(includeInactive: true);
			Toggle component = gameObject.GetComponent<Toggle>();
			component.onValueChanged.AddListener((bool isOn) =>
			{
				SetSelectedEnchantIndex();
				RefreshWarning();
				UpdateDisplayAvailableOverwriteEnchantments();
				CheckIfActionDoable();
			});
			if (componentInChildren != null)
			{
				componentInChildren.text = tuple.Item1;
				if (_runeAction == RuneActions.Extract && EnchantingUIController.TryGetCappedRuneExtractText(itemData, i, powerModifier, out var text))
				{
					componentInChildren.text = componentInChildren.text + "\n<size=80%><color=#FFB347>" + Localization.instance.Localize("$mod_epicloot_rune_extract_capped_row", text) + "</color></size>";
				}
				MagicTextShimmer.Ensure(componentInChildren);
			}
			bool item = tuple.Item2;
			component.interactable = item && !_locked;
			gameObject.SetActive(value: true);
			_enchantmentRows.Add(new EnchantmentRow
			{
				Toggle = component,
				Focus = gameObject.GetComponent<EffectRowFocus>(),
				Selectable = item
			});
		}
		_enchantmentColumn.ClampFocus();
		RefreshEnchantmentFocus();
		RefreshWarning();
		_focusScrollRequestFrame = Time.frameCount;
		if (itemData != null && !_locked)
		{
			EnchantmentRow enchantmentRow = _enchantmentRows.FirstOrDefault((EnchantmentRow row) => row.Selectable);
			if (enchantmentRow != null)
			{
				enchantmentRow.Toggle.isOn = true;
			}
		}
	}

	private void SetSelectedEnchantIndex()
	{
		for (int i = 0; i < _enchantmentRows.Count; i++)
		{
			Toggle toggle = _enchantmentRows[i].Toggle;
			if (toggle != null && toggle.isOn)
			{
				_selectedEnchantmentIndex = i;
				return;
			}
		}
		_selectedEnchantmentIndex = -1;
	}

	private bool LocalPlayerCanAffordRuneCost(List<InventoryItemListElement> cost)
	{
		return EnchantingTableUIPanelBase.LocalPlayerCanAffordCostOrNone(cost);
	}

	private void SelectMode(RuneActions action)
	{
		_runeAction = action;
		RefreshMainButtonLabel();
		RefreshWarning();
		AvailableRunesWindow.SetActive(action == RuneActions.Etch || action == RuneActions.SetEtch);
		if (AvailableRunes.GetItemCount() > 0)
		{
			AvailableRunes.SetItems(new List<IListElement>());
		}
		RefreshColumnHeaders();
		NewModeSelected(enabled: true);
	}

	private void RefreshWarning()
	{
		string text = Localization.instance.Localize(GetWarningKey(_runeAction));
		if (_runeAction == RuneActions.Extract && _selectedItem != null && EnchantingUIController.TryGetCappedRuneExtractText(_selectedItem, _selectedEnchantmentIndex, GetCurrentPowerModifier(), out var text2))
		{
			text = text + " <color=#FFB347>" + Localization.instance.Localize("$mod_epicloot_rune_extract_capped_warning", Localization.instance.Localize(global::EpicLoot.EpicLoot.GetRarityDisplayName(_selectedItem.GetRarity())), text2) + "</color>";
		}
		Warning.text = text;
	}

	private static string GetWarningKey(RuneActions action)
	{
		return action switch
		{
			RuneActions.Extract => EnchantingUIController.GetRuneExtractWarningKey(),
			RuneActions.SetExtract => EnchantingUIController.GetRuneSetExtractWarningKey(),
			RuneActions.SetEtch => "$mod_epicloot_rune_setetch_warning",
			_ => "$mod_epicloot_rune_etch_warning",
		};
	}

	private void RefreshColumnHeaders()
	{
		switch (_runeAction)
		{
		case RuneActions.SetExtract:
			SetHeader(EnchantHeader, _enchantHeaderDefault, "$mod_epicloot_rune_set_preview");
			break;
		case RuneActions.SetEtch:
			SetHeader(EnchantHeader, _enchantHeaderDefault, "$mod_epicloot_rune_set_result");
			SetHeader(RunesHeader, _runesHeaderDefault, "$mod_epicloot_rune_set_runes_header");
			break;
		default:
			SetHeader(EnchantHeader, _enchantHeaderDefault, null);
			SetHeader(RunesHeader, _runesHeaderDefault, null);
			break;
		}
	}

	private static void SetHeader(TMP_Text header, string shipped, string token)
	{
		if (!(header == null))
		{
			if (token == null)
			{
				header.text = shipped;
				return;
			}
			string text = Localization.instance.Localize(token);
			bool flag = !string.IsNullOrEmpty(shipped) && shipped.Any(char.IsLetter) && shipped == shipped.ToUpperInvariant();
			header.text = (flag ? text.ToUpperInvariant() : text);
		}
	}

	private void NewModeSelected(bool enabled)
	{
		RefreshAvailableItems();
		_selectedEnchantmentIndex = -1;
		if (!enabled)
		{
			MainButton.interactable = false;
			return;
		}
		Tuple<InventoryItemListElement, int> singleSelectedItem = AvailableItems.GetSingleSelectedItem<InventoryItemListElement>();
		if (singleSelectedItem?.Item1.GetItem() == null)
		{
			CostLabel.enabled = false;
			CostList.SetItems(new List<IListElement>());
			AvailableRunes.SetItems(new List<IListElement>());
			MainButton.interactable = false;
			return;
		}
		if (singleSelectedItem?.Item1.GetItem() != _selectedItem)
		{
			_selectedItem = singleSelectedItem.Item1.GetItem();
			_selectedRarity = _selectedItem.GetRarity();
		}
		UpdateDisplaySelectedItemEnchantments();
		bool flag = EnchantingTableUI.instance.SourceTable.IsFeatureUnlocked(EnchantingFeature.Rune);
		if (!flag)
		{
			MainButton.interactable = flag;
		}
	}

	protected override void DoMainAction()
	{
		Tuple<InventoryItemListElement, int> tuple = AvailableItems.GetSelectedItems<InventoryItemListElement>().FirstOrDefault();
		Cancel();
		if (tuple?.Item1.GetItem() == null)
		{
			return;
		}
		Tuple<float, float> featureCurrentValue = EnchantingTableUI.instance.SourceTable.GetFeatureCurrentValue(EnchantingFeature.Rune);
		float costReduction = EnchantingTableUIPanelBase.GetCostReduction(featureCurrentValue.Item1);
		float powerModifier = EnchantingTableUIPanelBase.GetPowerModifier(featureCurrentValue.Item2);
		ItemDrop.ItemData item = tuple.Item1.GetItem();
		bool flag = (EditsSelectedItem() ? InventoryManagement.Instance.IsEditable(item) : InventoryManagement.Instance.GetAllItems().Contains(item));
		if (item != _selectedItem || !flag || (!IsSetMode && !EnchantingUIController.CanRunifyEffect(item.GetMagicItem(), _selectedEnchantmentIndex)))
		{
			AbortMainAction("the selected item or enchantment is no longer valid", missingRequirements: false, flag ? null : item);
			return;
		}
		switch (_runeAction)
		{
		case RuneActions.Extract:
			ExtractSelectedEnchantment(item, costReduction, powerModifier);
			break;
		case RuneActions.Etch:
			EtchSelectedRune(item, costReduction);
			break;
		case RuneActions.SetExtract:
			ExtractSelectedSet(item, costReduction);
			break;
		case RuneActions.SetEtch:
			EtchSelectedSetRune(item, costReduction);
			break;
		}
	}

	private void FinishMainAction()
	{
		DeselectAll();
		RefreshAvailableItems();
		_selectedEnchantmentIndex = -1;
		CostList.SetItems(new List<IListElement>());
		AvailableRunes.SetItems(new List<IListElement>());
	}

	private void PaymentFailed()
	{
		AbortMainAction("the cost or the item could not be taken");
	}

	private void ExtractSelectedEnchantment(ItemDrop.ItemData item, float costReduction, float powerModifier)
	{
		if (EnchantingUIController.GetRuneExtractMode() != RuneExtractMode.KeepItem && ItemFavorites.IsProtected(item))
		{
			AbortMainAction("the item is favorited");
			return;
		}
		List<InventoryItemListElement> runeExtractCost = EnchantingUIController.GetRuneExtractCost(item, _selectedRarity, costReduction);
		ItemDrop.ItemData RuneWithEnchant = EnchantingUIController.BuildEnchantedRune(item, _selectedEnchantmentIndex, powerModifier);
		if (RuneWithEnchant == null)
		{
			AbortMainAction("the rune could not be built");
			return;
		}
		Player localPlayer = Player.m_localPlayer;
		if (!localPlayer.NoCostCheat() && !EnchantingTableUIPanelBase.LocalPlayerCanAffordCost(runeExtractCost))
		{
			AbortMainAction("the cost can no longer be paid", missingRequirements: true);
			return;
		}
		RuneExtractMode mode = EnchantingUIController.GetRuneExtractMode();
		List<InventoryItemListElement> reclaimedSockets = null;
		InventoryManagement.Payment payment = new InventoryManagement.Payment();
		if (mode == RuneExtractMode.DestroyItem)
		{
			if (item.IsMagic(out var magicItem) && magicItem.Sockets.Count > 0)
			{
				reclaimedSockets = EnchantingUIController.ReclaimSockets(magicItem);
			}
			if (localPlayer.IsItemEquiped(item))
			{
				localPlayer.UnequipItem(item, triggerEquipEffects: false);
			}
			payment.Exact(item, 1);
		}
		int effectIndex = _selectedEnchantmentIndex;
		PayThen(payment.Cost(runeExtractCost), (InventoryManagement.Receipt receipt) =>
		{
			bool flag = mode == RuneExtractMode.ReduceEnchants || mode == RuneExtractMode.ReduceEnchantsAndRarity;
			if (flag && !InventoryManagement.Instance.IsEditable(item))
			{
				receipt.Refund();
				AbortMainAction("the item moved before it could be changed", missingRequirements: false, item);
			}
			else
			{
				if (flag)
				{
					EnchantingUIController.ReduceItemAfterRuneExtract(item, effectIndex, mode == RuneExtractMode.ReduceEnchantsAndRarity);
				}
				if (reclaimedSockets != null)
				{
					EnchantingTableUIPanelBase.GiveItemsToPlayer(reclaimedSockets);
				}
				InventoryManagement.Instance.GiveItem(RuneWithEnchant);
				FinishMainAction();
			}
		}, PaymentFailed);
	}

	private void EtchSelectedRune(ItemDrop.ItemData item, float costReduction)
	{
		ItemDrop.ItemData rune = AvailableRunes.GetSingleSelectedItem<InventoryItemListElement>()?.Item1.GetItem();
		string selectedEnchantmentNameByIndex = EnchantingUIController.GetSelectedEnchantmentNameByIndex(item, _selectedEnchantmentIndex);
		bool flag = rune != null && InventoryManagement.Instance.GetAllItems().Contains(rune);
		if (!flag || rune == item || !EnchantingUIController.GetApplyableRunesforItem(item, selectedEnchantmentNameByIndex).Any((InventoryItemListElement x) => x.GetItem() == rune))
		{
			AbortMainAction("the selected rune is no longer available for this enchantment", missingRequirements: false, flag ? null : rune);
			return;
		}
		List<InventoryItemListElement> runeEtchCost = EnchantingUIController.GetRuneEtchCost(item, _selectedRarity, costReduction);
		if (!Player.m_localPlayer.NoCostCheat() && !EnchantingTableUIPanelBase.LocalPlayerCanAffordCost(runeEtchCost))
		{
			AbortMainAction("the cost can no longer be paid", missingRequirements: true);
			return;
		}
		MagicItem etched = EnchantingUIController.BuildRuneEtchResult(item, rune, _selectedEnchantmentIndex);
		if (etched == null)
		{
			AbortMainAction("the etch could not be applied");
			return;
		}
		PayThen(new InventoryManagement.Payment().Exact(rune, 1).Cost(runeEtchCost), (InventoryManagement.Receipt receipt) =>
		{
			if (!InventoryManagement.Instance.IsEditable(item))
			{
				receipt.Refund();
				AbortMainAction("the item moved before it could be changed", missingRequirements: false, item);
			}
			else
			{
				EnchantingUIController.ApplyRuneEtch(item, etched);
				if (_successDialog != null)
				{
					UnityEngine.Object.Destroy(_successDialog);
				}
				_successDialog = EnchantingUIController.ShowRuneEtchSuccessDialog(item);
				_successDialog.SetActive(value: true);
				FinishMainAction();
			}
		}, PaymentFailed);
	}

	private void ExtractSelectedSet(ItemDrop.ItemData item, float costReduction)
	{
		if (ItemFavorites.IsProtected(item))
		{
			AbortMainAction("the item is favorited");
			return;
		}
		List<InventoryItemListElement> runeSetExtractCost = EnchantingUIController.GetRuneSetExtractCost(item, _selectedRarity, costReduction);
		ItemDrop.ItemData setRune = EnchantingUIController.BuildSetRune(item);
		if (setRune == null)
		{
			AbortMainAction("the item is no longer a piece of a known set, or the set rune could not be built");
			return;
		}
		Player localPlayer = Player.m_localPlayer;
		if (!localPlayer.NoCostCheat() && !EnchantingTableUIPanelBase.LocalPlayerCanAffordCost(runeSetExtractCost))
		{
			AbortMainAction("the cost can no longer be paid", missingRequirements: true);
			return;
		}
		RuneSetExtractMode mode = EnchantingUIController.GetRuneSetExtractMode();
		List<InventoryItemListElement> reclaimedSockets = null;
		InventoryManagement.Payment payment = new InventoryManagement.Payment();
		if (mode == RuneSetExtractMode.DestroyItem)
		{
			if (item.IsMagic(out var magicItem) && magicItem.Sockets.Count > 0)
			{
				reclaimedSockets = EnchantingUIController.ReclaimSockets(magicItem);
			}
			if (localPlayer.IsItemEquiped(item))
			{
				localPlayer.UnequipItem(item, triggerEquipEffects: false);
			}
			payment.Exact(item, 1);
		}
		PayThen(payment.Cost(runeSetExtractCost), (InventoryManagement.Receipt receipt) =>
		{
			if (mode == RuneSetExtractMode.StripSet)
			{
				if (!InventoryManagement.Instance.IsEditable(item))
				{
					receipt.Refund();
					AbortMainAction("the item moved before it could be changed", missingRequirements: false, item);
					return;
				}
				EnchantingUIController.StripSetAfterExtract(item);
			}
			if (reclaimedSockets != null)
			{
				EnchantingTableUIPanelBase.GiveItemsToPlayer(reclaimedSockets);
			}
			InventoryManagement.Instance.GiveItem(setRune);
			FinishMainAction();
		}, PaymentFailed);
	}

	private void EtchSelectedSetRune(ItemDrop.ItemData item, float costReduction)
	{
		ItemDrop.ItemData rune = GetSelectedRune();
		bool flag = rune != null && InventoryManagement.Instance.GetAllItems().Contains(rune);
		if (!flag || rune == item || !EnchantingUIController.GetApplyableSetRunesForItem(item).Any((InventoryItemListElement x) => x.GetItem() == rune))
		{
			AbortMainAction("the selected set rune is no longer available for this item", missingRequirements: false, flag ? null : rune);
			return;
		}
		List<InventoryItemListElement> runeSetEtchCost = EnchantingUIController.GetRuneSetEtchCost(item, _selectedRarity, costReduction);
		if (!Player.m_localPlayer.NoCostCheat() && !EnchantingTableUIPanelBase.LocalPlayerCanAffordCost(runeSetEtchCost))
		{
			AbortMainAction("the cost can no longer be paid", missingRequirements: true);
			return;
		}
		MagicItem etched = EnchantingUIController.BuildSetEtchResult(item, rune);
		if (etched == null)
		{
			AbortMainAction("the set rune no longer fits this item");
			return;
		}
		PayThen(new InventoryManagement.Payment().Exact(rune, 1).Cost(runeSetEtchCost), (InventoryManagement.Receipt receipt) =>
		{
			if (!InventoryManagement.Instance.IsEditable(item))
			{
				receipt.Refund();
				AbortMainAction("the item moved before it could be changed", missingRequirements: false, item);
			}
			else
			{
				EnchantingUIController.ApplySetEtch(item, etched);
				if (_successDialog != null)
				{
					UnityEngine.Object.Destroy(_successDialog);
				}
				_successDialog = EnchantingUIController.ShowRuneEtchSuccessDialog(item);
				_successDialog.SetActive(value: true);
				FinishMainAction();
			}
		}, PaymentFailed);
	}

	private void AbortMainAction(string reason, bool missingRequirements = false, ItemDrop.ItemData unavailable = null)
	{
		global::EpicLoot.EpicLoot.LogWarning($"[Rune] {_runeAction} cancelled: {reason}.");
		if (missingRequirements)
		{
			Player.m_localPlayer?.Message(MessageHud.MessageType.Center, "$msg_missingrequirement");
		}
		EnchantingTableUIPanelBase.NotifyItemsUnavailable(unavailable);
		RefreshAvailableItems();
		_selectedEnchantmentIndex = -1;
		CostList.SetItems(new List<IListElement>());
		AvailableRunes.SetItems(new List<IListElement>());
		CheckIfActionDoable();
	}

	private void RefreshMainButtonLabel()
	{
		switch (_runeAction)
		{
		case RuneActions.Extract:
			SetMainButtonLabel("$mod_epicloot_rune_extract");
			break;
		case RuneActions.SetExtract:
			SetMainButtonLabel("$mod_epicloot_rune_setextract_action");
			break;
		case RuneActions.SetEtch:
			SetMainButtonLabel("$mod_epicloot_rune_setetch_action");
			break;
		default:
			SetMainButtonLabel("$mod_epicloot_rune_etch");
			break;
		}
	}

	private void SetMainButtonLabel(string token)
	{
		string text = Localization.instance.Localize(token);
		if (_buttonLabel != null)
		{
			_buttonLabel.text = text;
		}
	}

	protected override AudioClip GetCompleteAudioClip()
	{
		return RunicActionCompleted;
	}

	public void RefreshAvailableItems()
	{
		List<InventoryItemListElement> source = _runeAction switch
		{
			RuneActions.Extract => EnchantingUIController.GetRuneModifyableItems(allowBound: false),
			RuneActions.Etch => EnchantingUIController.GetRuneModifyableItems(allowBound: true),
			RuneActions.SetExtract => EnchantingUIController.GetRuneSetExtractItems(),
			RuneActions.SetEtch => EnchantingUIController.GetRuneSetEtchItems(),
			_ => new List<InventoryItemListElement>(),
		};
		AvailableItems.SetItems(source.Cast<IListElement>().ToList());
		if (IsSetMode)
		{
			ClearEnchantmentList();
		}
		else
		{
			RefreshSelectableEnchantments();
		}
		AvailableItems.DeselectAll();
		OnSelectedItemsChanged();
	}

	protected override void OnSelectedItemsChanged()
	{
		Tuple<InventoryItemListElement, int> singleSelectedItem = AvailableItems.GetSingleSelectedItem<InventoryItemListElement>();
		if (singleSelectedItem?.Item1.GetItem() != null)
		{
			_selectedItem = singleSelectedItem.Item1.GetItem();
			_selectedRarity = _selectedItem.GetRarity();
			UpdateDisplaySelectedItemEnchantments();
			return;
		}
		ClearEnchantmentList();
		if (IsSetMode)
		{
			_selectedItem = null;
			CostList.SetItems(new List<IListElement>());
			AvailableRunes.SetItems(new List<IListElement>());
			MainButton.interactable = false;
		}
	}

	protected void OnSelectedOverrideRuneChanged()
	{
		if (_runeAction == RuneActions.SetEtch)
		{
			RefreshSetPreview();
		}
		CheckIfActionDoable();
	}

	private void CheckIfActionDoable()
	{
		MainButton.interactable = IsActionDoable();
	}

	private bool IsActionDoable()
	{
		if (_selectedItem == null)
		{
			return false;
		}
		LegendarySetInfo set;
		switch (_runeAction)
		{
		case RuneActions.Extract:
		case RuneActions.Etch:
			if (_selectedEnchantmentIndex == -1 || !EnchantingUIController.CanRunifyEffect(_selectedItem.GetMagicItem(), _selectedEnchantmentIndex))
			{
				return false;
			}
			break;
		case RuneActions.SetExtract:
			if (!EnchantingUIController.TryGetSetExtractSource(_selectedItem, out set))
			{
				return false;
			}
			break;
		}
		List<InventoryItemListElement> currentCost = GetCurrentCost(_selectedItem);
		CostList.SetItems(GetCostDisplay(currentCost));
		if (_runeAction == RuneActions.Etch || _runeAction == RuneActions.SetEtch)
		{
			ItemDrop.ItemData selectedRune = GetSelectedRune();
			if (selectedRune == null)
			{
				return false;
			}
			if (_runeAction == RuneActions.SetEtch && !EnchantingUIController.TryResolveSetEtch(_selectedItem, selectedRune, out set, out var _))
			{
				return false;
			}
		}
		return LocalPlayerCanAffordRuneCost(currentCost);
	}

	public override bool CanCancel()
	{
		if (!base.CanCancel())
		{
			if (_successDialog != null)
			{
				return _successDialog.activeSelf;
			}
			return false;
		}
		return true;
	}

	public override void Cancel()
	{
		base.Cancel();
		RefreshMainButtonLabel();
		if (_successDialog != null && _successDialog.activeSelf)
		{
			UnityEngine.Object.Destroy(_successDialog);
			_successDialog = null;
		}
	}

	public override void Lock()
	{
		base.Lock();
		foreach (ModeToggle mode in _modes)
		{
			mode.Toggle.interactable = false;
		}
		MainButton.interactable = false;
		foreach (EnchantmentRow enchantmentRow in _enchantmentRows)
		{
			if (enchantmentRow.Toggle != null)
			{
				enchantmentRow.Toggle.interactable = false;
			}
		}
	}

	public override void Unlock()
	{
		base.Unlock();
		foreach (ModeToggle mode in _modes)
		{
			mode.Toggle.interactable = true;
		}
		foreach (EnchantmentRow enchantmentRow in _enchantmentRows)
		{
			if (enchantmentRow.Toggle != null)
			{
				enchantmentRow.Toggle.interactable = enchantmentRow.Selectable;
			}
		}
	}
}
