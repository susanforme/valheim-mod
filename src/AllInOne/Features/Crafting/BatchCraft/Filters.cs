// Adapted from Azumatt AAA_Crafting 2.1.12. See Modules.md for provenance.
using System;
using System.Collections.Generic;
using System.Linq;
using AzuAntiArthriticCrafting.Handlers;
using AzuAntiArthriticCrafting.RecipeTracking.Favoriting;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AzuAntiArthriticCrafting.Patches.Filtering
{
	public static class AdvancedFiltersOverlay
	{
		private static RectTransform _overlayRT;

		private static RectTransform _viewportRT;

		private static RectTransform _columnsRT;

		private static RectTransform _listColRT;

		private static RectTransform _sideColRT;

		private static RectTransform _topBarRT;

		private static GameObject _recipesGO;

		private static bool _built;

		private const float TopBarH = 36f;

		private const float Pad = 6f;

		private static readonly Dictionary<string, int> _sel = new Dictionary<string, int>();

		private static (string key, string[] opts)[] _defs;

		private static readonly Dictionary<string, TMP_Text> _headerLabels = new Dictionary<string, TMP_Text>();

		private static readonly Dictionary<string, (string topic, string text)> _headerTips = new Dictionary<string, (string, string)>
		{
			["$aaa_itemtype_button"] = ("$aaa_itemtype_button", "$aaa_itemtype_button_hover"),
			["$aaa_station_button"] = (Loc.T("Filters.Required_Station"), "$aaa_station_button_hover"),
			["$aaa_stationlevel_button"] = ("$aaa_stationlevel_button_required", "$aaa_stationlevel_button_hover"),
			["$item_armor"] = ("$aaa_armor_button_sort", "$aaa_armor_button_hover"),
			["$settings_block"] = ("$aaa_blockpower_button_sort", "$aaa_blockpower_button_hover"),
			["$inventory_damage"] = ("$aaa_damage_button", "$aaa_damage_button_hover"),
			["$aaa_foodstats_button"] = ("$aaa_foodstats_button", "$aaa_foodstats_button_hover")
		};

		public static bool IsOpen
		{
			get
			{
				if (_built)
				{
					return _overlayRT.gameObject.activeSelf;
				}
				return false;
			}
		}

		public static void Init(InventoryGui gui)
		{
			if (!_built && !(gui == null))
			{
				BuildDefs();
				_overlayRT = new GameObject("AAA_AdvancedFiltersOverlay", typeof(RectTransform)).GetComponent<RectTransform>();
				_overlayRT.SetParent(gui.m_crafting.transform, worldPositionStays: false);
				_overlayRT.gameObject.AddComponent<Canvas>().overrideSorting = true;
				_overlayRT.GetComponent<Canvas>().sortingOrder = 2000;
				_overlayRT.gameObject.AddComponent<GraphicRaycaster>();
				GameObject gameObject = new GameObject("Bg", typeof(RectTransform), typeof(Image));
				RectTransform obj = (RectTransform)gameObject.transform;
				obj.SetParent(_overlayRT, worldPositionStays: false);
				obj.anchorMin = Vector2.zero;
				obj.anchorMax = Vector2.one;
				obj.offsetMin = Vector2.zero;
				obj.offsetMax = Vector2.zero;
				Image component = gameObject.GetComponent<Image>();
				component.color = new Color(0f, 0f, 0f, 0.8f);
				component.raycastTarget = true;
				_viewportRT = (RectTransform)new GameObject("Viewport", typeof(RectTransform), typeof(RectMask2D)).transform;
				_viewportRT.SetParent(_overlayRT, worldPositionStays: false);
				_viewportRT.anchorMin = Vector2.zero;
				_viewportRT.anchorMax = Vector2.one;
				_viewportRT.offsetMin = new Vector2(6f, 6f);
				_viewportRT.offsetMax = new Vector2(-6f, -6f);
				GameObject gameObject2 = new GameObject("Columns", typeof(RectTransform), typeof(HorizontalLayoutGroup));
				_columnsRT = (RectTransform)gameObject2.transform;
				_columnsRT.SetParent(_viewportRT, worldPositionStays: false);
				_columnsRT.anchorMin = new Vector2(0f, 0f);
				_columnsRT.anchorMax = new Vector2(1f, 1f);
				_columnsRT.pivot = new Vector2(0.5f, 1f);
				_columnsRT.offsetMin = new Vector2(8f, 8f);
				_columnsRT.offsetMax = new Vector2(-8f, -50f);
				HorizontalLayoutGroup component2 = gameObject2.GetComponent<HorizontalLayoutGroup>();
				component2.spacing = 10f;
				component2.padding = new RectOffset(0, 0, 0, 0);
				component2.childControlWidth = true;
				component2.childControlHeight = true;
				component2.childForceExpandWidth = true;
				component2.childForceExpandHeight = false;
				GameObject gameObject3 = new GameObject("LeftScroll", typeof(RectTransform), typeof(ScrollRect));
				RectTransform rectTransform = (RectTransform)gameObject3.transform;
				rectTransform.SetParent(_columnsRT, worldPositionStays: false);
				LayoutElement layoutElement = gameObject3.AddComponent<LayoutElement>();
				layoutElement.minWidth = 100f;
				layoutElement.flexibleWidth = 1f;
				layoutElement.flexibleHeight = 1f;
				GameObject gameObject4 = new GameObject("LeftViewport", typeof(RectTransform), typeof(RectMask2D), typeof(Image));
				RectTransform rectTransform2 = (RectTransform)gameObject4.transform;
				rectTransform2.SetParent(rectTransform, worldPositionStays: false);
				rectTransform2.anchorMin = Vector2.zero;
				rectTransform2.anchorMax = Vector2.one;
				rectTransform2.offsetMin = Vector2.zero;
				rectTransform2.offsetMax = Vector2.zero;
				Image component3 = gameObject4.GetComponent<Image>();
				component3.color = new Color(0.1f, 0.1f, 0.1f, 0f);
				component3.raycastTarget = true;
				GameObject gameObject5 = new GameObject("ListCol", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
				_listColRT = (RectTransform)gameObject5.transform;
				_listColRT.SetParent(rectTransform2, worldPositionStays: false);
				_listColRT.anchorMin = new Vector2(0f, 1f);
				_listColRT.anchorMax = new Vector2(1f, 1f);
				_listColRT.pivot = new Vector2(0.5f, 1f);
				_listColRT.offsetMin = Vector2.zero;
				_listColRT.offsetMax = Vector2.zero;
				VerticalLayoutGroup component4 = gameObject5.GetComponent<VerticalLayoutGroup>();
				component4.spacing = 6f;
				component4.childControlWidth = true;
				component4.childControlHeight = true;
				component4.childForceExpandWidth = true;
				component4.childForceExpandHeight = false;
				ContentSizeFitter component5 = gameObject5.GetComponent<ContentSizeFitter>();
				component5.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
				component5.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
				ScrollRect component6 = gameObject3.GetComponent<ScrollRect>();
				component6.viewport = rectTransform2;
				component6.content = _listColRT;
				component6.horizontal = false;
				component6.vertical = true;
				component6.movementType = ScrollRect.MovementType.Clamped;
				component6.scrollSensitivity = 800f;
				BuildHeader(gui);
				BuildGroups(gui);
				BuildHeaderButtons(gui);
				LayoutRebuilder.ForceRebuildLayoutImmediate(_columnsRT);
				_overlayRT.gameObject.SetActive(value: false);
				_built = true;
			}
		}

		private static void SyncToRecipeList()
		{
			InventoryGui instance = InventoryGui.instance;
			if ((bool)instance && (bool)instance.m_recipeListRoot)
			{
				RectTransform rectTransform = instance.m_recipeListRoot.parent as RectTransform;
				if ((bool)rectTransform)
				{
					_overlayRT.SetParent(rectTransform, worldPositionStays: false);
					_overlayRT.anchorMin = Vector2.zero;
					_overlayRT.anchorMax = Vector2.one;
					_overlayRT.pivot = new Vector2(0.5f, 0.5f);
					_overlayRT.offsetMin = Vector2.zero;
					_overlayRT.offsetMax = Vector2.zero;
					_overlayRT.SetAsLastSibling();
				}
			}
		}

		private static void BuildDefs()
		{
			_defs = new(string, string[])[7]
			{
				("$aaa_itemtype_button", new string[1] { "$radial_all" }.Concat(Enum.GetNames(typeof(ItemDrop.ItemData.ItemType))).ToArray()),
				("$aaa_station_button", new string[1] { "$aaa_any_button" }.Concat(from p in ZNetScene.instance.m_prefabs
					where (bool)p && (bool)p.GetComponent<CraftingStation>()
					select Localization.instance.Localize(p.GetComponent<CraftingStation>().m_name)).ToArray()),
				("$aaa_stationlevel_button", new string[4] { "$aaa_any_button", "1-2", "3-4", "5+" }),
				("$item_armor", new string[3] { "$aaa_any_button", "$aaa_button_sort_highlow", "$aaa_button_sort_lowhigh" }),
				("$settings_block", new string[3] { "$aaa_any_button", "$aaa_button_sort_highlow", "$aaa_button_sort_lowhigh" }),
				("$inventory_damage", new string[9] { "$radial_all", "$inventory_blunt", "$inventory_slash", "$inventory_pierce", "$inventory_fire", "$inventory_frost", "$inventory_lightning", "$inventory_poison", "$inventory_spirit" }),
				("$aaa_foodstats_button", new string[4] { "$radial_all", "$item_food_health", "$item_food_stamina", "$item_food_eitr" })
			};
			(string, string[])[] defs = _defs;
			for (int num = 0; num < defs.Length; num++)
			{
				string item = defs[num].Item1;
				_sel[item] = 0;
			}
		}

		private static RectTransform MakeRow(InventoryGui gui, string label, bool big = false, RectTransform parent = null, float height = 34f, bool dim = false)
		{
			GameObject gameObject = UnityEngine.Object.Instantiate(gui.m_craftButton.gameObject);
			gameObject.name = "Row_" + label;
			RectTransform rectTransform = (RectTransform)gameObject.transform;
			rectTransform.SetParent(parent ? parent : _listColRT, worldPositionStays: false);
			StretchFullWidth(rectTransform, height);
			ContentSizeFitter[] components = gameObject.GetComponents<ContentSizeFitter>();
			for (int i = 0; i < components.Length; i++)
			{
				UnityEngine.Object.DestroyImmediate(components[i]);
			}
			Image component = gameObject.GetComponent<Image>();
			if ((bool)component)
			{
				component.type = Image.Type.Sliced;
				if (dim)
				{
					component.color = new Color(component.color.r, component.color.g, component.color.b, component.color.a * 0.65f);
				}
			}
			TMP_Text componentInChildren = gameObject.GetComponentInChildren<TMP_Text>(includeInactive: true);
			componentInChildren.enableAutoSizing = true;
			componentInChildren.fontSizeMin = (dim ? 10 : 12);
			componentInChildren.fontSizeMax = (dim ? 22 : 30);
			componentInChildren.alignment = TextAlignmentOptions.MidlineLeft;
			componentInChildren.margin = new Vector4(12f, 4f, 12f, 4f);
			componentInChildren.overflowMode = TextOverflowModes.Overflow;
			componentInChildren.text = label;
			componentInChildren.fontStyle = (big ? FontStyles.Bold : FontStyles.Normal);
			RectTransform obj = (RectTransform)componentInChildren.transform;
			obj.anchorMin = Vector2.zero;
			obj.anchorMax = Vector2.one;
			obj.offsetMin = new Vector2(12f, 4f);
			obj.offsetMax = new Vector2(-12f, -4f);
			gameObject.GetComponent<Button>().navigation = new Navigation
			{
				mode = Navigation.Mode.None
			};
			return rectTransform;
		}

		private static Button MakeOption(InventoryGui gui, RectTransform parent, string text, Action onClick)
		{
			Button component = MakeRow(gui, text, big: false, parent, 28f, dim: true).GetComponent<Button>();
			component.onClick.RemoveAllListeners();
			component.onClick.AddListener(delegate
			{
				onClick();
			});
			return component;
		}

		private static Button MakeSideButton(InventoryGui gui, string text, Action onClick)
		{
			GameObject gameObject = UnityEngine.Object.Instantiate(gui.m_craftButton.gameObject);
			gameObject.name = "Side_" + text;
			RectTransform rectTransform = (RectTransform)gameObject.transform;
			rectTransform.SetParent(_topBarRT, worldPositionStays: false);
			LayoutElement[] components = gameObject.GetComponents<LayoutElement>();
			for (int i = 0; i < components.Length; i++)
			{
				UnityEngine.Object.DestroyImmediate(components[i]);
			}
			Transform transform = gameObject.transform.Find("gamepad_hint");
			if ((bool)transform)
			{
				UnityEngine.Object.DestroyImmediate(transform.gameObject);
			}
			Vector2 vector = (rectTransform.pivot = new Vector2(0.5f, 0.5f));
			Vector2 anchorMin = (rectTransform.anchorMax = vector);
			rectTransform.anchorMin = anchorMin;
			rectTransform.sizeDelta = new Vector2(0f, 30f);
			LayoutElement layoutElement = gameObject.AddComponent<LayoutElement>();
			layoutElement.minHeight = 30f;
			layoutElement.preferredHeight = 30f;
			layoutElement.flexibleHeight = 0f;
			layoutElement.flexibleWidth = 1f;
			Image component = gameObject.GetComponent<Image>();
			if ((bool)component)
			{
				component.type = Image.Type.Sliced;
			}
			TextMeshProUGUI textMeshProUGUI = gameObject.GetComponentInChildren<TextMeshProUGUI>(includeInactive: true);
			if (!textMeshProUGUI)
			{
				GameObject gameObject2 = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
				gameObject2.transform.SetParent(gameObject.transform, worldPositionStays: false);
				textMeshProUGUI = gameObject2.GetComponent<TextMeshProUGUI>();
				textMeshProUGUI.font = InventoryGui.instance.m_recipeName.font;
			}
			RectTransform obj = (RectTransform)textMeshProUGUI.transform;
			obj.anchorMin = Vector2.zero;
			obj.anchorMax = Vector2.one;
			obj.offsetMin = new Vector2(10f, 4f);
			obj.offsetMax = new Vector2(-10f, -4f);
			textMeshProUGUI.enableAutoSizing = true;
			textMeshProUGUI.fontSizeMin = 12f;
			textMeshProUGUI.fontSizeMax = 22f;
			textMeshProUGUI.overflowMode = TextOverflowModes.Ellipsis;
			textMeshProUGUI.alignment = TextAlignmentOptions.Midline;
			textMeshProUGUI.text = text;
			Button component2 = gameObject.GetComponent<Button>();
			component2.onClick.RemoveAllListeners();
			component2.onClick.AddListener(delegate
			{
				onClick();
			});
			component2.navigation = new Navigation
			{
				mode = Navigation.Mode.None
			};
			return component2;
		}

		private static void StretchFullWidth(RectTransform rt, float height)
		{
			rt.localScale = Vector3.one;
			rt.anchorMin = new Vector2(0f, 0.5f);
			rt.anchorMax = new Vector2(1f, 0.5f);
			rt.pivot = new Vector2(0.5f, 0.5f);
			rt.anchoredPosition = Vector2.zero;
			rt.sizeDelta = new Vector2(0f, height);
			LayoutElement layoutElement = rt.GetComponent<LayoutElement>();
			if (!layoutElement)
			{
				layoutElement = rt.gameObject.AddComponent<LayoutElement>();
			}
			layoutElement.minHeight = height;
			layoutElement.preferredHeight = height;
			layoutElement.flexibleWidth = 1f;
		}

		private static void BuildHeader(InventoryGui gui)
		{
			GameObject gameObject = new GameObject("TopBar", typeof(RectTransform), typeof(HorizontalLayoutGroup));
			_topBarRT = (RectTransform)gameObject.transform;
			_topBarRT.SetParent(_viewportRT, worldPositionStays: false);
			_topBarRT.anchorMin = new Vector2(0f, 1f);
			_topBarRT.anchorMax = new Vector2(1f, 1f);
			_topBarRT.pivot = new Vector2(0.5f, 1f);
			_topBarRT.sizeDelta = new Vector2(0f, 36f);
			HorizontalLayoutGroup component = gameObject.GetComponent<HorizontalLayoutGroup>();
			component.childControlWidth = true;
			component.childControlHeight = true;
			component.childForceExpandWidth = true;
			component.childForceExpandHeight = false;
			component.spacing = 6f;
			component.padding = new RectOffset(8, 8, 4, 4);
			_columnsRT.offsetMin = new Vector2(_columnsRT.offsetMin.x, 42f);
		}

		private static void BuildGroups(InventoryGui gui)
		{
			(string, string[])[] defs = _defs;
			for (int i = 0; i < defs.Length; i++)
			{
				(string, string[]) tuple = defs[i];
				string key = tuple.Item1;
				string[] opts = tuple.Item2;
				RectTransform row = MakeRow(gui, string.Empty, big: true);
				Button component = row.GetComponent<Button>();
				TMP_Text componentInChildren = row.GetComponentInChildren<TMP_Text>(includeInactive: true);
				componentInChildren.text = Localization.instance.Localize(key + ": <color=#d3d3d3>" + opts[_sel[key]] + "</color>");
				_headerLabels[key] = componentInChildren;
				AttachHeaderTooltip(gui, row, key);
				GameObject dd = new GameObject(key + "_Dropdown", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter), typeof(Image));
				RectTransform ddRT = (RectTransform)dd.transform;
				ddRT.SetParent(_listColRT, worldPositionStays: false);
				ddRT.gameObject.SetActive(value: false);
				ddRT.anchorMin = new Vector2(0f, 0.5f);
				ddRT.anchorMax = new Vector2(1f, 0.5f);
				ddRT.pivot = new Vector2(0.5f, 0.5f);
				ddRT.sizeDelta = new Vector2(0f, 0f);
				ContentSizeFitter component2 = dd.GetComponent<ContentSizeFitter>();
				component2.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
				component2.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
				VerticalLayoutGroup component3 = dd.GetComponent<VerticalLayoutGroup>();
				component3.spacing = 4f;
				component3.childControlWidth = true;
				component3.childControlHeight = true;
				component3.childForceExpandWidth = true;
				component3.childForceExpandHeight = false;
				component3.padding = new RectOffset(8, 8, 6, 6);
				Image component4 = dd.GetComponent<Image>();
				component4.type = Image.Type.Sliced;
				component4.sprite = gui.m_craftButton.GetComponent<Image>()?.sprite;
				component4.color = new Color(0f, 0f, 0f, 0.2f);
				component.onClick.AddListener(delegate
				{
					for (int j = 0; j < _listColRT.childCount; j++)
					{
						Transform child = _listColRT.GetChild(j);
						if (child.name.EndsWith("_Dropdown") && child.gameObject != dd)
						{
							child.gameObject.SetActive(value: false);
						}
					}
					ddRT.gameObject.SetActive(!ddRT.gameObject.activeSelf);
					LayoutRebuilder.ForceRebuildLayoutImmediate(_listColRT);
				});
				for (int num = 0; num < opts.Length; num++)
				{
					int idx = num;
					MakeOption(gui, ddRT, opts[num], delegate
					{
						_sel[key] = idx;
						row.GetComponentInChildren<TMP_Text>().text = Localization.instance.Localize(key + ": <color=#d3d3d3>" + opts[idx] + "</color>");
						ddRT.gameObject.SetActive(value: false);
						RecipeListPerfCache.Invalidate();
						PaginatorPatches.CraftingWindowPage = 1;
						InventoryGui.instance?.UpdateCraftingPanel(false);
					});
				}
			}
		}

		private static void BuildHeaderButtons(InventoryGui gui)
		{
			MakeSideButton(gui, "$aaa_reset_button", delegate
			{
				(string, string[])[] defs = _defs;
				for (int i = 0; i < defs.Length; i++)
				{
					string item = defs[i].Item1;
					_sel[item] = 0;
				}
				CloseAllDropdowns();
				RefreshHeaderLabels();
				PaginatorPatches.CraftingWindowPage = 1;
				InventoryGui.instance.UpdateCraftingPanel(false);
			});
			MakeSideButton(gui, "$aaa_confirm_button", HideAfterConfirm);
		}

		private static void CloseAllDropdowns()
		{
			if (!_listColRT)
			{
				return;
			}
			for (int i = 0; i < _listColRT.childCount; i++)
			{
				Transform child = _listColRT.GetChild(i);
				if (child.name.EndsWith("_Dropdown"))
				{
					child.gameObject.SetActive(value: false);
				}
			}
		}

		private static void RefreshHeaderLabels()
		{
			if (_headerLabels.Count == 0)
			{
				return;
			}
			(string, string[])[] defs = _defs;
			for (int i = 0; i < defs.Length; i++)
			{
				var (text, array) = defs[i];
				if (_headerLabels.TryGetValue(text, out TMP_Text value) && (bool)value)
				{
					value.text = Localization.instance.Localize(text + ": <color=#d3d3d3>" + array[_sel[text]] + "</color>");
				}
			}
		}

		public static void Show()
		{
			if (_built)
			{
				SyncToRecipeList();
				RectTransform recipeListRoot = InventoryGui.instance.m_recipeListRoot;
				_recipesGO = (recipeListRoot ? recipeListRoot.gameObject : null);
				if ((bool)_recipesGO)
				{
					_recipesGO.SetActive(value: false);
				}
				CloseAllDropdowns();
				_overlayRT.gameObject.SetActive(value: true);
				_overlayRT.SetAsLastSibling();
			}
		}

		public static void Hide()
		{
			if (_built)
			{
				_overlayRT.gameObject.SetActive(value: false);
				CloseAllDropdowns();
				if ((bool)_recipesGO)
				{
					_recipesGO.SetActive(value: true);
				}
			}
		}

		public static void HideAfterConfirm()
		{
			FavoriteManager.advancedFiltersButton.onClick.Invoke();
		}

		public static void Toggle()
		{
			if (_built)
			{
				if (IsOpen)
				{
					Hide();
				}
				else
				{
					Show();
				}
			}
		}

		public static void Reset()
		{
			try
			{
				if ((bool)_overlayRT)
				{
					UnityEngine.Object.Destroy(_overlayRT.gameObject);
				}
			}
			catch
			{
			}
			_overlayRT = (_viewportRT = (_columnsRT = (_listColRT = (_sideColRT = (_topBarRT = null)))));

			_recipesGO = null;
			_built = false;
			_sel.Clear();
			_headerLabels.Clear();
		}

		public static void Apply(ref List<InventoryGui.RecipeDataPair> pairs)
		{
			if (!_built || !_sel.Values.Any((int v) => v > 0))
			{
				return;
			}
			bool num = ((bool)Player.m_localPlayer && Player.m_localPlayer.NoCostCheat()) || ZoneSystem.instance.GetGlobalKey(GlobalKeys.NoCraftCost);
			if (_sel["$aaa_itemtype_button"] > 0)
			{
				ItemDrop.ItemData.ItemType[] array = Enum.GetValues(typeof(ItemDrop.ItemData.ItemType)).Cast<ItemDrop.ItemData.ItemType>().ToArray();
				ItemDrop.ItemData.ItemType want = array[_sel["$aaa_itemtype_button"] - 1];
				pairs = pairs.Where((InventoryGui.RecipeDataPair p) => p.Recipe.m_item.m_itemData.m_shared.m_itemType == want).ToList();
			}
			if (num)
			{
				if (_sel["$aaa_station_button"] > 0)
				{
					string[] array2 = (from x in ZNetScene.instance.m_prefabs
						where (bool)x && x.GetComponent<CraftingStation>() != null
						select Localization.instance.Localize(x.GetComponent<CraftingStation>().m_name)).ToArray();
					string want2 = array2[_sel["$aaa_station_button"] - 1];
					pairs = pairs.Where(delegate(InventoryGui.RecipeDataPair p)
					{
						Recipe recipe = p.Recipe;
						string obj = (recipe.m_craftingStation ? Localization.instance.Localize(recipe.m_craftingStation.m_name) : "");
						string text = (recipe.m_repairStation ? Localization.instance.Localize(recipe.m_repairStation.m_name) : "");
						return obj == want2 || text == want2;
					}).ToList();
				}
				if (_sel["$aaa_stationlevel_button"] > 0)
				{
					int sl = _sel["$aaa_stationlevel_button"];
					pairs = pairs.Where(delegate(InventoryGui.RecipeDataPair p)
					{
						int requiredStationLevel = p.Recipe.GetRequiredStationLevel(1);
						return (sl == 1 && requiredStationLevel <= 2) || (sl == 2 && requiredStationLevel >= 3 && requiredStationLevel <= 4) || (sl == 3 && requiredStationLevel >= 5);
					}).ToList();
				}
			}
			if (_sel["$item_armor"] > 0)
			{
				bool highest = _sel["$item_armor"] == 1;
				pairs = (from p in pairs
					where !p.Recipe.m_item.m_itemData.IsWeapon() && p.Recipe.m_item.m_itemData.GetArmor() > 0f
					orderby p.Recipe.m_item.m_itemData.GetArmor() * (float)((!highest) ? 1 : (-1))
					select p).ToList();
			}
			if (_sel["$settings_block"] > 0)
			{
				bool highest2 = _sel["$settings_block"] == 1;
				pairs = (from p in pairs
					where p.Recipe.m_item.m_itemData.m_shared.m_blockPower > 0f
					orderby p.Recipe.m_item.m_itemData.m_shared.m_blockPower * (float)((!highest2) ? 1 : (-1))
					select p).ToList();
			}
			if (_sel["$inventory_damage"] > 0)
			{
				string[] array3 = new string[8] { "m_blunt", "m_slash", "m_pierce", "m_fire", "m_frost", "m_lightning", "m_poison", "m_spirit" };
				string field = array3[_sel["$inventory_damage"] - 1];
				pairs = pairs.Where(delegate(InventoryGui.RecipeDataPair p)
				{
					HitData.DamageTypes damages = p.Recipe.m_item.m_itemData.m_shared.m_damages;
					return (float)typeof(HitData.DamageTypes).GetField(field).GetValue(damages) > 0f;
				}).ToList();
			}
			if (_sel["$aaa_foodstats_button"] > 0)
			{
				Func<InventoryGui.RecipeDataPair, float> selector = _sel["$aaa_foodstats_button"] switch
				{
					1 => (InventoryGui.RecipeDataPair r) => r.Recipe.m_item.m_itemData.m_shared.m_food,
					2 => (InventoryGui.RecipeDataPair r) => r.Recipe.m_item.m_itemData.m_shared.m_foodStamina,
					3 => (InventoryGui.RecipeDataPair r) => r.Recipe.m_item.m_itemData.m_shared.m_foodEitr,
					_ => (InventoryGui.RecipeDataPair _) => 0f,
				};
				pairs = pairs.Where((InventoryGui.RecipeDataPair p) => p.Recipe.m_item.m_itemData.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Consumable && selector(p) > 0f).OrderByDescending(selector).ToList();
			}
		}

		private static void AttachHeaderTooltip(InventoryGui gui, RectTransform row, string key)
		{
			if ((bool)row)
			{
				if (!row.TryGetComponent<Selectable>(out var _))
				{
					row.gameObject.AddComponent<Button>();
				}
				RecipeHoverTooltip recipeHoverTooltip = row.GetComponent<RecipeHoverTooltip>() ?? row.gameObject.AddComponent<RecipeHoverTooltip>();
				GameObject gameObject = gui?.m_containerGrid?.m_elementPrefab?.GetComponent<UITooltip>()?.m_tooltipPrefab;
				if (gameObject != null)
				{
					recipeHoverTooltip.m_tooltipPrefab = gameObject;
				}
				if (_headerTips.TryGetValue(key, out (string, string) value))
				{
					(recipeHoverTooltip.m_topic, recipeHoverTooltip.m_text) = value;
				}
				else
				{
					recipeHoverTooltip.m_topic = key;
					recipeHoverTooltip.m_text = "$aaa_advancedfilter";
				}
				recipeHoverTooltip.m_anchor = row;
				recipeHoverTooltip.m_fixedPosition = Vector2.zero;
			}
		}
	}
	[Flags]
	public enum ItemTypeMask
	{
		None = 0,
		Undefined = 1,
		Ammo = 2,
		Weapon = 4,
		Food = 8,
		Armor = 0x10,
		Tools = 0x20,
		Bow = 0x40,
		Shield = 0x80,
		Potion = 0x100,
		Material = 0x200,
		All = 0x3FF
	}
	public static class FilterManager
	{
		public static ItemTypeMask ActiveMask = ItemTypeMask.All;

		public static bool IsAllowed(ItemTypeMask mask)
		{
			return (ActiveMask & mask) != 0;
		}

		public static void Toggle(ItemTypeMask mask)
		{
			if (ActiveMask == ItemTypeMask.All)
			{
				ActiveMask = mask;
			}
			else if ((ActiveMask & mask) != ItemTypeMask.None)
			{
				ActiveMask &= ~mask;
				if (ActiveMask == ItemTypeMask.None)
				{
					ActiveMask = ItemTypeMask.All;
				}
			}
			else
			{
				ActiveMask |= mask;
			}
			PaginatorPatches.CraftingWindowPage = 1;
			if (InventoryGui.instance != null)
			{
				InventoryGui.instance.UpdateCraftingPanel(false);
			}
		}

		public static void Apply(ref List<InventoryGui.RecipeDataPair> pairs)
		{
			if (ActiveMask != ItemTypeMask.All)
			{
				pairs = pairs.Where(delegate(InventoryGui.RecipeDataPair p)
				{
					ItemTypeMask itemTypeMask = Classify(p.Recipe);
					return (ActiveMask & itemTypeMask) != 0;
				}).ToList();
			}
		}

		public static ItemTypeMask Classify(Recipe r)
		{
			if (r == null || r.m_item == null || r.m_item.m_itemData == null)
			{
				return ItemTypeMask.Undefined;
			}
			ItemDrop.ItemData.SharedData shared = r.m_item.m_itemData.m_shared;
			if (shared == null)
			{
				return ItemTypeMask.Undefined;
			}
			if (shared.m_itemType == ItemDrop.ItemData.ItemType.Consumable && (shared.m_food > 0f || shared.m_foodStamina > 0f || shared.m_foodEitr > 0f || shared.m_foodRegen > 0f))
			{
				return ItemTypeMask.Food;
			}
			if (shared.m_itemType == ItemDrop.ItemData.ItemType.Material)
			{
				return ItemTypeMask.Material;
			}
			if (shared.m_itemType == ItemDrop.ItemData.ItemType.Bow)
			{
				return ItemTypeMask.Bow;
			}
			if (shared.m_itemType == ItemDrop.ItemData.ItemType.Consumable && (shared.m_food > 0f || shared.m_foodStamina > 0f || shared.m_foodRegen > 0f))
			{
				return ItemTypeMask.Food;
			}
			ItemDrop.ItemData.ItemType itemType = shared.m_itemType;
			if ((uint)(itemType - 6) <= 1u || itemType == ItemDrop.ItemData.ItemType.Legs || (uint)(itemType - 17) <= 1u)
			{
				return ItemTypeMask.Armor;
			}
			itemType = shared.m_itemType;
			if ((itemType == ItemDrop.ItemData.ItemType.Ammo || itemType == ItemDrop.ItemData.ItemType.AmmoNonEquipable) ? true : false)
			{
				return ItemTypeMask.Ammo;
			}
			if (r.m_item.m_itemData.IsWeapon())
			{
				return ItemTypeMask.Weapon;
			}
			if (shared.m_itemType == ItemDrop.ItemData.ItemType.Shield)
			{
				return ItemTypeMask.Shield;
			}
			if (shared.m_itemType == ItemDrop.ItemData.ItemType.Tool)
			{
				return ItemTypeMask.Tools;
			}
			return ItemTypeMask.Undefined;
		}
	}
}
