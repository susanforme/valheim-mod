// Adapted from shudnal My Little UI 1.2.35. See Modules.md.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace AllInOne.Display;

public static class CraftSort
{
	public class FilteringPanel
	{
		public string name;

		public RectTransform panel;

		public RectTransform selectedFrame;

		public List<FilteringState> filters;

		public bool enabled;

		public int enabledFilters;

		public override string ToString()
		{
			return name;
		}

		public FilteringPanel(string name)
		{
			this.name = name;
			panel = UnityEngine.Object.Instantiate(InventoryGui.instance.m_repairPanel as RectTransform, sortPanel);
			panel.name = "MLUI_SortingPanel_" + name;
			if ((bool)InventoryGui.instance.m_repairPanelSelection)
			{
				selectedFrame = UnityEngine.Object.Instantiate(InventoryGui.instance.m_repairPanelSelection as RectTransform, InventoryGui.instance.m_repairPanelSelection.transform.parent);
				selectedFrame.name = "selected (" + panel.name + ")";
			}
			filters = new List<FilteringState>();
			panels.Add(this);
		}

		public void AddFilter(FilteringState filter)
		{
			filters.Add(filter);
		}

		public void UpdatePosition(ref int height)
		{
			int num = Mathf.CeilToInt((float)enabledFilters / 3f);
			int num2 = 34 * num - 2 + 12;
			int num3 = 0;
			if (enabledFilters == 2)
			{
				num3 = 34;
			}
			else if (enabledFilters == 1)
			{
				num3 = 68;
			}
			panel.sizeDelta = new Vector2(120f - (float)num3, num2);
			height += num2;
			panel.anchoredPosition = new Vector2(0f, -height);
			if ((bool)selectedFrame)
			{
				selectedFrame.sizeDelta = panel.sizeDelta + new Vector2(4f, 4f);
				selectedFrame.anchoredPosition = panel.anchoredPosition - new Vector2(panel.sizeDelta.x + 2f, 202f);
			}
		}

		public void UpdateVisibility()
		{
			panel?.gameObject.SetActive(enabled);
			selectedFrame?.gameObject.SetActive(enabled);
		}

		public void ClearPanel()
		{
			enabled = false;
			enabledFilters = 0;
			filters.Do(delegate(FilteringState state)
			{
				state.ClearFiltering();
			});
			UpdateVisibility();
		}
	}

	public class FilteringState
	{
		public int position;

		public bool selectable;

		public bool enabled;

		public bool selected;

		public bool lastSelected;

		public string category;

		public string tooltip;

		public Sprite icon;

		public string name;

		public Color imageColor;

		public bool unique = true;

		public RectTransform element;

		public Button button;

		public Image image;

		public GameObject active;

		public GameObject select;

		public FilteringPanel panel;

		public Comparison<InventoryGui.RecipeDataPair> sort;

		public Func<ItemDrop.ItemData, bool> filter;

		public FilteringState()
		{
			filteringStates.Add(this);
		}

		public void CreateElement()
		{
			if (!element)
			{
				element = UnityEngine.Object.Instantiate(elementPrefab, panel.panel);
				element.name = name;
				element.gameObject.SetActive(value: true);
				element.GetComponent<UITooltip>().m_text = CultureInfo.CurrentCulture.TextInfo.ToTitleCase(Localization.instance.Localize(tooltip));
				image = element.Find("icon").GetComponent<Image>();
				if ((bool)image)
				{
					image.overrideSprite = icon;
					image.color = ((imageColor != Color.clear) ? imageColor : Color.white);
					image.transform.localScale *= 0.9f;
				}
				button = element.GetComponent<Button>();
				active = element.Find("active")?.gameObject;
				select = element.Find("selected")?.gameObject;
				button.onClick.AddListener(OnClick);
				UpdateElementPosition();
			}
		}

		public void UpdateElementPosition()
		{
			if ((bool)element)
			{
				element.anchoredPosition = new Vector2(8f + (float)(position % 3) * 34f, -6f - (float)(position / 3) * 34f);
			}
		}

		public void UpdatePosition(ref int currentPosition)
		{
			position = currentPosition;
			if (selectable)
			{
				currentPosition++;
			}
			UpdateElementPosition();
		}

		public void UpdateEnabled()
		{
			active?.SetActive(enabled);
		}

		public void UpdateSelectable()
		{
			element?.gameObject?.SetActive(selectable);
		}

		public void UpdateSelect()
		{
			select?.SetActive(selected);
		}

		public void SetSelected(bool selected)
		{
			this.selected = selected;
			if (selected)
			{
				lastSelected = true;
				filteringStates.DoIf((FilteringState fs) => fs != this, delegate(FilteringState fs)
				{
					fs.lastSelected = false;
				});
			}
		}

		public void ClearFiltering()
		{
			selectable = false;
			enabled = false;
			selected = false;
			position = 0;
			UpdateEnabled();
			UpdateSelectable();
			UpdateSelect();
		}

		public bool IsSelectable(ItemDrop.ItemData item)
		{
			return filter != null && filter(item);
		}

		public void OnClick()
		{
			enabled = !enabled;
			UpdateEnabled();
			if (unique)
			{
				filteringStates.DoIf((FilteringState fs) => fs != this, delegate(FilteringState fs)
				{
					fs.enabled = false;
					fs.UpdateEnabled();
				});
			}
			InventoryGui.instance.UpdateCraftingPanel(focusView: true);
		}
	}

	[HarmonyPatch(typeof(Game), "SpawnPlayer")]
	public static class Game_SpawnPlayer_InitializePanel
	{
		public static void Postfix()
		{
			CheckPanels();
		}
	}

