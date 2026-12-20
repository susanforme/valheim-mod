using System;
using System.Collections.Generic;
using EpicLoot;
using EpicLoot.Compatibility;
using EpicLoot.Config;
using EpicLoot.CraftingV2;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace EpicLoot_UnityLib;

public class MultiSelectItemListElement : MonoBehaviour
{
	public const string TotalQuantityFormat = "/ {0}";

	public const string ReadOnlyQuantityFormat = "{0}";

	public const string StorageCountColor = "#9BDB9B";

	public const string BlockedReasonColor = "#FF8A80";

	private const float BlockedAlpha = 0.45f;

	public Button MainButton;

	public Toggle SelectedToggle;

	public GameObject SelectedBackground;

	public TMP_Text ItemName;

	public Image MagicBG;

	public Image ItemIcon;

	public TMP_Text ItemTotalQuantity;

	public TMP_InputField ItemSelectedQuantity;

	public Button QuantityUpButton;

	public Button QuantityDownButton;

	public UITooltip Tooltip;

	[FormerlySerializedAs("ItemTooltip")]
	public UITooltip ItemHoverTooltip;

	public bool ReadOnly;

	public bool CheckPlayerInventory;

	public bool NoMax;

	public bool UseEnchantAsName;

	public AudioSource Audio;

	public AudioClip OnClickSFX;

	public GameObject GamepadFocusIndicator;

	[NonSerialized]
	public bool SuppressEvents;

	private IListElement _item;

	private int _selectedQuantity;

	private bool _locked;

	private bool _hasGamepadFocus;

	private List<string> _enchantmentSearchNames;

	private CanvasGroup _canvasGroup;

	private static readonly HashSet<string> ReportedFailures = new HashSet<string>();

	private string BlockedReason => (_item as InventoryItemListElement)?.BlockedReason;

	public bool IsBlocked => BlockedReason != null;

	public event Action<MultiSelectItemListElement, bool, int> OnSelectionChanged;

	public void Awake()
	{
		if (ItemIcon != null || MagicBG != null)
		{
			Material material = InventoryGui.instance.m_dragItemPrefab.transform.Find("icon").GetComponent<Image>().material;
			if (material != null)
			{
				if (ItemIcon != null)
				{
					ItemIcon.material = material;
				}
				if (MagicBG != null)
				{
					MagicBG.material = material;
				}
			}
		}
		if (Tooltip != null)
		{
			GameObject tooltipPrefab = StoreGui.instance.m_listElement.GetComponent<UITooltip>().m_tooltipPrefab;
			Tooltip.m_tooltipPrefab = tooltipPrefab;
		}
		else
		{
			ItemHoverTooltip = gameObject.AddComponent<UITooltip>();
			ItemHoverTooltip.m_tooltipPrefab = StoreGui.instance.m_listElement.GetComponent<UITooltip>().m_tooltipPrefab;
		}
		EnchantingUIController.SetupUIAudioSource(Audio);
		if (!ReadOnly)
		{
			if (MainButton != null)
			{
				MainButton.onClick.AddListener(OnClicked);
			}
			if (ItemSelectedQuantity != null)
			{
				ItemSelectedQuantity.onEndEdit.AddListener(OnSelectedAmountChanged);
			}
			if (SelectedToggle != null)
			{
				SelectedToggle.onValueChanged.AddListener(OnSelectedToggleChanged);
			}
			if (QuantityUpButton != null)
			{
				QuantityUpButton.onClick.AddListener(OnQuantityUpButtonClicked);
			}
			if (QuantityDownButton != null)
			{
				QuantityDownButton.onClick.AddListener(OnQuantityDownButtonClicked);
			}
		}
		Refresh();
	}

	public void Update()
	{
		if (!_locked && ZInput.IsGamepadActive() && HasGamepadFocus() && !ReadOnly)
		{
			if (ZInput.GetButtonDown("JoyButtonA"))
			{
				OnClicked();
				ZInput.ResetButtonStatus("JoyButtonA");
			}
			else if (ZInput.GetButtonDown("JoyDPadUp"))
			{
				SelectQuantity(_selectedQuantity + 1, noSound: false);
			}
			else if (ZInput.GetButtonDown("JoyDPadDown"))
			{
				SelectQuantity(_selectedQuantity - 1, noSound: false);
			}
		}
		RefreshGamepadFocusIndicator();
	}

