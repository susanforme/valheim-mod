// Adapted from Azumatt Recycle_N_Reclaim 1.4.5. See Modules.md.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace AllInOne.Reclaim;

internal class ContainerRecyclingButtonHolder : MonoBehaviour
{
	public delegate void RecycleAllHandler();

	private Button _recycleAllButton;

	private Container _confirmedContainer;

	private TMP_Text _textComponent;

	private Image _imageComponent;

	public event RecycleAllHandler OnRecycleAllTriggered;

	private void Start()
	{
		InvokeRepeating("EnsureRecyclingButtonExistsIfPossible", 0f, 5f);
	}

	private void EnsureRecyclingButtonExistsIfPossible()
	{
		if (InventoryGui.instance != null && !Settings.Dedicated)
		{
			if (_recycleAllButton == null)
			{
				SetupButton();
			}
			_recycleAllButton.gameObject.SetActive(ReclaimModule.ContainerActive);
		}
	}

	private void OnDestroy()
	{
		try
		{
			UnityEngine.Object.Destroy(_recycleAllButton.gameObject);
		}
		catch
		{
		}
	}

	private void FixedUpdate()
	{
		var gui = InventoryGui.instance;
		if (_recycleAllButton && !ReferenceEquals(_confirmedContainer, null) &&
			(!ReclaimModule.ContainerActive || !gui || !gui.IsContainerOpen() || gui.m_currentContainer != _confirmedContainer))
		{
			SetButtonState(showPrefire: false);
		}
	}

	private void SetupButton()
	{
		if (!(_recycleAllButton != null))
		{
			if (ReclaimModule.HasAuga && InventoryGui.instance.m_container.Find("RecycleAll")?.GetComponent<Button>() is Button button)
			{
				_recycleAllButton = button;
			}
			else
			{
				Vector3 savedButtonPosition = GetSavedButtonPosition();
				_recycleAllButton = UnityEngine.Object.Instantiate(InventoryGui.instance.m_takeAllButton, InventoryGui.instance.m_takeAllButton.transform);
				_recycleAllButton.transform.SetParent(InventoryGui.instance.m_takeAllButton.transform.parent);
				_recycleAllButton.transform.localPosition = savedButtonPosition;
			}
			_recycleAllButton.onClick = new Button.ButtonClickedEvent();
			_recycleAllButton.onClick.AddListener(OnRecycleAllPressed);
			_textComponent = _recycleAllButton.GetComponentInChildren<TMP_Text>();
			_imageComponent = _recycleAllButton.GetComponentInChildren<Image>();
			_recycleAllButton.gameObject.AddComponent<UIDragger>().OnUIDropped += delegate(object source, Vector3 position)
			{
				ReclaimModule.ContainerRecyclingButtonPositionJsonString.Value = position;
			};
			SetButtonState(showPrefire: false);
		}
	}

	private Vector3 GetSavedButtonPosition()
	{
		return ReclaimModule.ContainerRecyclingButtonPositionJsonString.Value;
	}

	private void SetButtonState(bool showPrefire)
	{
		if (showPrefire)
		{
			_confirmedContainer = InventoryGui.instance.m_currentContainer;
			_textComponent.text = ReclaimModule.Localize("$allinone_reclaim_confirm");
			_imageComponent.color = new Color(1f, 0.5f, 0.5f);
		}
		else
		{
			_confirmedContainer = null;
			_textComponent.text = ReclaimModule.Localize("$allinone_reclaim_reclaim_all");
			_imageComponent.color = new Color(0.5f, 1f, 0.5f);
		}
	}

	private void OnRecycleAllPressed()
	{
		if (ReclaimModule.ContainerActive && Player.m_localPlayer && InventoryGui.instance.m_currentContainer != null)
		{
			if (!_confirmedContainer || _confirmedContainer != InventoryGui.instance.m_currentContainer)
			{
				SetButtonState(showPrefire: true);
				return;
			}
			SetButtonState(showPrefire: false);
			this.OnRecycleAllTriggered?.Invoke();
		}
	}
}
[HarmonyPatch]
internal static class InventoryGuiPatches
{
	[HarmonyPatch(typeof(InventoryGui), "OnTabCraftPressed")]
	[HarmonyPriority(600)]
	[HarmonyPrefix]
	private static void LeaveTabForCraft(InventoryGui __instance) => LeaveTab(__instance);

