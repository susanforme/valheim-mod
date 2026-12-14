using AllInOne.InventoryFeatures.Storage;
using Bags = global::AdventureBackpacks.AdventureBackpacks;
using System;
using AdventureBackpacks.Components;
using AdventureBackpacks.Configuration;
using AdventureBackpacks.Extensions;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AllInOne.InventoryFeatures.Interface;

public static class ContainerTabs
{
	public static bool FeatureInitialized;

	private static Container _cachedExternalContainer;

	private static bool _isViewingBackpack;

	private static GameObject _tabBar;

	private static Button _chestTabButton;

	private static Button _backpackTabButton;

	public static bool HasActiveExternalContainer
	{
		get
		{
			if (_cachedExternalContainer != null)
			{
				return _cachedExternalContainer;
			}
			return false;
		}
	}

	public static bool IsViewingBackpack => _isViewingBackpack;

	public static Container CachedExternalContainer => _cachedExternalContainer;

	public static void InitializeWithContainer(Container container, InventoryGui gui, Player player)
	{
		if (!(container == null) && (bool)container && !(gui == null) && !(player == null))
		{
			_cachedExternalContainer = container;
			_isViewingBackpack = false;
			InventoryGuiPatches.BackpackIsOpen = false;
			EnsureTabBar(gui);
			if (_tabBar != null && (bool)_tabBar)
			{
				PositionTabBar(gui);
				string text = ((Localization.instance != null) ? Localization.instance.Localize("$piece_chestwood") : "Chest");
				string text2 = Loc.GameText("$vapok_mod_backpack");
				SetTabButtonText(_chestTabButton, text);
				SetTabButtonText(_backpackTabButton, text2);
				_tabBar.SetActive(value: true);
				UpdateTabVisuals();
			}
		}
	}

	private static void PositionTabBar(InventoryGui gui, RectTransform tabBarRect = null)
	{
		if (gui == null || gui.m_container == null || !gui.m_container)
		{
			return;
		}
		if (tabBarRect == null)
		{
			if (_tabBar == null || !_tabBar)
			{
				return;
			}
			tabBarRect = _tabBar.GetComponent<RectTransform>();
		}
		if (!(tabBarRect == null))
		{
			tabBarRect.anchorMin = new Vector2(0.5f, 1f);
			tabBarRect.anchorMax = new Vector2(0.5f, 1f);
			tabBarRect.pivot = new Vector2(0.5f, 0f);
			tabBarRect.sizeDelta = new Vector2(280f, 34f);
			tabBarRect.anchoredPosition = new Vector2(0f, 0f);
		}
	}

