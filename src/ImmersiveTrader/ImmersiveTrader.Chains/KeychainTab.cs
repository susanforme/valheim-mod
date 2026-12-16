using System;
using System.Collections.Generic;
using HarmonyLib;
using HypnoCode.Crafting;
using ImmersiveTrader.Quests;
using Jotunn.Managers;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ImmersiveTrader.Chains;

internal sealed class KeychainTab : MonoBehaviour
{
	[HarmonyPatch(typeof(InventoryGui), "Awake")]
	internal static class AwakePatch
	{
		private static void Postfix(InventoryGui __instance)
		{
			Attach(__instance);
		}
	}

	[HarmonyPatch(typeof(InventoryGui), "Hide")]
	internal static class HidePatch
	{
		private static void Postfix(InventoryGui __instance)
		{
			if (instance != null && instance.gui == __instance)
			{
				instance.Close();
			}
		}
	}

	[HarmonyPatch(typeof(InventoryGui), "OnRightClickItem")]
	internal static class RightClickPatch
	{
		private static bool Prefix(InventoryGui __instance, InventoryGrid grid, ItemDrop.ItemData item, Vector2i pos)
		{
			if (!IsOpen)
			{
				return true;
			}
			if (!Keychains.Is(Traverse.Create(__instance).Field("m_dragItem").GetValue<ItemDrop.ItemData>()) && !Keychains.Is(item))
			{
				return !Keychains.IsOurs(grid.GetInventory());
			}
			placing = true;
			try
			{
				AccessTools.Method(typeof(InventoryGui), "OnSelectedItem").Invoke(__instance, new object[4]
				{
					grid,
					item,
					pos,
					InventoryGrid.Modifier.Select
				});
			}
			finally
			{
				placing = false;
			}
			return false;
		}
	}

	[HarmonyPatch(typeof(InventoryGui), "SetupDragItem")]
	internal static class DragPatch
	{
		private static bool Prefix(InventoryGui __instance, ItemDrop.ItemData item)
		{
			if (item != null || placing || !IsOpen)
			{
				return true;
			}
			if (closingCarried && Keychains.IsOurs(Carried(__instance)))
			{
				return false;
			}
			if (!ZInput.GetMouseButton(1))
			{
				return true;
			}
			return !Keychains.Is(Traverse.Create(__instance).Field("m_dragItem").GetValue<ItemDrop.ItemData>());
		}
	}

	[HarmonyPatch(typeof(InventoryGui), "UpdateContainer")]
	internal static class NoChestPatch
	{
		private static void Prefix()
		{
			closingCarried = true;
		}

		private static void Finalizer()
		{
			closingCarried = false;
		}
	}

	private const int DecorationsPage = 4;

	private const float Gap = 8f;

	private const float Width = 104f;

	private static readonly Color Lit = new Color(1f, 0.63f, 0.235f, 1f);

	private static readonly Color Dim = new Color(0.98f, 0.95f, 0.9f, 1f);

	private static KeychainTab? instance;

	private static bool placing;

	private static bool closingCarried;

	private InventoryGui gui;

	private GameObject? tab;

	private GameObject? panel;

	private TMP_Text? label;

	private InventoryGrid? grid;

	private InventoryGrid? list;

	private Text? bonus;

	private bool open;

	private bool craftWas;

	private bool upgradeWas;

	private bool failed;

	private readonly Dictionary<RectTransform, Vector2[]> origins = new Dictionary<RectTransform, Vector2[]>();

	internal static bool IsOpen
	{
		get
		{
			if (instance != null)
			{
				return instance.open;
			}
			return false;
		}
	}

	internal static void Attach(InventoryGui to)
	{
		if (!(instance != null) || !(instance.gui == to))
		{
			if (instance != null)
			{
				UnityEngine.Object.Destroy(instance.gameObject);
			}
			instance = new GameObject("IT_KeychainTabHost").AddComponent<KeychainTab>();
			instance.gui = to;
		}
	}

	private StationDef? Bench()
	{
		Player localPlayer = Player.m_localPlayer;
		CraftingStation craftingStation = ((localPlayer != null) ? localPlayer.GetCurrentCraftingStation() : null);
		if (craftingStation == null || craftingStation.m_name != "$it_traders_bench")
		{
			return null;
		}
		foreach (StationDef item in Stations.All)
		{
			if (item.Name == "$it_traders_bench")
			{
				return item;
			}
		}
		return null;
	}

	private void LateUpdate()
	{
		if (gui == null)
		{
			if (instance == this)
			{
				instance = null;
			}
			UnityEngine.Object.Destroy(gameObject);
		}
		else
		{
			if (failed)
			{
				return;
			}
			try
			{
				instance = this;
				StationDef stationDef = (InventoryGui.IsVisible() ? Bench() : null);
				if (stationDef == null || Tabs.OpenPage(stationDef) != 4 || !(gui.m_crafting != null) || !gui.m_crafting.gameObject.activeInHierarchy)
				{
					Close();
					if (tab != null)
					{
						tab.SetActive(value: false);
					}
					return;
				}
				if (tab == null)
				{
					Make();
				}
				if (!(tab == null))
				{
					tab.SetActive(value: true);
					Place();
					if (open)
					{
						Show();
					}
				}
			}
			catch (Exception ex)
			{
				failed = true;
				Close();
				Plugin.Log.LogError("The Keychains tab failed: " + ex);
			}
		}
	}