	[HarmonyPatch(typeof(InventoryGui), "Update")]
	public static class InventoryGui_Update_SortingPanelVisibility
	{
		public static void Postfix()
		{
			UpdateVisibility();
		}
	}

	[HarmonyPatch(typeof(InventoryGui), "Show")]
	public static class InventoryGui_Show_ClearFiltersState
	{
		public static void Prefix()
		{
			ClearPanels();
		}
	}

	[HarmonyPatch(typeof(InventoryGui), "OnDestroy")]
	public static class InventoryGui_OnDestroy_ClearData
	{
		public static void Prefix()
		{
			filteringStates.Clear();
			tempEnabledStates.Clear();
			panels.Clear();
			sortPanel = null;
			elementPrefab = null;
			foodSprite = null;
		}
	}

	[HarmonyPatch(typeof(InventoryGui), "UpdateCraftingPanel")]
	public static class InventoryGui_UpdateCraftingPanel_HideWithOtherMods
	{
		[HarmonyPriority(0)]
		public static void Postfix(InventoryGui __instance)
		{
			if (!__instance.InCraftTab() && !__instance.InUpradeTab())
			{
				ClearPanels();
			}
		}
	}

	[HarmonyPatch(typeof(InventoryGui), "Update")]
	public static class InventoryGui_Update_HideWithOtherMods
	{
		[HarmonyPriority(0)]
		public static void Postfix(InventoryGui __instance)
		{
			if (!__instance.InCraftTab() && !__instance.InUpradeTab())
			{
				ClearPanels();
			}
		}
	}

	[HarmonyPatch(typeof(InventoryGui), "UpdateRecipeList")]
	public static class InventoryGui_UpdateRecipeList_FilteringAndSorting
	{
		[HarmonyPriority(800)]
		[HarmonyAfter(new string[] { "ZenDragon.ZenUI" })]
		public static void Prefix(InventoryGui __instance, List<Recipe> recipes)
		{
			FilterRecipes(recipes, __instance.InCraftTab(), __instance.InUpradeTab());
		}

		[HarmonyPriority(800)]
		[HarmonyAfter(new string[] { "ZenDragon.ZenUI" })]
		public static void Postfix()
		{
			SortRecipes();
		}
	}

	[HarmonyPatch(typeof(InventoryGui), "Update")]
	public static class InventoryGui_Update_GamepadControls
	{
		public static FilteringState GetSelectedFilter()
		{
			return filteringStates.FirstOrDefault((FilteringState fs) => fs.selectable && fs.selected);
		}