	[HarmonyPatch(typeof(InventoryGui), "OnTabUpgradePressed")]
	[HarmonyPriority(600)]
	[HarmonyPrefix]
	private static void LeaveTab(InventoryGui __instance)
	{
		if (ReclaimModule.RecyclingTabButtonHolder == null) return;
		if (ReclaimModule.InRecycleTab) __instance.m_craftTimer = -1f;
		ReclaimModule.RecyclingTabButtonHolder.SetInteractable(interactable: true);
		__instance.UpdateCraftingPanel();
	}

	[HarmonyPatch(typeof(InventoryGui), "UpdateCraftingPanel")]
	[HarmonyPrefix]
	private static bool UpdateCraftingPanelDetourOnRecyclingTab(InventoryGui __instance)
	{
		return !ReclaimModule.InRecycleTab;
	}

	[HarmonyPatch(typeof(InventoryGui), "Hide")]
	[HarmonyPrefix]
	private static void OnHideSetToCraftingTab(InventoryGui __instance)
	{
		if (!(ReclaimModule.RecyclingTabButtonHolder == null) && ReclaimModule.InRecycleTab)
		{
			InventoryGui.instance.OnTabCraftPressed();
			ReclaimModule.RecyclingTabButtonHolder.SetActive(active: false);
		}
	}

	[HarmonyPatch(typeof(InventoryGui), "UpdateCraftingPanel")]
	[HarmonyPostfix]
	private static void UpdateCraftingPanelDetourOnOtherTabsEnableRecyclingButton(InventoryGui __instance)
	{
		if (ReclaimModule.RecyclingTabButtonHolder == null || Player.m_localPlayer == null) return;
		if (!ReclaimModule.InRecycleTab)
		{
			Player localPlayer = Player.m_localPlayer;
			ReclaimModule.RecyclingTabButtonHolder.SetInteractable(interactable: true);
			if (!localPlayer.GetCurrentCraftingStation() && !localPlayer.NoCostCheat())
			{
				ReclaimModule.RecyclingTabButtonHolder.SetActive(active: false);
			}
			else
			{
				ReclaimModule.RecyclingTabButtonHolder.SetActive(active: true);
			}
		}
	}

	[HarmonyPrefix]
	[HarmonyPatch(typeof(InventoryGui), "UpdateRecipe", new Type[]
	{
		typeof(Player),
		typeof(float)
	})]
	private static bool UpdateRecipeOnRecyclingTab(InventoryGui __instance, Player player, float dt)
	{
		if (!ReclaimModule.InRecycleTab)
		{
			return true;
		}
		ReclaimModule.RecyclingTabButtonHolder.UpdateRecipe(player, dt);
		return false;
	}

	[HarmonyPostfix]
	[HarmonyPatch(typeof(Inventory), "Changed")]
	private static void InventorySave(Inventory __instance)
	{
		if (!InventoryTransaction.Busy && ReclaimModule.TabActive && ReclaimModule.InRecycleTab && __instance == Player.m_localPlayer.GetInventory() && ReclaimModule.RecyclingTabButtonHolder.HasInventoryChanged(__instance))
		{
			ReclaimModule.RecyclingTabButtonHolder.UpdateRecyclingList();
			InventoryGui.instance.SetRecipe(-1, center: false);
		}
	}

	[HarmonyPatch(typeof(InventoryGui), "Update")]
	[HarmonyPostfix]
	private static void OnInventoryGuiUpdate()
	{
		if (ReclaimModule.TabActive && InventoryGui.IsVisible() && !(Player.m_localPlayer == null) && ReclaimModule.UndoRecycleKeybind.Value.IsKeyDown() && RecycleUndoManager.CanUndo)
		{
			RecycleUndoManager.TryUndo();
		}
	}

	[HarmonyPatch(typeof(Humanoid), "EquipItem", new Type[]
	{
		typeof(ItemDrop.ItemData),
		typeof(bool)
	})]
	[HarmonyPostfix]
	private static void OnEquip(Humanoid __instance) => HumanoidEquip(__instance);

	[HarmonyPatch(typeof(Humanoid), "UnequipItem", new Type[]
	{
		typeof(ItemDrop.ItemData),
		typeof(bool)
	})]
	[HarmonyPostfix]
	private static void HumanoidEquip(Humanoid __instance)
	{
		if (!InventoryTransaction.Busy && ReclaimModule.TabActive && __instance == Player.m_localPlayer && ReclaimModule.InRecycleTab && __instance.GetInventory() == Player.m_localPlayer.GetInventory())
		{
			ReclaimModule.RecyclingTabButtonHolder.UpdateRecyclingList();
			InventoryGui.instance.SetRecipe(-1, center: false);
		}
	}
}
[HarmonyPatch]
internal static class RecipeListScroll
{
	private static ScrollRect _scrollRect;

