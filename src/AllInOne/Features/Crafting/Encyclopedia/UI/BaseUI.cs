using System;
using System.Collections.Generic;
using Jotunn.GUI;
using Jotunn.Managers;
using UnityEngine;
using UnityEngine.UI;
using VNEI.Logic;

namespace VNEI.UI;

[DefaultExecutionOrder(5)]
public class BaseUI : MonoBehaviour
{
	[Header("Local References")]
	public RectTransform root;

	public RectTransform dragHandler;

	public RectTransform lastViewItemsParent;

	public SearchUI searchUi;

	public RecipeUI recipeUi;

	[Header("Prefabs")]
	public GameObject itemPrefab;

	public GameObject rowPrefab;

	public GameObject recipeDroppedTextPrefab;

	public GameObject arrowPrefab;

	private List<DisplayItem> lastViewedDisplayItems = new List<DisplayItem>();

	private List<Item> lastViewedItems = new List<Item>();

	public const string HistoryQueueKey = "VNEI_History";

	private bool sizeDirty;

	[HideInInspector]
	public List<ItemTypeToggle> typeToggles = new List<ItemTypeToggle>();

	[HideInInspector]
	public FavoriteTypeToggle favoriteToggle;

	public Action typeToggleChange;

	private bool canBeHidden;

	private bool usePluginSize = true;
	private RectTransform panel;
	private Vector2 panelSize;
	private int panelHeader;

	public bool BlockInput { get; private set; }

	public int ItemSizeX { get; private set; }

	public int ItemSizeY { get; private set; }

	public event Action RebuildedSize;

	public static BaseUI CreateBaseUI(bool canBeHidden = false, bool scaleWithPluginSetting = false, bool draggable = true)
	{
		GameObject gameObject = UnityEngine.Object.Instantiate(Plugin.Instance.vneiUI, GUIManager.CustomGUIFront ? GUIManager.CustomGUIFront.transform : null);
		BaseUI component = gameObject.GetComponent<BaseUI>();
		component.canBeHidden = canBeHidden;
		component.usePluginSize = scaleWithPluginSetting;
		component.UpdateVisibility();
		if (component.usePluginSize)
		{
			Plugin.columnCount.SettingChanged += component.RebuildSizeEvent;
			Plugin.rowCount.SettingChanged += component.RebuildSizeEvent;
		}
		if (draggable)
		{
			component.dragHandler.gameObject.AddComponent<DragWindowCntrl>();
		}
		return component;
	}

	private void Awake()
	{
		BlockInput = false;
		ShowSearch(trackHistory: false);
		ShowSearch(trackHistory: true);
		Styling.ApplyAllComponents(root);
		Styling.ApplyAllComponents(Plugin.Instance.craftingStationTemplate.transform);
		GUIManager.Instance.ApplyWoodpanelStyle(dragHandler);
		recipeUi.OnSetItem += AddItemToLastViewedQueue;
		Plugin.OnOpenHotkey += UpdateVisibility;
		Plugin.transparency.SettingChanged += UpdateTransparency;
		Plugin.showRecentItems.SettingChanged += UpdateLastViewItemsParent;
		if ((bool)InventoryGui.instance)
		{
			base.transform.SetParent(InventoryGui.instance.m_player, false);
			((RectTransform)base.transform).anchoredPosition = new Vector2(665f, -45f);
			UpdateVisibility();
		}
		else
		{
			SetVisibility(visible: false);
		}
		UpdateTransparency(null, EventArgs.Empty);
		UpdateLastViewItemsParent(null, EventArgs.Empty);
		RebuildSize();
		RebuildDisplayItemRows();
	}

	private void RebuildSizeEvent(object sender, EventArgs e)
	{
		sizeDirty = true;
	}

	private void RebuildSize()
	{
		if (usePluginSize)
		{
			ItemSizeX = Plugin.columnCount.Value;
			ItemSizeY = Plugin.rowCount.Value;
		}
		root.sizeDelta = new Vector2(ItemSizeX * PanelLayout.Cell + PanelLayout.Frame, ItemSizeY * PanelLayout.Cell + PanelLayout.Toolbars);
		dragHandler.sizeDelta = root.sizeDelta + Vector2.one * PanelLayout.Frame;
		this.RebuildedSize?.Invoke();
	}