		[HarmonyPriority(800)]
		public static void Prefix(InventoryGui __instance)
		{
			if (!IsCraftingFilterEnabled || !InventoryGui.IsVisible() || !__instance.m_inventoryGroup.IsActive || __instance.m_activeGroup != 3)
			{
				return;
			}
			if (!ZInput.IsGamepadActive() || ZInput.GetButtonDown("JoyLStickDown") || ZInput.GetButtonDown("JoyLStickUp") || ((DisplayModule.ZenUI || BatchControlsActive) ? ZInput.GetButtonDown("JoyRStickRight") : ZInput.GetButtonDown("JoyLStickRight")))
			{
				filteringStates.Do(delegate(FilteringState fs)
				{
					fs.SetSelected(selected: false);
				});
				return;
			}
			string name = ((DisplayModule.ZenUI || BatchControlsActive) ? "JoyRStickLeft" : "JoyLStickLeft");
			if (ZInput.GetButtonDown(name))
			{
				FilteringState filteringState = filteringStates.FirstOrDefault((FilteringState fs) => fs.selectable && fs.enabled);
				if (filteringState != null)
				{
					filteringState.SetSelected(selected: true);
					ZInput.ResetButtonStatus(name);
				}
				else if (panels.Count > 0)
				{
					FilteringState selectedFilter = GetSelectedFilter();
					selectedFilter = filteringStates.FirstOrDefault((FilteringState fs) => fs.selectable && fs.lastSelected) ?? filteringStates.FirstOrDefault((FilteringState fs) => fs.selectable);
					if (selectedFilter != null)
					{
						selectedFilter.SetSelected(selected: true);
						ZInput.ResetButtonStatus(name);
					}
				}
			}
			else if (ZInput.GetButtonDown("JoyDPadLeft"))
			{
				FilteringState selectedFilter2 = GetSelectedFilter();
				if (selectedFilter2 != null)
				{
					for (int num = selectedFilter2.panel.filters.IndexOf(selectedFilter2) - 1; num >= 0; num--)
					{
						if (selectedFilter2.panel.filters[num].selectable)
						{
							selectedFilter2.SetSelected(selected: false);
							selectedFilter2.panel.filters[num].SetSelected(selected: true);
							ZInput.ResetButtonStatus("JoyDPadLeft");
							return;
						}
					}
					int num2 = panels.IndexOf(selectedFilter2.panel);
					for (int num3 = num2 - 1; num3 >= 0; num3--)
					{
						FilteringState filteringState2 = panels[num3].filters.LastOrDefault((FilteringState fs) => fs.selectable);
						if (filteringState2 != null)
						{
							selectedFilter2.SetSelected(selected: false);
							filteringState2.SetSelected(selected: true);
							ZInput.ResetButtonStatus("JoyDPadLeft");
							return;
						}
					}
					FilteringState filteringState3 = filteringStates.LastOrDefault((FilteringState fs) => fs.selectable);
					if (filteringState3 != null)
					{
						selectedFilter2.SetSelected(selected: false);
						filteringState3.SetSelected(selected: true);
						ZInput.ResetButtonStatus("JoyDPadLeft");
					}
					return;
				}
				if (!BatchControlsActive)
				{
					FilteringState filteringState4 = filteringStates.FirstOrDefault((FilteringState fs) => fs.selectable && fs.enabled);
					if (filteringState4 != null)
					{
						filteringState4.SetSelected(selected: true);
						ZInput.ResetButtonStatus("JoyDPadLeft");
						return;
					}
				}
				if (!BatchControlsActive && panels.Count > 0)
				{
					selectedFilter2 = filteringStates.FirstOrDefault((FilteringState fs) => fs.selectable && fs.lastSelected) ?? filteringStates.FirstOrDefault((FilteringState fs) => fs.selectable);
					if (selectedFilter2 != null)
					{
						selectedFilter2.SetSelected(selected: true);
						ZInput.ResetButtonStatus("JoyDPadLeft");
					}
				}
			}
			else if (ZInput.GetButtonDown("JoyDPadRight"))
			{
				FilteringState selectedFilter3 = GetSelectedFilter();
				if (selectedFilter3 == null)
				{
					return;
				}
				for (int num4 = selectedFilter3.panel.filters.IndexOf(selectedFilter3) + 1; num4 < selectedFilter3.panel.filters.Count; num4++)
				{
					if (selectedFilter3.panel.filters[num4].selectable)
					{
						selectedFilter3.SetSelected(selected: false);
						selectedFilter3.panel.filters[num4].SetSelected(selected: true);
						ZInput.ResetButtonStatus("JoyDPadRight");
						return;
					}
				}
				int num5 = panels.IndexOf(selectedFilter3.panel);
				for (int num6 = num5 + 1; num6 < panels.Count; num6++)
				{
					FilteringState filteringState5 = panels[num6].filters.FirstOrDefault((FilteringState fs) => fs.selectable);
					if (filteringState5 != null)
					{
						selectedFilter3.SetSelected(selected: false);
						filteringState5.SetSelected(selected: true);
						ZInput.ResetButtonStatus("JoyDPadRight");
						return;
					}
				}
				FilteringState filteringState6 = filteringStates.FirstOrDefault((FilteringState fs) => fs.selectable);
				if (filteringState6 != null)
				{
					selectedFilter3.SetSelected(selected: false);
					filteringState6.SetSelected(selected: true);
					ZInput.ResetButtonStatus("JoyDPadRight");
				}
			}
			else if (ZInput.GetButtonDown("JoyDPadUp"))
			{
				FilteringState selectedFilter4 = GetSelectedFilter();
				if (selectedFilter4 == null)
				{
					return;
				}
				int num7 = 0;
				for (int num8 = selectedFilter4.panel.filters.IndexOf(selectedFilter4); num8 >= 0; num8--)
				{
					if (selectedFilter4.panel.filters[num8].selectable)
					{
						if (num7 >= 3)
						{
							selectedFilter4.SetSelected(selected: false);
							selectedFilter4.panel.filters[num8].SetSelected(selected: true);
							ZInput.ResetButtonStatus("JoyDPadUp");
							return;
						}
						num7++;
					}
				}
				int num9 = panels.IndexOf(selectedFilter4.panel);
				List<FilteringState> list = selectedFilter4.panel.filters.Where((FilteringState fs) => fs.selectable).ToList();
				int column = list.IndexOf(selectedFilter4) % 3;
				if (list.Count == 2)
				{
					column++;
				}
				else if (list.Count == 1)
				{
					column += 2;
				}
				for (int num10 = num9 + panels.Count - 1; num10 > num9; num10--)
				{
					FilteringPanel filteringPanel = panels[num10 % panels.Count];
					list = filteringPanel.filters.Where((FilteringState fs) => fs.selectable).ToList();
					if (list.Count == 2)
					{
						column = Math.Max(0, column - 1);
					}
					else if (list.Count == 1)
					{
						column = Math.Max(0, column - 2);
					}
					FilteringState filteringState7 = list.LastOrDefault((FilteringState fs) => list.IndexOf(fs) % 3 == column) ?? filteringPanel.filters.LastOrDefault((FilteringState fs) => fs.selectable);
					if (filteringState7 != null)
					{
						selectedFilter4.SetSelected(selected: false);
						filteringState7.SetSelected(selected: true);
						ZInput.ResetButtonStatus("JoyDPadUp");
						break;
					}
				}
			}
			else if (ZInput.GetButtonDown("JoyDPadDown"))
			{
				FilteringState selectedFilter5 = GetSelectedFilter();
				if (selectedFilter5 == null)
				{
					return;
				}
				int num11 = 0;
				for (int num12 = selectedFilter5.panel.filters.IndexOf(selectedFilter5); num12 < selectedFilter5.panel.filters.Count; num12++)
				{
					if (selectedFilter5.panel.filters[num12].selectable)
					{
						if (num11 >= 3)
						{
							selectedFilter5.SetSelected(selected: false);
							selectedFilter5.panel.filters[num12].SetSelected(selected: true);
							ZInput.ResetButtonStatus("JoyDPadDown");
							return;
						}
						num11++;
					}
				}
				int num13 = panels.IndexOf(selectedFilter5.panel);
				List<FilteringState> list2 = selectedFilter5.panel.filters.Where((FilteringState fs) => fs.selectable).ToList();
				int column2 = list2.IndexOf(selectedFilter5) % 3;
				if (list2.Count == 2)
				{
					column2++;
				}
				else if (list2.Count == 1)
				{
					column2 += 2;
				}
				for (int num14 = num13 + 1; num14 < panels.Count + num13; num14++)
				{
					FilteringPanel filteringPanel2 = panels[num14 % panels.Count];
					list2 = filteringPanel2.filters.Where((FilteringState fs) => fs.selectable).ToList();
					if (list2.Count == 2)
					{
						column2 = Math.Max(0, column2 - 1);
					}
					else if (list2.Count == 1)
					{
						column2 = Math.Max(0, column2 - 2);
					}
					FilteringState filteringState8 = list2.FirstOrDefault((FilteringState fs) => list2.IndexOf(fs) % 3 == column2) ?? filteringPanel2.filters.FirstOrDefault((FilteringState fs) => fs.selectable);
					if (filteringState8 != null)
					{
						selectedFilter5.SetSelected(selected: false);
						filteringState8.SetSelected(selected: true);
						ZInput.ResetButtonStatus("JoyDPadDown");
						break;
					}
				}
			}
			else if (ZInput.GetButtonDown("JoyRStick"))
			{
				FilteringState selectedFilter6 = GetSelectedFilter();
				if (selectedFilter6 != null)
				{
					selectedFilter6.OnClick();
					ZInput.ResetButtonStatus("JoyRStick");
				}
			}
			else if (ZInput.GetButtonDown("JoyJump"))
			{
				FilteringState selectedFilter7 = GetSelectedFilter();
				if (selectedFilter7 != null)
				{
					selectedFilter7.OnClick();
					ZInput.ResetButtonStatus("JoyJump");
				}
			}
		}