	private static void EnsureTabBar(InventoryGui gui)
	{
		if (gui == null || gui.m_container == null || !gui.m_container)
		{
			return;
		}
		if (_tabBar != null && (bool)_tabBar)
		{
			if (_tabBar.transform.parent != gui.m_container)
			{
				_tabBar.transform.SetParent(gui.m_container, worldPositionStays: false);
			}
			PositionTabBar(gui);
			if (_chestTabButton != null && (bool)_chestTabButton)
			{
				_chestTabButton.onClick.RemoveAllListeners();
				_chestTabButton.onClick.AddListener(delegate
				{
					SwitchToChest(gui, Player.m_localPlayer);
				});
			}
			if (_backpackTabButton != null && (bool)_backpackTabButton)
			{
				_backpackTabButton.onClick.RemoveAllListeners();
				_backpackTabButton.onClick.AddListener(delegate
				{
					SwitchToBackpack(gui, Player.m_localPlayer);
				});
			}
			return;
		}
		GameObject gameObject = new GameObject("AB_ContainerTabs", typeof(RectTransform));
		RectTransform component = gameObject.GetComponent<RectTransform>();
		component.SetParent(gui.m_container, worldPositionStays: false);
		HorizontalLayoutGroup horizontalLayoutGroup = gameObject.AddComponent<HorizontalLayoutGroup>();
		horizontalLayoutGroup.childAlignment = TextAnchor.MiddleCenter;
		horizontalLayoutGroup.childControlWidth = false;
		horizontalLayoutGroup.childControlHeight = false;
		horizontalLayoutGroup.childForceExpandWidth = false;
		horizontalLayoutGroup.childForceExpandHeight = false;
		horizontalLayoutGroup.spacing = 8f;
		PositionTabBar(gui, component);
		Button button = ((gui.m_tabCraft != null) ? gui.m_tabCraft : gui.m_takeAllButton);
		if (!(button == null))
		{
			Button button2 = UnityEngine.Object.Instantiate(button, component, worldPositionStays: false);
			button2.name = "ChestTab";
			SanitizeTabButton(button2);
			button2.onClick.RemoveAllListeners();
			button2.onClick.AddListener(delegate
			{
				SwitchToChest(gui, Player.m_localPlayer);
			});
			Image component2 = button2.GetComponent<Image>();
			if (component2 != null)
			{
				button2.targetGraphic = component2;
			}
			LayoutElement layoutElement = button2.gameObject.GetComponent<LayoutElement>();
			if (layoutElement == null)
			{
				layoutElement = button2.gameObject.AddComponent<LayoutElement>();
			}
			layoutElement.minWidth = 110f;
			layoutElement.preferredWidth = 135f;
			layoutElement.minHeight = 30f;
			layoutElement.preferredHeight = 34f;
			layoutElement.flexibleWidth = 0f;
			layoutElement.flexibleHeight = 0f;
			TMP_Text primaryLabel = GetPrimaryLabel(button2);
			if (primaryLabel != null)
			{
				primaryLabel.text = ((Localization.instance != null) ? Localization.instance.Localize("$piece_chestwood") : "Chest");
				primaryLabel.enableAutoSizing = true;
				primaryLabel.fontSizeMin = 11f;
				primaryLabel.fontSizeMax = 18f;
				primaryLabel.color = new Color(1f, 0.85f, 0.35f, 1f);
			}
			Button button3 = UnityEngine.Object.Instantiate(button, component, worldPositionStays: false);
			button3.name = "BackpackTab";
			SanitizeTabButton(button3);
			button3.onClick.RemoveAllListeners();
			button3.onClick.AddListener(delegate
			{
				SwitchToBackpack(gui, Player.m_localPlayer);
			});
			Image component3 = button3.GetComponent<Image>();
			if (component3 != null)
			{
				button3.targetGraphic = component3;
			}
			LayoutElement layoutElement2 = button3.gameObject.GetComponent<LayoutElement>();
			if (layoutElement2 == null)
			{
				layoutElement2 = button3.gameObject.AddComponent<LayoutElement>();
			}
			layoutElement2.minWidth = 110f;
			layoutElement2.preferredWidth = 135f;
			layoutElement2.minHeight = 30f;
			layoutElement2.preferredHeight = 34f;
			layoutElement2.flexibleWidth = 0f;
			layoutElement2.flexibleHeight = 0f;
			TMP_Text primaryLabel2 = GetPrimaryLabel(button3);
			if (primaryLabel2 != null)
			{
				primaryLabel2.text = Loc.GameText("$vapok_mod_backpack");
				primaryLabel2.enableAutoSizing = true;
				primaryLabel2.fontSizeMin = 11f;
				primaryLabel2.fontSizeMax = 18f;
				primaryLabel2.color = new Color(1f, 0.85f, 0.35f, 1f);
			}
			_tabBar = gameObject;
			_chestTabButton = button2;
			_backpackTabButton = button3;
		}
	}