	private void Update()
	{
		bool isFocused = searchUi.searchField.isFocused;
		bool activeInHierarchy = searchUi.searchField.gameObject.activeInHierarchy;
		bool flag = (bool)Hud.instance && Hud.instance.IsVisible();
		if (!BlockInput && isFocused && activeInHierarchy && flag)
		{
			GUIManager.BlockInput(state: true);
			BlockInput = true;
		}
		if (BlockInput && (!isFocused || !activeInHierarchy || !flag))
		{
			GUIManager.BlockInput(state: false);
			BlockInput = false;
		}
		if (sizeDirty)
		{
			sizeDirty = false;
			RebuildSize();
			RebuildDisplayItemRows();
		}
		if (!Plugin.Active || !root.gameObject.activeInHierarchy) return;
		if (Plugin.goForwardHotkey.Value.IsKeyDown())
		{
			NextView();
		}
		else if (Plugin.goBackHotkey.Value.IsKeyDown())
		{
			PreviousView();
		}
	}

	public void PreviousView()
	{
		UndoManager.Instance.Undo("VNEI_History");
	}

	public void NextView()
	{
		if (UndoManager.Instance.GetQueue("VNEI_History").GetIndex() == -1)
		{
			UndoManager.Instance.Redo("VNEI_History");
		}
		UndoManager.Instance.Redo("VNEI_History");
	}

	private void RebuildDisplayItemRows()
	{
		RebuildDisplayItemRow(lastViewedDisplayItems, lastViewItemsParent);
		UpdateDisplayItemRow(lastViewedDisplayItems, lastViewedItems);
	}

	private void RebuildDisplayItemRow(List<DisplayItem> displayItems, RectTransform parent)
	{
		foreach (DisplayItem displayItem in displayItems)
		{
			UnityEngine.Object.Destroy(displayItem.gameObject);
		}
		displayItems.Clear();
		if (!GetComponent<SelectUI>())
		{
			int num = Mathf.Max(ItemSizeX - 5, 0);
			parent.anchoredPosition = new Vector2((float)num * 50f / 2f + 5f, parent.anchoredPosition.y);
			parent.sizeDelta = new Vector2((float)num * 50f, 50f);
			for (int i = 0; i < num; i++)
			{
				DisplayItem item = SpawnDisplayItem(new Vector2(25f + (float)(i * 50), -25f), parent);
				displayItems.Add(item);
			}
		}
	}

	private DisplayItem SpawnDisplayItem(Vector2 anchoredPosition, Transform parent)
	{
		GameObject gameObject = UnityEngine.Object.Instantiate(itemPrefab, parent);
		((RectTransform)gameObject.transform).anchoredPosition = anchoredPosition;
		DisplayItem component = gameObject.GetComponent<DisplayItem>();
		component.Init(this);
		return component;
	}

	internal void AttachToPanel(RectTransform parent, int header)
	{
		panel = parent;
		panelHeader = header;
		var view = (RectTransform)transform;
		// Jotunn's canvas and InventoryGui can have different scale factors.
		view.SetParent(parent, false);
		view.anchorMin = view.anchorMax = view.pivot = Vector2.one * .5f;
		view.localScale = Vector3.one;
		dragHandler.anchoredPosition = root.anchoredPosition = Vector2.zero;
		view.anchoredPosition3D = new Vector3(0f, -header * 0.5f, 0f);
		dragHandler.GetComponent<Image>().enabled = false;
		FitPanel();
	}

	private void FitPanel()
	{
		var size = panel.rect.size;
		if (size == panelSize) return;
		panelSize = size;
		var (columns, rows, scale) = PanelLayout.Fit(size.x, size.y, panelHeader);
		if (scale <= 0f) return; // Layout may not be ready until the inventory opens.
		transform.localScale = new Vector3(scale, scale, 1f);
		if (columns != ItemSizeX || rows != ItemSizeY) SetSize(false, columns, rows);
	}

	private void LateUpdate()
	{
		if (panel && root.gameObject.activeSelf) FitPanel();
		root.anchoredPosition = dragHandler.anchoredPosition;
	}

