// Adapted from KadrioS RecipePinner 1.7.0. See Modules.md for provenance.
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace AllInOne.RecipePins;

internal class UIManager
{
	private Transform _pinListRoot;

	private readonly List<PinSlotUI> _pinPool = new List<PinSlotUI>();

	private Font _cachedFont;

	private bool _warnedNoHud;

	private bool _mapOrderChecked;

	private bool _rootRaised;

	private readonly Dictionary<string, int> _reusableInvCounts = new Dictionary<string, int>();

	private int _invCountsSignature;

	private bool _invCountsBuilt;

	private Sprite _inventoryBgSprite;

	private Material _inventoryBgMaterial;

	private bool _inventoryBgLookupFailed;

	private const float PlankInset = 20f;

	private const float CraftingWindowClearance = 10f;

	private readonly Vector3[] _craftingCorners = new Vector3[4];

	private readonly Vector3[] _slotCorners = new Vector3[4];

	private readonly Vector3[] _gridCorners = new Vector3[4];

	private readonly Vector3[] _healthBarCorners = new Vector3[4];

	private readonly Vector3[] _keyHintCorners = new Vector3[4];

	private readonly Vector3[] _rootCorners = new Vector3[4];

	private CanvasGroup _pinRootGroup;

	private bool _pinsMaskedForRoom;

	private const int RootSettleFrames = 2;

	private int _rootSettleFramesLeft;

	private const float DefaultVerticalPositionX = -40f;

	private const float DefaultVerticalPositionY = -250f;

	private const float MluMapListDisabledVerticalY = -275f;

	private const float MluNoMapListDisabledVerticalY = -75f;

	private int _currentPage;

	private GameObject _paginationRoot;

	private PinCountPanel _pinCountPanel;

	private readonly List<Image> _pageDots = new List<Image>();

	private GatheringListUI _gatheringListPanel;

	private bool _gatheringListVisible = PinModule.GatheringListOpen;

	private bool _gatheringListRepositioned;

	private readonly List<GatheringItemData> _gatheringData = new List<GatheringItemData>();

	private readonly Dictionary<string, GatheringItemData> _gatheringAggregator = new Dictionary<string, GatheringItemData>();

	private int _previousPinCount;

	private bool _pinCountSeeded;

	private string _lastHintKey;

	private int _lastGatheringSlotCount = -1;

	private int _gatheringStamp;

	private static readonly Vector2 DefaultContainerGap = new Vector2(90f, 10f);

	private const float InventoryWindowGap = 10f;

	private readonly Vector3[] _containerCorners = new Vector3[4];

	private readonly Vector3[] _sideButtonCorners = new Vector3[4];

	private readonly Vector3[] _playerCorners = new Vector3[4];

	private readonly Vector3[] _listCorners = new Vector3[4];

	private const int GatheringOverflowFontSize = 22;

	private const float ContainerSideButtonGap = 8f;

	private float _loggedSideButtonPush;

	private bool _warnedLegacyContainerOffset;

	private string _hexEnough;

	private string _hexMissing;

	private string _hexChests;

	private Color _hexEnoughSource;

	private Color _hexMissingSource;

	private Color _hexChestsSource;

	private MyPinsPanelUI _myPinsPanel;

	private GroupNameDialog _groupNameDialog;

	private ConfirmDialog _confirmDialog;

	private GameObject _modalOverlay;

	private Button _myPinsButton;

	private bool _isSelectionMode;

	private readonly List<string> _selectedForGroup = new List<string>();

	private readonly HashSet<string> _expandedGroups = new HashSet<string>();

	private bool _inventoryWasOpen;

	private int _lastKnownPinCount = -1;

	private int _lastKnownGroupCount = -1;

	private int _lastKnownInvSignature;

	private int _lastKnownContainerSignature;

	private readonly Dictionary<string, PinnedRecipeData> _reusablePinLookup = new Dictionary<string, PinnedRecipeData>();

	public int CurrentPage => _currentPage;

	public bool IsMyPinsPanelOpen
	{
		get
		{
			if (_myPinsPanel != null)
			{
				return _myPinsPanel.gameObject.activeSelf;
			}
			return false;
		}
	}

	public void DestroyUI()
	{
		DebugLogger.Verbose("DestroyUI");
		ClosePinCountPanel();
		if (_pinCountPanel)
		{
			UnityEngine.Object.Destroy(_pinCountPanel.gameObject);
			_pinCountPanel = null;
		}
		if (_pinListRoot != null)
		{
			UnityEngine.Object.Destroy(_pinListRoot.gameObject);
			_pinListRoot = null;
		}
		_pinPool?.Clear();
		_pageDots.Clear();
		_paginationRoot = null;
		if (_gatheringListPanel != null)
		{
			UnityEngine.Object.Destroy(_gatheringListPanel.gameObject);
			_gatheringListPanel = null;
		}
		_gatheringData.Clear();
		_gatheringAggregator.Clear();
		_lastHintKey = null;
		_lastGatheringSlotCount = -1;
		_gatheringStamp = 0;
		_gatheringListRepositioned = false;
		_invCountsBuilt = false;
		DebugLogger.Log("UI destroyed");
	}

	public void ShowPinCountPanel(string key, Vector2 screenPos)
	{
		RecipeManager recipeMgr = PinModule.Instance?.RecipeMgr;
		if (recipeMgr == null)
		{
			return;
		}
		bool flag = InventoryGui.instance != null && InventoryGui.IsVisible();
		Transform transform = null;
		if (flag)
		{
			transform = InventoryGui.instance.transform;
		}
		else if (Hud.instance != null && Hud.instance.m_rootObject != null)
		{
			transform = Hud.instance.m_rootObject.transform;
		}
		if (transform == null)
		{
			DebugLogger.Warning("ShowPinCountPanel: no parent for the panel");
			return;
		}
		if (_cachedFont == null)
		{
			_cachedFont = GetGameFont();
		}
		if (_cachedFont == null)
		{
			DebugLogger.Error("ShowPinCountPanel: no valid font found");
			return;
		}
		if (_pinCountPanel == null)
		{
			_pinCountPanel = UIBuilder.CreatePinCountPanel(transform, _cachedFont);
			if (_pinCountPanel == null)
			{
				return;
			}
		}
		else if (_pinCountPanel.transform.parent != transform)
		{
			_pinCountPanel.transform.SetParent(transform, worldPositionStays: false);
		}
		int individualPinCount = recipeMgr.GetIndividualPinCount(key);
		_pinCountPanel.Show(key, recipeMgr.GetPinTitle(key), Mathf.Max(1, individualPinCount), screenPos, flag, delegate(string k, int count)
		{
			recipeMgr.SetPinCount(k, count);
		}, individualPinCount > 0, delegate(string k)
		{
			recipeMgr.RemoveIndividualPins(k);
		});
	}

	public void ClosePinCountPanel()
	{
		PinCountPanel.CloseIfOpen();
	}

	public void ResetPage()
	{
		_currentPage = 0;
	}

	public void CyclePage()
	{
		int count = PinModule.Instance.RecipeMgr.CachedPins.Count;
		int num = Mathf.Min(PinModule.PinsPerPage.Value, PinModule.MaximumPins.Value);
		if (num < 1)
		{
			num = 1;
		}
		if (count > num)
		{
			int num2 = Mathf.CeilToInt((float)count / (float)num);
			_currentPage++;
			if (_currentPage >= num2)
			{
				_currentPage = 0;
			}
			DebugLogger.Log($"Switched to Page: {_currentPage + 1}/{num2}");
			UpdateUI(PinModule.IsUiVisible);
		}
	}

	private void RefreshInventoryCounts(Inventory inv)
	{
		if (inv == null)
		{
			return;
		}
		List<ItemDrop.ItemData> allItems = inv.GetAllItems();
		int num = 17;
		for (int i = 0; i < allItems.Count; i++)
		{
			ItemDrop.ItemData itemData = allItems[i];
			if (itemData != null && itemData.m_shared != null)
			{
				num = num * 31 + RuntimeHelpers.GetHashCode(itemData.m_shared);
				num = num * 31 + itemData.m_stack;
			}
		}
		if (_invCountsBuilt && num == _invCountsSignature)
		{
			return;
		}
		_invCountsSignature = num;
		_invCountsBuilt = true;
		_reusableInvCounts.Clear();
		for (int j = 0; j < allItems.Count; j++)
		{
			ItemDrop.ItemData itemData2 = allItems[j];
			if (itemData2 != null && itemData2.m_shared != null)
			{
				string name = itemData2.m_shared.m_name;
				if (_reusableInvCounts.TryGetValue(name, out var value))
				{
					_reusableInvCounts[name] = value + itemData2.m_stack;
				}
				else
				{
					_reusableInvCounts[name] = itemData2.m_stack;
				}
			}
		}
	}

	public void UpdateUI(bool isVisible)
	{
		if (PinModule.EnableMod != null && !PinModule.EnableMod.Value)
		{
			return;
		}
		if (Player.m_localPlayer == null || Player.m_localPlayer.IsDead())
		{
			HideHudOverlay();
			return;
		}
		Inventory inventory = Player.m_localPlayer.GetInventory();
		if (inventory == null)
		{
			HideHudOverlay();
			return;
		}
		PinModule instance = PinModule.Instance;
		RecipeManager recipeMgr = instance.RecipeMgr;
		PinScanner containerMgr = instance.ContainerMgr;
		if (_pinListRoot != null && _pinPool.Count != PinModule.MaximumPins.Value)
		{
			DebugLogger.Log($"Pin limit changed ({_pinPool.Count} -> {PinModule.MaximumPins.Value}), rebuilding");
			ResetPage();
			DestroyUI();
		}
		if (_pinListRoot == null)
		{
			_pinPool.Clear();
			CreateCanvasUI();
			if (_pinListRoot == null)
			{
				return;
			}
			foreach (PinnedRecipeData cachedPin in recipeMgr.CachedPins)
			{
				cachedPin.IsDirty = true;
			}
		}
		EnsurePinsBehindMap();
		UpdateLayout();
		UpdateCraftingRoomMask();
		KeyHintInjector.EnsureInjected();
		KeyHintInjector.UpdateHintVisibility();
		if (_pinListRoot == null)
		{
			return;
		}
		bool flag = InventoryUi.IsInventoryShown();
		bool flag2 = isVisible && recipeMgr.CachedPins.Count > 0;
		int count = recipeMgr.CachedPins.Count;
		if (!_pinCountSeeded && instance.IsPinDataLoaded)
		{
			_previousPinCount = ((_gatheringListVisible || PinModule.GatheringListClosedByHand) ? count : 0);
			_pinCountSeeded = true;
		}
		int value = PinModule.AutoOpenGatheringListAt.Value;
		if (value > 0 && PinModule.EnableGatheringList.Value && !_gatheringListVisible && count >= value && _previousPinCount < value)
		{
			_gatheringListVisible = true;
			PinModule.GatheringListClosedByHand = false;
			if (_gatheringListPanel != null)
			{
				_gatheringListPanel.SetActive(active: true);
			}
			_lastGatheringSlotCount = -1;
			DebugLogger.Log($"Gathering list auto-opened ({count} pins, threshold {value})");
		}
		if (value > 0 && _gatheringListVisible && count < value && _previousPinCount >= value)
		{
			_gatheringListVisible = false;
			if (_gatheringListPanel != null)
			{
				_gatheringListPanel.SetActive(active: false);
			}
			DebugLogger.Log($"Gathering list auto-closed (below {value} pins)");
		}
		if (_pinCountSeeded && _gatheringListVisible && count == 0 && _previousPinCount > 0)
		{
			CloseGatheringList();
			DebugLogger.Log("Gathering list closed (no pins left)");
		}
		_previousPinCount = count;
		if (PinModule.GatheringListOpen != _gatheringListVisible)
		{
			PinModule.GatheringListOpen = _gatheringListVisible;
		}
		if (PinModule.ShowPinsOnlyWithInventory.Value && !flag && !Player.m_localPlayer.InPlaceMode())
		{
			if (_gatheringListRepositioned && _gatheringListPanel != null)
			{
				RestoreGatheringListParent();
				_gatheringListRepositioned = false;
			}
			if (_pinListRoot.gameObject.activeSelf)
			{
				_pinListRoot.gameObject.SetActive(value: false);
			}
			return;
		}
		if (!flag2 && _gatheringListVisible && _gatheringListPanel != null && recipeMgr.CachedPins.Count > 0)
		{
			if (!_pinListRoot.gameObject.activeSelf)
			{
				_pinListRoot.gameObject.SetActive(value: true);
			}
			for (int i = 0; i < _pinPool.Count; i++)
			{
				if (_pinPool[i] != null && _pinPool[i].gameObject.activeSelf)
				{
					_pinPool[i].SetActive(active: false);
				}
			}
			if (_paginationRoot != null && _paginationRoot.activeSelf)
			{
				_paginationRoot.SetActive(value: false);
			}
			_gatheringListPanel.SetActive(active: true);
			LayoutElement obj = _gatheringListPanel.GetComponent<LayoutElement>() ?? _gatheringListPanel.gameObject.AddComponent<LayoutElement>();
			RectTransform panelRect = _gatheringListPanel.PanelRect;
			bool flag3 = Player.m_localPlayer.GetControlledShip() != null;
			bool flag4 = (obj.ignoreLayout = PinModule.Instance.IsHorizontalMode || flag3 || flag);
			if (flag)
			{
				RepositionGatheringListForInventory();
			}
			else
			{
				if (_gatheringListRepositioned)
				{
					RestoreGatheringListParent();
					_gatheringListRepositioned = false;
				}
				if (!flag4)
				{
					_pinListRoot.GetComponent<RectTransform>().anchoredPosition = GetVerticalLayoutPosition();
				}
				else
				{
					panelRect.anchoredPosition = Vector2.zero;
				}
			}
			RefreshInventoryCounts(Player.m_localPlayer.GetInventory());
			UpdateGatheringList();
			return;
		}
		if (_pinListRoot.gameObject.activeSelf != flag2)
		{
			_pinListRoot.gameObject.SetActive(flag2);
		}
		if (!flag2)
		{
			if (_gatheringListRepositioned && _gatheringListPanel != null)
			{
				RestoreGatheringListParent();
				_gatheringListRepositioned = false;
				_gatheringListPanel.SetActive(_gatheringListVisible);
			}
			return;
		}
		if (flag && _gatheringListPanel != null && recipeMgr.CachedPins.Count > 0 && _gatheringListVisible)
		{
			_gatheringListPanel.SetActive(active: true);
			RepositionGatheringListForInventory();
		}
		else if (_gatheringListRepositioned && _gatheringListPanel != null)
		{
			RestoreGatheringListParent();
			_gatheringListRepositioned = false;
			_gatheringListPanel.SetActive(_gatheringListVisible);
		}
		RefreshInventoryCounts(inventory);
		int count2 = recipeMgr.CachedPins.Count;
		int num = Mathf.Min(PinModule.PinsPerPage.Value, _pinPool.Count);
		if (num < 1)
		{
			num = 1;
		}
		int num2 = ((count2 <= 0) ? 1 : Mathf.CeilToInt((float)count2 / (float)num));
		if (_currentPage >= num2)
		{
			_currentPage = num2 - 1;
		}
		if (_currentPage < 0)
		{
			_currentPage = 0;
		}
		int num3 = _currentPage * num;
		if (num3 >= count2 && _currentPage > 0)
		{
			_currentPage--;
			num3 = _currentPage * num;
		}
		int num4 = Mathf.Min(num3 + num, count2);
		bool uncapCompact = count2 == 1 && recipeMgr.CachedPins[0] != null && recipeMgr.CachedPins[0].IsGroup;
		for (int j = 0; j < _pinPool.Count; j++)
		{
			if (!(_pinPool[j] == null))
			{
				int num5 = num3 + j;
				if (num5 < num4)
				{
					UpdatePinSlot(j, recipeMgr.CachedPins[num5], containerMgr, uncapCompact);
				}
				else if (_pinPool[j].gameObject.activeSelf)
				{
					_pinPool[j].SetActive(active: false);
				}
			}
		}
		bool flag6 = Player.m_localPlayer.GetControlledShip() != null;
		bool flag7 = InventoryUi.IsInventoryShown();
		bool isHorizontal = PinModule.Instance.IsHorizontalMode || flag6 || flag7;
		EqualizePinHeights(num3, num4, isHorizontal);
		int totalPages = 1;
		if (count2 > 0)
		{
			totalPages = Mathf.CeilToInt((float)count2 / (float)num);
		}
		UpdatePageDots(totalPages);
		UpdateGatheringList();
	}