	private void Make()
	{
		if (gui.m_tabUpgrade == null)
		{
			return;
		}
		tab = UnityEngine.Object.Instantiate(gui.m_tabUpgrade.gameObject, gui.m_crafting, worldPositionStays: false);
		tab.name = "IT_KeychainsTab";
		Button component = tab.GetComponent<Button>();
		component.interactable = true;
		component.onClick = new Button.ButtonClickedEvent();
		component.onClick.AddListener(Press);
		string[] array = new string[3] { "gamepad_hint", "Selected", "Glow" };
		foreach (string n in array)
		{
			Transform transform = tab.transform.Find(n);
			if (transform != null)
			{
				transform.gameObject.SetActive(value: false);
			}
		}
		Transform transform2 = tab.transform.Find("Text");
		if (transform2 != null)
		{
			transform2.gameObject.SetActive(value: true);
			label = transform2.GetComponent<TMP_Text>();
		}
		gui.m_tabCraft.onClick.AddListener(Leave);
		gui.m_tabUpgrade.onClick.AddListener(Leave);
	}

	private void Place()
	{
		RectTransform crafting = gui.m_crafting;
		RectTransform rectTransform = (RectTransform)gui.m_tabUpgrade.transform;
		Vector3 vector = crafting.InverseTransformPoint(rectTransform.position);
		float num = vector.x + crafting.rect.width * crafting.pivot.x;
		float y = vector.y - crafting.rect.height * (1f - crafting.pivot.y);
		RectTransform rectTransform2 = (RectTransform)tab.transform;
		Vector2 anchorMin = (rectTransform2.anchorMax = new Vector2(0f, 1f));
		rectTransform2.anchorMin = anchorMin;
		rectTransform2.pivot = new Vector2(0f, 0.5f);
		rectTransform2.anchoredPosition = new Vector2(num - rectTransform.rect.width * rectTransform.pivot.x + rectTransform.rect.width + 8f, y);
		float num2 = 104f;
		if (label != null)
		{
			label.text = Tr.T("Keychains").ToUpperInvariant();
			num2 = Mathf.Max(104f, label.GetPreferredValues(label.text).x + 36f);
			label.color = (open ? Lit : Dim);
		}
		rectTransform2.sizeDelta = new Vector2(num2, rectTransform.rect.height);
		Shift("SBQ_SearchButton", num2 + 8f, box: false);
		Shift("SBQ_Search", num2 + 8f, box: true);
	}

	private void Shift(string name, float shift, bool box)
	{
		if (gui.m_crafting.Find(name) is RectTransform rectTransform)
		{
			if (!origins.TryGetValue(rectTransform, out Vector2[] value))
			{
				Dictionary<RectTransform, Vector2[]> dictionary = origins;
				Vector2[] array = new Vector2[2] { rectTransform.anchoredPosition, rectTransform.sizeDelta };
				value = array;
				dictionary[rectTransform] = array;
			}
			rectTransform.anchoredPosition = value[0] + new Vector2(shift, 0f);
			if (box)
			{
				rectTransform.sizeDelta = new Vector2(Mathf.Max(60f, value[1].x - shift), value[1].y);
			}
		}
	}

	private void Press()
	{
		if (!open)
		{
			craftWas = gui.m_tabCraft.interactable;
			upgradeWas = gui.m_tabUpgrade.interactable;
			open = true;
			gui.m_tabCraft.interactable = true;
			gui.m_tabUpgrade.interactable = true;
		}
	}

	private void Leave()
	{
		Close(restore: false);
	}

	private void Close(bool restore = true)
	{
		if (open)
		{
			open = false;
			if (gui != null && Keychains.IsOurs(Carried(gui)))
			{
				AccessTools.Method(typeof(InventoryGui), "SetupDragItem").Invoke(gui, new object[3] { null, null, 1 });
			}
			if (restore && gui != null)
			{
				gui.m_tabCraft.interactable = craftWas;
				gui.m_tabUpgrade.interactable = upgradeWas;
			}
			if (panel != null)
			{
				panel.SetActive(value: false);
			}
		}
	}

	private void Show()
	{
		Player localPlayer = Player.m_localPlayer;
		Inventory inventory = Keychains.Of(localPlayer);
		Inventory inventory2 = Keychains.Available(localPlayer);
		if (inventory == null || inventory2 == null)
		{
			Close();
			return;
		}
		Keychains.Sweep(localPlayer);
		if (panel == null)
		{
			Build();
		}
		panel.SetActive(value: true);
		panel.transform.SetAsLastSibling();
		ItemDrop.ItemData value = Traverse.Create(gui).Field("m_dragItem").GetValue<ItemDrop.ItemData>();
		gui.m_tabCraft.interactable = true;
		gui.m_tabUpgrade.interactable = true;
		grid.UpdateInventory(inventory, null, value);
		ItemDrop.ItemData itemAt = inventory.GetItemAt(0, 0);
		if (bonus != null)
		{
			bonus.text = (Keychains.Is(itemAt) ? ChainBonus.Text(itemAt.m_dropPrefab.name) : string.Empty);
		}
		list.UpdateInventory(inventory2, null, value);
	}