	public void ShowSearch(bool trackHistory)
	{
		SwitchView(delegate
		{
			recipeUi.gameObject.SetActive(value: false);
			searchUi.gameObject.SetActive(value: true);
		}, trackHistory);
	}

	public void ShowRecipe(Item item, bool trackHistory)
	{
		if (item == null || !item.IsKnown || (Plugin.useBlacklist.Value && item.isOnBlacklist)) return;
		SwitchView(delegate
		{
			recipeUi.SetItem(item);
			recipeUi.gameObject.SetActive(value: true);
			searchUi.gameObject.SetActive(value: false);
		}, trackHistory && item != recipeUi.GetItem());
	}

	private void SwitchView(Action changeView, bool trackHistory)
	{
		if (trackHistory)
		{
			HistorySnapshot currentView = GetCurrentView();
			changeView?.Invoke();
			HistorySnapshot currentView2 = GetCurrentView();
			UndoManager.Instance.Add("VNEI_History", new HistoryElement(currentView, currentView2));
		}
		else
		{
			changeView?.Invoke();
		}
	}

	private HistorySnapshot GetCurrentView()
	{
		if (recipeUi.gameObject.activeSelf)
		{
			return new HistorySnapshotRecipe(this, recipeUi.GetItem());
		}
		return new HistorySnapshotSearch(this);
	}

	private void AddItemToLastViewedQueue(Item item)
	{
		lastViewedItems.Insert(0, item);
		for (int i = 1; i < lastViewedItems.Count; i++)
		{
			if (lastViewedItems[i] == item)
			{
				lastViewedItems.RemoveAt(i);
			}
		}
		if (lastViewedItems.Count > 50)
		{
			lastViewedItems.RemoveAt(lastViewedItems.Count - 1);
		}
		UpdateDisplayItemRow(lastViewedDisplayItems, lastViewedItems);
	}

	public void RemoveItemFromLastViewedQueue(Item item)
	{
		lastViewedItems.Remove(item);
		UpdateDisplayItemRow(lastViewedDisplayItems, lastViewedItems);
	}

	private static void UpdateDisplayItemRow(List<DisplayItem> displayItems, List<Item> items)
	{
		for (int i = 0; i < displayItems.Count; i++)
		{
			if (i >= items.Count)
			{
				displayItems[i].SetItem(null, 1);
			}
			else
			{
				displayItems[i].SetItem(items[i], 1);
			}
		}
	}

	private void OnDisable()
	{
		if (!BlockInput) return;
		GUIManager.BlockInput(state: false);
		BlockInput = false;
	}

	private void OnDestroy()
	{
		Plugin.columnCount.SettingChanged -= RebuildSizeEvent;
		Plugin.rowCount.SettingChanged -= RebuildSizeEvent;
		recipeUi.OnSetItem -= AddItemToLastViewedQueue;
		Plugin.OnOpenHotkey -= UpdateVisibility;
		Plugin.transparency.SettingChanged -= UpdateTransparency;
		Plugin.showRecentItems.SettingChanged -= UpdateLastViewItemsParent;
	}

	public void SetSize(bool usePluginSize, int itemsX, int itemsY)
	{
		this.usePluginSize = usePluginSize;
		ItemSizeX = Mathf.Max(itemsX, 1);
		ItemSizeY = Mathf.Max(itemsY, 1);
		RebuildSize();
		RebuildDisplayItemRows();
	}

	public void SetVisibility(bool visible)
	{
		root.gameObject.SetActive(visible);
		dragHandler.gameObject.SetActive(visible);
	}

	private void UpdateVisibility()
	{
		SetVisibility(!canBeHidden || Plugin.isUiOpen);
	}

	private void UpdateTransparency(object sender, EventArgs args)
	{
		dragHandler.GetComponent<Image>().color = new Color(1f, 1f, 1f, 1f - (float)Plugin.transparency.Value / 100f);
	}

	private void UpdateLastViewItemsParent(object sender, EventArgs args)
	{
		lastViewItemsParent.gameObject.SetActive(Plugin.showRecentItems.Value);
	}
}