	private void HideHudOverlay()
	{
		if (_pinListRoot != null && _pinListRoot.gameObject.activeSelf)
		{
			_pinListRoot.gameObject.SetActive(value: false);
		}
		if (_paginationRoot != null && _paginationRoot.activeSelf)
		{
			_paginationRoot.SetActive(value: false);
		}
		if (_gatheringListPanel != null && _gatheringListPanel.gameObject.activeSelf)
		{
			_gatheringListPanel.SetActive(active: false);
		}
	}

	private bool UseInventoryBackground()
	{
		if (!PinModule.InventoryBackground.Value)
		{
			return false;
		}
		if (!InventoryUi.IsInventoryShown())
		{
			return false;
		}
		if (_inventoryBgSprite == null && !_inventoryBgLookupFailed && !TryGetInventoryPanelBackground())
		{
			_inventoryBgLookupFailed = true;
		}
		return _inventoryBgSprite != null;
	}

	private bool TryGetInventoryPanelBackground()
	{
		InventoryGui instance = InventoryGui.instance;
		Transform transform = ((instance != null && instance.m_player != null) ? instance.m_player.Find("Bkg") : null);
		Image image = ((transform != null) ? transform.GetComponent<Image>() : null);
		if (image == null || image.sprite == null)
		{
			DebugLogger.Warning("Inventory panel background not found; the pins keep their own boxes");
			return false;
		}
		_inventoryBgSprite = image.sprite;
		_inventoryBgMaterial = image.material;
		DebugLogger.Log("Inventory panel background: " + _inventoryBgSprite.name);
		return true;
	}

	private void ApplyPanelBackground(Image image, bool plank)
	{
		Sprite sprite = (image.sprite = (plank ? _inventoryBgSprite : UIBuilder.GetBackgroundSprite()));
		image.material = (plank ? _inventoryBgMaterial : null);
		image.type = ((sprite != null && sprite.border != Vector4.zero) ? Image.Type.Sliced : Image.Type.Simple);
		image.pixelsPerUnitMultiplier = (plank ? PinModule.UIScale.Value : 1f);
		image.color = (plank ? Color.white : new Color(0f, 0f, 0f, PinModule.BackgroundOpacity.Value));
	}

	private Image SetPlankInset(GameObject panel, Image inset, bool plank)
	{
		if (plank && inset == null)
		{
			GameObject gameObject = new GameObject("PlankInset", typeof(RectTransform));
			gameObject.layer = 5;
			gameObject.transform.SetParent(panel.transform, worldPositionStays: false);
			gameObject.transform.SetAsFirstSibling();
			gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
			RectTransform component = gameObject.GetComponent<RectTransform>();
			component.anchorMin = Vector2.zero;
			component.anchorMax = Vector2.one;
			component.offsetMin = new Vector2(20f, 20f);
			component.offsetMax = new Vector2(-20f, -20f);
			inset = gameObject.AddComponent<Image>();
			inset.raycastTarget = false;
			Sprite sprite = (inset.sprite = UIBuilder.GetBackgroundSprite());
			inset.type = ((sprite != null && sprite.border != Vector4.zero) ? Image.Type.Sliced : Image.Type.Simple);
		}
		if (inset != null)
		{
			inset.color = new Color(0f, 0f, 0f, PinModule.BackgroundOpacity.Value);
			if (inset.gameObject.activeSelf != plank)
			{
				inset.gameObject.SetActive(plank);
			}
		}
		VerticalLayoutGroup component2 = panel.GetComponent<VerticalLayoutGroup>();
		if (component2 != null)
		{
			int num = (plank ? 20 : 0);
			component2.padding = new RectOffset(14 + num, 8 + num, 8 + num, 8 + num);
		}
		return inset;
	}

	private void UpdatePageDots(int totalPages)
	{
		if (_paginationRoot == null)
		{
			return;
		}
		HorizontalLayoutGroup component = _paginationRoot.GetComponent<HorizontalLayoutGroup>();
		if (component != null)
		{
			component.spacing = PinModule.PaginationDotSpacing.Value;
		}
		if (totalPages <= 1)
		{
			if (_paginationRoot.activeSelf)
			{
				_paginationRoot.SetActive(value: false);
			}
			return;
		}
		if (!_paginationRoot.activeSelf)
		{
			_paginationRoot.SetActive(value: true);
		}
		while (_pageDots.Count < totalPages)
		{
			_pageDots.Add(UIBuilder.CreatePageDot(_paginationRoot.transform));
		}
		int value = PinModule.PaginationDotSize.Value;
		Color value2 = PinModule.ColorPaginationActive.Value;
		for (int i = 0; i < _pageDots.Count; i++)
		{
			if (i < totalPages)
			{
				_pageDots[i].gameObject.SetActive(value: true);
				if (i == _currentPage)
				{
					_pageDots[i].color = value2;
					_pageDots[i].rectTransform.sizeDelta = new Vector2((float)value * 1.2f, (float)value * 1.2f);
					continue;
				}
				Color color = value2;
				color.a = PinModule.PaginationInactiveOpacity.Value;
				_pageDots[i].color = color;
				_pageDots[i].rectTransform.sizeDelta = new Vector2(value, value);
			}
			else
			{
				_pageDots[i].gameObject.SetActive(value: false);
			}
		}
	}

	private void UpdateDotsPosition()
	{
		if (_paginationRoot == null || _pinListRoot == null)
		{
			return;
		}
		RectTransform component = _paginationRoot.GetComponent<RectTransform>();
		bool flag = PinModule.LayoutModeConfig.Value == PinModule.PinLayoutMode.BottomRightHorizontal;
		bool flag2 = Player.m_localPlayer.GetControlledShip() != null;
		bool flag3 = InventoryUi.IsInventoryShown();
		if (PinModule.Instance.IsHorizontalMode || flag2 || flag3)
		{
			bool num = flag || flag2 || flag3;
			float x = 0f - (num ? PinModule.BottomRightColumnWidth.Value : PinModule.HorizontalColumnWidth.Value) / 2f;
			if (num)
			{
				component.anchorMin = new Vector2(1f, 0f);
				component.anchorMax = new Vector2(1f, 0f);
				component.pivot = new Vector2(0.5f, 1f);
				component.anchoredPosition = new Vector2(x, -15f);
			}
			else
			{
				component.anchorMin = new Vector2(1f, 1f);
				component.anchorMax = new Vector2(1f, 1f);
				component.pivot = new Vector2(0.5f, 0f);
				component.anchoredPosition = new Vector2(x, 15f);
			}
		}
		else
		{
			component.anchorMin = new Vector2(0.5f, 1f);
			component.anchorMax = new Vector2(0.5f, 1f);
			component.pivot = new Vector2(0.5f, 0f);
			component.anchoredPosition = new Vector2(0f, 20f);
		}
	}

	private void EqualizePinHeights(int startIndex, int endIndex, bool isHorizontal)
	{
		for (int i = 0; i < _pinPool.Count; i++)
		{
			PinSlotUI pinSlotUI = _pinPool[i];
			if (pinSlotUI?.Csf == null)
			{
				continue;
			}
			bool flag = startIndex + i < endIndex;
			if (isHorizontal && flag)
			{
				if (pinSlotUI.Csf.verticalFit != ContentSizeFitter.FitMode.Unconstrained)
				{
					pinSlotUI.Csf.verticalFit = ContentSizeFitter.FitMode.Unconstrained;
				}
			}
			else if (pinSlotUI.Csf.verticalFit != ContentSizeFitter.FitMode.PreferredSize)
			{
				pinSlotUI.Csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
			}
		}
	}

	private void RefreshResourceAmountStrings(PinnedRecipeData pinData, PinScanner containerMgr)
	{
		if (pinData == null || pinData.Resources == null)
		{
			return;
		}
		foreach (PinnedResData resource in pinData.Resources)
		{
			if (resource.Alternatives != null)
			{
				if (RefreshAnyOneRow(resource, containerMgr))
				{
					pinData.IsDirty = true;
				}
				continue;
			}
			_reusableInvCounts.TryGetValue(resource.ItemName, out var value);
			int value2 = 0;
			if (PinModule.EnableChestScanning.Value)
			{
				containerMgr.ContainerCache.TryGetValue(resource.ItemName, out value2);
			}
			int num = value + value2;
			if (num != resource.LastKnownAmount || value != resource.LastKnownInvAmount || resource.CachedAmountString == null)
			{
				resource.LastKnownAmount = num;
				resource.LastKnownInvAmount = value;
				Color color = ((value >= resource.RequiredAmount) ? PinModule.ColorEnoughInInventory.Value : ((num >= resource.RequiredAmount) ? PinModule.ColorEnoughWithChests.Value : PinModule.ColorMissing.Value));
				string arg = "#" + ColorUtility.ToHtmlStringRGBA(color);
				string text = $"<color={arg}>{num}/{resource.RequiredAmount}</color>";
				if (PinModule.ShowSingleUnitRequirement.Value && resource.SingleAmount > 0 && resource.RequiredAmount != resource.SingleAmount)
				{
					Color color2 = ((value >= resource.SingleAmount) ? PinModule.ColorEnoughInInventory.Value : ((num >= resource.SingleAmount) ? PinModule.ColorEnoughWithChests.Value : PinModule.ColorMissing.Value));
					string arg2 = "#" + ColorUtility.ToHtmlStringRGBA(color2);
					text += $"<color={arg2}>({resource.SingleAmount})</color>";
				}
				if (resource.CachedAmountString != text)
				{
					resource.CachedAmountString = text;
					pinData.IsDirty = true;
				}
			}
		}
		if (pinData.AnyOneRow != null && RefreshAnyOneRow(pinData.AnyOneRow, containerMgr))
		{
			pinData.IsDirty = true;
		}
	}

	private bool RefreshAnyOneRow(PinnedResData row, PinScanner containerMgr)
	{
		CountAnyOne(row.Alternatives, containerMgr, out var invUnits, out var totalUnits, out var bestIcon);
		if (bestIcon == null)
		{
			bestIcon = row.Icon;
		}
		if (totalUnits == row.LastKnownAmount && invUnits == row.LastKnownInvAmount && row.Icon == bestIcon && row.CachedAmountString != null)
		{
			return false;
		}
		row.LastKnownAmount = totalUnits;
		row.LastKnownInvAmount = invUnits;
		row.Icon = bestIcon;
		Color color = ((invUnits >= row.RequiredAmount) ? PinModule.ColorEnoughInInventory.Value : ((totalUnits >= row.RequiredAmount) ? PinModule.ColorEnoughWithChests.Value : PinModule.ColorMissing.Value));
		string arg = "#" + ColorUtility.ToHtmlStringRGBA(color);
		row.CachedAmountString = $"<color={arg}>{totalUnits}/{row.RequiredAmount}</color>";
		return true;
	}

	private void CountAnyOne(List<PinnedResData> alternatives, PinScanner containerMgr, out int invUnits, out int totalUnits, out Sprite bestIcon)
	{
		invUnits = 0;
		totalUnits = 0;
		bestIcon = null;
		int num = -1;
		foreach (PinnedResData alternative in alternatives)
		{
			_reusableInvCounts.TryGetValue(alternative.ItemName, out var value);
			int value2 = 0;
			if (PinModule.EnableChestScanning.Value)
			{
				containerMgr.ContainerCache.TryGetValue(alternative.ItemName, out value2);
			}
			int num2 = value + value2;
			int num3 = ((alternative.SingleAmount <= 0) ? 1 : alternative.SingleAmount);
			invUnits += value / num3;
			totalUnits += num2 / num3;
			if (num2 > num)
			{
				num = num2;
				bestIcon = alternative.Icon;
			}
		}
	}