		public static void Postfix()
		{
			filteringStates.Do(delegate(FilteringState fs)
			{
				fs.UpdateSelect();
			});
		}
	}

	public static readonly List<FilteringPanel> panels = new List<FilteringPanel>();

	public static readonly List<FilteringState> filteringStates = new List<FilteringState>();

	public static readonly List<FilteringState> tempEnabledStates = new List<FilteringState>();

	public static readonly List<string> tempUnfitItems = new List<string>();

	public static RectTransform sortPanel;

	public static RectTransform elementPrefab;

	public static Sprite foodSprite;

	private static bool BatchControlsActive => DisplayModule.AAA_Crafting || !MultiCraft.IsMulticraftEnabled;

	public static bool IsCraftingFilterEnabled => DisplayModule.Enabled && DisplayModule.craftingSortingEnabled.Value;

	public static void UpdateVisibility()
	{
		sortPanel?.gameObject.SetActive(IsCraftingFilterEnabled);
	}

	internal static void InitElementPrefab(Transform parent)
	{
		if ((bool)elementPrefab)
		{
			return;
		}
		elementPrefab = UnityEngine.Object.Instantiate(InventoryGui.instance.m_playerGrid.m_elementPrefab, parent).GetComponent<RectTransform>();
		for (int num = elementPrefab.childCount - 1; num >= 0; num--)
		{
			Transform child = elementPrefab.GetChild(num);
			child.gameObject.SetActive(value: false);
			switch (child.name)
			{
			case "foodicon":
				if ((object)foodSprite == null)
				{
					foodSprite = child.GetComponent<Image>().sprite;
				}
				UnityEngine.Object.DestroyImmediate(child.gameObject);
				break;
			case "amount":
			case "durability":
			case "binding":
			case "quality":
			case "noteleport":
			case "equiped":
				UnityEngine.Object.DestroyImmediate(child.gameObject);
				break;
			case "icon":
				child.gameObject.SetActive(value: true);
				break;
			case "queued":
				child.name = "active";
				break;
			}
		}
		elementPrefab.name = "filterElement";
		elementPrefab.sizeDelta = Vector2.one * 32f;
		elementPrefab.gameObject.SetActive(value: false);
		elementPrefab.GetComponent<UITooltip>().m_tooltipPrefab = InventoryGui.instance.m_repairButton.GetComponent<UITooltip>().m_tooltipPrefab;
		elementPrefab.GetComponent<Button>().onClick.RemoveAllListeners();
	}

	internal static void InitSortingPanel()
	{
		if (IsCraftingFilterEnabled && (bool)InventoryGui.instance && !sortPanel && (bool)InventoryGui.instance.m_repairPanel && (bool)InventoryGui.instance.m_repairButton && (bool)InventoryGui.instance.m_playerGrid.m_elementPrefab)
		{
			sortPanel = UnityEngine.Object.Instantiate(InventoryGui.instance.m_repairPanel as RectTransform, InventoryGui.instance.m_repairPanel.transform.parent);
			sortPanel.name = "MLUI_SortingPanels";
			sortPanel.SetSiblingIndex(InventoryGui.instance.m_repairPanel.GetSiblingIndex() + 1);
			sortPanel.anchoredPosition = new Vector2(0f, -200f);
			sortPanel.sizeDelta = new Vector2(0f, 0f);
			sortPanel.gameObject.SetActive(value: false);
			panels.Clear();
			filteringStates.Clear();
			InitElementPrefab(sortPanel);
			InitFoodCategory();
			InitArmorCategory();
			InitSkillsCategory();
			InitBowsCategory();
			InitCrossbowsCategory();
			InitMagicCategory();
			InitToolsCategory();
			filteringStates.ForEach(delegate(FilteringState fs)
			{
				fs.CreateElement();
			});
		}
	}