	private static void SanitizeTabButton(Button button)
	{
		if (button == null || !button)
		{
			return;
		}
		button.navigation = new Navigation
		{
			mode = Navigation.Mode.None
		};
		button.onClick = new Button.ButtonClickedEvent();
		UITooltip component = button.GetComponent<UITooltip>();
		if (component != null)
		{
			UnityEngine.Object.Destroy(component);
		}
		Localize[] componentsInChildren = button.GetComponentsInChildren<Localize>(includeInactive: true);
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			UnityEngine.Object.Destroy(componentsInChildren[i]);
		}
		UIGamePad[] componentsInChildren2 = button.GetComponentsInChildren<UIGamePad>(includeInactive: true);
		for (int j = 0; j < componentsInChildren2.Length; j++)
		{
			if (componentsInChildren2[j].m_hint != null)
			{
				UnityEngine.Object.Destroy(componentsInChildren2[j].m_hint);
			}
			UnityEngine.Object.Destroy(componentsInChildren2[j]);
		}
		UIInputHint[] componentsInChildren3 = button.GetComponentsInChildren<UIInputHint>(includeInactive: true);
		for (int k = 0; k < componentsInChildren3.Length; k++)
		{
			if (componentsInChildren3[k].m_gamepadHint != null)
			{
				UnityEngine.Object.Destroy(componentsInChildren3[k].m_gamepadHint);
			}
			if (componentsInChildren3[k].m_mouseKeyboardHint != null)
			{
				UnityEngine.Object.Destroy(componentsInChildren3[k].m_mouseKeyboardHint);
			}
			if (componentsInChildren3[k].m_gamepadMouseHint != null)
			{
				UnityEngine.Object.Destroy(componentsInChildren3[k].m_gamepadMouseHint);
			}
			UnityEngine.Object.Destroy(componentsInChildren3[k]);
		}
		UIInputHandler[] componentsInChildren4 = button.GetComponentsInChildren<UIInputHandler>(includeInactive: true);
		for (int l = 0; l < componentsInChildren4.Length; l++)
		{
			UnityEngine.Object.Destroy(componentsInChildren4[l]);
		}
		for (int num = button.transform.childCount - 1; num >= 0; num--)
		{
			Transform child = button.transform.GetChild(num);
			string text = child.name.ToLower();
			if (text.Contains("hint") || text.Contains("key") || text.Contains("gamepad") || text.Contains("binding"))
			{
				UnityEngine.Object.Destroy(child.gameObject);
			}
		}
	}

	public static void SwitchToBackpack(InventoryGui gui, Player player)
	{
		if (gui == null || player == null || !player.CanOpenBackpack() || (gui.m_splitDialog != null && gui.m_splitDialog.gameObject.activeInHierarchy))
		{
			return;
		}
		BackpackComponent equippedBackpack = player.GetEquippedBackpack();
		if (equippedBackpack == null)
		{
			return;
		}
		Container backpackContainer = player.GetBackpackContainerProxy();
		if (backpackContainer == null)
		{
			return;
		}
		equippedBackpack.UpdateContainerSizing(ref backpackContainer);
		Inventory inventory = backpackContainer.GetInventory();
		if (inventory != null)
		{
			if (gui.m_dragItem != null)
			{
				gui.SetupDragItem(null, null, 1);
			}
			_isViewingBackpack = true;
			InventoryGuiPatches.BackpackIsOpen = true;
			gui.m_currentContainer = backpackContainer;
			gui.m_firstContainerUpdate = true;
			if (gui.m_containerGrid != null)
			{
				gui.m_containerGrid.ResetView();
				gui.m_containerGrid.UpdateInventory(inventory, player, gui.m_dragItem);
			}
			if (gui.m_containerName != null)
			{
				string name = inventory.GetName();
				gui.m_containerName.text = ((Localization.instance != null) ? Localization.instance.Localize(name) : name);
			}
			if (ZInput.instance != null && ZInput.IsGamepadActive() && gui.m_containerGrid != null)
			{
				gui.m_containerGrid.SetGamepadSelection(new Vector2i(0, 0));
			}
			PositionTabBar(gui);
			UpdateTabVisuals();
		}
	}

	public static void SwitchToChest(InventoryGui gui, Player player)
	{
		if (gui == null || player == null)
		{
			return;
		}
		if (_cachedExternalContainer == null || !_cachedExternalContainer)
		{
			Reset(gui);
		}
		else if (!(gui.m_splitDialog != null) || !gui.m_splitDialog.gameObject.activeInHierarchy)
		{
			if (gui.m_dragItem != null)
			{
				gui.SetupDragItem(null, null, 1);
			}
			_isViewingBackpack = false;
			InventoryGuiPatches.BackpackIsOpen = false;
			gui.m_currentContainer = _cachedExternalContainer;
			gui.m_firstContainerUpdate = true;
			Inventory inventory = _cachedExternalContainer.GetInventory();
			if (gui.m_containerGrid != null && inventory != null)
			{
				gui.m_containerGrid.ResetView();
				gui.m_containerGrid.UpdateInventory(inventory, player, gui.m_dragItem);
			}
			if (gui.m_containerName != null && inventory != null)
			{
				string name = inventory.GetName();
				gui.m_containerName.text = ((Localization.instance != null) ? Localization.instance.Localize(name) : name);
			}
			if (ZInput.instance != null && ZInput.IsGamepadActive() && gui.m_containerGrid != null)
			{
				gui.m_containerGrid.SetGamepadSelection(new Vector2i(0, 0));
			}
			PositionTabBar(gui);
			UpdateTabVisuals();
		}
	}

	public static void ToggleTab(InventoryGui gui, Player player)
	{
		if (!(gui == null) && !(player == null) && (!(gui.m_splitDialog != null) || !gui.m_splitDialog.gameObject.activeInHierarchy) && gui.m_dragItem == null && !(gui.m_dragGo != null))
		{
			if (_isViewingBackpack)
			{
				SwitchToChest(gui, player);
			}
			else
			{
				SwitchToBackpack(gui, player);
			}
		}
	}

	public static bool IsGamepadButtonTriggered(string buttonConfig)
	{
		if (string.IsNullOrEmpty(buttonConfig) || buttonConfig.Equals("None", StringComparison.OrdinalIgnoreCase))
		{
			return false;
		}
		if (buttonConfig.Contains("+"))
		{
			string[] array = buttonConfig.Split(new char[1] { '+' });
			if (array.Length < 2)
			{
				return false;
			}
			for (int i = 0; i < array.Length - 1; i++)
			{
				string text = array[i].Trim();
				if (text.Equals("JoyLTrigger", StringComparison.OrdinalIgnoreCase) || text.Equals("JoyAltKeys", StringComparison.OrdinalIgnoreCase))
				{
					if (!ZInput.GetButton("JoyLTrigger") && !ZInput.GetButton("JoyAltKeys"))
					{
						return false;
					}
				}
				else if (!ZInput.GetButton(text))
				{
					return false;
				}
			}
			return ZInput.GetButtonDown(array[array.Length - 1].Trim());
		}
		if (ZInput.GetButton("JoyLTrigger") || ZInput.GetButton("JoyAltKeys") || ZInput.GetButton("JoyRTrigger") || Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift) || Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl))
		{
			return false;
		}
		return ZInput.GetButtonDown(buttonConfig.Trim());
	}

	public static void ResetGamepadButtonStatus(string buttonConfig)
	{
		if (!string.IsNullOrEmpty(buttonConfig) && !buttonConfig.Equals("None", StringComparison.OrdinalIgnoreCase))
		{
			if (buttonConfig.Contains("+"))
			{
				ZInput.ResetButtonStatus(buttonConfig.Substring(buttonConfig.LastIndexOf('+') + 1).Trim());
			}
			else
			{
				ZInput.ResetButtonStatus(buttonConfig.Trim());
			}
		}
	}

	public static bool IsContainerGroupActive(InventoryGui gui)
	{
		if (gui == null)
		{
			return false;
		}
		if (gui.ActiveGroup == 0)
		{
			return true;
		}
		if (gui.m_containerGrid != null && gui.m_containerGrid.m_uiGroup != null && gui.m_containerGrid.m_uiGroup.IsActive)
		{
			return true;
		}
		return false;
	}

	public static void CheckGamepadInput(Player player)
	{
		if (player == null || ConfigRegistry.EnableContainerTabs == null || !ConfigRegistry.EnableContainerTabs.Value || !HasActiveExternalContainer || ZInput.instance == null)
		{
			return;
		}
		InventoryGui instance = InventoryGui.instance;
		if (!(instance == null) && InventoryGui.IsVisible() && player.CanOpenBackpack() && !InventoryGuiPatches.CheckForTextInput() && (!(instance.m_splitDialog != null) || !instance.m_splitDialog.gameObject.activeInHierarchy) && instance.m_dragItem == null && !(instance.m_dragGo != null) && ZInput.IsGamepadActive() && IsContainerGroupActive(instance))
		{
			string buttonConfig = ((ConfigRegistry.ContainerTabsGamepadButton != null) ? ConfigRegistry.ContainerTabsGamepadButton.Value : "JoyRTrigger + JoyRStick");
			if (IsGamepadButtonTriggered(buttonConfig))
			{
				ToggleTab(instance, player);
				ResetGamepadButtonStatus(buttonConfig);
			}
		}
	}

	public static void Update(InventoryGui gui, Player player)
	{
		if (gui == null || player == null || ConfigRegistry.EnableContainerTabs == null || !ConfigRegistry.EnableContainerTabs.Value)
		{
			return;
		}
		if (_cachedExternalContainer == null || !_cachedExternalContainer)
		{
			Reset(gui);
			return;
		}
		if (!player.CanOpenBackpack())
		{
			if (_isViewingBackpack)
			{
				SwitchToChest(gui, player);
			}
			Reset(gui);
			return;
		}
		if (_isViewingBackpack)
		{
			if (_cachedExternalContainer.transform == null || player.transform == null)
			{
				return;
			}
			if (Vector3.Distance(_cachedExternalContainer.transform.position, player.transform.position) > gui.m_autoCloseDistance)
			{
				gui.CloseContainer();
				return;
			}
		}
		if (InventoryGuiPatches.CheckForTextInput() || (gui.m_splitDialog != null && gui.m_splitDialog.gameObject.activeInHierarchy) || gui.m_dragItem != null || gui.m_dragGo != null || ZInput.instance == null || ZInput.GetButton("JoyLTrigger") || ZInput.GetButton("JoyAltKeys") || ZInput.GetButton("JoyRTrigger") || Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift) || Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl))
		{
			return;
		}
		if (ZInput.IsGamepadActive())
		{
			CheckGamepadInput(player);
		}
		else if (ZInput.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.LeftArrow) || ZInput.GetKeyDown(KeyCode.Comma) || Input.GetKeyDown(KeyCode.Comma) || Input.GetKeyDown(KeyCode.Less))
		{
			if (_isViewingBackpack)
			{
				SwitchToChest(gui, player);
			}
		}
		else if ((ZInput.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.RightArrow) || ZInput.GetKeyDown(KeyCode.Period) || Input.GetKeyDown(KeyCode.Period) || Input.GetKeyDown(KeyCode.Greater)) && !_isViewingBackpack)
		{
			SwitchToBackpack(gui, player);
		}
	}

	public static void ClearExternalContainer(InventoryGui gui = null)
	{
		if (_cachedExternalContainer != null && (bool)_cachedExternalContainer)
		{
			try
			{
				if (_cachedExternalContainer.m_nview != null && _cachedExternalContainer.m_nview.IsValid())
				{
					_cachedExternalContainer.SetInUse(inUse: false);
				}
			}
			catch (Exception ex)
			{
				Bags.Log?.Debug("Exception in ClearExternalContainer: " + ex.Message);
			}
			_cachedExternalContainer = null;
		}
		_isViewingBackpack = false;
		if (gui == null)
		{
			gui = InventoryGui.instance;
		}
		if (gui != null)
		{
			if (_tabBar != null && (bool)_tabBar)
			{
				_tabBar.SetActive(value: false);
			}
			if (gui.m_containerName != null && (bool)gui.m_containerName)
			{
				gui.m_containerName.gameObject.SetActive(value: true);
			}
		}
	}

	public static void Reset(InventoryGui gui = null)
	{
		ClearExternalContainer(gui);
		if (gui == null)
		{
			gui = InventoryGui.instance;
		}
		if (gui != null && gui.m_currentContainer != null && gui.m_currentContainer.IsBackpackProxy())
		{
			InventoryGuiPatches.BackpackIsOpen = true;
		}
		else
		{
			InventoryGuiPatches.BackpackIsOpen = false;
		}
		BackpackKeyHints.HideHudHints();
	}

	public static void OnConfigDisabled()
	{
		InventoryGui instance = InventoryGui.instance;
		if (instance != null)
		{
			if (_isViewingBackpack && Player.m_localPlayer != null)
			{
				SwitchToChest(instance, Player.m_localPlayer);
			}
			if (_tabBar != null && (bool)_tabBar)
			{
				_tabBar.SetActive(value: false);
			}
			Reset(instance);
		}
	}

	public static void OnConfigEnabled()
	{
		InventoryGui instance = InventoryGui.instance;
		Player localPlayer = Player.m_localPlayer;
		if (instance != null && instance.IsContainerOpen() && instance.m_currentContainer != null && !instance.m_currentContainer.IsBackpackProxy() && localPlayer != null && localPlayer.CanOpenBackpack())
		{
			InitializeWithContainer(instance.m_currentContainer, instance, localPlayer);
		}
	}

	private static void UpdateTabVisuals()
	{
		if (!(_chestTabButton == null) && (bool)_chestTabButton && !(_backpackTabButton == null) && (bool)_backpackTabButton)
		{
			if (_isViewingBackpack)
			{
				_chestTabButton.interactable = true;
				_backpackTabButton.interactable = false;
			}
			else
			{
				_chestTabButton.interactable = false;
				_backpackTabButton.interactable = true;
			}
			Color color = new Color(1f, 0.85f, 0.35f, 1f);
			SetTabButtonColor(_chestTabButton, color);
			SetTabButtonColor(_backpackTabButton, color);
		}
	}

	private static TMP_Text GetPrimaryLabel(Button button)
	{
		if (button == null || !button)
		{
			return null;
		}
		Transform transform = button.transform.Find("Text");
		if (transform != null)
		{
			TMP_Text component = transform.GetComponent<TMP_Text>();
			if (component != null)
			{
				component.raycastTarget = false;
				return component;
			}
		}
		TMP_Text componentInChildren = button.GetComponentInChildren<TMP_Text>();
		if (componentInChildren != null)
		{
			componentInChildren.raycastTarget = false;
			return componentInChildren;
		}
		return null;
	}

	private static void SetTabButtonText(Button button, string text)
	{
		if (button == null || !button)
		{
			return;
		}
		TMP_Text primaryLabel = GetPrimaryLabel(button);
		if (primaryLabel != null)
		{
			primaryLabel.text = text;
			primaryLabel.color = new Color(1f, 0.85f, 0.35f, 1f);
			return;
		}
		Text componentInChildren = button.GetComponentInChildren<Text>();
		if (componentInChildren != null)
		{
			componentInChildren.text = text;
			componentInChildren.color = new Color(1f, 0.85f, 0.35f, 1f);
		}
	}

	private static void SetTabButtonColor(Button button, Color color)
	{
		if (button == null || !button)
		{
			return;
		}
		TMP_Text primaryLabel = GetPrimaryLabel(button);
		if (primaryLabel != null)
		{
			primaryLabel.color = color;
			return;
		}
		Text componentInChildren = button.GetComponentInChildren<Text>();
		if (componentInChildren != null)
		{
			componentInChildren.color = color;
		}
	}

	internal static void ResetSession()
	{
		_cachedExternalContainer = null;
		_isViewingBackpack = false;
		_tabBar = null;
		_chestTabButton = _backpackTabButton = null;
	}
}