	private void UpdatePinSlot(int index, PinnedRecipeData pinData, PinScanner containerMgr, bool uncapCompact)
	{
		PinSlotUI pinSlotUI = _pinPool[index];
		if (pinSlotUI == null || pinSlotUI.gameObject == null)
		{
			return;
		}
		if (!pinSlotUI.gameObject.activeSelf)
		{
			pinSlotUI.SetActive(active: true);
		}
		if (pinSlotUI.BgImage != null)
		{
			bool flag = UseInventoryBackground();
			if (flag != pinSlotUI.HasInventoryBackground)
			{
				pinSlotUI.HasInventoryBackground = flag;
				ApplyPanelBackground(pinSlotUI.BgImage, flag);
				pinSlotUI.PlankInset = SetPlankInset(pinSlotUI.gameObject, pinSlotUI.PlankInset, flag);
				if (pinSlotUI.AccentBar != null)
				{
					RectTransform rectTransform = pinSlotUI.AccentBar.rectTransform;
					rectTransform.anchoredPosition = new Vector2(flag ? 20f : 0f, 0f);
					rectTransform.sizeDelta = new Vector2(4f, flag ? (-40f) : 0f);
				}
			}
			if (!flag)
			{
				if (Mathf.Abs(pinSlotUI.BgImage.color.a - PinModule.BackgroundOpacity.Value) > 0.01f)
				{
					pinSlotUI.BgImage.color = new Color(0f, 0f, 0f, PinModule.BackgroundOpacity.Value);
				}
			}
			else if (pinSlotUI.PlankInset != null && Mathf.Abs(pinSlotUI.PlankInset.color.a - PinModule.BackgroundOpacity.Value) > 0.01f)
			{
				pinSlotUI.PlankInset.color = new Color(0f, 0f, 0f, PinModule.BackgroundOpacity.Value);
			}
		}
		bool flag2 = PinModule.LayoutModeConfig.Value == PinModule.PinLayoutMode.BottomRightHorizontal;
		bool flag3 = Player.m_localPlayer.GetControlledShip() != null;
		bool flag4 = InventoryUi.IsInventoryShown();
		bool num = PinModule.Instance.IsHorizontalMode || flag3 || flag4;
		float num2 = ((!num) ? PinModule.VerticalListWidth.Value : ((flag2 || flag3 || flag4) ? PinModule.BottomRightColumnWidth.Value : PinModule.HorizontalColumnWidth.Value));
		GridLayoutGroup gridLayoutGroup = ((pinSlotUI.CompactResourceRoot != null) ? pinSlotUI.CompactResourceRoot.GetComponent<GridLayoutGroup>() : null);
		if (gridLayoutGroup != null && flag4 && ShouldPlaceSinglePinBesideChest())
		{
			num2 = (float)(PinModule.GatheringListColumns?.Value ?? 4) * (gridLayoutGroup.cellSize.x + gridLayoutGroup.spacing.x) - gridLayoutGroup.spacing.x + 22f;
		}
		float num3 = (pinSlotUI.HasInventoryBackground ? (num2 + 40f) : num2);
		if (num)
		{
			RectTransform rectTransform2 = pinSlotUI.Rect ?? pinSlotUI.GetComponent<RectTransform>();
			if (Mathf.Abs(rectTransform2.sizeDelta.x - num3) > 0.5f)
			{
				rectTransform2.sizeDelta = new Vector2(num3, rectTransform2.sizeDelta.y);
			}
		}
		bool flag5 = pinSlotUI.CurrentData != pinData;
		pinSlotUI.CurrentData = pinData;
		RefreshResourceAmountStrings(pinData, containerMgr);
		if (PinModule.ShowStationRequirement.Value && StationBadge.RefreshState(pinData))
		{
			pinData.IsDirty = true;
		}
		if (pinSlotUI.AccentBar != null)
		{
			if (PinModule.EnableCraftReadiness.Value)
			{
				if (!pinSlotUI.AccentBar.gameObject.activeSelf)
				{
					pinSlotUI.AccentBar.gameObject.SetActive(value: true);
				}
				bool flag6 = true;
				if (pinData.AnyOneRow != null)
				{
					flag6 = pinData.AnyOneRow.LastKnownAmount >= pinData.AnyOneRow.RequiredAmount;
				}
				else
				{
					for (int i = 0; i < pinData.Resources.Count; i++)
					{
						if (pinData.Resources[i].LastKnownAmount < pinData.Resources[i].RequiredAmount)
						{
							flag6 = false;
							break;
						}
					}
				}
				Color color = (flag6 ? PinModule.ColorCraftReady.Value : PinModule.ColorCraftNotReady.Value);
				if (pinSlotUI.AccentBar.color != color)
				{
					pinSlotUI.AccentBar.color = color;
				}
			}
			else if (pinSlotUI.AccentBar.gameObject.activeSelf)
			{
				pinSlotUI.AccentBar.gameObject.SetActive(value: false);
			}
		}
		bool flag7 = Mathf.Abs(num3 - pinSlotUI.LastSlotWidth) > 0.5f;
		bool flag8 = uncapCompact != pinSlotUI.LastUncap;
		int fitRows = GetFitRows(pinSlotUI);
		bool flag9 = fitRows != pinSlotUI.LastFitRows;
		if (flag5 || pinData.IsDirty || flag7 || flag8 || flag9)
		{
			pinSlotUI.UpdateData(pinData, _cachedFont, num3, uncapCompact, fitRows);
			pinSlotUI.LastSlotWidth = num3;
			pinSlotUI.LastUncap = uncapCompact;
			pinSlotUI.LastFitRows = fitRows;
			pinData.IsDirty = false;
		}
	}

	private int GetFitRows(PinSlotUI uiSlot)
	{
		if (!InventoryUi.IsInventoryShown())
		{
			return 0;
		}
		bool flag = ShouldPlaceSinglePinBesideChest();
		RectTransform crafting = InventoryGui.instance.m_crafting;
		RectTransform rectTransform = uiSlot.CompactResourceRoot as RectTransform;
		RectTransform rectTransform2 = uiSlot.Rect;
		if (rectTransform2 == null)
		{
			rectTransform2 = uiSlot.GetComponent<RectTransform>();
		}
		if (!flag && (crafting == null || !crafting.gameObject.activeInHierarchy))
		{
			return 0;
		}
		if (rectTransform == null || !rectTransform.gameObject.activeInHierarchy || rectTransform2 == null)
		{
			return 0;
		}
		GridLayoutGroup component = rectTransform.GetComponent<GridLayoutGroup>();
		VerticalLayoutGroup component2 = uiSlot.GetComponent<VerticalLayoutGroup>();
		float y = rectTransform2.lossyScale.y;
		if (component == null || component2 == null || y <= 0f)
		{
			return 0;
		}
		rectTransform2.GetWorldCorners(_slotCorners);
		rectTransform.GetWorldCorners(_gridCorners);
		float num;
		if (flag)
		{
			num = (_slotCorners[1].y - GetLowerBound(_slotCorners[0].x, _slotCorners[2].x)) / y;
		}
		else
		{
			VisibleEdge(crafting).GetWorldCorners(_craftingCorners);
			num = (_craftingCorners[0].y - _slotCorners[0].y) / y - 10f;
		}
		float num2 = (_slotCorners[1].y - _gridCorners[1].y) / y;
		int b = Mathf.FloorToInt((num - num2 - (float)component2.padding.bottom - (float)component.padding.vertical + component.spacing.y) / (component.cellSize.y + component.spacing.y));
		return Mathf.Max(1, b);
	}

	private float GetLowerBound(float left, float right, bool aboveKeyHints = false)
	{
		float num = 0f;
		Hud instance = Hud.instance;
		RectTransform rectTransform = ((instance != null) ? instance.m_healthBarRoot : null);
		if (rectTransform != null && rectTransform.gameObject.activeInHierarchy)
		{
			rectTransform.GetWorldCorners(_healthBarCorners);
			float num2 = Mathf.Min(Mathf.Min(_healthBarCorners[0].x, _healthBarCorners[1].x), Mathf.Min(_healthBarCorners[2].x, _healthBarCorners[3].x));
			float num3 = Mathf.Max(Mathf.Max(_healthBarCorners[0].x, _healthBarCorners[1].x), Mathf.Max(_healthBarCorners[2].x, _healthBarCorners[3].x));
			float num4 = Mathf.Max(Mathf.Max(_healthBarCorners[0].y, _healthBarCorners[1].y), Mathf.Max(_healthBarCorners[2].y, _healthBarCorners[3].y));
			if (num3 > left && num2 < right)
			{
				num = num4;
			}
		}
		if (aboveKeyHints && PlatformPrefs.GetInt("KeyHints", 1) == 1)
		{
			KeyHints instance2 = KeyHints.instance;
			RectTransform rectTransform2 = ((instance2 != null) ? (instance2.transform as RectTransform) : null);
			if (rectTransform2 != null)
			{
				rectTransform2.GetWorldCorners(_keyHintCorners);
				if (_keyHintCorners[2].x > left && _keyHintCorners[0].x < right && _keyHintCorners[1].y > num)
				{
					num = _keyHintCorners[1].y;
				}
			}
		}
		float num5 = ((instance != null && instance.m_rootObject != null) ? instance.m_rootObject.transform.lossyScale.y : 1f);
		return num + 10f * num5;
	}

	private void UpdateCraftingRoomMask()
	{
		bool flag = false;
		InventoryGui instance = InventoryGui.instance;
		RectTransform rectTransform = _pinListRoot as RectTransform;
		if (instance != null && InventoryUi.IsInventoryShown() && rectTransform != null && !ShouldPlaceSinglePinBesideChest())
		{
			RectTransform crafting = instance.m_crafting;
			if (crafting != null && crafting.gameObject.activeInHierarchy)
			{
				VisibleEdge(crafting).GetWorldCorners(_craftingCorners);
				rectTransform.GetWorldCorners(_rootCorners);
				float num = 10f * rectTransform.lossyScale.y;
				flag = _rootCorners[2].x > _craftingCorners[0].x && _rootCorners[1].y > _craftingCorners[0].y - num;
			}
		}
		if (_pinRootGroup == null || _pinRootGroup.transform != _pinListRoot)
		{
			if (_pinListRoot == null)
			{
				return;
			}
			_pinRootGroup = _pinListRoot.GetComponent<CanvasGroup>();
			if (_pinRootGroup == null)
			{
				_pinRootGroup = _pinListRoot.gameObject.AddComponent<CanvasGroup>();
			}
		}
		bool flag2 = _rootSettleFramesLeft > 0;
		if (flag2)
		{
			_rootSettleFramesLeft--;
		}
		float num2 = ((flag || flag2) ? 0f : 1f);
		if (_pinRootGroup.alpha != num2)
		{
			_pinRootGroup.alpha = num2;
		}
		if (flag != _pinsMaskedForRoom)
		{
			_pinsMaskedForRoom = flag;
			DebugLogger.Log(flag ? "Pins hidden while the inventory is open: no room under the crafting window" : "Pins shown under the crafting window again");
		}
	}

	private void EnsurePinsBehindMap()
	{
		if (_mapOrderChecked || _pinListRoot == null)
		{
			return;
		}
		Minimap instance = Minimap.instance;
		if (instance == null || instance.m_largeRoot == null)
		{
			return;
		}
		_mapOrderChecked = true;
		Transform parent = _pinListRoot.parent;
		if (parent == null)
		{
			return;
		}
		Transform transform = instance.m_largeRoot.transform;
		while (transform != null && transform.parent != parent)
		{
			transform = transform.parent;
		}
		if (transform == null)
		{
			DebugLogger.Log("Large map is not under the pins' HUD root; draw order left unchanged");
			return;
		}
		int siblingIndex = transform.GetSiblingIndex();
		int siblingIndex2 = _pinListRoot.GetSiblingIndex();
		if (siblingIndex2 > siblingIndex)
		{
			_pinListRoot.SetSiblingIndex(siblingIndex);
			DebugLogger.Log($"Pins moved behind the large map: '{transform.name}' was at {siblingIndex}, pins were at {siblingIndex2}");
		}
		else
		{
			DebugLogger.Log($"Pins already behind the large map: '{transform.name}' at {siblingIndex}, pins at {siblingIndex2}");
		}
	}

	private void CreateCanvasUI()
	{
		if (_pinListRoot != null)
		{
			return;
		}
		if (Hud.instance == null || Hud.instance.m_rootObject == null)
		{
			if (!_warnedNoHud)
			{
				_warnedNoHud = true;
				DebugLogger.Warning("Cannot create canvas - Hud.instance is null");
			}
			return;
		}
		_warnedNoHud = false;
		if (_cachedFont == null)
		{
			_cachedFont = GetGameFont();
		}
		if (_cachedFont == null)
		{
			DebugLogger.Error("Cannot create UI - no valid font found");
			return;
		}
		DebugLogger.Log("CreateCanvasUI");
		Transform transform = Hud.instance.m_rootObject.transform;
		GameObject gameObject = new GameObject("PinListRoot", typeof(RectTransform))
		{
			layer = 5
		};
		gameObject.transform.SetParent(transform, worldPositionStays: false);
		_pinListRoot = gameObject.transform;
		_mapOrderChecked = false;
		_rootRaised = false;
		_rootSettleFramesLeft = 2;
		_pinListRoot.localScale = Vector3.one * PinModule.UIScale.Value;
		RectTransform component = gameObject.GetComponent<RectTransform>();
		component.anchorMin = new Vector2(1f, 1f);
		component.anchorMax = new Vector2(1f, 1f);
		component.pivot = new Vector2(1f, 1f);
		bool flag = Player.m_localPlayer != null && Player.m_localPlayer.GetControlledShip() != null;
		bool flag2 = PinModule.LayoutModeConfig.Value == PinModule.PinLayoutMode.BottomRightHorizontal;
		bool flag3 = InventoryUi.IsInventoryShown();
		bool flag4 = flag || flag2 || flag3;
		bool flag5 = PinModule.Instance.IsHorizontalMode || flag || flag3;
		DebugLogger.Verbose($"UI Layout - Horizontal: {flag5}, BottomRight: {flag4}, Sailing: {flag}");
		if (flag5)
		{
			HorizontalLayoutGroup horizontalLayoutGroup = gameObject.AddComponent<HorizontalLayoutGroup>();
			horizontalLayoutGroup.childControlHeight = true;
			horizontalLayoutGroup.childControlWidth = false;
			horizontalLayoutGroup.childForceExpandHeight = true;
			horizontalLayoutGroup.childForceExpandWidth = false;
			horizontalLayoutGroup.childAlignment = (flag4 ? TextAnchor.LowerRight : TextAnchor.UpperRight);
			horizontalLayoutGroup.spacing = PinModule.HorizontalPinSpacing.Value;
			ContentSizeFitter contentSizeFitter = gameObject.AddComponent<ContentSizeFitter>();
			contentSizeFitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
			contentSizeFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
		}
		else
		{
			VerticalLayoutGroup verticalLayoutGroup = gameObject.AddComponent<VerticalLayoutGroup>();
			verticalLayoutGroup.childControlHeight = true;
			verticalLayoutGroup.childControlWidth = true;
			verticalLayoutGroup.childForceExpandHeight = false;
			verticalLayoutGroup.spacing = 8f;
			gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
		}
		for (int i = 0; i < PinModule.MaximumPins.Value; i++)
		{
			PinSlotUI pinSlotUI = UIBuilder.CreatePinSlot(_pinListRoot, _cachedFont);
			if (pinSlotUI != null)
			{
				pinSlotUI.SetActive(active: false);
				_pinPool.Add(pinSlotUI);
			}
		}
		_paginationRoot = UIBuilder.CreatePaginationContainer(_pinListRoot);
		_paginationRoot.transform.SetAsLastSibling();
		_pageDots.Clear();
		if (PinModule.EnableGatheringList.Value)
		{
			string title = PinModule.Instance?.LocalizationMgr.GetText("gathering_title");
			_gatheringListPanel = UIBuilder.CreateGatheringListPanel(_pinListRoot, _cachedFont, title);
			_gatheringListPanel.SetActive(_gatheringListVisible);
			_lastHintKey = null;
			_lastGatheringSlotCount = -1;
			_gatheringListRepositioned = false;
			DebugLogger.Log("Gathering list panel ready");
		}
		DebugLogger.Log($"UI ready ({_pinPool.Count} slots)");
	}

	private void UpdateLayout()
	{
		if (_pinListRoot == null)
		{
			return;
		}
		PinModule instance = PinModule.Instance;
		bool num = PinModule.LayoutModeConfig.Value == PinModule.PinLayoutMode.BottomRightHorizontal;
		bool flag = !num && Player.m_localPlayer.GetControlledShip() != null;
		bool flag2 = InventoryUi.IsInventoryShown();
		bool flag3 = num || flag || flag2;
		bool flag4 = instance.IsHorizontalMode || flag || flag2;
		bool flag5 = _pinListRoot.GetComponent<HorizontalLayoutGroup>() != null;
		if (flag4 != flag5)
		{
			DebugLogger.Log("Layout mode changed - rebuilding UI");
			DestroyUI();
			return;
		}
		if (_pinListRoot.localScale.x != PinModule.UIScale.Value)
		{
			_pinListRoot.localScale = Vector3.one * PinModule.UIScale.Value;
		}
		if (_rootRaised && !ShouldPlaceSinglePinBesideChest())
		{
			_rootRaised = false;
			_mapOrderChecked = false;
		}
		RectTransform component = _pinListRoot.GetComponent<RectTransform>();
		if (flag4)
		{
			if (ShouldPlaceSinglePinBesideChest())
			{
				PlaceSinglePinBesideChest(component);
			}
			else
			{
				UpdateHorizontalLayout(component, flag3);
			}
		}
		else
		{
			UpdateVerticalLayout(component);
		}
		UpdateDotsPosition();
		UpdateGatheringListPosition(flag4, flag3);
	}