	private static void InitFoodCategory()
	{
		FilteringPanel filteringPanel = new FilteringPanel("Food");
		filteringPanel.AddFilter(new FilteringState
		{
			panel = filteringPanel,
			name = "food",
			category = "$hud_food",
			tooltip = "$item_food_health",
			icon = foodSprite,
			imageColor = InventoryGui.instance.m_playerGrid.m_foodHealthColor,
			unique = true,
			sort = delegate(InventoryGui.RecipeDataPair a, InventoryGui.RecipeDataPair b)
			{
				float num = b.Recipe.m_item.m_itemData.m_shared.m_appendToolTip?.m_itemData.m_shared.m_food ?? b.Recipe.m_item.m_itemData.m_shared.m_food;
				float value = a.Recipe.m_item.m_itemData.m_shared.m_appendToolTip?.m_itemData.m_shared.m_food ?? a.Recipe.m_item.m_itemData.m_shared.m_food;
				return num.CompareTo(value);
			},
			filter = (ItemDrop.ItemData item) => (item.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Consumable && item.m_shared.m_food > 0f) || (item.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Material && item.m_shared.m_appendToolTip != null && item.m_shared.m_appendToolTip.m_itemData.m_shared.m_food > 0f)
		});
		filteringPanel.AddFilter(new FilteringState
		{
			panel = filteringPanel,
			name = "food_stamina",
			category = "$hud_food",
			tooltip = "$item_food_stamina",
			icon = foodSprite,
			imageColor = InventoryGui.instance.m_playerGrid.m_foodStaminaColor,
			unique = true,
			sort = delegate(InventoryGui.RecipeDataPair a, InventoryGui.RecipeDataPair b)
			{
				float num = b.Recipe.m_item.m_itemData.m_shared.m_appendToolTip?.m_itemData.m_shared.m_foodStamina ?? b.Recipe.m_item.m_itemData.m_shared.m_foodStamina;
				float value = a.Recipe.m_item.m_itemData.m_shared.m_appendToolTip?.m_itemData.m_shared.m_foodStamina ?? a.Recipe.m_item.m_itemData.m_shared.m_foodStamina;
				return num.CompareTo(value);
			},
			filter = (ItemDrop.ItemData item) => (item.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Consumable && item.m_shared.m_foodStamina > 0f) || (item.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Material && item.m_shared.m_appendToolTip != null && item.m_shared.m_appendToolTip.m_itemData.m_shared.m_foodStamina > 0f)
		});
		filteringPanel.AddFilter(new FilteringState
		{
			panel = filteringPanel,
			name = "food_eitr",
			category = "$hud_food",
			tooltip = "$item_food_eitr",
			icon = foodSprite,
			imageColor = InventoryGui.instance.m_playerGrid.m_foodEitrColor,
			unique = true,
			sort = delegate(InventoryGui.RecipeDataPair a, InventoryGui.RecipeDataPair b)
			{
				float num = b.Recipe.m_item.m_itemData.m_shared.m_appendToolTip?.m_itemData.m_shared.m_foodEitr ?? b.Recipe.m_item.m_itemData.m_shared.m_foodEitr;
				float value = a.Recipe.m_item.m_itemData.m_shared.m_appendToolTip?.m_itemData.m_shared.m_foodEitr ?? a.Recipe.m_item.m_itemData.m_shared.m_foodEitr;
				return num.CompareTo(value);
			},
			filter = (ItemDrop.ItemData item) => (item.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Consumable && item.m_shared.m_foodEitr > 0f) || (item.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Material && item.m_shared.m_appendToolTip != null && item.m_shared.m_appendToolTip.m_itemData.m_shared.m_foodEitr > 0f)
		});
	}

	private static void InitArmorCategory()
	{
		FilteringPanel filteringPanel = new FilteringPanel("Armor");
		filteringPanel.AddFilter(new FilteringState
		{
			panel = filteringPanel,
			name = "armor_helmet",
			category = "Armor",
			tooltip = "$radial_armor_utility",
			icon = GetItemIcon("HelmetBronze"),
			sort = ByArmor,
			filter = (ItemDrop.ItemData item) => item.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Helmet || item.m_shared.m_attachOverride == ItemDrop.ItemData.ItemType.Helmet
		});
		filteringPanel.AddFilter(new FilteringState
		{
			panel = filteringPanel,
			name = "armor_chest",
			category = "Armor",
			tooltip = "$radial_armor_utility",
			icon = GetItemIcon("ArmorIronChest"),
			sort = ByArmor,
			filter = (ItemDrop.ItemData item) => item.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Chest || item.m_shared.m_attachOverride == ItemDrop.ItemData.ItemType.Chest
		});
		filteringPanel.AddFilter(new FilteringState
		{
			panel = filteringPanel,
			name = "armor_legs",
			category = "Armor",
			tooltip = "$radial_armor_utility",
			icon = GetItemIcon("ArmorIronLegs"),
			sort = ByArmor,
			filter = (ItemDrop.ItemData item) => item.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Legs || item.m_shared.m_attachOverride == ItemDrop.ItemData.ItemType.Legs
		});
		filteringPanel.AddFilter(new FilteringState
		{
			panel = filteringPanel,
			name = "armor_cape",
			category = "Armor",
			tooltip = "$radial_armor_utility",
			icon = GetItemIcon("CapeDeerHide"),
			sort = SortCape,
			filter = (ItemDrop.ItemData item) => item.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Shoulder || item.m_shared.m_attachOverride == ItemDrop.ItemData.ItemType.Shoulder
		});
		filteringPanel.AddFilter(new FilteringState
		{
			panel = filteringPanel,
			name = "armor_utility",
			category = "Armor",
			tooltip = "$radial_armor_utility",
			icon = GetItemIcon("Demister"),
			sort = ByArmor,
			filter = (ItemDrop.ItemData item) => item.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Utility || item.m_shared.m_attachOverride == ItemDrop.ItemData.ItemType.Utility
		});
		filteringPanel.AddFilter(new FilteringState
		{
			panel = filteringPanel,
			name = "armor_trinket",
			category = "Armor",
			tooltip = "$radial_armor_utility",
			icon = GetItemIcon("TrinketBronzeHealth"),
			sort = ByAdrenaline,
			filter = (ItemDrop.ItemData item) => item.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Trinket || item.m_shared.m_attachOverride == ItemDrop.ItemData.ItemType.Trinket
		});
	}