	private void OnClicked()
	{
		if (IsSelected())
		{
			Deselect(noSound: false);
		}
		else
		{
			SelectMaxQuantity(noSound: false);
		}
	}

	public void SelectMaxQuantity(bool noSound)
	{
		int quantity = ((NoMax || _item == null) ? 1 : (_item?.GetItem()?.m_stack).GetValueOrDefault());
		SelectQuantity(quantity, noSound);
	}

	public bool IsSelected()
	{
		return _selectedQuantity > 0;
	}

	public bool IsMaxSelected()
	{
		if (_item != null)
		{
			return _selectedQuantity >= _item.GetItem().m_stack;
		}
		return _selectedQuantity > 0;
	}

	private void OnSelectedAmountChanged(string typedInAmount)
	{
		if (!int.TryParse(typedInAmount, out var result))
		{
			Deselect(noSound: false);
		}
		else
		{
			SelectQuantity(result, noSound: false);
		}
	}

	private void OnSelectedToggleChanged(bool _)
	{
		if (SelectedToggle.isOn)
		{
			SelectMaxQuantity(noSound: true);
		}
		else
		{
			Deselect(noSound: true);
		}
	}

	private void OnQuantityUpButtonClicked()
	{
		SelectQuantity(_selectedQuantity + 1, noSound: false);
	}

	private void OnQuantityDownButtonClicked()
	{
		SelectQuantity(_selectedQuantity - 1, noSound: false);
	}

	public void SetItem(IListElement item)
	{
		bool flag = _item == item;
		_item = item;
		_enchantmentSearchNames = null;
		if (_item?.GetItem() == null)
		{
			if (MagicBG != null)
			{
				MagicBG.enabled = false;
			}
			if (ItemIcon != null)
			{
				ItemIcon.sprite = null;
			}
			if (ItemName != null)
			{
				ItemName.text = Common.EpicText.Word("mod_epicloot_no_item");
			}
			if (Tooltip != null)
			{
				Tooltip.m_topic = string.Empty;
				Tooltip.m_text = string.Empty;
			}
			if (ItemHoverTooltip != null)
			{
				ItemHoverTooltip.Set("", "");
			}
		}
		else
		{
			ItemDrop.ItemData item2 = _item.GetItem();
			try
			{
				ShowItem(item2);
			}
			catch (Exception e)
			{
				ReportItemFailure(item2, e, shownPlainly: true);
				ShowPlainItem(item2);
			}
		}
		if (!flag)
		{
			Deselect(noSound: true);
		}
		ItemFavorites.UpdateStar(ItemIcon, ReadOnly ? null : _item?.GetItem());
		ItemBackgroundHelper.UpdateIconSetMarker(ItemIcon, _item?.GetItem());
		RefreshGamepadFocusIndicator();
	}

	private void ShowItem(ItemDrop.ItemData item)
	{
		EnchantingUIController.SetMagicItem(this, item, Tooltip);
		CheckAndSetNameToEnchantingEffects();
		int storageCount = GetStorageCount();
		if (Tooltip != null && storageCount > 0)
		{
			string text = Localization.instance.Localize("$mod_epicloot_storagecount", storageCount.ToString());
			UITooltip tooltip = Tooltip;
			tooltip.m_text = tooltip.m_text + "\n<color=#9BDB9B>" + text + "</color>";
		}
		if (ItemName != null)
		{
			ItemName.text += _item.GetDisplayNameSuffix();
		}
		if (ItemHoverTooltip != null)
		{
			EnchantingUIController.SetItemTooltip(item, ItemHoverTooltip);
		}
		if (IsBlocked)
		{
			string text2 = "\n\n<color=#FF8A80>" + BlockedReason + "</color>";
			if (Tooltip != null)
			{
				Tooltip.m_text += text2;
			}
			if (ItemHoverTooltip != null)
			{
				ItemHoverTooltip.m_text += text2;
			}
		}
	}