	private void UpdateHorizontalLayout(RectTransform rootRect, bool isBottomRightMode)
	{
		HorizontalLayoutGroup component = _pinListRoot.GetComponent<HorizontalLayoutGroup>();
		if (isBottomRightMode)
		{
			if (rootRect.anchorMin != new Vector2(1f, 0f) || rootRect.pivot != new Vector2(1f, 0f))
			{
				rootRect.anchorMin = new Vector2(1f, 0f);
				rootRect.anchorMax = new Vector2(1f, 0f);
				rootRect.pivot = new Vector2(1f, 0f);
			}
			if (component != null && component.childAlignment != TextAnchor.LowerRight)
			{
				component.childAlignment = TextAnchor.LowerRight;
			}
			if (component != null && Mathf.Abs(component.spacing - PinModule.BottomRightPinSpacing.Value) > 0.01f)
			{
				component.spacing = PinModule.BottomRightPinSpacing.Value;
			}
			Vector2 value = PinModule.BottomRightPosition.Value;
			if (PinModule.AvoidKeyHintBar.Value && IsKeyHintBarVisible())
			{
				value.y += PinModule.KeyHintBarOffset.Value;
			}
			if (rootRect.anchoredPosition != value)
			{
				rootRect.anchoredPosition = value;
			}
			return;
		}
		if (rootRect.anchorMin != new Vector2(1f, 1f) || rootRect.pivot != new Vector2(1f, 1f))
		{
			rootRect.anchorMin = new Vector2(1f, 1f);
			rootRect.anchorMax = new Vector2(1f, 1f);
			rootRect.pivot = new Vector2(1f, 1f);
		}
		if (component != null && component.childAlignment != TextAnchor.UpperRight)
		{
			component.childAlignment = TextAnchor.UpperRight;
		}
		if (component != null && Mathf.Abs(component.spacing - PinModule.HorizontalPinSpacing.Value) > 0.01f)
		{
			component.spacing = PinModule.HorizontalPinSpacing.Value;
		}
		Vector2 value2 = PinModule.HorizontalPosition.Value;
		if (Game.m_noMap && PinModule.Instance._mluiInstalled && PinModule.Instance._mluiNoMapListEnabled)
		{
			if (Mathf.Abs(value2.x - -250f) < 1f)
			{
				value2.x = -270f;
			}
			if (Mathf.Abs(value2.y - -40f) < 1f)
			{
				value2.y = -15f;
			}
		}
		if (rootRect.anchoredPosition != value2)
		{
			rootRect.anchoredPosition = value2;
		}
	}

	private bool ShouldPlaceSinglePinBesideChest()
	{
		if (!PinModule.SinglePinBesideChest.Value)
		{
			return false;
		}
		if (!InventoryUi.IsInventoryShown())
		{
			return false;
		}
		RecipeManager recipeMgr = PinModule.Instance.RecipeMgr;
		if (recipeMgr == null || recipeMgr.CachedPins.Count != 1)
		{
			return false;
		}
		if (_gatheringListVisible)
		{
			return !(_gatheringListPanel != null);
		}
		return true;
	}

	private void PlaceSinglePinBesideChest(RectTransform rootRect)
	{
		RectTransform rectTransform = _pinListRoot.parent as RectTransform;
		RectTransform rectTransform2 = ((InventoryGui.instance != null) ? InventoryGui.instance.m_container : null);
		if (rectTransform == null || rectTransform2 == null)
		{
			UpdateHorizontalLayout(rootRect, isBottomRightMode: true);
			return;
		}
		Vector3 inventorySpot = GetInventorySpot(rootRect, rectTransform2, rectTransform.lossyScale.x);
		if (!_rootRaised)
		{
			_pinListRoot.SetAsLastSibling();
			_rootRaised = true;
		}
		Vector2 vector = new Vector2(0f, 1f);
		if (rootRect.pivot != vector)
		{
			rootRect.pivot = vector;
		}
		if (rootRect.position != inventorySpot)
		{
			rootRect.position = inventorySpot;
		}
	}

	private void UpdateVerticalLayout(RectTransform rootRect)
	{
		if (rootRect.anchorMin != new Vector2(1f, 1f))
		{
			rootRect.anchorMin = new Vector2(1f, 1f);
			rootRect.anchorMax = new Vector2(1f, 1f);
			rootRect.pivot = new Vector2(1f, 1f);
		}
		VerticalLayoutGroup component = _pinListRoot.GetComponent<VerticalLayoutGroup>();
		if (component != null && Mathf.Abs(component.spacing - PinModule.VerticalPinSpacing.Value) > 0.01f)
		{
			component.spacing = PinModule.VerticalPinSpacing.Value;
		}
		Vector2 verticalLayoutPosition = GetVerticalLayoutPosition();
		if (PinModule.Instance.RecipeMgr.CachedPins.Count > PinModule.PinsPerPage.Value)
		{
			verticalLayoutPosition.y -= 30f;
		}
		if (rootRect.anchoredPosition != verticalLayoutPosition)
		{
			rootRect.anchoredPosition = verticalLayoutPosition;
		}
		if (Mathf.Abs(rootRect.sizeDelta.x - PinModule.VerticalListWidth.Value) > 1f)
		{
			rootRect.sizeDelta = new Vector2(PinModule.VerticalListWidth.Value, 0f);
		}
	}

	private static bool IsKeyHintBarVisible()
	{
		KeyHints instance = KeyHints.instance;
		if (instance == null)
		{
			return false;
		}
		if (!IsHintObjectActive(instance.m_inventoryHints) && !IsHintObjectActive(instance.m_inventoryWithContainerHints) && !IsHintObjectActive(instance.m_combatHints) && !IsHintObjectActive(instance.m_buildHints) && !IsHintObjectActive(instance.m_fishingHints))
		{
			return IsHintObjectActive(instance.m_barberHints);
		}
		return true;
	}

	private static bool IsHintObjectActive(GameObject hintObject)
	{
		if (hintObject == null)
		{
			return false;
		}
		return hintObject.activeInHierarchy;
	}

	private Vector2 GetVerticalLayoutPosition()
	{
		Vector2 value = PinModule.VerticalPosition.Value;
		if (PinModule.LayoutModeConfig.Value != PinModule.PinLayoutMode.Auto)
		{
			return value;
		}
		PinModule instance = PinModule.Instance;
		if (instance == null || !instance._mluiInstalled || !IsDefaultVerticalPosition(value))
		{
			return value;
		}
		if (Game.m_noMap)
		{
			if (!instance._mluiNoMapListEnabled)
			{
				value.y = -75f;
			}
		}
		else if (!instance._mluiMapListEnabled)
		{
			value.y = -275f;
		}
		return value;
	}

	private static bool IsDefaultVerticalPosition(Vector2 position)
	{
		if (Mathf.Abs(position.x - -40f) < 1f)
		{
			return Mathf.Abs(position.y - -250f) < 1f;
		}
		return false;
	}

	private static Font _chineseFont;

	// Many of the base game's decorative Latin fonts have no Chinese glyphs.
	internal static Font GetGameFont()
	{
		if (_chineseFont) return _chineseFont;
		var fonts = Resources.FindObjectsOfTypeAll<Font>();
		var sample = Loc.T("pins.group_button");
		foreach (var font in fonts)
			if (font && font.HasCharacter(sample[0]) && font.HasCharacter(sample[sample.Length - 1])) return _chineseFont = font;
		try
		{
			_chineseFont = Font.CreateDynamicFontFromOSFont(new[]
			{
				"Microsoft YaHei UI", "Microsoft YaHei", "PingFang SC", "Noto Sans CJK SC", "SimHei", "Arial"
			}, 16);
		}
		catch (Exception error)
		{
			DebugLogger.Warning(Loc.T("UIManager.Could_not_load_a_Chinese_font") + error.Message);
		}
		return _chineseFont ? _chineseFont : fonts.Length > 0 ? fonts[0] : null;
	}

	public void ResetPinCountSeed()
	{
		_pinCountSeeded = false;
	}

	public void ToggleGatheringList()
	{
		RecipeManager recipeManager = PinModule.Instance?.RecipeMgr;
		if (!_gatheringListVisible && (recipeManager == null || recipeManager.CachedPins.Count == 0))
		{
			DebugLogger.Log("Gathering list toggle blocked: no pins");
			if (Player.m_localPlayer != null)
			{
				string msg = (PinModule.Instance?.LocalizationMgr).GetText("gathering_empty");
				Player.m_localPlayer.Message(MessageHud.MessageType.Center, msg);
			}
			return;
		}
		_gatheringListVisible = !_gatheringListVisible;
		PinModule.GatheringListClosedByHand = !_gatheringListVisible;
		DebugLogger.Log($"Gathering list toggled: {_gatheringListVisible}");
		bool flag = InventoryUi.IsInventoryShown();
		if (_gatheringListPanel != null && !(_gatheringListVisible && flag))
		{
			_gatheringListPanel.SetActive(_gatheringListVisible);
		}
		_lastGatheringSlotCount = -1;
		if (Player.m_localPlayer != null)
		{
			LocalizationManager localizationManager = PinModule.Instance?.LocalizationMgr;
			string msg2 = ((!_gatheringListVisible) ? (localizationManager.GetText("gathering_closed")) : (localizationManager.GetText("gathering_opened")));
			Player.m_localPlayer.Message(MessageHud.MessageType.Center, msg2);
		}
	}

	public void CloseGatheringList()
	{
		_gatheringListVisible = false;
		if (_gatheringListPanel != null)
		{
			_gatheringListPanel.SetActive(active: false);
		}
		if (_gatheringListRepositioned)
		{
			RestoreGatheringListParent();
			_gatheringListRepositioned = false;
		}
		_gatheringData.Clear();
		_gatheringAggregator.Clear();
		if (!(_gatheringListPanel != null))
		{
			return;
		}
		foreach (GatheringItemUI itemSlot in _gatheringListPanel.ItemSlots)
		{
			if (itemSlot != null && itemSlot.gameObject.activeSelf)
			{
				itemSlot.SetActive(active: false);
			}
		}
	}

	private void UpdateGatheringListPosition(bool isHorizontal, bool isBottomRight)
	{
		if (_gatheringListPanel == null || _gatheringListRepositioned)
		{
			return;
		}
		LayoutElement layoutElement = _gatheringListPanel.GetComponent<LayoutElement>() ?? _gatheringListPanel.gameObject.AddComponent<LayoutElement>();
		RectTransform panelRect = _gatheringListPanel.PanelRect;
		int configCols = PinModule.GatheringListColumns?.Value ?? 4;
		if (isHorizontal)
		{
			layoutElement.ignoreLayout = true;
			_gatheringListPanel.ApplyColumns(configCols);
			if (isBottomRight)
			{
				panelRect.anchorMin = new Vector2(1f, 1f);
				panelRect.anchorMax = new Vector2(1f, 1f);
				panelRect.pivot = new Vector2(1f, 0f);
				panelRect.anchoredPosition = new Vector2(0f, 10f);
			}
			else
			{
				panelRect.anchorMin = new Vector2(1f, 0f);
				panelRect.anchorMax = new Vector2(1f, 0f);
				panelRect.pivot = new Vector2(1f, 1f);
				panelRect.anchoredPosition = new Vector2(0f, -10f);
			}
		}
		else
		{
			layoutElement.ignoreLayout = false;
			_gatheringListPanel.ApplyColumns(_gatheringListPanel.ColumnsForWidth(PinModule.VerticalListWidth.Value, 4));
		}
	}

	private Vector2 GetContainerGatheringListGap()
	{
		Vector2 vector = PinModule.ContainerGatheringListPosition?.Value ?? DefaultContainerGap;
		if (vector.x < 0f)
		{
			if (!_warnedLegacyContainerOffset)
			{
				_warnedLegacyContainerOffset = true;
				DebugLogger.Log($"ContainerGatheringListPosition {vector} is in the pre-1.3.1 screen-centre format; using the default gap {DefaultContainerGap} instead. Set a positive X to choose your own.");
			}
			return DefaultContainerGap;
		}
		return vector;
	}

	private Vector3 GetInventorySpot(RectTransform panelRect, RectTransform containerRect, float canvasScale)
	{
		var warehouse = Logistics.NearbyStorageWindow.VisiblePanel;
		if (warehouse) containerRect = warehouse;
		containerRect.GetWorldCorners(_containerCorners);
		if (containerRect.gameObject.activeSelf)
		{
			Vector3 vector = _containerCorners[2];
			Vector2 containerGatheringListGap = GetContainerGatheringListGap();
			float left = vector.x + containerGatheringListGap.x * canvasScale;
			float num = vector.y + containerGatheringListGap.y * canvasScale;
			left = ClearContainerSideButtons(panelRect, left, num, vector.x, canvasScale);
			return new Vector3(left, num, 0f);
		}
		VisibleEdge(containerRect).GetWorldCorners(_containerCorners);
		Vector3 vector2 = _containerCorners[1];
		float num2 = vector2.y;
		RectTransform rectTransform = ((InventoryGui.instance != null) ? InventoryGui.instance.m_player : null);
		if (rectTransform != null)
		{
			VisibleEdge(rectTransform).GetWorldCorners(_playerCorners);
			float num3 = _playerCorners[0].y - 10f * canvasScale;
			if (num3 < num2)
			{
				num2 = num3;
			}
		}
		return new Vector3(vector2.x, num2, 0f);
	}

	private static RectTransform VisibleEdge(RectTransform window)
	{
		RectTransform rectTransform = window.Find("Bkg") as RectTransform;
		if (rectTransform == null)
		{
			return window;
		}
		return rectTransform;
	}

	private void RepositionGatheringListForInventory()
	{
		if (_gatheringListPanel == null)
		{
			return;
		}
		Transform transform = Hud.instance?.m_rootObject?.transform;
		RectTransform panelRect = _gatheringListPanel.PanelRect;
		if (!_gatheringListRepositioned)
		{
			if (transform != null && _gatheringListPanel.transform.parent != transform)
			{
				_gatheringListPanel.transform.SetParent(transform, worldPositionStays: false);
			}
			(_gatheringListPanel.GetComponent<LayoutElement>() ?? _gatheringListPanel.gameObject.AddComponent<LayoutElement>()).ignoreLayout = true;
			_gatheringListPanel.ApplyColumns(PinModule.GatheringListColumns?.Value ?? 4);
		}
		RectTransform rectTransform = transform as RectTransform;
		RectTransform rectTransform2 = ((InventoryGui.instance != null) ? InventoryGui.instance.m_container : null);
		bool flag = false;
		if (rectTransform != null && rectTransform2 != null)
		{
			Vector3 inventorySpot = GetInventorySpot(panelRect, rectTransform2, rectTransform.lossyScale.x);
			Vector2 vector = new Vector2(0f, 1f);
			if (panelRect.pivot != vector)
			{
				panelRect.pivot = vector;
			}
			if (panelRect.position != inventorySpot)
			{
				panelRect.position = inventorySpot;
			}
			flag = true;
		}
		if (!flag)
		{
			panelRect.anchorMin = new Vector2(0.5f, 0.5f);
			panelRect.anchorMax = new Vector2(0.5f, 0.5f);
			panelRect.pivot = new Vector2(0.5f, 1f);
			panelRect.anchoredPosition = new Vector2(-400f, 320f);
		}
		Vector3 vector2 = Vector3.one * PinModule.UIScale.Value;
		if (panelRect.localScale != vector2)
		{
			panelRect.localScale = vector2;
		}
		_gatheringListRepositioned = true;
	}