	private static void InitSkillsCategory()
	{
		FilteringPanel panel = new FilteringPanel("Skills");
		Skills skills = Player.m_localPlayer.GetSkills();
		AddMelee(skills, Skills.SkillType.Swords);
		AddMelee(skills, Skills.SkillType.Knives);
		AddMelee(skills, Skills.SkillType.Clubs);
		AddMelee(skills, Skills.SkillType.Polearms);
		AddMelee(skills, Skills.SkillType.Spears);
		AddMelee(skills, Skills.SkillType.Axes);
		AddMelee(skills, Skills.SkillType.Unarmed);
		AddMelee(skills, Skills.SkillType.Pickaxes);
		panel.AddFilter(new FilteringState
		{
			panel = panel,
			name = "skill_shields",
			category = "Melee",
			tooltip = "$skill_shields",
			icon = skills.GetSkillDef(Skills.SkillType.Blocking).m_icon,
			sort = SortShield,
			filter = (ItemDrop.ItemData item) => item.m_shared.m_skillType == Skills.SkillType.Blocking
		});
		void AddMelee(Skills skills2, Skills.SkillType skill)
		{
			panel.AddFilter(new FilteringState
			{
				panel = panel,
				name = "skill_" + skill.ToString().ToLower(),
				category = "Melee",
				tooltip = "$skill_" + skill.ToString().ToLower(),
				icon = skills2.GetSkillDef(skill).m_icon,
				sort = ByTotalDamage,
				filter = (ItemDrop.ItemData item) => item.m_shared.m_skillType == skill && item.m_shared.m_attack.m_attackAnimation != "" && item.m_shared.m_damages.GetTotalDamage() > 0f
			});
		}
	}

	private static void InitBowsCategory()
	{
		FilteringPanel filteringPanel = new FilteringPanel("Bows");
		filteringPanel.AddFilter(new FilteringState
		{
			panel = filteringPanel,
			name = "skill_bows",
			category = "Bows",
			tooltip = "$skill_bows",
			icon = Player.m_localPlayer.GetSkills().GetSkillDef(Skills.SkillType.Bows).m_icon,
			sort = ByTotalDamage,
			filter = (ItemDrop.ItemData item) => item.m_shared.m_skillType == Skills.SkillType.Bows && item.m_shared.m_attack.m_attackAnimation != "" && item.m_shared.m_damages.GetTotalDamage() > 0f
		});
		filteringPanel.AddFilter(new FilteringState
		{
			panel = filteringPanel,
			name = "ammo_arrows",
			category = "Bows",
			tooltip = "$ammo_arrows",
			icon = GetItemIcon("ArrowIron"),
			sort = ByTotalDamage,
			filter = (ItemDrop.ItemData item) => item.m_shared.m_attack.m_attackAnimation == "" && item.m_shared.m_ammoType == "$ammo_arrows" && item.m_shared.m_damages.GetTotalDamage() > 0f
		});
	}

	private static void InitCrossbowsCategory()
	{
		FilteringPanel filteringPanel = new FilteringPanel("Crossbows");
		filteringPanel.AddFilter(new FilteringState
		{
			panel = filteringPanel,
			name = "skill_crossbows",
			category = "Crossbows",
			tooltip = "$skill_crossbows",
			icon = Player.m_localPlayer.GetSkills().GetSkillDef(Skills.SkillType.Crossbows).m_icon,
			sort = ByTotalDamage,
			filter = (ItemDrop.ItemData item) => item.m_shared.m_skillType == Skills.SkillType.Crossbows && item.m_shared.m_attack.m_attackAnimation != "" && item.m_shared.m_damages.GetTotalDamage() > 0f
		});
		filteringPanel.AddFilter(new FilteringState
		{
			panel = filteringPanel,
			name = "ammo_arrows",
			category = "Crossbows",
			tooltip = "$ammo_bolts",
			icon = GetItemIcon("BoltIron"),
			sort = ByTotalDamage,
			filter = (ItemDrop.ItemData item) => item.m_shared.m_attack.m_attackAnimation == "" && item.m_shared.m_ammoType == "$ammo_bolts" && item.m_shared.m_damages.GetTotalDamage() > 0f
		});
	}

	private static void InitMagicCategory()
	{
		FilteringPanel filteringPanel = new FilteringPanel("Magic");
		filteringPanel.AddFilter(new FilteringState
		{
			panel = filteringPanel,
			name = "skill_elementalmagic",
			category = "Magic",
			tooltip = "$skill_elementalmagic",
			icon = Player.m_localPlayer.GetSkills().GetSkillDef(Skills.SkillType.ElementalMagic).m_icon,
			sort = ByTotalDamage,
			filter = (ItemDrop.ItemData item) => item.m_shared.m_skillType == Skills.SkillType.ElementalMagic && item.m_shared.m_attack.m_attackAnimation != "" && item.m_shared.m_damages.GetTotalDamage() > 0f
		});
		filteringPanel.AddFilter(new FilteringState
		{
			panel = filteringPanel,
			name = "skill_bloodmagic",
			category = "Magic",
			tooltip = "$skill_bloodmagic",
			icon = Player.m_localPlayer.GetSkills().GetSkillDef(Skills.SkillType.BloodMagic).m_icon,
			sort = ByDefault,
			filter = (ItemDrop.ItemData item) => item.m_shared.m_skillType == Skills.SkillType.BloodMagic && item.m_shared.m_attack.m_attackAnimation != ""
		});
	}

