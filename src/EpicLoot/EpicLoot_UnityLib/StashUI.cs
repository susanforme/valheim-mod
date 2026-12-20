using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EpicLoot_UnityLib;

public class StashUI : EnchantingTableUIPanelBase
{
	private const float EmptyCellAlpha = 0.25f;

	private const float CapacityLabelMargin = 2f;

	private const float CapacityLabelHeight = 48f;

	private const float CapacityLabelY = -62f;

	private const float CapacityLabelMinFontSize = 10f;

	public TMP_Text CapacityLabel;

	public MultiSelectItemList MaterialsList;

	public MultiSelectItemList ShardstonesList;

	public Button TakeAllMaterialsButton;

	public Button TakeAllShardstonesButton;

	private const string TakeAllInput = "JoyLStick";

	private readonly Dictionary<string, StashEntry> _entries = new Dictionary<string, StashEntry>();

	private EnchantingTable _table;

	private EnchantingTableStash _stash;

	private bool _hadAccess;

	private GameObject _takeAllMaterialsHint;

	private GameObject _takeAllShardstonesHint;

	protected override string MainActionInput => "JoyRStick";

	protected override void OnSelectedItemsChanged()
	{
	}

	public override void Awake()
	{
		base.Awake();
		MultiSelectListFocusController component = GetComponent<MultiSelectListFocusController>();
		if (component != null)
		{
			component.SetPanes(new IGamepadFocusPane[2] { MaterialsList, ShardstonesList });
		}
		if (TakeAllMaterialsButton != null)
		{
			TakeAllMaterialsButton.onClick.AddListener(() =>
			{
				OnTakeAllClicked(StashCatalog.MaterialGrid);
			});
			_takeAllMaterialsHint = EnchantingTableUIPanelBase.FindGamepadHint(TakeAllMaterialsButton.transform);
		}
		if (TakeAllShardstonesButton != null)
		{
			TakeAllShardstonesButton.onClick.AddListener(() =>
			{
				OnTakeAllClicked(StashCatalog.ShardstoneGrid);
			});
			_takeAllShardstonesHint = EnchantingTableUIPanelBase.FindGamepadHint(TakeAllShardstonesButton.transform);
		}
		FitCapacityLabelBetweenButtons();
	}

	private void FitCapacityLabelBetweenButtons()
	{
		if (!(CapacityLabel == null) && !(TakeAllMaterialsButton == null) && !(TakeAllShardstonesButton == null))
		{
			RectTransform rectTransform = (RectTransform)TakeAllMaterialsButton.transform;
			RectTransform rectTransform2 = (RectTransform)TakeAllShardstonesButton.transform;
			float num = rectTransform2.anchoredPosition.x - rectTransform2.rect.width / 2f - (rectTransform.anchoredPosition.x + rectTransform.rect.width / 2f);
			RectTransform rectTransform3 = CapacityLabel.rectTransform;
			rectTransform3.sizeDelta = new Vector2(num - 4f, 48f);
			rectTransform3.anchoredPosition = new Vector2(rectTransform3.anchoredPosition.x, -62f);
			CapacityLabel.fontSizeMax = CapacityLabel.fontSize;
			CapacityLabel.fontSizeMin = 10f;
			CapacityLabel.enableAutoSizing = true;
			CapacityLabel.overflowMode = TextOverflowModes.Overflow;
		}
	}

	public void OnEnable()
	{
		Unsubscribe();
		_table = ((EnchantingTableUI.instance != null) ? EnchantingTableUI.instance.SourceTable : null);
		_stash = ((_table != null) ? _table.Stash : null);
		if (_stash != null)
		{
			_stash.OnChanged += Refresh;
			_table.OnAnyFeatureLevelChanged += Refresh;
			_stash.HasAccess(flash: true);
		}
		Refresh();
	}

	public void OnDisable()
	{
		Unsubscribe();
	}