	private float ClearContainerSideButtons(RectTransform panelRect, float left, float top, float windowRight, float canvasScale)
	{
		Transform parent = Logistics.NearbyStorageWindow.VisibleActions;
		if (!parent && InventoryGui.instance && InventoryGui.instance.m_takeAllButton)
			parent = InventoryGui.instance.m_takeAllButton.transform.parent;
		if (parent == null)
		{
			return left;
		}
		float num = top - panelRect.rect.height * panelRect.lossyScale.y;
		float num2 = left;
		for (int i = 0; i < parent.childCount; i++)
		{
			RectTransform rectTransform = parent.GetChild(i) as RectTransform;
			if (rectTransform == null || !rectTransform.gameObject.activeInHierarchy)
			{
				continue;
			}
			rectTransform.GetWorldCorners(_sideButtonCorners);
			if (!(_sideButtonCorners[2].x <= windowRight) && !(_sideButtonCorners[0].y >= top) && !(_sideButtonCorners[1].y <= num))
			{
				float num3 = _sideButtonCorners[2].x + 8f * canvasScale;
				if (num3 > num2)
				{
					num2 = num3;
				}
			}
		}
		float num4 = ((canvasScale > 0f) ? ((num2 - left) / canvasScale) : 0f);
		if (Mathf.Abs(num4 - _loggedSideButtonPush) > 0.5f)
		{
			_loggedSideButtonPush = num4;
			DebugLogger.Log($"Gathering List beside a chest: pushed {num4:F0} units right to clear buttons beside Take All.");
		}
		return num2;
	}

	private void RestoreGatheringListParent()
	{
		if (!(_gatheringListPanel == null) && !(_pinListRoot == null))
		{
			if (_gatheringListPanel.transform.parent != _pinListRoot)
			{
				_gatheringListPanel.transform.SetParent(_pinListRoot, worldPositionStays: false);
				_gatheringListPanel.transform.localScale = Vector3.one;
			}
			_gatheringListRepositioned = false;
			bool isHorizontal = _pinListRoot.GetComponent<HorizontalLayoutGroup>() != null;
			bool flag = PinModule.LayoutModeConfig.Value == PinModule.PinLayoutMode.BottomRightHorizontal;
			bool flag2 = !flag && Player.m_localPlayer != null && Player.m_localPlayer.GetControlledShip() != null;
			UpdateGatheringListPosition(isHorizontal, flag || flag2 || InventoryUi.IsInventoryShown());
		}
	}

	private void UpdateGatheringList()
	{
		if (_gatheringListPanel == null)
		{
			return;
		}
		bool activeSelf = _gatheringListPanel.gameObject.activeSelf;
		if (!_gatheringListVisible && !_gatheringListRepositioned && !activeSelf)
		{
			return;
		}
		if (_gatheringListPanel.BgImage != null)
		{
			bool flag = UseInventoryBackground();
			if (flag != _gatheringListPanel.HasInventoryBackground)
			{
				_gatheringListPanel.HasInventoryBackground = flag;
				ApplyPanelBackground(_gatheringListPanel.BgImage, flag);
				_gatheringListPanel.PlankInset = SetPlankInset(_gatheringListPanel.gameObject, _gatheringListPanel.PlankInset, flag);
				bool flag2 = _gatheringListRepositioned || (_pinListRoot != null && _pinListRoot.GetComponent<HorizontalLayoutGroup>() != null);
				_gatheringListPanel.ApplyColumns((!flag2) ? _gatheringListPanel.ColumnsForWidth(PinModule.VerticalListWidth.Value, 4) : (PinModule.GatheringListColumns?.Value ?? 4));
			}
			if (!flag)
			{
				if (Mathf.Abs(_gatheringListPanel.BgImage.color.a - PinModule.BackgroundOpacity.Value) > 0.01f)
				{
					_gatheringListPanel.BgImage.color = new Color(0f, 0f, 0f, PinModule.BackgroundOpacity.Value);
				}
			}
			else if (_gatheringListPanel.PlankInset != null && Mathf.Abs(_gatheringListPanel.PlankInset.color.a - PinModule.BackgroundOpacity.Value) > 0.01f)
			{
				_gatheringListPanel.PlankInset.color = new Color(0f, 0f, 0f, PinModule.BackgroundOpacity.Value);
			}
		}
		RecipeManager recipeManager = PinModule.Instance?.RecipeMgr;
		if (recipeManager == null)
		{
			return;
		}
		PinScanner containerMgr = PinModule.Instance.ContainerMgr;
		_gatheringStamp++;
		_gatheringData.Clear();
		foreach (PinnedRecipeData cachedPin in recipeManager.CachedPins)
		{
			if (cachedPin.AnyOneRow != null)
			{
				AddGatheringResource(cachedPin.AnyOneRow);
				continue;
			}
			foreach (PinnedResData resource in cachedPin.Resources)
			{
				AddGatheringResource(resource);
			}
		}
		foreach (GatheringItemData gatheringDatum in _gatheringData)
		{
			if (gatheringDatum.Alternatives != null)
			{
				CountAnyOne(gatheringDatum.Alternatives, containerMgr, out var invUnits, out var totalUnits, out var bestIcon);
				gatheringDatum.TotalHave = totalUnits;
				gatheringDatum.IsComplete = totalUnits >= gatheringDatum.TotalRequired;
				gatheringDatum.InInventory = invUnits >= gatheringDatum.TotalRequired;
				if (bestIcon != null)
				{
					gatheringDatum.Icon = bestIcon;
				}
				continue;
			}
			_reusableInvCounts.TryGetValue(gatheringDatum.ItemName, out var value);
			int value2 = 0;
			if (PinModule.EnableChestScanning.Value)
			{
				containerMgr.ContainerCache.TryGetValue(gatheringDatum.ItemName, out value2);
			}
			gatheringDatum.TotalHave = value + value2;
			gatheringDatum.IsComplete = gatheringDatum.TotalHave >= gatheringDatum.TotalRequired;
			gatheringDatum.InInventory = value >= gatheringDatum.TotalRequired;
		}
		GatheringListUI gatheringListPanel = _gatheringListPanel;
		Color value3 = PinModule.ColorEnoughInInventory.Value;
		Color value4 = PinModule.ColorMissing.Value;
		Color value5 = PinModule.ColorEnoughWithChests.Value;
		bool flag3 = false;
		if (_hexEnough == null || value3 != _hexEnoughSource)
		{
			_hexEnoughSource = value3;
			_hexEnough = "#" + ColorUtility.ToHtmlStringRGBA(value3);
			flag3 = true;
		}
		if (_hexMissing == null || value4 != _hexMissingSource)
		{
			_hexMissingSource = value4;
			_hexMissing = "#" + ColorUtility.ToHtmlStringRGBA(value4);
			flag3 = true;
		}
		if (_hexChests == null || value5 != _hexChestsSource)
		{
			_hexChestsSource = value5;
			_hexChests = "#" + ColorUtility.ToHtmlStringRGBA(value5);
			flag3 = true;
		}
		if (flag3)
		{
			for (int i = 0; i < gatheringListPanel.ItemSlots.Count; i++)
			{
				if (gatheringListPanel.ItemSlots[i] != null)
				{
					gatheringListPanel.ItemSlots[i].LastHave = int.MinValue;
				}
			}
		}
		int gatheringListCellCap = GetGatheringListCellCap();
		int num = _gatheringData.Count;
		int num2 = 0;
		if (gatheringListCellCap > 0 && _gatheringData.Count > gatheringListCellCap)
		{
			num = gatheringListCellCap - 1;
			num2 = _gatheringData.Count - num;
		}
		int num3 = num + ((num2 > 0) ? 1 : 0);
		while (gatheringListPanel.ItemSlots.Count < num3)
		{
			gatheringListPanel.ItemSlots.Add(UIBuilder.CreateGatheringItemSlot(gatheringListPanel.ItemListRoot, _cachedFont));
		}
		for (int j = 0; j < gatheringListPanel.ItemSlots.Count; j++)
		{
			if (j < num)
			{
				GatheringItemUI gatheringItemUI = gatheringListPanel.ItemSlots[j];
				if (gatheringItemUI == null)
				{
					continue;
				}
				GatheringItemData gatheringItemData = _gatheringData[j];
				if (!gatheringItemUI.gameObject.activeSelf)
				{
					gatheringItemUI.SetActive(active: true);
				}
				if (gatheringItemUI.IsOverflow)
				{
					RestoreMaterialCell(gatheringItemUI);
				}
				if (gatheringItemUI.Icon != null && gatheringItemUI.Icon.sprite != gatheringItemData.Icon)
				{
					gatheringItemUI.Icon.sprite = gatheringItemData.Icon;
				}
				if (gatheringItemData.TotalHave != gatheringItemUI.LastHave || gatheringItemData.TotalRequired != gatheringItemUI.LastRequired || gatheringItemData.IsComplete != gatheringItemUI.LastComplete || gatheringItemData.InInventory != gatheringItemUI.LastInInventory)
				{
					gatheringItemUI.LastHave = gatheringItemData.TotalHave;
					gatheringItemUI.LastRequired = gatheringItemData.TotalRequired;
					gatheringItemUI.LastComplete = gatheringItemData.IsComplete;
					gatheringItemUI.LastInInventory = gatheringItemData.InInventory;
					string arg = (gatheringItemData.InInventory ? _hexEnough : (gatheringItemData.IsComplete ? _hexChests : _hexMissing));
					if (gatheringItemUI.AmountText != null)
					{
						gatheringItemUI.AmountText.text = $"<color={arg}>{gatheringItemData.TotalHave}/{gatheringItemData.TotalRequired}</color>";
					}
				}
			}
			else if (num2 > 0 && j == num)
			{
				GatheringItemUI gatheringItemUI2 = gatheringListPanel.ItemSlots[j];
				if (!(gatheringItemUI2 == null))
				{
					if (!gatheringItemUI2.gameObject.activeSelf)
					{
						gatheringItemUI2.SetActive(active: true);
					}
					ShowOverflowCell(gatheringItemUI2, num2);
				}
			}
			else
			{
				GatheringItemUI gatheringItemUI3 = gatheringListPanel.ItemSlots[j];
				if (gatheringItemUI3 != null && gatheringItemUI3.gameObject.activeSelf)
				{
					gatheringItemUI3.SetActive(active: false);
				}
			}
		}
		if (gatheringListPanel.HintText != null)
		{
			string text = PinModule.HotkeyGatheringList.Value.ToString();
			if (_lastHintKey != text)
			{
				_lastHintKey = text;
				string format = (PinModule.Instance?.LocalizationMgr).GetText("gathering_hint");
				gatheringListPanel.HintText.text = string.Format(format, text);
				gatheringListPanel.HintText.transform.SetAsLastSibling();
			}
		}
		if (_lastGatheringSlotCount != num3)
		{
			_lastGatheringSlotCount = num3;
			gatheringListPanel.RefreshLayout();
		}
	}

	private int GetGatheringListCellCap()
	{
		if (_gatheringListPanel == null)
		{
			return 0;
		}
		bool flag = _pinListRoot != null && _pinListRoot.GetComponent<HorizontalLayoutGroup>() == null;
		if (!_gatheringListRepositioned && !flag)
		{
			return 0;
		}
		RectTransform panelRect = _gatheringListPanel.PanelRect;
		RectTransform rectTransform = _gatheringListPanel.ItemListRoot as RectTransform;
		GridLayoutGroup gridLayoutGroup = ((rectTransform != null) ? rectTransform.GetComponent<GridLayoutGroup>() : null);
		if (panelRect == null || gridLayoutGroup == null)
		{
			return 0;
		}
		float y = panelRect.lossyScale.y;
		if (y <= 0f)
		{
			return 0;
		}
		panelRect.GetWorldCorners(_listCorners);
		float num = (_listCorners[1].y - GetLowerBound(_listCorners[0].x, _listCorners[2].x, !_gatheringListRepositioned)) / y;
		float num2 = panelRect.rect.height - rectTransform.rect.height;
		int b = Mathf.FloorToInt((num - num2 - (float)gridLayoutGroup.padding.vertical + gridLayoutGroup.spacing.y) / (gridLayoutGroup.cellSize.y + gridLayoutGroup.spacing.y));
		return Mathf.Max(1, b) * Mathf.Max(1, gridLayoutGroup.constraintCount);
	}

	private void ShowOverflowCell(GatheringItemUI slot, int overflow)
	{
		if (!slot.IsOverflow)
		{
			slot.IsOverflow = true;
			slot.LastOverflow = -1;
			if (slot.Icon != null)
			{
				slot.Icon.gameObject.SetActive(value: false);
			}
			if (slot.AmountText != null)
			{
				slot.AmountText.fontSize = 22;
				LayoutElement component = slot.AmountText.GetComponent<LayoutElement>();
				GridLayoutGroup component2 = _gatheringListPanel.ItemListRoot.GetComponent<GridLayoutGroup>();
				if (component != null && component2 != null)
				{
					component.minHeight = component2.cellSize.y;
				}
			}
		}
		if (slot.LastOverflow != overflow)
		{
			slot.LastOverflow = overflow;
			if (slot.AmountText != null)
			{
				slot.AmountText.text = "+" + overflow;
			}
		}
	}

	private static void RestoreMaterialCell(GatheringItemUI slot)
	{
		slot.IsOverflow = false;
		if (slot.Icon != null)
		{
			slot.Icon.gameObject.SetActive(value: true);
		}
		if (slot.AmountText != null)
		{
			slot.AmountText.fontSize = ((PinModule.GatheringListFontSizeMaterials != null) ? PinModule.GatheringListFontSizeMaterials.Value : 15);
			LayoutElement component = slot.AmountText.GetComponent<LayoutElement>();
			if (component != null)
			{
				component.minHeight = 16f;
			}
		}
		slot.LastHave = int.MinValue;
	}

	private void AddGatheringResource(PinnedResData res)
	{
		if (!_gatheringAggregator.TryGetValue(res.ItemName, out var value))
		{
			value = new GatheringItemData
			{
				ItemName = res.ItemName
			};
			_gatheringAggregator[res.ItemName] = value;
		}
		if (value.Stamp != _gatheringStamp)
		{
			value.Stamp = _gatheringStamp;
			value.Icon = res.Icon;
			value.TotalRequired = res.RequiredAmount;
			value.Alternatives = res.Alternatives;
			_gatheringData.Add(value);
		}
		else
		{
			value.TotalRequired += res.RequiredAmount;
		}
	}

	public void ResetMyPinsInputState(string reason)
	{
		if (!IsMyPinsPanelOpen && !ControlsInfoPanel.IsOpen && !GroupNameDialog.IsDialogOpen && !ConfirmDialog.IsDialogOpen)
		{
			return;
		}
		try
		{
			if (EventSystem.current != null)
			{
				EventSystem.current.SetSelectedGameObject(null);
			}
		}
		catch (Exception ex)
		{
			DebugLogger.Warning("ResetMyPinsInputState: EventSystem reset failed (" + ex.Message + ")");
		}
		try
		{
			Input.ResetInputAxes();
		}
		catch (Exception ex2)
		{
			DebugLogger.Warning("ResetMyPinsInputState: Unity input reset failed (" + ex2.Message + ")");
		}
		try
		{
			if (ZInput.instance != null)
			{
				ZInput.ResetButtonStatus("Forward");
				ZInput.ResetButtonStatus("Backward");
				ZInput.ResetButtonStatus("Left");
				ZInput.ResetButtonStatus("Right");
				ZInput.ResetButtonStatus("Jump");
				ZInput.ResetButtonStatus("Crouch");
				ZInput.ResetButtonStatus("Run");
				ZInput.ResetButtonStatus("Use");
				ZInput.ResetButtonStatus("Attack");
				ZInput.ResetButtonStatus("Block");
				ZInput.ResetButtonStatus("Inventory");
				ZInput.ResetButtonStatus("Hide");
				ZInput.ResetButtonStatus("Sit");
			}
		}
		catch (Exception ex3)
		{
			DebugLogger.Warning("ResetMyPinsInputState: ZInput reset failed (" + ex3.Message + ")");
		}
		DebugLogger.Verbose("My Pins input state reset (" + reason + ")");
	}