	private void ShowPlainItem(ItemDrop.ItemData item)
	{
		try
		{
			if (ItemIcon != null)
			{
				Sprite[] array = item.m_shared?.m_icons;
				ItemIcon.sprite = ((array == null || array.Length == 0) ? null : array[Mathf.Clamp(item.m_variant, 0, array.Length - 1)]);
			}
			if (MagicBG != null)
			{
				MagicBG.enabled = false;
			}
			string text = Localization.instance.Localize(item.m_shared?.m_name ?? string.Empty);
			if (ItemName != null)
			{
				ItemName.text = text + _item.GetDisplayNameSuffix();
			}
			if (Tooltip != null)
			{
				Tooltip.m_topic = text;
				Tooltip.m_text = string.Empty;
			}
			if (ItemHoverTooltip != null)
			{
				ItemHoverTooltip.Set(text, string.Empty);
			}
		}
		catch (Exception e)
		{
			ReportItemFailure(item, e, shownPlainly: false);
		}
	}

	internal static void ReportItemFailure(ItemDrop.ItemData item, Exception e, bool shownPlainly)
	{
		string text = ((item?.m_dropPrefab != null) ? item.m_dropPrefab.name : (item?.m_shared?.m_name ?? "<no item>"));
		string text2 = (shownPlainly ? "so its row shows it plainly" : "so its row may be incomplete");
		ReportOnce(text, e, "Could not show " + text + " normally in an enchanting table list, " + text2 + ". Something run for this item (usually another mod's patch on its name, icon or tooltip) threw:");
	}

	internal static void ReportOnce(string key, Exception e, string message)
	{
		if (ReportedFailures.Add(key + "|" + e.GetType().FullName + "|" + e.Message))
		{
			global::EpicLoot.EpicLoot.LogErrorForce($"{message}\n{e}");
		}
	}

	private int GetStorageCount()
	{
		if (!CheckPlayerInventory || !ELConfig.ShowStorageCounts.Value || _item?.GetItem() == null)
		{
			return 0;
		}
		return InventoryManagement.Instance.CountProviderItem(_item.GetItem());
	}

	private bool CheckAndSetNameToEnchantingEffects()
	{
		if (UseEnchantAsName && _item.GetEnchantName() != string.Empty)
		{
			ItemName.text = _item.GetEnchantName();
			MagicTextShimmer.Ensure(ItemName);
			ItemName.alignment = TextAlignmentOptions.Left;
			ItemName.GetComponent<RectTransform>().offsetMax = new Vector2(-5f, 0f);
			return true;
		}
		return false;
	}

	public void Deselect(bool noSound)
	{
		SelectQuantity(0, noSound);
	}

	public void SelectQuantity(int quantity, bool noSound)
	{
		if (IsBlocked)
		{
			quantity = 0;
		}
		int selectedQuantity = _selectedQuantity;
		if (_item == null)
		{
			_selectedQuantity = Mathf.Clamp(quantity, 0, 1);
		}
		else if (NoMax)
		{
			_selectedQuantity = Mathf.Clamp(quantity, 0, 999);
		}
		else if (_item.GetItem().m_shared.m_maxStackSize == 1)
		{
			_selectedQuantity = Mathf.Clamp(quantity, 0, 1);
		}
		else
		{
			_selectedQuantity = Mathf.Clamp(quantity, 0, _item.GetItem().m_stack);
		}
		if (!SuppressEvents && selectedQuantity != _selectedQuantity)
		{
			OnSelectionChanged?.Invoke(this, IsSelected(), _selectedQuantity);
		}
		if (Audio != null && !ReadOnly && !noSound && selectedQuantity != _selectedQuantity)
		{
			Audio.PlayOneShot(OnClickSFX);
		}
		Refresh();
	}