	private static float _vanillaSensitivity = 40f;

	[HarmonyPatch(typeof(InventoryGui), "Awake")]
	[HarmonyPostfix]
	private static void GrabScrollRect(InventoryGui __instance)
	{
		_scrollRect = FindRecipeScrollRect(__instance);
		if (_scrollRect == null)
		{
			ReclaimModule.Log.LogWarning("Couldn't find the recipe list ScrollRect, scroll speed setting won't do anything");
			return;
		}
		_vanillaSensitivity = _scrollRect.scrollSensitivity;
		Apply();
	}

	private static ScrollRect FindRecipeScrollRect(InventoryGui igui)
	{
		RectTransform root = igui.m_recipeListRoot;
		if (root == null)
		{
			return null;
		}
		ScrollRect componentInParent = root.GetComponentInParent<ScrollRect>();
		if (componentInParent != null)
		{
			return componentInParent;
		}
		return igui.GetComponentsInChildren<ScrollRect>(includeInactive: true).FirstOrDefault((ScrollRect sr) => sr.content == root);
	}

	public static void Apply()
	{
		if (!(_scrollRect == null))
		{
			_scrollRect.scrollSensitivity = _vanillaSensitivity * Mathf.Max(0.1f, ReclaimModule.RecipeListScrollSpeedMultiplier.Value);
		}
	}
}

internal class StationRecyclingTabHolder : MonoBehaviour
{
	private GameObject _recyclingTabButtonGameObject;

	private Button _recyclingTabButtonComponent;

	private List<RecyclingAnalysisContext> _recyclingAnalysisContexts = new List<RecyclingAnalysisContext>();

	private int _lastInventoryHash;

	private WorkbenchTabData _augaTabData;

	private GameObject _itemInfoGo;

	private GameObject _descriptionBoxGo;

	private void Start()
	{
		InvokeRepeating("EnsureRecyclingTabExists", 5f, 5f);
	}

	private void EnsureRecyclingTabExists()
	{
		if (!(InventoryGui.instance == null) && _recyclingTabButtonComponent == null)
		{
			SetupTabButton();
		}
	}

	private void OnDestroy()
	{
		try
		{
			UnityEngine.Object.Destroy(_recyclingTabButtonGameObject.gameObject);
		}
		catch
		{
		}
	}

	private void SetupTabButton()
	{
		if (Player.m_localPlayer == null)
		{
			return;
		}
		ReclaimModule.Log.LogDebug("Creating Workbench Tab");
		if (ReclaimModule.HasAuga)
		{
			if (!AugaBridge.Workbench_HasWorkbenchTab("Reclaim"))
			{
				Texture2D texture2D = Disposal.LoadTextureFromResources("RecyclingPanel.png");
				Sprite tabIcon = Sprite.Create(texture2D, new Rect(0f, 0f, texture2D.width, texture2D.height), new Vector2(0f, 0f), 100f);
				if (ReclaimModule.HasEpicLoot)
				{
					_augaTabData = AugaBridge.Workbench_AddWorkbenchTab("Reclaim", tabIcon, ReclaimModule.Localize("$allinone_reclaim_reclaim_tab"), delegate
					{
						OnRecycleClick();
					});
				}
				else
				{
					_augaTabData = AugaBridge.Workbench_AddVanillaWorkbenchTab("Reclaim", tabIcon, ReclaimModule.Localize("$allinone_reclaim_reclaim_tab"), delegate
					{
						OnRecycleClick();
					});
				}
				_recyclingTabButtonComponent = (_recyclingTabButtonGameObject = _augaTabData.TabButtonGO).GetComponent<Button>();
				_itemInfoGo = _augaTabData.ItemInfoGO;
				AugaBridge.ComplexTooltip_AddDivider(_itemInfoGo);
				_descriptionBoxGo = AugaBridge.ComplexTooltip_AddTwoColumnTextBox(_itemInfoGo);
				AugaBridge.ComplexTooltip_EnableDescription(_itemInfoGo, enabled: false);
			}
		}
		else
		{
			Transform transform = InventoryGui.instance.m_tabUpgrade.transform;
			_recyclingTabButtonGameObject = UnityEngine.Object.Instantiate(InventoryGui.instance.m_tabUpgrade.gameObject, transform.position, transform.rotation, transform.parent);
			_recyclingTabButtonGameObject.name = "RECLAIM";
			_recyclingTabButtonGameObject.transform.parent.Find("TabBorder")?.SetAsLastSibling();
			_recyclingTabButtonGameObject.transform.localPosition = new Vector3(-45f, -94f, 0f);
			_recyclingTabButtonComponent = _recyclingTabButtonGameObject.GetComponent<Button>();
			_recyclingTabButtonComponent.interactable = true;
			_recyclingTabButtonComponent.onClick = new Button.ButtonClickedEvent();
			_recyclingTabButtonComponent.onClick.AddListener(OnRecycleClick);
			TMP_Text componentInChildren = _recyclingTabButtonGameObject.GetComponentInChildren<TMP_Text>();
			if (componentInChildren != null)
			{
				componentInChildren.text = ReclaimModule.Localize("$allinone_reclaim_reclaim_tab");
			}
		}
		SetActive(Player.m_localPlayer.GetCurrentCraftingStation() != null || Player.m_localPlayer.NoCostCheat());
	}