	public void UpdateMyPinsInventoryState()
	{
		if (PinModule.EnableMod != null && !PinModule.EnableMod.Value)
		{
			HideMyPinsPanel();
			if (_myPinsButton != null)
			{
				_myPinsButton.gameObject.SetActive(value: false);
			}
			_inventoryWasOpen = false;
			return;
		}
		bool flag = InventoryGui.instance != null && InventoryGui.IsVisible();
		if (flag && !_inventoryWasOpen)
		{
			EnsureMyPinsButton();
			if (_myPinsButton != null)
			{
				_myPinsButton.gameObject.SetActive(value: true);
			}
		}
		else if (!flag && _inventoryWasOpen)
		{
			HideMyPinsPanel();
		}
		if (flag && _myPinsPanel != null && _myPinsPanel.gameObject.activeSelf)
		{
			RecipeManager recipeManager = PinModule.Instance?.RecipeMgr;
			if (recipeManager != null)
			{
				int count = recipeManager.PinnedRecipes.Count;
				int count2 = recipeManager.PinGroups.Count;
				if (Player.m_localPlayer != null)
				{
					RefreshInventoryCounts(Player.m_localPlayer.GetInventory());
				}
				int num = PinModule.Instance.ContainerMgr?.CacheSignature ?? 0;
				if (count != _lastKnownPinCount || count2 != _lastKnownGroupCount || _invCountsSignature != _lastKnownInvSignature || num != _lastKnownContainerSignature)
				{
					_lastKnownPinCount = count;
					_lastKnownGroupCount = count2;
					RefreshMyPinsList();
				}
			}
		}
		_inventoryWasOpen = flag;
	}

	private void EnsureMyPinsButton()
	{
		if (_myPinsButton != null || InventoryGui.instance == null)
		{
			return;
		}
		Transform transform = InventoryGui.instance.transform;
		if (transform == null)
		{
			DebugLogger.Warning("EnsureMyPinsButton: InventoryGui root is null");
			return;
		}
		Transform transform2 = transform;
		try
		{
			Button craftButton = InventoryGui.instance.m_craftButton;
			if (craftButton != null && craftButton.transform.parent != null)
			{
				transform2 = craftButton.transform.parent;
				DebugLogger.Log("EnsureMyPinsButton: Using m_craftButton.parent = '" + transform2.name + "'");
			}
			else
			{
				DebugLogger.Warning("EnsureMyPinsButton: m_craftButton or its parent is null, falling back to invRoot");
			}
		}
		catch (Exception ex)
		{
			DebugLogger.Warning("EnsureMyPinsButton: m_craftButton lookup failed: " + ex.Message);
		}
		_myPinsButton = UIBuilder.CreateMyPinsButton(transform2, _cachedFont);
		if (_myPinsButton == null)
		{
			DebugLogger.Error("EnsureMyPinsButton: Failed to create button");
			return;
		}
		RectTransform component = _myPinsButton.GetComponent<RectTransform>();
		component.anchorMin = new Vector2(1f, 1f);
		component.anchorMax = new Vector2(1f, 1f);
		component.pivot = new Vector2(1f, 1f);
		Vector2 anchoredPosition = PinModule.MyPinsButtonPosition?.Value ?? new Vector2(-10f, -10f);
		component.anchoredPosition = anchoredPosition;
		_myPinsButton.onClick.AddListener(ToggleMyPinsPanel);
		Outline componentInChildren = _myPinsButton.GetComponentInChildren<Outline>();
		if (componentInChildren != null)
		{
			componentInChildren.effectDistance = new Vector2(3f, -3f);
		}
		DebugLogger.Log("My Pins button ensured on inventory");
	}

	private void EnsureMyPinsPanel()
	{
		if (_myPinsPanel != null || InventoryGui.instance == null)
		{
			return;
		}
		Transform transform = InventoryGui.instance.transform;
		DebugLogger.Log("Creating My Pins panel (persistent)");
		_myPinsPanel = UIBuilder.CreateMyPinsPanel(transform, _cachedFont);
		if (_myPinsPanel == null)
		{
			DebugLogger.Error("EnsureMyPinsPanel: UIBuilder returned null");
			return;
		}
		_myPinsPanel.PanelRect.anchorMin = new Vector2(0.5f, 0.5f);
		_myPinsPanel.PanelRect.anchorMax = new Vector2(0.5f, 0.5f);
		_myPinsPanel.PanelRect.pivot = new Vector2(0.5f, 0.5f);
		_myPinsPanel.PanelRect.anchoredPosition = PinModule.MyPinsPanelPosition?.Value ?? Vector2.zero;
		if (_myPinsPanel.GroupButton != null)
		{
			_myPinsPanel.GroupButton.onClick.AddListener(OnGroupButtonClicked);
		}
		if (_myPinsPanel.ConfirmButton != null)
		{
			_myPinsPanel.ConfirmButton.onClick.AddListener(delegate
			{
				DebugLogger.Log("Confirm button clicked - confirming group selection");
				OnGroupButtonClicked();
			});
		}
		if (_myPinsPanel.CancelButton != null)
		{
			_myPinsPanel.CancelButton.onClick.AddListener(delegate
			{
				DebugLogger.Log("Cancel button clicked - exiting selection mode");
				ExitSelectionMode();
				RefreshMyPinsList();
			});
		}
		if (_myPinsPanel.CloseButton != null)
		{
			_myPinsPanel.CloseButton.onClick.AddListener(delegate
			{
				DebugLogger.Log("Close button clicked");
				ToggleMyPinsPanel();
			});
		}
		if (_myPinsPanel.ClearButton != null)
		{
			_myPinsPanel.ClearButton.onClick.AddListener(OnClearButtonClicked);
		}
		_myPinsPanel.SetActive(active: false);
		_modalOverlay = UIBuilder.CreateModalOverlay(transform, delegate
		{
			DebugLogger.Log("Modal overlay clicked - closing My Pins panel");
			ToggleMyPinsPanel();
		});
		_modalOverlay.transform.SetAsLastSibling();
		_myPinsPanel.transform.SetAsLastSibling();
		_groupNameDialog = UIBuilder.CreateGroupNameDialog(transform, _cachedFont);
		if (_groupNameDialog != null)
		{
			_groupNameDialog.OnConfirm = OnGroupNameConfirmed;
			_groupNameDialog.OnCancel = OnGroupNameCancelled;
			_groupNameDialog.SetActive(active: false);
		}
		_confirmDialog = UIBuilder.CreateConfirmDialog(transform, _cachedFont);
		if (_confirmDialog != null)
		{
			_confirmDialog.SetActive(active: false);
		}
		DebugLogger.Log("My Pins panel, overlay, and dialogs created (persistent)");
	}

	public void ToggleMyPinsPanel()
	{
		DebugLogger.Log("ToggleMyPinsPanel called");
		if (PinModule.EnableMod != null && !PinModule.EnableMod.Value)
		{
			HideMyPinsPanel();
			if (_myPinsButton != null)
			{
				_myPinsButton.gameObject.SetActive(value: false);
			}
			DebugLogger.Verbose("ToggleMyPinsPanel ignored - mod disabled");
			return;
		}
		EnsureMyPinsPanel();
		if (_myPinsPanel == null)
		{
			DebugLogger.Error("ToggleMyPinsPanel: Panel is null after ensure");
			return;
		}
		bool flag = !_myPinsPanel.gameObject.activeSelf;
		if (!flag)
		{
			_myPinsPanel.ControlsPanel?.Hide();
		}
		_myPinsPanel.SetActive(flag);
		if (_modalOverlay != null)
		{
			_modalOverlay.SetActive(flag);
		}
		if (flag)
		{
			if (_modalOverlay != null)
			{
				_modalOverlay.transform.SetAsLastSibling();
			}
			_myPinsPanel.transform.SetAsLastSibling();
			if (_groupNameDialog != null)
			{
				_groupNameDialog.transform.SetAsLastSibling();
			}
			if (_myPinsPanel.PanelRect != null)
			{
				LayoutRebuilder.ForceRebuildLayoutImmediate(_myPinsPanel.PanelRect);
			}
			RefreshMyPinsList();
			DebugLogger.Log("My Pins panel opened (with overlay)");
		}
		else
		{
			if (_isSelectionMode)
			{
				ExitSelectionMode();
			}
			DebugLogger.Log("My Pins panel closed");
		}
	}

	private void HideMyPinsPanel()
	{
		if (_isSelectionMode)
		{
			ExitSelectionMode();
		}
		if (_modalOverlay != null)
		{
			_modalOverlay.SetActive(value: false);
		}
		if (_myPinsPanel != null)
		{
			if (_myPinsPanel.ControlsPanel != null && ControlsInfoPanel.IsOpen)
			{
				_myPinsPanel.ControlsPanel.Hide();
			}
			_myPinsPanel.SetActive(active: false);
		}
		if (_groupNameDialog != null)
		{
			_groupNameDialog.SetActive(active: false);
		}
		if (_confirmDialog != null)
		{
			_confirmDialog.SetActive(active: false);
		}
		_lastKnownPinCount = -1;
		_lastKnownGroupCount = -1;
		DebugLogger.Verbose("My Pins button+panel hidden (inventory closed)");
	}

	public void CloseMyPinsPanel()
	{
		HideMyPinsPanel();
	}

