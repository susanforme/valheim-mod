// Adapted from Azumatt AAA_Crafting 2.1.12. See Modules.md for provenance.
using System;
using System.Collections.Generic;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace AzuAntiArthriticCrafting.Patches
{
	[HarmonyPatch(typeof(InventoryGui))]
	public static class InventoryGuiPatches
	{
		internal static RectTransform? virtualKeyboardRoot;

		internal static TMP_InputField? targetInputField;

		internal static readonly List<Button> KeyboardButtons = new List<Button>();

		internal static int _selectedKeyIndex = -1;

		private static readonly string[] _keyboardLayout = new string[40]
		{
			"!", "@", "1", "2", "3", "4", "5", "6", "7", "8",
			"9", "0", "Q", "W", "E", "R", "T", "Y", "U", "I",
			"O", "P", "A", "S", "D", "F", "G", "H", "J", "K",
			"L", "Z", "X", "C", "V", "B", "N", "M", "Space", "Backspace"
		};

		[HarmonyPostfix]
		[HarmonyPatch("Awake")]
		public static void CreateVirtualKeyboard(InventoryGui __instance)
		{
			if (!(virtualKeyboardRoot != null))
			{
				virtualKeyboardRoot = new GameObject("VirtualKeyboardRoot").AddComponent<RectTransform>();
				virtualKeyboardRoot.gameObject.AddComponent<Localize>();
				virtualKeyboardRoot.SetParent(__instance.transform);
				virtualKeyboardRoot.localScale = Vector3.one;
				GridLayoutGroup gridLayoutGroup = virtualKeyboardRoot.gameObject.AddComponent<GridLayoutGroup>();
				gridLayoutGroup.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
				gridLayoutGroup.constraintCount = 10;
				gridLayoutGroup.cellSize = new Vector2(50f, 50f);
				gridLayoutGroup.spacing = new Vector2(5f, 5f);
				virtualKeyboardRoot.gameObject.SetActive(value: false);
				virtualKeyboardRoot.anchoredPosition = new Vector2(-200f, 0f);
				string[] keyboardLayout = _keyboardLayout;
				foreach (string key in keyboardLayout)
				{
					CreateKeyButton(__instance, key);
				}
			}
		}

		private static void CreateKeyButton(InventoryGui gui, string key)
		{
			if (gui.m_craftButton == null || virtualKeyboardRoot == null)
			{
				return;
			}
			Button button = UnityEngine.Object.Instantiate(gui.m_craftButton, virtualKeyboardRoot);
			button.gameObject.name = "AAACraftingVirtualKey_" + key;
			UIGamePad component = button.gameObject.GetComponent<UIGamePad>();
			string text;
			if (component.m_hint != null)
			{
				TextMeshProUGUI componentInChildren = component.m_hint.GetComponentInChildren<TextMeshProUGUI>(includeInactive: true);
				text = key;
				if (!(text == "Space"))
				{
					if (text == "Backspace")
					{
						if ((bool)componentInChildren)
						{
							componentInChildren.text = "<sprite=\"xbox\" name=\"button_x\">";
						}
					}
					else if ((bool)componentInChildren)
					{
						componentInChildren.text = "<sprite=\"xbox\" name=\"button_a\">";
					}
				}
				else if ((bool)componentInChildren)
				{
					componentInChildren.text = "<sprite=\"xbox\" name=\"button_y\">";
				}
			}
			UIGamePad uIGamePad = component;
			text = key;
			KeyCode keyCode = ((text == "Space") ? KeyCode.JoystickButton3 : ((!(text == "Backspace")) ? KeyCode.JoystickButton0 : KeyCode.JoystickButton2));
			uIGamePad.m_keyCode = keyCode;
			uIGamePad = component;
			string text2 = key;
			text = ((text2 == "Space") ? "JoyButtonY" : ((!(text2 == "Backspace")) ? "JoyButtonA" : "JoyButtonX"));
			uIGamePad.m_zinputKey = text;
			button.GetComponentInChildren<TMP_Text>().text = key switch
			{
				"Space" => Loc.T("ControlsInfoPanel.Space"),
				"Backspace" => Loc.T("keyboard.backspace"),
				_ => key
			};
			button.onClick = new Button.ButtonClickedEvent();
			button.onClick.AddListener(delegate
			{
				OnKeyPressed(key);
			});
			button.interactable = false;
			button.gameObject.SetActive(value: true);
			KeyboardButtons.Add(button);
		}

		private static void OnKeyPressed(string key)
		{
			if (targetInputField == null)
			{
				UnityEngine.Debug.LogWarning("No target input field assigned for the virtual keyboard.");
				return;
			}
			if (key == "Backspace")
			{
				if (!string.IsNullOrEmpty(targetInputField.text))
				{
					targetInputField.text = targetInputField.text.Substring(0, targetInputField.text.Length - 1);
				}
			}
			else if (key == "Space")
			{
				targetInputField.text += " ";
			}
			else
			{
				targetInputField.text += key;
			}
			targetInputField.ActivateInputField();
			targetInputField.caretPosition = targetInputField.text.Length;
		}

		[HarmonyPostfix]
		[HarmonyPatch("Show")]
		public static void ShowVirtualKeyboard()
		{
			if (!(virtualKeyboardRoot == null) && !(targetInputField == null))
			{
				virtualKeyboardRoot.gameObject.SetActive(value: true);
				if (KeyboardButtons.Count > 0)
				{
					SelectKey(0);
				}
				else
				{
					UnityEngine.Debug.LogWarning("No keyboard buttons available to select.");
				}
			}
		}

		[HarmonyPostfix]
		[HarmonyPatch("Hide")]
		public static void HideVirtualKeyboard()
		{
			if (!(virtualKeyboardRoot == null))
			{
				virtualKeyboardRoot.gameObject.SetActive(value: false);
				DeselectKey();
			}
		}

		private static void SelectKey(int index)
		{
			DeselectKey();
			if (index >= 0 && index < KeyboardButtons.Count)
			{
				_selectedKeyIndex = index;
				Button button = KeyboardButtons[_selectedKeyIndex];
				if (!(button != null))
				{
					return;
				}
				HighlightButton(button, highlight: true);
				button.interactable = true;
				foreach (Button keyboardButton in KeyboardButtons)
				{
					if (keyboardButton.name.Contains("Space") || keyboardButton.name.Contains("Backspace"))
					{
						keyboardButton.interactable = true;
					}
				}
				EventSystem.current?.SetSelectedGameObject(button.gameObject);
			}
			else
			{
				UnityEngine.Debug.LogWarning($"SelectKey: Invalid index {index}");
			}
		}

		private static void DeselectKey()
		{
			if (_selectedKeyIndex >= 0 && _selectedKeyIndex < KeyboardButtons.Count)
			{
				Button button = KeyboardButtons[_selectedKeyIndex];
				if (button != null)
				{
					HighlightButton(button, highlight: false);
					button.interactable = false;
				}
			}
			foreach (Button keyboardButton in KeyboardButtons)
			{
				if (!keyboardButton.name.Contains("Space") && !keyboardButton.name.Contains("Backspace"))
				{
					keyboardButton.interactable = false;
				}
			}
			_selectedKeyIndex = -1;
		}

		private static void HighlightButton(Button button, bool highlight)
		{
			ColorBlock colors = button.colors;
			colors.normalColor = (highlight ? Color.yellow : Color.white);
			colors.selectedColor = (highlight ? Color.yellow : Color.white);
			button.colors = colors;
			button.GetComponent<RectTransform>().localScale = (highlight ? new Vector3(1.1f, 1.1f, 1f) : Vector3.one);
		}

		public static void HandleJoystickNavigation(Vector2 direction)
		{
			if (KeyboardButtons.Count == 0)
			{
				UnityEngine.Debug.LogWarning("No buttons available for navigation.");
				return;
			}
			if (_selectedKeyIndex < 0)
			{
				UnityEngine.Debug.LogWarning("No key selected. Selecting the first key.");
				SelectKey(0);
				return;
			}
			int num = Mathf.CeilToInt((float)KeyboardButtons.Count / 10f);
			int num2 = _selectedKeyIndex / 10;
			int num3 = _selectedKeyIndex % 10;
			if (direction.y > 0f)
			{
				num2 = (num2 - 1 + num) % num;
			}
			else if (direction.y < 0f)
			{
				num2 = (num2 + 1) % num;
			}
			else if (direction.x > 0f)
			{
				num3 = (num3 + 1) % 10;
			}
			else if (direction.x < 0f)
			{
				num3 = (num3 - 1 + 10) % 10;
			}
			int num4 = num2 * 10 + num3;
			if (num4 >= 0 && num4 < KeyboardButtons.Count)
			{
				SelectKey(num4);
				if (ZInput.GetButtonDown("JoyButtonA") || ZInput.GetButtonDown("JoyJump"))
				{
					KeyboardButtons[_selectedKeyIndex].onClick.Invoke();
				}
			}
			else
			{
				UnityEngine.Debug.LogWarning($"HandleJoystickNavigation: Invalid new index {num4}");
			}
		}

		public static void SetTargetInputField(TMP_InputField? inputField)
		{
			if (ZInput.IsGamepadActive())
			{
				targetInputField = inputField;
				if (virtualKeyboardRoot != null && targetInputField != null)
				{
					virtualKeyboardRoot.gameObject.SetActive(value: true);
				}
				else if (virtualKeyboardRoot != null)
				{
					virtualKeyboardRoot.gameObject.SetActive(value: false);
				}
			}
		}
	}
	public class ControllerSupport
	{
		[HarmonyPatch(typeof(InventoryGui), "UpdateGamepad")]
		internal static class CheckForGamepadInventoryGuiUpdateRecipeGamepadInputPatch
		{
			private static bool _loggedError;

			private static void Postfix(InventoryGui __instance)
			{
				try
				{
					if (!PaginatorPatches.CraftingWindowInputField || !AAACraft.inputAmount || !__instance.m_inventoryGroup || !__instance.m_inventoryGroup.IsActive)
					{
						return;
					}
					if (!GetActiveGroupGameObject(__instance))
					{
						InventoryGuiPatches.SetTargetInputField(null);
					}
					else if ((bool)__instance.m_uiGroups[__instance.m_activeGroup].gameObject)
					{
						var active = __instance.m_uiGroups[__instance.m_activeGroup].gameObject;
						var field = active == PaginatorPatches.CraftingWindowInputField.gameObject ? PaginatorPatches.CraftingWindowInputField :
							active == AAACraft.inputAmount.gameObject ? AAACraft.inputAmount : null;
						if (field && field.isActiveAndEnabled)
						{
							FocusInputField(field);
							InventoryGuiPatches.SetTargetInputField(field);
							HandleJoysticks();
						}
						else InventoryGuiPatches.SetTargetInputField(null);
						if (__instance.ActiveGroup == 3)
						{
							HandlePageChange(__instance);
						}
					}
				}
				catch (Exception ex)
				{
					if (!_loggedError)
					{
						_loggedError = true;
						BatchCraftSettings.Log.LogError(ex.ToString());
					}
				}
			}

			private static GameObject? GetActiveGroupGameObject(InventoryGui gui)
			{
				UIGroupHandler[] uiGroups = gui.m_uiGroups;
				if (uiGroups == null)
				{
					return null;
				}
				int activeGroup = gui.m_activeGroup;
				if ((uint)activeGroup >= (uint)uiGroups.Length)
				{
					return null;
				}
				UIGroupHandler uIGroupHandler = uiGroups[activeGroup];
				if ((bool)uIGroupHandler)
				{
					return uIGroupHandler.gameObject;
				}
				return null;
			}

			internal static void HandleJoysticks()
			{
				Vector2 zero = Vector2.zero;
				if (ZInput.GetButtonDown("JoyLStickUp"))
				{
					zero.y = 1f;
				}
				if (ZInput.GetButtonDown("JoyLStickDown"))
				{
					zero.y = -1f;
				}
				if (ZInput.GetButtonDown("JoyLStickLeft"))
				{
					zero.x = -1f;
				}
				if (ZInput.GetButtonDown("JoyLStickRight"))
				{
					zero.x = 1f;
				}
				if (zero != Vector2.zero)
				{
					InventoryGuiPatches.HandleJoystickNavigation(zero);
				}
			}

			private static void HandlePageChange(InventoryGui inventoryGui)
			{
				if (ZInput.GetButtonDown("JoyDPadLeft") && PaginatorPatches.CraftingWindowPage > 1)
				{
					PaginatorPatches.CraftingWindowPage--;
					inventoryGui.UpdateCraftingPanel(false);
				}
				if (ZInput.GetButtonDown("JoyDPadRight") && PaginatorPatches.CraftingWindowPage < AzuAntiArthriticCrafting.Utilities.Utilities.GetMaxPage())
				{
					PaginatorPatches.CraftingWindowPage++;
					inventoryGui.UpdateCraftingPanel(false);
				}
			}

			internal static void FocusInputField(TMP_InputField inputField)
			{
				if (!(inputField == null) && !(EventSystem.current == null))
				{
					if (!inputField.interactable || !inputField.gameObject.activeInHierarchy)
					{
						inputField.gameObject.SetActive(value: true);
						inputField.interactable = true;
					}
					EventSystem.current.SetSelectedGameObject(inputField.gameObject);
					inputField.ActivateInputField();
				}
			}
		}

		[HarmonyPatch(typeof(InventoryGui), "Hide")]
		private static class InventoryGuiHidePatch
		{
			private static void Prefix(InventoryGui __instance)
			{
				ScrollableInputField.TurnOffHover();
				InventoryGuiPatches.SetTargetInputField(null);
				__instance.m_activeGroup = 1;
			}
		}

		[HarmonyPatch(typeof(InventoryGui), "OnDestroy")]
		private static class CleanUpstuffInventoryGuiDestroyPatch
		{
			private static void Postfix(InventoryGui __instance)
			{
				InventoryGuiPatches.virtualKeyboardRoot = null;
				InventoryGuiPatches.targetInputField = null;
				InventoryGuiPatches.KeyboardButtons.Clear();
				InventoryGuiPatches._selectedKeyIndex = -1;
			}
		}
	}
	[HarmonyPatch(typeof(InventoryGui), "Show")]
	internal static class InventoryGuiShowPatch
	{
		private static void Postfix(InventoryGui __instance)
		{
			TutorialOverlay.StartCraftingTutorial();
		}
	}
	[HarmonyPatch(typeof(InventoryGui), "UpdateRecipe")]
	internal static class DisableVariantButton
	{
		private static void Postfix(InventoryGui __instance)
		{
			__instance.m_variantButton.gameObject.SetActive(value: false);
			if ((bool)__instance.m_selectedRecipe.Recipe)
			{
				__instance.m_minStationLevelIcon.overrideSprite = (__instance.m_selectedRecipe.Recipe.m_craftingStation ? __instance.m_selectedRecipe.Recipe.m_craftingStation.m_icon : AzuAntiArthriticCrafting.Utilities.Utilities.FindSpriteByName("hands"));
				__instance.m_minStationLevelIcon.rectTransform.localScale = new Vector3(1.5f, 1.5f, 1.5f);
				RectTransform rectTransform = __instance.m_itemCraftType.transform as RectTransform;
				if (rectTransform != null)
				{
					rectTransform.SetInsetAndSizeFromParentEdge(RectTransform.Edge.Bottom, 65f, 18f);
					rectTransform.SetInsetAndSizeFromParentEdge(RectTransform.Edge.Left, 0f, 250f);
				}
				AzuAntiArthriticCrafting.Compatibility.Jewelcrafting.ChangeSocketLocation(__instance);
				AzuAntiArthriticCrafting.Compatibility.Jewelcrafting.ChangeSocketButtonLocation(__instance);
			}
		}
	}
}