	private void Unsubscribe()
	{
		if (_stash != null)
		{
			_stash.OnChanged -= Refresh;
		}
		if (_table != null)
		{
			_table.OnAnyFeatureLevelChanged -= Refresh;
		}
		_stash = null;
		_table = null;
	}

	public override void Update()
	{
		base.Update();
		if (_stash != null && _stash.HasAccess() != _hadAccess)
		{
			Refresh();
		}
		UpdateTakeAllGamepadInput();
		if (_locked || !ZInput.IsGamepadActive())
		{
			return;
		}
		if (ShardstonesList.HasGamepadFocus())
		{
			ShardstonesList.ScrollWithRightStick();
		}
		if (ZInput.GetButtonDown("JoyButtonA"))
		{
			MultiSelectItemListElement multiSelectItemListElement = MaterialsList.GetFocusedElement() ?? ShardstonesList.GetFocusedElement();
			if (multiSelectItemListElement != null)
			{
				ZInput.ResetButtonStatus("JoyButtonA");
				OnCellClicked(multiSelectItemListElement);
			}
		}
	}

	public void Refresh()
	{
		if (MaterialsList == null || ShardstonesList == null)
		{
			return;
		}
		MaterialsList.SetItems(BuildEntries(StashCatalog.MaterialGrid));
		ShardstonesList.SetItems(BuildEntries(StashCatalog.ShardstoneGrid));
		StyleCells();
		bool flag = _stash != null && _stash.CanDeposit;
		_hadAccess = _stash != null && _stash.HasAccess();
		if (CapacityLabel != null)
		{
			int num = (flag ? _stash.Capacity : 0);
			TMP_Text capacityLabel = CapacityLabel;
			string text;
			if (flag)
			{
				if (_hadAccess)
				{
					text = ((num > 0) ? Localization.instance.Localize("$mod_epicloot_storage_capacity", num.ToString()) : Localization.instance.Localize("$mod_epicloot_storage_unlimited"));
				}
				else
				{
					text = Localization.instance.Localize("$mod_epicloot_storage_warded");
				}
			}
			else
			{
				text = Localization.instance.Localize("$mod_epicloot_storage_locked");
			}
			capacityLabel.text = text;
		}
		if (MainButton != null)
		{
			MainButton.interactable = flag && _hadAccess && HasStashableItems();
		}
		if (TakeAllMaterialsButton != null)
		{
			TakeAllMaterialsButton.interactable = HasAnyStored(StashCatalog.MaterialGrid);
		}
		if (TakeAllShardstonesButton != null)
		{
			TakeAllShardstonesButton.interactable = HasAnyStored(StashCatalog.ShardstoneGrid);
		}
	}

	private bool HasAnyStored(IReadOnlyList<StashItemKind> kinds)
	{
		if (_stash != null)
		{
			return kinds.Any((StashItemKind kind) => _stash.GetCount(kind.PrefabName) > 0);
		}
		return false;
	}

	private void UpdateTakeAllGamepadInput()
	{
		Button button = null;
		if (!_locked && ZInput.IsGamepadActive())
		{
			if (MaterialsList.HasGamepadFocus())
			{
				button = TakeAllMaterialsButton;
			}
			else
			{
				button = (ShardstonesList.HasGamepadFocus() ? TakeAllShardstonesButton : null);
			}
		}
		bool flag = button != null && button.IsInteractable();
		SetHintActive(_takeAllMaterialsHint, flag && button == TakeAllMaterialsButton);
		SetHintActive(_takeAllShardstonesHint, flag && button == TakeAllShardstonesButton);
		if (flag && ZInput.GetButtonDown("JoyLStick"))
		{
			ZInput.ResetButtonStatus("JoyLStick");
			button.onClick.Invoke();
		}
	}

	private static void SetHintActive(GameObject hint, bool active)
	{
		if (hint != null && hint.activeSelf != active)
		{
			hint.SetActive(active);
		}
	}