	public void RefreshMyPinsList()
	{
		if (_myPinsPanel == null || !_myPinsPanel.gameObject.activeSelf)
		{
			return;
		}
		RecipeManager recipeManager = PinModule.Instance?.RecipeMgr;
		if (recipeManager == null)
		{
			return;
		}
		_reusablePinLookup.Clear();
		foreach (PinnedRecipeData cachedPin in recipeManager.CachedPins)
		{
			if (cachedPin != null && !cachedPin.IsGroup && !string.IsNullOrEmpty(cachedPin.PinKey))
			{
				_reusablePinLookup[cachedPin.PinKey] = cachedPin;
			}
		}
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer != null)
		{
			RefreshInventoryCounts(localPlayer.GetInventory());
		}
		_lastKnownPinCount = recipeManager.PinnedRecipes.Count;
		_lastKnownGroupCount = recipeManager.PinGroups.Count;
		_lastKnownInvSignature = _invCountsSignature;
		_lastKnownContainerSignature = PinModule.Instance.ContainerMgr?.CacheSignature ?? 0;
		PinScanner containerMgr = PinModule.Instance.ContainerMgr;
		List<MyPinDisplayItem> list = new List<MyPinDisplayItem>();
		Dictionary<string, int> dictionary = new Dictionary<string, int>();
		foreach (PinGroupData value9 in recipeManager.PinGroups.Values)
		{
			foreach (string memberRecipeKey in value9.MemberRecipeKeys)
			{
				int value;
				int num = ((!value9.MemberCounts.TryGetValue(memberRecipeKey, out value)) ? 1 : value);
				if (dictionary.ContainsKey(memberRecipeKey))
				{
					dictionary[memberRecipeKey] += num;
				}
				else
				{
					dictionary[memberRecipeKey] = num;
				}
			}
		}
		Dictionary<string, MyPinDisplayItem> dictionary2 = new Dictionary<string, MyPinDisplayItem>();
		foreach (KeyValuePair<string, PinGroupData> pinGroup in recipeManager.PinGroups)
		{
			PinGroupData value2 = pinGroup.Value;
			dictionary2[pinGroup.Key] = new MyPinDisplayItem
			{
				Key = value2.GroupName,
				DisplayName = value2.GroupName,
				Icon = null,
				Count = value2.MemberRecipeKeys.Count,
				IsGroup = true,
				GroupData = value2
			};
		}
		foreach (string item2 in recipeManager.GetDisplayPinOrder())
		{
			if (item2.StartsWith("GROUP:"))
			{
				if (_isSelectionMode)
				{
					continue;
				}
				string text = item2.Substring(6);
				if (!dictionary2.TryGetValue(text, out var value3))
				{
					continue;
				}
				list.Add(value3);
				if (!_expandedGroups.Contains(text) || value3.GroupData == null)
				{
					continue;
				}
				foreach (string memberRecipeKey2 in value3.GroupData.MemberRecipeKeys)
				{
					int value4;
					int count = ((!value3.GroupData.MemberCounts.TryGetValue(memberRecipeKey2, out value4)) ? 1 : value4);
					string text2 = memberRecipeKey2;
					Sprite icon = null;
					PinnedRecipeData pinnedRecipeData = null;
					foreach (PinnedRecipeData memberPin in value3.GroupData.MemberPins)
					{
						if (memberPin != null && memberPin.PinKey == memberRecipeKey2)
						{
							pinnedRecipeData = memberPin;
							break;
						}
					}
					if (pinnedRecipeData != null)
					{
						if (string.IsNullOrEmpty(pinnedRecipeData.CachedHeader))
						{
							text2 = memberRecipeKey2;
						}
						else
						{
							text2 = pinnedRecipeData.CachedHeader;
							string text3 = count + "x ";
							if (text2.StartsWith(text3))
							{
								text2 = text2.Substring(text3.Length);
							}
							text2 += RecipeManager.BuildUpgradeRouteSuffix(memberRecipeKey2);
						}
						icon = pinnedRecipeData.Icon;
					}
					else
					{
						Recipe recipeByName = recipeManager.GetRecipeByName(memberRecipeKey2);
						if (recipeByName != null && recipeByName.m_item != null && recipeByName.m_item.m_itemData != null)
						{
							icon = recipeByName.m_item.m_itemData.GetIcon();
							string text4 = ((recipeByName.m_item.m_itemData.m_shared != null) ? recipeByName.m_item.m_itemData.m_shared.m_name : null);
							if (Localization.instance != null && !string.IsNullOrEmpty(text4))
							{
								text2 = Localization.instance.Localize(text4) + PinKey.BuildUpgradeLevelSuffix(memberRecipeKey2) + RecipeManager.BuildUpgradeRouteSuffix(memberRecipeKey2);
							}
							if (recipeByName.m_amount > 1)
							{
								text2 += $" (x{recipeByName.m_amount})";
							}
						}
						else
						{
							foreach (PinnedRecipeData cachedPin2 in recipeManager.CachedPins)
							{
								if (!cachedPin2.IsGroup && cachedPin2.RecipeRef != null && cachedPin2.RecipeRef.name == memberRecipeKey2)
								{
									text2 = cachedPin2.CachedHeader + RecipeManager.BuildUpgradeRouteSuffix(memberRecipeKey2);
									icon = cachedPin2.Icon;
									break;
								}
							}
						}
					}
					list.Add(new MyPinDisplayItem
					{
						Key = memberRecipeKey2,
						DisplayName = text2,
						Icon = icon,
						Count = count,
						IsGroup = false,
						IsSubItem = true,
						ParentGroupName = text,
						GroupData = null,
						Resources = GetStripResources(pinnedRecipeData),
						BadgePin = pinnedRecipeData
					});
					if (pinnedRecipeData != null)
					{
						RefreshResourceAmountStrings(pinnedRecipeData, containerMgr);
					}
					if (pinnedRecipeData != null && PinModule.ShowStationRequirement.Value && StationBadge.RefreshState(pinnedRecipeData))
					{
						pinnedRecipeData.IsDirty = true;
					}
				}
			}
			else
			{
				if (!recipeManager.PinnedRecipes.TryGetValue(item2, out var value5))
				{
					continue;
				}
				if (dictionary.TryGetValue(item2, out var value6))
				{
					value5 -= value6;
					if (value5 <= 0)
					{
						continue;
					}
				}
				string text5 = item2;
				Sprite icon2 = null;
				Recipe recipeByName2 = recipeManager.GetRecipeByName(item2);
				PinnedRecipeData value7;
				if (recipeByName2 != null && recipeByName2.m_item != null && recipeByName2.m_item.m_itemData != null)
				{
					icon2 = recipeByName2.m_item.m_itemData.GetIcon();
					string text6 = ((recipeByName2.m_item.m_itemData.m_shared != null) ? recipeByName2.m_item.m_itemData.m_shared.m_name : null);
					if (Localization.instance != null && !string.IsNullOrEmpty(text6))
					{
						text5 = Localization.instance.Localize(text6) + PinKey.BuildUpgradeLevelSuffix(item2) + RecipeManager.BuildUpgradeRouteSuffix(item2);
					}
					if (recipeByName2.m_amount > 1)
					{
						text5 += $" (x{recipeByName2.m_amount})";
					}
				}
				else if (_reusablePinLookup.TryGetValue(item2, out value7) && value7 != null)
				{
					text5 = value7.CachedHeader ?? item2;
					string text7 = value5 + "x ";
					if (text5.StartsWith(text7))
					{
						text5 = text5.Substring(text7.Length);
					}
					text5 += RecipeManager.BuildUpgradeRouteSuffix(item2);
					icon2 = value7.Icon;
				}
				if (!_reusablePinLookup.TryGetValue(item2, out var value8))
				{
					value8 = null;
				}
				if (value8 != null)
				{
					RefreshResourceAmountStrings(value8, containerMgr);
				}
				if (value8 != null && PinModule.ShowStationRequirement.Value && StationBadge.RefreshState(value8))
				{
					value8.IsDirty = true;
				}
				list.Add(new MyPinDisplayItem
				{
					Key = item2,
					DisplayName = text5,
					Icon = icon2,
					Count = value5,
					IsGroup = false,
					IsSubItem = false,
					ParentGroupName = null,
					GroupData = null,
					Resources = GetStripResources(value8),
					BadgePin = value8
				});
			}
		}
		while (_myPinsPanel.PinItems.Count < list.Count)
		{
			MyPinItemUI item = UIBuilder.CreateMyPinItem(_myPinsPanel.PinListRoot, _cachedFont);
			_myPinsPanel.PinItems.Add(item);
			DebugLogger.Log($"Created pool item #{_myPinsPanel.PinItems.Count} under {_myPinsPanel.PinListRoot.name}");
		}
		for (int i = 0; i < _myPinsPanel.PinItems.Count; i++)
		{
			MyPinItemUI myPinItemUI = _myPinsPanel.PinItems[i];
			if (i < list.Count)
			{
				MyPinDisplayItem myPinDisplayItem = list[i];
				if (!myPinItemUI.gameObject.activeSelf)
				{
					myPinItemUI.SetActive(active: true);
				}
				myPinItemUI.RecipeKey = myPinDisplayItem.Key;
				myPinItemUI.IsGroupItem = myPinDisplayItem.IsGroup;
				myPinItemUI.IsSubItem = myPinDisplayItem.IsSubItem;
				myPinItemUI.ParentGroupName = myPinDisplayItem.ParentGroupName;
				myPinItemUI.SetSubItemStyle(myPinDisplayItem.IsSubItem);
				bool flag = i + 1 < list.Count && list[i + 1].IsSubItem;
				bool flag2 = myPinDisplayItem.IsGroup && _expandedGroups.Contains(myPinDisplayItem.Key);
				myPinItemUI.SetGroupBorder(flag2 || myPinDisplayItem.IsSubItem, flag2, !flag);
				if (myPinItemUI.NameText != null)
				{
					myPinItemUI.NameText.text = myPinDisplayItem.DisplayName;
				}
				if (myPinItemUI.CountText != null)
				{
					if (myPinDisplayItem.IsGroup)
					{
						myPinItemUI.CountText.text = $"({myPinDisplayItem.Count})";
					}
					else
					{
						myPinItemUI.CountText.text = ((myPinDisplayItem.Count > 1) ? $"x{myPinDisplayItem.Count}" : "");
					}
				}
				if (myPinItemUI.IconRoot != null)
				{
					for (int num2 = myPinItemUI.IconRoot.childCount - 1; num2 >= 0; num2--)
					{
						GameObject gameObject = myPinItemUI.IconRoot.GetChild(num2).gameObject;
						if (!(gameObject.name == "Icon"))
						{
							UnityEngine.Object.Destroy(gameObject);
						}
					}
					LayoutElement component = myPinItemUI.IconRoot.GetComponent<LayoutElement>();
					if (component != null)
					{
						component.minWidth = 30f;
						component.preferredWidth = 30f;
						component.minHeight = 30f;
						component.preferredHeight = 30f;
					}
				}
				if (myPinDisplayItem.IsGroup && myPinDisplayItem.GroupData != null)
				{
					if (myPinItemUI.Icon != null)
					{
						myPinItemUI.Icon.gameObject.SetActive(value: false);
					}
					UIBuilder.CreateGroupIconWidget(myPinItemUI.IconRoot, _cachedFont, 30).countText.text = myPinDisplayItem.GroupData.MemberRecipeKeys.Count.ToString();
				}
				else if (myPinItemUI.Icon != null)
				{
					myPinItemUI.Icon.gameObject.SetActive(myPinDisplayItem.Icon != null);
					myPinItemUI.Icon.sprite = myPinDisplayItem.Icon;
				}
				int num3 = ((myPinDisplayItem.Resources != null) ? myPinDisplayItem.Resources.Count : 0);
				if (myPinItemUI.MaterialsRoot != null)
				{
					for (int j = myPinItemUI.MaterialCells.Count; j < num3; j++)
					{
						myPinItemUI.MaterialCells.Add(UIBuilder.CreateMyPinMaterialCell(myPinItemUI.MaterialsRoot, _cachedFont));
					}
					for (int k = 0; k < myPinItemUI.MaterialCells.Count; k++)
					{
						MyPinMaterialUI myPinMaterialUI = myPinItemUI.MaterialCells[k];
						if (myPinMaterialUI == null)
						{
							continue;
						}
						if (k < num3)
						{
							PinnedResData pinnedResData = myPinDisplayItem.Resources[k];
							if (!myPinMaterialUI.gameObject.activeSelf)
							{
								myPinMaterialUI.gameObject.SetActive(value: true);
							}
							if (myPinMaterialUI.Icon != null)
							{
								myPinMaterialUI.Icon.sprite = pinnedResData.Icon;
							}
							if (myPinMaterialUI.AmountText != null)
							{
								myPinMaterialUI.AmountText.text = pinnedResData.CachedAmountString ?? "";
							}
						}
						else if (myPinMaterialUI.gameObject.activeSelf)
						{
							myPinMaterialUI.gameObject.SetActive(value: false);
						}
					}
				}
				if (myPinItemUI.Badge != null)
				{
					int fontSize = ((myPinItemUI.NameText != null) ? myPinItemUI.NameText.fontSize : 15);
					myPinItemUI.Badge.Apply(myPinDisplayItem.BadgePin, fontSize);
				}
				int lineCount = PlaceMaterialCells(myPinItemUI, num3);
				myPinItemUI.SetMaterialsVisible(num3 > 0, lineCount);
				string capturedKey = myPinDisplayItem.Key;
				string capturedName = myPinDisplayItem.DisplayName;
				bool capturedIsGroup = myPinDisplayItem.IsGroup;
				bool isSubItem = myPinDisplayItem.IsSubItem;
				string capturedParent = myPinDisplayItem.ParentGroupName;
				int count2 = myPinDisplayItem.Count;
				if (myPinItemUI.ExpandButton != null)
				{
					myPinItemUI.ExpandButton.gameObject.SetActive(capturedIsGroup);
					if (capturedIsGroup)
					{
						bool flag3 = _expandedGroups.Contains(capturedKey);
						if (myPinItemUI.ExpandButtonText != null)
						{
							myPinItemUI.ExpandButtonText.text = (flag3 ? "▼" : "►");
						}
						myPinItemUI.ExpandButton.onClick.RemoveAllListeners();
						myPinItemUI.ExpandButton.onClick.AddListener(delegate
						{
							OnExpandToggle(capturedKey);
						});
						myPinItemUI.ExpandButton.onClick.AddListener(UIBuilder.PlayButtonSFX);
					}
				}
				if (myPinItemUI.DisbandButton != null)
				{
					myPinItemUI.DisbandButton.gameObject.SetActive(capturedIsGroup);
					if (capturedIsGroup)
					{
						myPinItemUI.DisbandButton.onClick.RemoveAllListeners();
						myPinItemUI.DisbandButton.onClick.AddListener(delegate
						{
							OnDisbandGroup(capturedKey, capturedName);
						});
						myPinItemUI.DisbandButton.onClick.AddListener(UIBuilder.PlayButtonSFX);
					}
				}
				if (myPinItemUI.DeleteButton != null)
				{
					myPinItemUI.DeleteButton.onClick.RemoveAllListeners();
					if (isSubItem)
					{
						myPinItemUI.DeleteButton.onClick.AddListener(delegate
						{
							OnSubItemDelete(capturedParent, capturedKey, capturedName);
						});
						myPinItemUI.DeleteButton.gameObject.SetActive(value: true);
					}
					else
					{
						myPinItemUI.DeleteButton.onClick.AddListener(delegate
						{
							OnPinDelete(capturedKey, capturedName, capturedIsGroup);
						});
						myPinItemUI.DeleteButton.gameObject.SetActive(value: true);
					}
					myPinItemUI.DeleteButton.onClick.AddListener(UIBuilder.PlayButtonSFX);
				}
				if (myPinItemUI.PlusButton != null)
				{
					myPinItemUI.PlusButton.onClick.RemoveAllListeners();
					if (!capturedIsGroup)
					{
						if (isSubItem)
						{
							myPinItemUI.PlusButton.onClick.AddListener(delegate
							{
								OnSubItemCountChange(capturedParent, capturedKey, 1);
							});
						}
						else
						{
							myPinItemUI.PlusButton.onClick.AddListener(delegate
							{
								OnPinCountChange(capturedKey, 1);
							});
						}
					}
					myPinItemUI.PlusButton.onClick.AddListener(UIBuilder.PlayButtonSFX);
					myPinItemUI.PlusButton.gameObject.SetActive(!capturedIsGroup);
				}
				if (myPinItemUI.MinusButton != null)
				{
					myPinItemUI.MinusButton.onClick.RemoveAllListeners();
					bool flag4 = !capturedIsGroup && count2 > 1;
					if (flag4)
					{
						if (isSubItem)
						{
							myPinItemUI.MinusButton.onClick.AddListener(delegate
							{
								OnSubItemCountChange(capturedParent, capturedKey, -1);
							});
						}
						else
						{
							myPinItemUI.MinusButton.onClick.AddListener(delegate
							{
								OnPinCountChange(capturedKey, -1);
							});
						}
					}
					myPinItemUI.MinusButton.onClick.AddListener(UIBuilder.PlayButtonSFX);
					myPinItemUI.MinusButton.gameObject.SetActive(flag4);
				}
				myPinItemUI.SetSelectionMode(_isSelectionMode);
			}
			else if (myPinItemUI.gameObject.activeSelf)
			{
				myPinItemUI.SetActive(active: false);
				if (myPinItemUI.NameText != null)
				{
					myPinItemUI.NameText.text = "";
				}
				if (myPinItemUI.CountText != null)
				{
					myPinItemUI.CountText.text = "";
				}
				if (myPinItemUI.Icon != null)
				{
					myPinItemUI.Icon.sprite = null;
				}
				myPinItemUI.RecipeKey = null;
			}
		}
		if (_myPinsPanel.EmptyText != null)
		{
			_myPinsPanel.EmptyText.gameObject.SetActive(list.Count == 0);
		}
		int num4 = 0;
		foreach (MyPinDisplayItem item3 in list)
		{
			if (!item3.IsGroup && !item3.IsSubItem)
			{
				num4++;
			}
		}
		Canvas.ForceUpdateCanvases();
		_myPinsPanel.RefreshLayout();
		DebugLogger.Verbose($"My Pins list refreshed: {list.Count} items ({num4} individual)");
	}

	private int PlaceMaterialCells(MyPinItemUI slot, int matCount)
	{
		if (slot.MaterialsRoot == null)
		{
			return 1;
		}
		int num = 1;
		int[] array = null;
		RectTransform rectTransform = _myPinsPanel.PinListRoot as RectTransform;
		HorizontalLayoutGroup component = slot.MaterialsRoot.GetComponent<HorizontalLayoutGroup>();
		StationBadgeUI badge = slot.Badge;
		if (slot.MaterialsLine2 != null && rectTransform != null && component != null && matCount > 0)
		{
			float num2 = rectTransform.rect.width;
			RectTransform rectTransform2 = ((rectTransform.parent != null) ? (rectTransform.parent.parent as RectTransform) : null);
			ScrollbarViewportFitter scrollbarViewportFitter = ((rectTransform2 != null) ? rectTransform2.GetComponent<ScrollbarViewportFitter>() : null);
			if (scrollbarViewportFitter != null)
			{
				num2 = rectTransform2.rect.width - scrollbarViewportFitter.ScrollbarWidth;
			}
			float num3 = num2 - (float)component.padding.horizontal;
			if (slot.RowLayout != null)
			{
				num3 -= (float)slot.RowLayout.padding.horizontal;
			}
			float num4 = num3;
			if (badge != null && badge.gameObject.activeSelf)
			{
				float num5 = ((badge.LevelText != null && badge.LevelText.gameObject.activeSelf) ? badge.LevelText.preferredWidth : 0f);
				num4 -= component.spacing + badge.IconSize + 2f + num5;
			}
			if (num4 > 0f)
			{
				float num6 = ((PinModule.MaterialIconSize == null) ? 18f : PinModule.MaterialIconSize.Value);
				float num7 = 0f;
				float num8 = num4;
				array = new int[matCount];
				for (int i = 0; i < matCount; i++)
				{
					MyPinMaterialUI myPinMaterialUI = slot.MaterialCells[i];
					float num9 = ((myPinMaterialUI != null && myPinMaterialUI.AmountText != null) ? myPinMaterialUI.AmountText.preferredWidth : 0f);
					float num10 = num6 + 2f + num9;
					if (num7 > 0f && num7 + component.spacing + num10 > num8)
					{
						num++;
						num7 = 0f;
						num8 = num3;
					}
					num7 += ((num7 > 0f) ? component.spacing : 0f) + num10;
					array[i] = num - 1;
				}
			}
		}
		while (slot.ExtraLines.Count < num - 2)
		{
			LayoutElement layout;
			Transform item = UIBuilder.CreateMyPinMaterialLine(slot.transform, component.spacing, out layout);
			slot.ExtraLines.Add(item);
			slot.ExtraLineLayouts.Add(layout);
		}
		for (int j = 0; j < slot.MaterialCells.Count; j++)
		{
			MyPinMaterialUI myPinMaterialUI2 = slot.MaterialCells[j];
			if (!(myPinMaterialUI2 == null))
			{
				int num11 = ((array != null && j < matCount) ? array[j] : 0);
				Transform transform = slot.MaterialsRoot;
				if (num11 == 1)
				{
					transform = slot.MaterialsLine2;
				}
				else if (num11 >= 2)
				{
					transform = slot.ExtraLines[num11 - 2];
				}
				if (myPinMaterialUI2.transform.parent != transform)
				{
					myPinMaterialUI2.transform.SetParent(transform, worldPositionStays: false);
				}
				myPinMaterialUI2.transform.SetAsLastSibling();
			}
		}
		if (badge != null)
		{
			if (badge.transform.parent != slot.MaterialsRoot)
			{
				badge.transform.SetParent(slot.MaterialsRoot, worldPositionStays: false);
			}
			badge.transform.SetAsLastSibling();
		}
		return num;
	}

	private static List<PinnedResData> GetStripResources(PinnedRecipeData pin)
	{
		if (pin == null)
		{
			return null;
		}
		if (pin.AnyOneRow != null)
		{
			return new List<PinnedResData> { pin.AnyOneRow };
		}
		return pin.Resources;
	}

	private void OnClearButtonClicked()
	{
		DebugLogger.Log("Clear button clicked");
		RecipeManager recipeMgr = PinModule.Instance?.RecipeMgr;
		if (recipeMgr == null || (recipeMgr.PinnedRecipes.Count == 0 && recipeMgr.PinGroups.Count == 0))
		{
			if (Player.m_localPlayer != null)
			{
				string msg = (PinModule.Instance?.LocalizationMgr).GetText("mypins_empty");
				Player.m_localPlayer.Message(MessageHud.MessageType.Center, msg);
			}
			return;
		}
		if (_confirmDialog == null)
		{
			DebugLogger.Error("Clear: ConfirmDialog is null");
			return;
		}
		string message = (PinModule.Instance?.LocalizationMgr).GetText("clear_confirm_msg");
		_confirmDialog.Show(message, delegate
		{
			DebugLogger.Log("Clear confirmed - removing all pins");
			if (recipeMgr != null)
			{
				recipeMgr.PinnedRecipes.Clear();
				recipeMgr.PinnedRecipeOrder.Clear();
				recipeMgr.PinGroups.Clear();
				recipeMgr.RefreshRecipeCache();
				CloseGatheringList();
				PinModule.Instance?.DataMgr.SavePins();
			}
			RefreshMyPinsList();
		});
	}

	private void OnGroupButtonClicked()
	{
		if (_isSelectionMode)
		{
			ConfirmGroupSelection();
			return;
		}
		RecipeManager recipeManager = PinModule.Instance?.RecipeMgr;
		if (recipeManager != null)
		{
			int num = 0;
			foreach (KeyValuePair<string, int> pinnedRecipe in recipeManager.PinnedRecipes)
			{
				int groupClaimCount = recipeManager.GetGroupClaimCount(pinnedRecipe.Key);
				if (pinnedRecipe.Value > groupClaimCount)
				{
					num++;
				}
			}
			if (num < 2)
			{
				if (Player.m_localPlayer != null)
				{
					string msg = (PinModule.Instance?.LocalizationMgr).GetText("group_need_more");
					Player.m_localPlayer.Message(MessageHud.MessageType.Center, msg);
				}
				return;
			}
		}
		EnterSelectionMode();
	}

	public void EnterSelectionMode()
	{
		_isSelectionMode = true;
		_selectedForGroup.Clear();
		if (_myPinsPanel?.GroupButton != null)
		{
			_myPinsPanel.GroupButton.transform.parent.gameObject.SetActive(value: false);
		}
		if (_myPinsPanel?.ConfirmButton != null)
		{
			_myPinsPanel.ConfirmButton.transform.parent.gameObject.SetActive(value: true);
		}
		if (_myPinsPanel?.CloseButton != null)
		{
			_myPinsPanel.CloseButton.transform.parent.gameObject.SetActive(value: false);
		}
		RefreshMyPinsList();
		if (Player.m_localPlayer != null)
		{
			string msg = PinModule.Instance?.LocalizationMgr.GetText("group_select_hint");
			Player.m_localPlayer.Message(MessageHud.MessageType.Center, msg);
		}
		DebugLogger.Log("Entered selection mode");
	}

	public void ExitSelectionMode()
	{
		_isSelectionMode = false;
		_selectedForGroup.Clear();
		if (_myPinsPanel?.GroupButton != null)
		{
			_myPinsPanel.GroupButton.transform.parent.gameObject.SetActive(value: true);
		}
		if (_myPinsPanel?.ConfirmButton != null)
		{
			_myPinsPanel.ConfirmButton.transform.parent.gameObject.SetActive(value: false);
		}
		if (_myPinsPanel?.CloseButton != null)
		{
			_myPinsPanel.CloseButton.transform.parent.gameObject.SetActive(value: true);
		}
		if (_myPinsPanel?.ClearButton != null)
		{
			_myPinsPanel.ClearButton.gameObject.SetActive(value: true);
		}
		if (_myPinsPanel != null)
		{
			foreach (MyPinItemUI pinItem in _myPinsPanel.PinItems)
			{
				if (pinItem.gameObject.activeSelf)
				{
					pinItem.SetSelectionMode(selectionMode: false);
				}
			}
		}
		DebugLogger.Log("Exited selection mode");
	}

	private void ConfirmGroupSelection()
	{
		_selectedForGroup.Clear();
		foreach (MyPinItemUI pinItem in _myPinsPanel.PinItems)
		{
			if (pinItem.gameObject.activeSelf && !pinItem.IsGroupItem && pinItem.SelectToggle != null && pinItem.SelectToggle.isOn)
			{
				_selectedForGroup.Add(pinItem.RecipeKey);
			}
		}
		if (_selectedForGroup.Count < 2)
		{
			if (Player.m_localPlayer != null)
			{
				string msg = PinModule.Instance?.LocalizationMgr.GetText("group_min_select");
				Player.m_localPlayer.Message(MessageHud.MessageType.Center, msg);
			}
			DebugLogger.Log($"Group selection rejected: only {_selectedForGroup.Count} selected");
		}
		else
		{
			DebugLogger.Log($"Group selection confirmed: {_selectedForGroup.Count} pins selected");
			ShowGroupNameDialog();
		}
	}

	private void ShowGroupNameDialog()
	{
		if (_groupNameDialog == null)
		{
			DebugLogger.Error("ShowGroupNameDialog: Dialog is null");
			return;
		}
		_groupNameDialog.SetActive(active: true);
		DebugLogger.Log("Group name dialog shown");
	}

	private bool OnGroupNameConfirmed(string groupName)
	{
		DebugLogger.Log("Group name confirmed: '" + groupName + "'");
		RecipeManager recipeManager = PinModule.Instance?.RecipeMgr;
		if (recipeManager == null)
		{
			return false;
		}
		bool num = recipeManager.CreateGroup(groupName, _selectedForGroup);
		if (num && Player.m_localPlayer != null)
		{
			string format = PinModule.Instance?.LocalizationMgr.GetText("group_created");
			Player.m_localPlayer.Message(MessageHud.MessageType.Center, string.Format(format, groupName));
		}
		if (!num)
		{
			if (Player.m_localPlayer != null)
			{
				string msg = ((!recipeManager.PinGroups.ContainsKey(groupName)) ? (PinModule.Instance?.LocalizationMgr.GetText("group_create_failed")) : string.Format(PinModule.Instance?.LocalizationMgr.GetText("group_name_exists"), groupName));
				Player.m_localPlayer.Message(MessageHud.MessageType.Center, msg);
			}
			return false;
		}
		ExitSelectionMode();
		RefreshMyPinsList();
		return true;
	}

	private void OnGroupNameCancelled()
	{
		DebugLogger.Log("Group name cancelled");
		_groupNameDialog?.SetActive(active: false);
	}

	private void OnPinDelete(string key, string displayName, bool isGroup)
	{
		DebugLogger.Log("OnPinDelete requested: " + key);
		RecipeManager recipeMgr = PinModule.Instance?.RecipeMgr;
		if (recipeMgr == null)
		{
			return;
		}
		LocalizationManager localizationManager = PinModule.Instance?.LocalizationMgr;
		string message = (isGroup ? string.Format(localizationManager.GetText("confirm_delete_group"), displayName) : string.Format(localizationManager.GetText("confirm_delete_pin"), displayName));
		if (_confirmDialog != null)
		{
			_confirmDialog.Show(message, delegate
			{
				DebugLogger.Log("OnPinDelete confirmed: " + key);
				recipeMgr.RemovePinFromMyPinsPanel(key, isGroup);
				if (isGroup)
				{
					_expandedGroups.Remove(key);
				}
				RefreshMyPinsList();
			});
		}
		else
		{
			recipeMgr.RemovePinFromMyPinsPanel(key, isGroup);
			if (isGroup)
			{
				_expandedGroups.Remove(key);
			}
			RefreshMyPinsList();
		}
	}

	private void OnPinCountChange(string key, int delta)
	{
		DebugLogger.Log($"OnPinCountChange: {key} delta={delta}");
		RecipeManager recipeManager = PinModule.Instance?.RecipeMgr;
		if (recipeManager != null)
		{
			recipeManager.AdjustPinCount(key, delta, showMessage: false);
			RefreshMyPinsList();
		}
	}

	private void OnSubItemCountChange(string groupName, string key, int delta)
	{
		DebugLogger.Log($"OnSubItemCountChange: group={groupName} key={key} delta={delta}");
		RecipeManager recipeManager = PinModule.Instance?.RecipeMgr;
		if (recipeManager == null)
		{
			return;
		}
		if (string.IsNullOrEmpty(groupName) || !recipeManager.PinGroups.TryGetValue(groupName, out var value))
		{
			DebugLogger.Warning("OnSubItemCountChange: group '" + groupName + "' not found for key '" + key + "'");
			return;
		}
		if (!value.MemberRecipeKeys.Contains(key))
		{
			DebugLogger.Warning("OnSubItemCountChange: key '" + key + "' not found in group '" + groupName + "'");
			return;
		}
		int value2;
		int num = ((!value.MemberCounts.TryGetValue(key, out value2)) ? 1 : value2);
		if (!recipeManager.PinnedRecipes.TryGetValue(key, out var value3))
		{
			DebugLogger.Warning("SubItem: " + key + " missing from PinnedRecipes while adjusting group claim; ignoring change");
			return;
		}
		int num2 = num + delta;
		if (num2 < 1)
		{
			num2 = 1;
		}
		int num3 = num2 - num;
		value.MemberCounts[key] = num2;
		int num4 = Math.Max(1, value3 + num3);
		recipeManager.PinnedRecipes[key] = num4;
		DebugLogger.Log(string.Format("SubItem: {0}/{1} claim {2}->{3}, total={4}", new object[5] { groupName, key, num, num2, num4 }));
		recipeManager.RefreshRecipeCache();
		PinModule.Instance?.DataMgr.SavePins();
		RefreshMyPinsList();
	}

	private void OnExpandToggle(string groupName)
	{
		if (_expandedGroups.Contains(groupName))
		{
			_expandedGroups.Remove(groupName);
			DebugLogger.Log("Group collapsed: " + groupName);
		}
		else
		{
			_expandedGroups.Add(groupName);
			DebugLogger.Log("Group expanded: " + groupName);
		}
		RefreshMyPinsList();
	}

	private void OnDisbandGroup(string groupName, string displayName)
	{
		DebugLogger.Log("OnDisbandGroup requested: " + groupName);
		RecipeManager recipeMgr = PinModule.Instance?.RecipeMgr;
		if (recipeMgr == null)
		{
			return;
		}
		LocalizationManager locMgr = PinModule.Instance?.LocalizationMgr;
		if (recipeMgr.GetEffectivePinCountAfterDisband(groupName) > PinModule.MaximumPins.Value)
		{
			DebugLogger.Log("OnDisbandGroup refused: " + groupName + " would exceed MaximumPins");
			if (Player.m_localPlayer != null)
			{
				Player.m_localPlayer.Message(MessageHud.MessageType.Center, locMgr.GetText("list_full"));
			}
			return;
		}
		string message = string.Format(locMgr.GetText("confirm_disband_group"), displayName);
		if (_confirmDialog != null)
		{
			_confirmDialog.Show(message, delegate
			{
				DebugLogger.Log("OnDisbandGroup confirmed: " + groupName);
				if (!recipeMgr.DisbandGroup(groupName))
				{
					RefreshMyPinsList();
				}
				else
				{
					_expandedGroups.Remove(groupName);
					RefreshMyPinsList();
					if (Player.m_localPlayer != null)
					{
						string format = locMgr.GetText("group_disbanded");
						Player.m_localPlayer.Message(MessageHud.MessageType.Center, string.Format(format, displayName));
					}
				}
			});
		}
		else
		{
			recipeMgr.DisbandGroup(groupName);
			_expandedGroups.Remove(groupName);
			RefreshMyPinsList();
		}
	}

	private void OnSubItemDelete(string groupName, string recipeKey, string displayName)
	{
		DebugLogger.Log("OnSubItemDelete requested: " + recipeKey + " from group " + groupName);
		RecipeManager recipeMgr = PinModule.Instance?.RecipeMgr;
		if (recipeMgr == null)
		{
			return;
		}
		string message = string.Format((PinModule.Instance?.LocalizationMgr).GetText("confirm_remove_member"), displayName, groupName);
		if (_confirmDialog != null)
		{
			_confirmDialog.Show(message, delegate
			{
				DebugLogger.Log("OnSubItemDelete confirmed: " + recipeKey + " from group " + groupName);
				recipeMgr.RemoveMemberFromGroup(groupName, recipeKey);
				if (!recipeMgr.PinGroups.ContainsKey(groupName))
				{
					_expandedGroups.Remove(groupName);
				}
				RefreshMyPinsList();
			});
		}
		else
		{
			recipeMgr.RemoveMemberFromGroup(groupName, recipeKey);
			if (!recipeMgr.PinGroups.ContainsKey(groupName))
			{
				_expandedGroups.Remove(groupName);
			}
			RefreshMyPinsList();
		}
	}

	public void DestroyMyPinsUI()
	{
		DebugLogger.Verbose("DestroyMyPinsUI");
		if (_myPinsButton != null)
		{
			UnityEngine.Object.Destroy(_myPinsButton.gameObject);
			_myPinsButton = null;
		}
		if (_modalOverlay != null)
		{
			UnityEngine.Object.Destroy(_modalOverlay);
			_modalOverlay = null;
		}
		if (_myPinsPanel != null)
		{
			UnityEngine.Object.Destroy(_myPinsPanel.gameObject);
			_myPinsPanel = null;
		}
		if (_groupNameDialog != null)
		{
			UnityEngine.Object.Destroy(_groupNameDialog.gameObject);
			_groupNameDialog = null;
		}
		if (_confirmDialog != null)
		{
			UnityEngine.Object.Destroy(_confirmDialog.gameObject);
			_confirmDialog = null;
		}
		_isSelectionMode = false;
		_selectedForGroup.Clear();
		_inventoryWasOpen = false;
		_expandedGroups.Clear();
		_lastKnownPinCount = -1;
		_lastKnownGroupCount = -1;
		DebugLogger.Log("My Pins UI destroyed");
	}
}