	private static void InitToolsCategory()
	{
		FilteringPanel filteringPanel = new FilteringPanel("Tools");
		filteringPanel.AddFilter(new FilteringState
		{
			panel = filteringPanel,
			name = "tools_crafting",
			category = "Tools",
			tooltip = "$radial_weapons_tools",
			icon = Player.m_localPlayer.GetSkills().GetSkillDef(Skills.SkillType.Crafting).m_icon,
			sort = ByDefault,
			filter = (ItemDrop.ItemData item) => item.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Tool || item.m_shared.m_attack.m_attackAnimation == "throw_bomb" || item.m_shared.m_skillType == Skills.SkillType.Farming || item.m_shared.m_ammoType == "mead"
		});
		filteringPanel.AddFilter(new FilteringState
		{
			panel = filteringPanel,
			name = "tools_consumables",
			category = "Tools",
			tooltip = "$radial_consumables",
			icon = GetItemIcon("MeadBaseTasty"),
			sort = ByDefault,
			filter = (ItemDrop.ItemData item) => (item.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Consumable && item.m_shared.m_consumeStatusEffect != null) || (item.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Material && item.m_shared.m_consumeStatusEffect != null)
		});
		filteringPanel.AddFilter(new FilteringState
		{
			panel = filteringPanel,
			name = "tools_material",
			category = "Tools",
			tooltip = "$skill_crafting",
			icon = GetItemIcon("Bronze"),
			sort = ByDefault,
			filter = (ItemDrop.ItemData item) => (item.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Material && item.m_shared.m_appendToolTip == null && item.m_shared.m_consumeStatusEffect == null && !item.m_shared.m_name.StartsWith("$jc_")) || item.m_shared.m_itemType == ItemDrop.ItemData.ItemType.AmmoNonEquipable
		});
		filteringPanel.AddFilter(new FilteringState
		{
			panel = filteringPanel,
			name = "skill_fishing",
			category = "Tools",
			tooltip = "$skill_fishing",
			icon = GetItemIcon("FishingRod"),
			sort = ByDefault,
			filter = (ItemDrop.ItemData item) => item.m_shared.m_skillType == Skills.SkillType.Fishing || item.m_shared.m_name == "$item_helmet_fishinghat" || item.m_shared.m_ammoType == "$item_fishingbait"
		});
		filteringPanel.AddFilter(new FilteringState
		{
			panel = filteringPanel,
			name = "tools_misc",
			category = "Tools",
			tooltip = "$hud_misc",
			icon = GetItemIcon("BoneFragments"),
			sort = ByDefault,
			filter = (ItemDrop.ItemData item) => tempUnfitItems.Contains(item.m_shared.m_name) || ((item.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Misc || item.m_shared.m_attachOverride == ItemDrop.ItemData.ItemType.Misc || item.m_shared.m_itemType > (ItemDrop.ItemData.ItemType)25) && !item.m_shared.m_name.StartsWith("$jc_"))
		});
		if (DisplayModule.Jewelcrafting)
		{
			filteringPanel.AddFilter(new FilteringState
			{
				panel = filteringPanel,
				name = "tools_jewelcrafting",
				category = "Tools",
				tooltip = "$jc_jewelcrafting_skill_name",
				icon = (DisplayModule.GetJewelcraftingIcon() ?? GetItemIcon("GemstoneRed")),
				sort = ByName,
				filter = (ItemDrop.ItemData item) => item.m_shared.m_itemType != ItemDrop.ItemData.ItemType.Utility && item.m_shared.m_name.StartsWith("$jc_")
			});
		}
	}

	private static int ByAdrenaline(InventoryGui.RecipeDataPair a, InventoryGui.RecipeDataPair b)
	{
		int num = b.Recipe.m_item.m_itemData.m_shared.m_maxAdrenaline.CompareTo(a.Recipe.m_item.m_itemData.m_shared.m_maxAdrenaline);
		if (num == 0)
		{
			num = ByName(a, b);
		}
		return num;
	}

	private static int SortCape(InventoryGui.RecipeDataPair a, InventoryGui.RecipeDataPair b)
	{
		int num = ByArmor(a, b);
		if (num == 0)
		{
			num = b.Recipe.m_item.m_itemData.GetMaxDurability().CompareTo(a.Recipe.m_item.m_itemData.GetMaxDurability());
		}
		if (num == 0)
		{
			num = ByName(a, b);
		}
		return num;
	}

	private static int SortShield(InventoryGui.RecipeDataPair a, InventoryGui.RecipeDataPair b)
	{
		int num = b.Recipe.m_item.m_itemData.GetBaseBlockPower().CompareTo(a.Recipe.m_item.m_itemData.GetBaseBlockPower());
		if (num == 0)
		{
			num = b.Recipe.m_item.m_itemData.m_shared.m_timedBlockBonus.CompareTo(a.Recipe.m_item.m_itemData.m_shared.m_timedBlockBonus);
		}
		if (num == 0)
		{
			num = ByName(a, b);
		}
		return num;
	}

	private static int ByArmor(InventoryGui.RecipeDataPair a, InventoryGui.RecipeDataPair b)
	{
		int num = b.Recipe.m_item.m_itemData.GetArmor().CompareTo(a.Recipe.m_item.m_itemData.GetArmor());
		if (num == 0)
		{
			num = b.Recipe.m_item.m_itemData.GetMaxDurability().CompareTo(a.Recipe.m_item.m_itemData.GetMaxDurability());
		}
		if (num == 0)
		{
			num = ByName(a, b);
		}
		return num;
	}