	private void OnRecycleClick()
	{
		if (!ReclaimModule.TabActive || InventoryGui.instance.m_craftTimer >= 0f) return;
		_recyclingTabButtonComponent.interactable = false;
		InventoryGui.instance.m_tabCraft.interactable = true;
		InventoryGui.instance.m_tabUpgrade.interactable = true;
		ReclaimModule.Log.LogDebug("OnRecycleClick");
		UpdateCraftingPanel();
	}

	public void UpdateCraftingPanel()
	{
		InventoryGui instance = InventoryGui.instance;
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer.GetCurrentCraftingStation() == null && !localPlayer.NoCostCheat())
		{
			instance.m_tabCraft.interactable = false;
			instance.m_tabUpgrade.interactable = true;
			instance.m_tabUpgrade.gameObject.SetActive(value: false);
			_recyclingTabButtonComponent.interactable = true;
			_recyclingTabButtonComponent.gameObject.SetActive(value: false);
		}
		else
		{
			instance.m_tabUpgrade.gameObject.SetActive(value: true);
		}
		UpdateRecyclingList();
		if (instance.m_availableRecipes.Count > 0)
		{
			if (instance.m_selectedRecipe.Recipe != null)
			{
				instance.SetRecipe(instance.GetSelectedRecipeIndex(), center: true);
			}
			else
			{
				instance.SetRecipe(0, center: true);
			}
		}
		else
		{
			InventoryGui.instance.SetRecipe(-1, center: true);
		}
		if (ReclaimModule.HasAuga)
		{
			AugaBridge.ComplexTooltip_SetItem(_itemInfoGo, instance.m_selectedRecipe.ItemData);
		}
	}

	public void UpdateRecyclingList()
	{
		Player localPlayer = Player.m_localPlayer;
		InventoryGui instance = InventoryGui.instance;
		List<InventoryGui.RecipeDataPair> list = instance.m_availableRecipes;
		ReclaimModule.Log.LogDebug($"Old recipe list had {list.Count} entries. Cleaning up");
		foreach (InventoryGui.RecipeDataPair item in list)
		{
			UnityEngine.Object.Destroy(item.InterfaceElement);
		}
		list.Clear();
		_recyclingAnalysisContexts.Clear();
		IEnumerable<RecyclingAnalysisContext> source = from context in Reclaimer.GetRecyclingAnalysisForInventory(localPlayer.GetInventory(), localPlayer)
			where context.Recipe != null && context.DisplayImpediments.Count == 0
			select context;
		_recyclingAnalysisContexts.AddRange(source.Where((RecyclingAnalysisContext x) => !GroupUtils.IsPrefabExcludedInReclaiming(x.Item.m_dropPrefab.name)));
		foreach (RecyclingAnalysisContext recyclingAnalysisContext in _recyclingAnalysisContexts)
		{
			if (!(recyclingAnalysisContext.Recipe == null))
			{
				AddRecipeToList(recyclingAnalysisContext, list);
			}
		}
		ReclaimModule.Log.LogDebug($"Added {list.Count} entries");
		instance.m_recipeListRoot.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, Mathf.Max(instance.m_recipeListBaseSize, (float)list.Count * instance.m_recipeListSpace));
		_lastInventoryHash = ComputeInventoryHash(localPlayer.GetInventory());
	}

	private void AddRecipeToList(RecyclingAnalysisContext context, List<InventoryGui.RecipeDataPair> m_recipeList)
	{
		int count = m_recipeList.Count;
		InventoryGui igui = InventoryGui.instance;
		RectTransform recipeListRoot = igui.m_recipeListRoot;
		GameObject element = UnityEngine.Object.Instantiate(igui.m_recipeElementPrefab, recipeListRoot);
		element.SetActive(value: true);
		((RectTransform)element.transform).anchoredPosition = new Vector2(0f, (float)count * (0f - igui.m_recipeListSpace));
		Image component = element.transform.Find("icon").GetComponent<Image>();
		component.sprite = context.Item.GetIcon();
		component.color = ((context.RecyclingImpediments.Count == 0) ? Color.white : new Color(1f, 0f, 1f, 0f));
		if (ReclaimModule.HasEpicLoot && context.RecyclingImpediments.Count == 0)
		{
			EpicLoot.ApplyMagicItemBackgroundToIcon(component.gameObject, context.Item);
		}
		TMP_Text component2 = element.transform.Find("name").GetComponent<TMP_Text>();
		bool flag = context.RecyclingImpediments.Count > 0;
		string text = ReclaimModule.Localize(ItemDisplayName(context.Item, flag));
		if (context.Item.m_stack > 1 && context.Item.m_shared.m_maxStackSize > 1)
		{
			text = $"{text} x{context.Item.m_stack}";
		}
		component2.text = text;
		component2.color = (flag ? new Color(0.66f, 0.66f, 0.66f, 1f) : Color.white);
		GuiBar component3 = element.transform.Find("Durability").GetComponent<GuiBar>();
		if (context.Item.m_shared.m_useDurability && (double)context.Item.m_durability < (double)context.Item.GetMaxDurability())
		{
			component3.gameObject.SetActive(value: true);
			component3.SetValue(context.Item.GetDurabilityPercentage());
		}
		else
		{
			component3.gameObject.SetActive(value: false);
		}
		TMP_Text component4 = element.transform.Find("QualityLevel").GetComponent<TMP_Text>();
		component4.gameObject.SetActive(value: true);
		component4.text = context.Item.m_quality.ToString();
		element.GetComponent<Button>().onClick.AddListener(delegate
		{
			igui.OnSelectedRecipe(element);
		});
		bool globalKey = ZoneSystem.instance.GetGlobalKey(GlobalKeys.NoCraftCost);
		CraftingStation currentCraftingStation = Player.m_localPlayer.GetCurrentCraftingStation();
		bool flag2 = currentCraftingStation != null && currentCraftingStation.m_upgrader;
		bool canCraft = (igui.InCraftTab() ? (Player.m_localPlayer.HaveRequirements(context.Recipe, discover: false, 1) || globalKey) : ((context.Item.m_quality < context.Item.m_shared.m_maxQuality || flag2) && (Player.m_localPlayer.HaveRequirements(context.Recipe, discover: false, context.Item.m_quality + 1) || globalKey)));
		m_recipeList.Add(new InventoryGui.RecipeDataPair(context.Recipe, context.Item, element, canCraft));
	}

	private static string ItemDisplayName(ItemDrop.ItemData item, bool blocked)
	{
		if (!ReclaimModule.HasEpicLoot)
		{
			return item.m_shared.m_name;
		}
		return item.GetDecoratedName(blocked ? "#A8A8A8FF" : null);
	}

	private static int ComputeInventoryHash(Inventory inventory)
	{
		int num = 17;
		foreach (ItemDrop.ItemData item in from i in inventory.GetAllItems()
			orderby i.m_shared.m_name, i.m_quality
			select i)
		{
			num = num * 31 + item.m_shared.m_name.GetHashCode();
			num = num * 31 + item.m_quality;
			num = num * 31 + item.m_stack;
			num = num * 31 + (item.m_equipped ? 1 : 0);
		}
		return num;
	}

	public bool HasInventoryChanged(Inventory inventory)
	{
		int num = ComputeInventoryHash(inventory);
		if (num == _lastInventoryHash)
		{
			return false;
		}
		_lastInventoryHash = num;
		return true;
	}

	public bool InRecycleTab()
	{
		if (_recyclingTabButtonComponent == null)
		{
			return false;
		}
		return !_recyclingTabButtonComponent.interactable;
	}

	public void SetInteractable(bool interactable)
	{
		EnsureRecyclingTabExists();
		if (_recyclingTabButtonComponent != null) _recyclingTabButtonComponent.interactable = interactable;
	}

	public void SetActive(bool active)
	{
		if (_recyclingTabButtonGameObject != null) _recyclingTabButtonGameObject.SetActive(active && ReclaimModule.TabActive);
	}

	public void UpdateRecipe(Player player, float dt)
	{
		InventoryGui instance = InventoryGui.instance;
		int selectedRecipeIndex = instance.GetSelectedRecipeIndex();
		UpdateRecyclingAnalysisContexts(selectedRecipeIndex, player);
		UpdateCraftingStationUI(player);
		if ((bool)instance.m_selectedRecipe.Recipe && selectedRecipeIndex >= 0 && selectedRecipeIndex < _recyclingAnalysisContexts.Count)
		{
			UpdateRecipeUI(selectedRecipeIndex, instance);
		}
		else
		{
			ClearRecipeUI(instance);
		}
		UpdateCraftingTimer(dt, selectedRecipeIndex, player, instance);
	}

	private void UpdateRecyclingAnalysisContexts(int selectedRecipeIndex, Player player)
	{
		if (selectedRecipeIndex > -1 && _recyclingAnalysisContexts.Count > 0 && selectedRecipeIndex < _recyclingAnalysisContexts.Count)
		{
			RecyclingAnalysisContext recyclingAnalysisContext = new RecyclingAnalysisContext(_recyclingAnalysisContexts[selectedRecipeIndex].Item);
			Reclaimer.TryAnalyzeOneItem(recyclingAnalysisContext, player.GetInventory(), player);
			_recyclingAnalysisContexts[selectedRecipeIndex] = recyclingAnalysisContext;
		}
	}

	private void UpdateCraftingStationUI(Player player)
	{
		InventoryGui instance = InventoryGui.instance;
		CraftingStation currentCraftingStation = player.GetCurrentCraftingStation();
		if ((bool)currentCraftingStation)
		{
			SetActive(instance.m_craftingStationIcon.gameObject, isActive: true);
			SetActive(instance.m_craftingStationLevelRoot.gameObject, isActive: true);
			instance.m_craftingStationName.text = ReclaimModule.Localize(currentCraftingStation.m_name);
			instance.m_craftingStationIcon.sprite = currentCraftingStation.m_icon;
			instance.m_craftingStationLevel.text = currentCraftingStation.GetLevel().ToString();
		}
		else
		{
			SetActive(instance.m_craftingStationIcon.gameObject, isActive: false);
			SetActive(instance.m_craftingStationLevelRoot.gameObject, isActive: false);
			instance.m_craftingStationName.text = ReclaimModule.Localize("$hud_crafting");
		}
	}

	private void UpdateRecipeUI(int selectedRecipeIndex, InventoryGui igui)
	{
		RecyclingAnalysisContext recyclingAnalysisContext = _recyclingAnalysisContexts[selectedRecipeIndex];
		ItemDrop.ItemData itemData = igui.m_selectedRecipe.ItemData;
		_ = itemData?.m_quality;
		igui.m_recipeIcon.enabled = true;
		igui.m_recipeName.enabled = true;
		igui.m_recipeDecription.enabled = true;
		igui.m_recipeIcon.sprite = igui.m_selectedRecipe.Recipe.m_item.m_itemData.m_shared.m_icons[itemData?.m_variant ?? igui.m_selectedVariant];
		if (ReclaimModule.HasEpicLoot)
		{
			EpicLoot.ApplyMagicItemBackgroundToIcon(igui.m_recipeIcon.gameObject, recyclingAnalysisContext.Item);
		}
		string text = ReclaimModule.Localize(ItemDisplayName(recyclingAnalysisContext.Item, blocked: false));
		if (recyclingAnalysisContext.Item.m_stack > 1)
		{
			text = text + " x" + recyclingAnalysisContext.Item.m_stack;
		}
		igui.m_recipeName.text = text;
		if (recyclingAnalysisContext.RecyclingImpediments.Count == 0)
		{
			igui.m_recipeDecription.text = "\n" + ReclaimModule.Localize("$allinone_reclaim_requirements_fulfilled");
		}
		else
		{
			igui.m_recipeDecription.text = "\n" + ReclaimModule.Localize("$allinone_reclaim_requirements_blocked") + ":\n\n<size=15>" + string.Join("\n", recyclingAnalysisContext.RecyclingImpediments) + "</size>";
		}
		if (itemData != null)
		{
			SetActive(igui.m_itemCraftType.gameObject, isActive: true);
			string text2 = (ReclaimModule.HasEpicLoot ? itemData.GetDisplayName() : itemData.m_shared.m_name);
			igui.m_itemCraftType.text = ReclaimModule.Localize("$allinone_reclaim_reclaim_item_level", ReclaimModule.Localize(text2), itemData.m_quality.ToString());
		}
		else
		{
			SetActive(igui.m_itemCraftType.gameObject, isActive: false);
		}
		if (ReclaimModule.HasAuga)
		{
			if (_descriptionBoxGo == null)
			{
				_descriptionBoxGo = AugaBridge.ComplexTooltip_AddTwoColumnTextBox(_augaTabData.ItemInfoGO);
			}
			AugaBridge.TooltipTextBox_AddLine(_descriptionBoxGo, igui.m_recipeDecription.text, localize: true, overwrite: true);
		}
		SetActive(igui.m_variantButton.gameObject, igui.m_selectedRecipe.Recipe.m_item.m_itemData.m_shared.m_variants > 1 && igui.m_selectedRecipe.ItemData == null);
		if (ReclaimModule.HasEpicLoot)
		{
			SetupRequirementListEpicLoot(recyclingAnalysisContext);
		}
		else
		{
			SetupRequirementList(recyclingAnalysisContext);
		}
		SetActive(igui.m_minStationLevelIcon.gameObject, isActive: false);
		igui.m_craftButton.interactable = recyclingAnalysisContext.RecyclingImpediments.Count == 0;
		igui.m_craftButton.GetComponentInChildren<TMP_Text>().text = ReclaimModule.Localize("$allinone_reclaim_reclaim_button");
		igui.m_craftButton.GetComponent<UITooltip>().m_text = ((recyclingAnalysisContext.RecyclingImpediments.Count == 0) ? "" : ReclaimModule.Localize("$msg_missingrequirement"));
	}

	private void ClearRecipeUI(InventoryGui igui)
	{
		igui.m_recipeIcon.enabled = false;
		if (ReclaimModule.HasEpicLoot)
		{
			EpicLoot.ApplyMagicItemBackgroundToIcon(igui.m_recipeIcon.gameObject, null);
		}
		igui.m_recipeName.enabled = false;
		igui.m_recipeDecription.enabled = false;
		SetActive(igui.m_qualityPanel.gameObject, isActive: false);
		SetActive(igui.m_minStationLevelIcon.gameObject, isActive: false);
		igui.m_craftButton.GetComponent<UITooltip>().m_text = "";
		SetActive(igui.m_variantButton.gameObject, isActive: false);
		igui.m_craftButton.GetComponentInChildren<TMP_Text>().text = ReclaimModule.Localize("$allinone_reclaim_reclaim_button");
		SetActive(igui.m_itemCraftType.gameObject, isActive: false);
		for (int i = 0; i < igui.m_recipeRequirementList.Length; i++)
		{
			InventoryGui.HideRequirement(igui.m_recipeRequirementList[i].transform);
		}
		igui.m_craftButton.interactable = false;
	}

	private void UpdateCraftingTimer(float dt, int selectedRecipeIndex, Player player, InventoryGui igui)
	{
		if ((double)igui.m_craftTimer < 0.0)
		{
			SetActive(igui.m_craftProgressPanel.gameObject, isActive: false);
			SetActive(igui.m_craftButton.gameObject, isActive: true);
			return;
		}
		SetActive(igui.m_craftButton.gameObject, isActive: false);
		SetActive(igui.m_craftProgressPanel.gameObject, isActive: true);
		igui.m_craftProgressBar.SetMaxValue(igui.m_craftDuration);
		igui.m_craftProgressBar.SetValue(igui.m_craftTimer);
		igui.m_craftTimer = igui.m_craftTimer + dt;
		if (igui.m_craftTimer >= igui.m_craftDuration)
		{
			if (ReclaimModule.TabActive && selectedRecipeIndex >= 0 && selectedRecipeIndex < _recyclingAnalysisContexts.Count)
			{
				var entry = _recyclingAnalysisContexts[selectedRecipeIndex];
				if (entry.Item == igui.m_selectedRecipe.ItemData && entry.RecyclingImpediments.Count == 0 &&
					entry.DisplayImpediments.Count == 0 && !GroupUtils.IsPrefabExcludedInReclaiming(entry.Item.m_dropPrefab.name))
					Reclaimer.DoInventoryChanges(entry, player.GetInventory(), player, recordUndo: true);
			}
			igui.m_craftTimer = -1f;
			igui.SetRecipe(-1, center: false);
			UpdateCraftingPanel();
		}
	}

	private void SetActive(GameObject gameObject, bool isActive)
	{
		if ((bool)gameObject)
		{
			gameObject.SetActive(isActive);
		}
	}

	private void SetupRequirementListEpicLoot(RecyclingAnalysisContext analysisContexts)
	{
		InventoryGui instance = InventoryGui.instance;
		List<RecyclingAnalysisContext.ReclaimingYieldEntry> list = analysisContexts.Entries.Where((RecyclingAnalysisContext.ReclaimingYieldEntry entry) => entry.Amount != 0).ToList();
		for (int num = 0; num < instance.m_recipeRequirementList.Length; num++)
		{
			Transform elementRoot = instance.m_recipeRequirementList[num].transform;
			if (num < list.Count)
			{
				if (analysisContexts.Entries[num].Amount == 0)
				{
					InventoryGui.HideRequirement(elementRoot);
				}
				else
				{
					SetupRequirementEpicLoot(elementRoot, list[num]);
				}
			}
			else
			{
				InventoryGui.HideRequirement(elementRoot);
			}
		}
	}

	public static void SetupRequirementEpicLoot(Transform elementRoot, RecyclingAnalysisContext.ReclaimingYieldEntry entry)
	{
		Image component = elementRoot.transform.Find("res_icon").GetComponent<Image>();
		TMP_Text component2 = elementRoot.transform.Find("res_name").GetComponent<TMP_Text>();
		TMP_Text component3 = elementRoot.transform.Find("res_amount").GetComponent<TMP_Text>();
		UITooltip component4 = elementRoot.GetComponent<UITooltip>();
		component.gameObject.SetActive(value: true);
		component2.gameObject.SetActive(value: true);
		component3.gameObject.SetActive(value: true);
		component.sprite = entry.RecipeItemData.GetIcon();
		component.color = Color.white;
		component4.m_text = ReclaimModule.Localize(entry.RecipeItemData.m_shared.m_name);
		component2.text = ReclaimModule.Localize(entry.RecipeItemData.m_shared.m_name);
		component3.text = entry.Amount.ToString();
		component3.color = Color.white;
	}

	private void SetupRequirementList(RecyclingAnalysisContext analysisContexts)
	{
		InventoryGui instance = InventoryGui.instance;
		int num = 0;
		List<RecyclingAnalysisContext.ReclaimingYieldEntry> list = analysisContexts.Entries.Where((RecyclingAnalysisContext.ReclaimingYieldEntry entry) => entry.Amount != 0).ToList();
		int num2 = 0;
		if (list.Count > 4)
		{
			num2 = (int)Time.fixedTime % (int)Mathf.Ceil((float)list.Count / (float)instance.m_recipeRequirementList.Length) * instance.m_recipeRequirementList.Length;
		}
		for (int num3 = num2; num3 < list.Count; num3++)
		{
			if (SetupRequirement(instance.m_recipeRequirementList[num].transform, list[num3]))
			{
				num++;
			}
			if (num >= instance.m_recipeRequirementList.Length)
			{
				break;
			}
		}
		for (; num < instance.m_recipeRequirementList.Length; num++)
		{
			InventoryGui.HideRequirement(instance.m_recipeRequirementList[num].transform);
		}
	}

	public static bool SetupRequirement(Transform elementRoot, RecyclingAnalysisContext.ReclaimingYieldEntry entry)
	{
		Image component = elementRoot.transform.Find("res_icon").GetComponent<Image>();
		TMP_Text component2 = elementRoot.transform.Find("res_name").GetComponent<TMP_Text>();
		TMP_Text component3 = elementRoot.transform.Find("res_amount").GetComponent<TMP_Text>();
		UITooltip component4 = elementRoot.GetComponent<UITooltip>();
		component.gameObject.SetActive(value: true);
		component2.gameObject.SetActive(value: true);
		component3.gameObject.SetActive(value: true);
		component.sprite = entry.RecipeItemData.GetIcon();
		component.color = Color.white;
		component4.m_text = ReclaimModule.Localize(entry.RecipeItemData.m_shared.m_name);
		component2.text = ReclaimModule.Localize(entry.RecipeItemData.m_shared.m_name);
		component3.text = entry.Amount.ToString();
		component3.color = Color.white;
		if (entry.Amount <= 0)
		{
			InventoryGui.HideRequirement(elementRoot);
			return false;
		}
		return true;
	}
}

internal class UIDragger : EventTrigger
{
	public delegate void UIDroppedHandler(object source, Vector3 newLocalPosition);

	private bool _isDragging;

	public event UIDroppedHandler OnUIDropped;

	public void Update()
	{
		if (_isDragging)
		{
			base.transform.position = new Vector2(Input.mousePosition.x, Input.mousePosition.y);
		}
	}

	public override void OnPointerDown(PointerEventData eventData)
	{
		if (eventData.button == PointerEventData.InputButton.Right && Input.GetKey(KeyCode.LeftControl))
		{
			_isDragging = true;
		}
	}

	public override void OnPointerUp(PointerEventData eventData)
	{
		if (eventData.button == PointerEventData.InputButton.Right)
		{
			_isDragging = false;
			this.OnUIDropped?.Invoke(this, new Vector3(base.transform.localPosition.x, base.transform.localPosition.y, -1f));
		}
	}
}