	private void OnTakeAllClicked(IReadOnlyList<StashItemKind> kinds)
	{
		if (!_locked && _stash != null)
		{
			if (Audio != null && MainActionSFX != null)
			{
				Audio.PlayOneShot(MainActionSFX);
			}
			_stash.WithdrawAll(kinds);
		}
	}

	private List<IListElement> BuildEntries(IReadOnlyList<StashItemKind> kinds)
	{
		HashSet<string> heldUnidentifiedBiomes = GetHeldUnidentifiedBiomes(kinds);
		List<IListElement> list = new List<IListElement>(kinds.Count);
		foreach (StashItemKind kind in kinds)
		{
			if (kind.Kind != StashKind.Unidentified || heldUnidentifiedBiomes.Contains(kind.Family))
			{
				if (!_entries.TryGetValue(kind.PrefabName, out var value))
				{
					value = new StashEntry
					{
						PrefabName = kind.PrefabName,
						Item = kind.CreateItem(0)
					};
					_entries[kind.PrefabName] = value;
				}
				value.Item.m_stack = ((_stash != null) ? _stash.GetCount(kind.PrefabName) : 0);
				list.Add(value);
			}
		}
		return list;
	}

	private HashSet<string> GetHeldUnidentifiedBiomes(IReadOnlyList<StashItemKind> kinds)
	{
		HashSet<string> hashSet = new HashSet<string>();
		if (_stash == null)
		{
			return hashSet;
		}
		foreach (StashItemKind kind in kinds)
		{
			if (kind.Kind == StashKind.Unidentified && _stash.GetCount(kind.PrefabName) > 0)
			{
				hashSet.Add(kind.Family);
			}
		}
		return hashSet;
	}

	private void StyleCells()
	{
		MaterialsList.ForeachElement(StyleCell);
		ShardstonesList.ForeachElement(StyleCell);
	}

	private void StyleCell(int _, MultiSelectItemListElement element)
	{
		StashEntry stashEntry = element.GetListElement() as StashEntry;
		bool flag = stashEntry == null || stashEntry.GetMax() <= 0;
		if (element.ItemIcon != null)
		{
			Color color = element.ItemIcon.color;
			color.a = (flag ? 0.25f : 1f);
			element.ItemIcon.color = color;
		}
		if ((element.MagicBG != null) & flag)
		{
			element.MagicBG.enabled = false;
		}
		if (element.ItemTotalQuantity != null)
		{
			element.ItemTotalQuantity.text = (flag ? string.Empty : stashEntry.GetMax().ToString());
		}
		Button component = element.GetComponent<Button>();
		if (component != null)
		{
			component.onClick.RemoveAllListeners();
			component.onClick.AddListener(() =>
			{
				OnCellClicked(element);
			});
		}
	}

	private void OnCellClicked(MultiSelectItemListElement element)
	{
		if (!_locked && _stash != null && element.GetListElement() is StashEntry stashEntry && stashEntry.GetMax() > 0)
		{
			if (Audio != null && MainActionSFX != null)
			{
				Audio.PlayOneShot(MainActionSFX);
			}
			_stash.Withdraw(stashEntry.PrefabName, stashEntry.Item.m_shared.m_maxStackSize);
		}
	}

	private static bool HasStashableItems()
	{
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer != null)
		{
			return localPlayer.GetInventory().GetAllItems().Any(StashCatalog.IsStashable);
		}
		return false;
	}

	protected override void OnMainButtonClicked()
	{
		if (Audio != null && MainActionSFX != null)
		{
			Audio.PlayOneShot(MainActionSFX);
		}
		DoMainAction();
	}

	protected override void DoMainAction()
	{
		if (_stash != null && _stash.CanDeposit)
		{
			_stash.DepositAll();
		}
		Refresh();
	}

	public override void Lock()
	{
		base.Lock();
		StyleCells();
	}

	public override void Unlock()
	{
		base.Unlock();
		StyleCells();
	}
}