	private static Inventory? Carried(InventoryGui gui)
	{
		return Traverse.Create(gui).Field("m_dragInventory").GetValue<Inventory>();
	}

	private void Build()
	{
		RectTransform rectTransform = (RectTransform)(panel = ShipAddons.MakePanel(gui.m_crafting, "IT_Keychains")).transform;
		float width = rectTransform.rect.width;
		Text text = QuestUi.Label("Title", rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -10f), new Vector2(width - 40f, 40f), 32, QuestUi.Orange, TextAnchor.MiddleCenter, outline: true);
		text.font = GUIManager.Instance.NorseBold;
		text.text = Tr.T("Keychains").ToUpperInvariant();
		QuestSkin.Braid(rectTransform, new Vector2(0f, -52f), new Vector2(Mathf.Min(width - 60f, 520f), 14f));
		InventoryGrid value = Traverse.Create(gui).Field("m_playerGrid").GetValue<InventoryGrid>();
		float elementSpace = value.m_elementSpace;
		QuestUi.Label("About", rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -62f), new Vector2(width - 60f, 44f), 18, QuestUi.Body, TextAnchor.MiddleCenter, outline: true).text = Tr.T("Put your keychains here: a trophy that will always be with you.");
		float num = (float)Keychains.ListHeight * elementSpace;
		Vector2 vector = new Vector2(0.5f, 0f);
		list = Grid(rectTransform, "IT_KeychainListGrid", value, vector, new Vector2(0f, 12f), 6, elementSpace, num);
		QuestUi.Label("Available", rectTransform, vector, vector, new Vector2(0f, 16f + num), new Vector2(width - 60f, 24f), 20, QuestUi.Title, TextAnchor.MiddleCenter, outline: true).text = Tr.T("Available");
		float num2 = (16f + num + 24f - 106f) * 0.5f + 8f;
		grid = Grid(rectTransform, "IT_KeychainGrid", value, new Vector2(0.5f, 0.5f), new Vector2(0f, num2), 1, elementSpace, elementSpace);
		Vector2 vector2 = new Vector2(0.5f, 0.5f);
		QuestUi.Label("InUse", rectTransform, vector2, vector2, new Vector2(0f, num2 + elementSpace * 0.5f + 14f), new Vector2(width - 60f, 24f), 22, QuestUi.Title, TextAnchor.MiddleCenter, outline: true).text = Tr.T("In use");
		bonus = QuestUi.Label("Bonus", rectTransform, vector2, vector2, new Vector2(0f, num2 - elementSpace * 0.5f - 20f), new Vector2(width - 60f, 40f), 18, QuestUi.Body, TextAnchor.MiddleCenter, outline: true);
		Plugin.Log.LogInfo($"Keychains window: {width:0} x {rectTransform.rect.height:0}");
	}

	private static InventoryGrid Grid(RectTransform parent, string name, InventoryGrid players, Vector2 anchor, Vector2 position, int columns, float space, float height)
	{
		GameObject gameObject = new GameObject(name, typeof(RectTransform));
		RectTransform rectTransform = (RectTransform)gameObject.transform;
		rectTransform.SetParent(parent, worldPositionStays: false);
		Vector2 vector = (rectTransform.pivot = anchor);
		Vector2 anchorMin = (rectTransform.anchorMax = vector);
		rectTransform.anchorMin = anchorMin;
		rectTransform.sizeDelta = new Vector2((float)columns * space, height);
		rectTransform.anchoredPosition = position;
		RectTransform rectTransform2 = (RectTransform)new GameObject("root", typeof(RectTransform)).transform;
		rectTransform2.SetParent(rectTransform, worldPositionStays: false);
		rectTransform2.anchorMin = Vector2.zero;
		rectTransform2.anchorMax = Vector2.one;
		anchorMin = (rectTransform2.offsetMax = Vector2.zero);
		rectTransform2.offsetMin = anchorMin;
		rectTransform2.pivot = new Vector2(0.5f, 0.5f);
		InventoryGrid inventoryGrid = gameObject.AddComponent<InventoryGrid>();
		inventoryGrid.m_elementPrefab = players.m_elementPrefab;
		inventoryGrid.m_gridRoot = rectTransform2;
		inventoryGrid.m_elementSpace = space;
		inventoryGrid.m_uiGroup = players.m_uiGroup;
		inventoryGrid.m_tooltipAnchor = players.m_tooltipAnchor;
		inventoryGrid.m_onSelected = players.m_onSelected;
		inventoryGrid.m_onRightClick = players.m_onRightClick;
		InventoryGui gui = InventoryGui.instance;
		inventoryGrid.CanDropDragOntoItem = (ItemDrop.ItemData _) => Keychains.Is(Traverse.Create(gui).Field("m_dragItem").GetValue<ItemDrop.ItemData>());
		return inventoryGrid;
	}
}