	public void Refresh()
	{
		RefreshGamepadFocusIndicator();
		bool flag = _item != null && _item.GetItem().m_shared.m_maxStackSize > 1;
		bool isBlocked = IsBlocked;
		if (MainButton != null)
		{
			MainButton.interactable = !_locked && !isBlocked;
		}
		if (SelectedToggle != null)
		{
			SelectedToggle.interactable = !_locked && !isBlocked;
			SelectedToggle.gameObject.SetActive(!ReadOnly);
			SelectedToggle.SetIsOnWithoutNotify(_selectedQuantity > 0);
		}
		if (ItemSelectedQuantity != null)
		{
			ItemSelectedQuantity.interactable = !_locked;
			ItemSelectedQuantity.gameObject.SetActive(!ReadOnly & flag);
			ItemSelectedQuantity.text = _selectedQuantity.ToString();
		}
		if (ItemTotalQuantity != null && _item != null)
		{
			ItemTotalQuantity.gameObject.SetActive(ReadOnly | flag);
			string text = string.Format(ReadOnly ? "{0}" : "/ {0}", _item.GetMax());
			if (CheckPlayerInventory && !InventoryManagement.Instance.HasItem(_item.GetItem()))
			{
				text = "<color=red>" + text + "</color>";
			}
			int storageCount = GetStorageCount();
			if (storageCount > 0)
			{
				text = string.Format("<nobr>{0} <color={1}>+{2}</color></nobr>", text, "#9BDB9B", storageCount);
			}
			ItemTotalQuantity.text = text;
		}
		if (QuantityUpButton != null)
		{
			QuantityUpButton.interactable = !_locked;
			QuantityUpButton.gameObject.SetActive(!ReadOnly & flag);
		}
		if (QuantityDownButton != null)
		{
			QuantityDownButton.interactable = !_locked;
			QuantityDownButton.gameObject.SetActive(!ReadOnly & flag);
		}
		if (SelectedBackground != null)
		{
			SelectedBackground.SetActive(!ReadOnly && _selectedQuantity > 0);
		}
		if (isBlocked && _canvasGroup == null)
		{
			_canvasGroup = gameObject.GetComponent<CanvasGroup>();
			if (_canvasGroup == null)
			{
				_canvasGroup = gameObject.AddComponent<CanvasGroup>();
			}
		}
		if (_canvasGroup != null)
		{
			_canvasGroup.alpha = (isBlocked ? 0.45f : 1f);
		}
		Localization.instance.Localize(transform);
	}

	public ItemDrop.ItemData GetItem()
	{
		return _item.GetItem();
	}

	public IListElement GetListElement()
	{
		return _item;
	}

	public IReadOnlyList<string> GetEnchantmentSearchNames()
	{
		if (_enchantmentSearchNames != null)
		{
			return _enchantmentSearchNames;
		}
		_enchantmentSearchNames = new List<string>();
		MagicItem magicItem = _item?.GetItem()?.GetMagicItem();
		if (magicItem == null)
		{
			return _enchantmentSearchNames;
		}
		foreach (MagicItemEffect effect in magicItem.GetEffects(null, includeSocketed: true))
		{
			if (MagicItemEffectDefinitions.TryGet(effect.EffectType, out var effectDef) && !string.IsNullOrEmpty(effectDef.DisplayText))
			{
				string text = ItemSearchFilter.NormalizeEffectName(Localization.instance.Localize(effectDef.DisplayText));
				if (text.Length > 0)
				{
					_enchantmentSearchNames.Add(text);
				}
			}
		}
		return _enchantmentSearchNames;
	}

	public int GetSelectedQuantity()
	{
		return _selectedQuantity;
	}

	public void Lock()
	{
		_locked = true;
		Refresh();
	}

	public void Unlock()
	{
		_locked = false;
		Refresh();
	}

	public void GiveFocus(bool focused)
	{
		_hasGamepadFocus = focused;
		RefreshGamepadFocusIndicator();
	}

	private void RefreshGamepadFocusIndicator()
	{
		if (!(GamepadFocusIndicator == null))
		{
			GamepadFocusIndicator.SetActive(ZInput.IsGamepadActive() && _hasGamepadFocus);
		}
	}

	public bool HasGamepadFocus()
	{
		return _hasGamepadFocus;
	}
}