	private static int ByTotalDamage(InventoryGui.RecipeDataPair a, InventoryGui.RecipeDataPair b)
	{
		return b.Recipe.m_item.m_itemData.m_shared.m_damages.GetTotalDamage().CompareTo(a.Recipe.m_item.m_itemData.m_shared.m_damages.GetTotalDamage());
	}

	private static int ByName(InventoryGui.RecipeDataPair a, InventoryGui.RecipeDataPair b)
	{
		return Localization.instance.Localize(a.Recipe.m_item.m_itemData.m_shared.m_name).CompareTo(Localization.instance.Localize(b.Recipe.m_item.m_itemData.m_shared.m_name));
	}

	private static int ByDefault(InventoryGui.RecipeDataPair a, InventoryGui.RecipeDataPair b)
	{
		int num = a.Recipe.m_listSortWeight.CompareTo(b.Recipe.m_listSortWeight);
		if (num == 0)
		{
			num = b.Recipe.m_item.m_itemData.m_shared.m_itemType.CompareTo(a.Recipe.m_item.m_itemData.m_shared.m_itemType);
		}
		if (num == 0)
		{
			num = ByName(a, b);
		}
		return num;
	}

	internal static void FilterRecipes(List<Recipe> recipes, bool inCraftTab, bool inUpradeTab)
	{
		tempEnabledStates.Clear();
		int height = 0;
		foreach (FilteringPanel panel in panels)
		{
			int currentPosition = 0;
			panel.enabled = false;
			panel.enabledFilters = 0;
			if (IsCraftingFilterEnabled)
			{
				foreach (FilteringState state in panel.filters)
				{
					if (inCraftTab)
					{
						state.selectable = recipes.Any((Recipe recipe) => state.IsSelectable(recipe.m_item.m_itemData));
					}
					else if (inUpradeTab)
					{
						state.selectable = recipes.Any((Recipe recipe) => state.IsSelectable(recipe.m_item.m_itemData) && recipe.m_item.m_itemData.m_shared.m_maxQuality > 1 && Player.m_localPlayer.GetInventory().GetItem(recipe.m_item.m_itemData.m_shared.m_name) != null);
					}
					else
					{
						state.selectable = false;
					}
					state.enabled = state.enabled && state.selectable;
					state.UpdateSelectable();
					if (state.enabled)
					{
						tempEnabledStates.Add(state);
					}
					state.UpdatePosition(ref currentPosition);
					if (state.selectable)
					{
						panel.enabledFilters++;
						panel.enabled = true;
					}
				}
			}
			if (panel.enabled)
			{
				panel.UpdatePosition(ref height);
			}
			panel.UpdateVisibility();
		}
		tempUnfitItems.Clear();
		tempUnfitItems.AddRange(from rec in recipes
			where !filteringStates.Any((FilteringState fs) => fs.IsSelectable(rec.m_item.m_itemData))
			select rec.m_item.m_itemData.m_shared.m_name);
		if (tempEnabledStates.Count <= 0)
		{
			return;
		}
		recipes.RemoveAll(delegate(Recipe recipe)
		{
			bool flag = false;
			foreach (FilteringState tempEnabledState in tempEnabledStates)
			{
				if (tempEnabledState.filter(recipe.m_item.m_itemData))
				{
					flag = true;
					break;
				}
			}
			return !flag;
		});
	}

	internal static void SortRecipes()
	{
		if (tempEnabledStates.Count == 0)
		{
			return;
		}
		InventoryGui.instance.m_availableRecipes.Sort(delegate(InventoryGui.RecipeDataPair a, InventoryGui.RecipeDataPair b)
		{
			foreach (FilteringState tempEnabledState in tempEnabledStates)
			{
				int num = tempEnabledState.sort(a, b);
				if (num != 0)
				{
					return num;
				}
			}
			return 0;
		});
		if (DisplayModule.craftingCraftableFirst.Value)
		{
			PutCraftableRecipesFirst();
		}
		SortAvailableRecipes();
	}

	private static void PutCraftableRecipesFirst()
	{
		List<InventoryGui.RecipeDataPair> availableRecipes = InventoryGui.instance.m_availableRecipes;
		List<InventoryGui.RecipeDataPair> list = availableRecipes.Where((InventoryGui.RecipeDataPair pair) => pair.CanCraft).ToList();
		if (list.Count != 0 && list.Count != availableRecipes.Count)
		{
			list.AddRange(availableRecipes.Where((InventoryGui.RecipeDataPair pair) => !pair.CanCraft));
			availableRecipes.Clear();
			availableRecipes.AddRange(list);
		}
	}

	public static void SortAvailableRecipes()
	{
		for (int i = 0; i < InventoryGui.instance.m_availableRecipes.Count; i++)
		{
			if (InventoryGui.instance.m_availableRecipes[i].InterfaceElement?.transform is RectTransform rectTransform)
			{
				rectTransform.anchoredPosition = new Vector2(0f, (float)i * (0f - InventoryGui.instance.m_recipeListSpace));
			}
		}
	}

	private static Sprite GetItemIcon(string prefabName)
	{
		return ObjectDB.instance?.GetItemPrefab(prefabName)?.GetComponent<ItemDrop>()?.m_itemData?.GetIcon();
	}

	internal static void ClearPanels()
	{
		panels.Do(delegate(FilteringPanel panel)
		{
			panel.ClearPanel();
		});
	}

	public static void CheckPanels()
	{
		InitSortingPanel();
		UpdateVisibility();
	}
}
