using AllInOne.InventoryFeatures.Storage;
using System;
using System.Collections.Generic;
using AdventureBackpacks.Configuration;
using AdventureBackpacks.Extensions;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AllInOne.InventoryFeatures.Interface;

public static class BackpackKeyHints
{
	[HarmonyPatch(typeof(KeyHints), "UpdateHints")]
	private static class KeyHintsUpdateHintsPatch
	{
		[HarmonyPrepare]
		private static bool Prepare()
		{
			return !PlayerExtensions.IsDedicatedOrHeadless();
		}

		[HarmonyPostfix]
		private static void Postfix(KeyHints __instance)
		{
			UpdateHints(__instance);
		}
	}

	private static GameObject _invHintKB;

	private static TMP_Text _invHintLabelKB;

	private static TMP_Text _invHintKeyKB;

	private static GameObject _invDropHintKB;

	private static TMP_Text _invDropHintLabelKB;

	private static TMP_Text _invDropHintKeyKB;

	private static GameObject _containerTabHintKB;

	private static TMP_Text _containerTabHintLabelKB;

	private static TMP_Text _containerTabHintKeyKB;

	private static GameObject _containerTabHintGP;

	private static TMP_Text _containerTabHintLabelGP;

	private static TMP_Text _containerTabHintKeyGP;

	private static GameObject _containerBpHintKB;

	private static TMP_Text _containerBpHintLabelKB;

	private static TMP_Text _containerBpHintKeyKB;

	private static GameObject _containerDropHintKB;

	private static TMP_Text _containerDropHintLabelKB;

	private static TMP_Text _containerDropHintKeyKB;

	private static Transform ResolveTransform(Transform root, string childName, UIInputHint inputHint, bool isGamepad)
	{
		if (root == null)
		{
			return null;
		}
		Transform transform = root.Find(childName);
		if (transform != null)
		{
			return transform;
		}
		if (inputHint != null)
		{
			if (!isGamepad && inputHint.m_mouseKeyboardHint != null)
			{
				return inputHint.m_mouseKeyboardHint.transform;
			}
			if (isGamepad && inputHint.m_gamepadHint != null)
			{
				return inputHint.m_gamepadHint.transform;
			}
		}
		return null;
	}

	private static string GetGamepadButtonDisplayName(string buttonName)
	{
		if (string.IsNullOrEmpty(buttonName))
		{
			return "";
		}
		if (buttonName.Contains("+"))
		{
			string[] array = buttonName.Split(new char[1] { '+' });
			List<string> list = new List<string>();
			for (int i = 0; i < array.Length; i++)
			{
				list.Add(GetSingleButtonDisplayName(array[i].Trim()));
			}
			return string.Join(" + ", list);
		}
		return GetSingleButtonDisplayName(buttonName.Trim());
	}

	private static string GetSingleButtonDisplayName(string singleButton)
	{
		string text = ((ZInput.instance != null) ? ZInput.instance.GetBoundKeyString(singleButton, emptyStringOnMissing: true) : "");
		if (!string.IsNullOrEmpty(text))
		{
			return text;
		}
		if (singleButton.Equals("JoyLStick", StringComparison.OrdinalIgnoreCase))
		{
			return "L3";
		}
		if (singleButton.Equals("JoyRStick", StringComparison.OrdinalIgnoreCase))
		{
			return "R3";
		}
		if (singleButton.Equals("JoyBack", StringComparison.OrdinalIgnoreCase))
		{
			return "Back";
		}
		if (singleButton.Equals("JoyStart", StringComparison.OrdinalIgnoreCase))
		{
			return "Start";
		}
		if (singleButton.Equals("JoyTabLeft", StringComparison.OrdinalIgnoreCase))
		{
			return "LB";
		}
		if (singleButton.Equals("JoyTabRight", StringComparison.OrdinalIgnoreCase))
		{
			return "RB";
		}
		if (singleButton.Equals("JoyLTrigger", StringComparison.OrdinalIgnoreCase) || singleButton.Equals("JoyAltKeys", StringComparison.OrdinalIgnoreCase))
		{
			return "LT";
		}
		if (singleButton.Equals("JoyRTrigger", StringComparison.OrdinalIgnoreCase))
		{
			return "RT";
		}
		if (singleButton.Equals("JoyButtonY", StringComparison.OrdinalIgnoreCase))
		{
			return "Y";
		}
		if (singleButton.Equals("JoyButtonX", StringComparison.OrdinalIgnoreCase))
		{
			return "X";
		}
		if (singleButton.Equals("JoyButtonA", StringComparison.OrdinalIgnoreCase))
		{
			return "A";
		}
		if (singleButton.Equals("JoyButtonB", StringComparison.OrdinalIgnoreCase))
		{
			return "B";
		}
		if (singleButton.Equals("JoyDPadUp", StringComparison.OrdinalIgnoreCase))
		{
			return "D-Up";
		}
		if (singleButton.Equals("JoyDPadDown", StringComparison.OrdinalIgnoreCase))
		{
			return "D-Down";
		}
		if (singleButton.Equals("JoyDPadLeft", StringComparison.OrdinalIgnoreCase))
		{
			return "D-Left";
		}
		if (singleButton.Equals("JoyDPadRight", StringComparison.OrdinalIgnoreCase))
		{
			return "D-Right";
		}
		return singleButton;
	}

	private static GameObject SetupHintRow(Transform parent, string hintName, ref TMP_Text labelOut, ref TMP_Text keyOut)
	{
		if (parent == null)
		{
			return null;
		}
		Transform transform = parent.Find(hintName);
		GameObject gameObject = ((transform != null) ? transform.gameObject : null);
		if (gameObject == null)
		{
			Transform transform2 = parent.Find("PrimaryAttack");
			if (transform2 == null && parent.childCount > 0)
			{
				transform2 = parent.GetChild(0);
			}
			if (transform2 == null)
			{
				return null;
			}
			gameObject = UnityEngine.Object.Instantiate(transform2.gameObject, parent, worldPositionStays: false);
			gameObject.name = hintName;
			gameObject.transform.SetAsLastSibling();
		}
		if (gameObject != null)
		{
			Localize component = gameObject.GetComponent<Localize>();
			if (component != null)
			{
				UnityEngine.Object.Destroy(component);
			}
			Transform transform3 = gameObject.transform.Find("Text");
			if (transform3 != null)
			{
				labelOut = transform3.GetComponent<TMP_Text>();
				Localize component2 = transform3.GetComponent<Localize>();
				if (component2 != null)
				{
					UnityEngine.Object.Destroy(component2);
				}
			}
			Transform transform4 = gameObject.transform.Find("key_bkg/Key") ?? gameObject.transform.Find("Key");
			if (transform4 != null)
			{
				keyOut = transform4.GetComponent<TMP_Text>();
				Localize component3 = transform4.GetComponent<Localize>();
				if (component3 != null)
				{
					UnityEngine.Object.Destroy(component3);
				}
			}
			else
			{
				TMP_Text[] componentsInChildren = gameObject.GetComponentsInChildren<TMP_Text>(includeInactive: true);
				foreach (TMP_Text tMP_Text in componentsInChildren)
				{
					if (tMP_Text != labelOut)
					{
						keyOut = tMP_Text;
						Localize component4 = tMP_Text.GetComponent<Localize>();
						if (component4 != null)
						{
							UnityEngine.Object.Destroy(component4);
						}
						break;
					}
				}
			}
		}
		return gameObject;
	}

	public static void HideHudHints()
	{
		if (_invHintKB != null && (bool)_invHintKB)
		{
			_invHintKB.SetActive(value: false);
		}
		if (_invDropHintKB != null && (bool)_invDropHintKB)
		{
			_invDropHintKB.SetActive(value: false);
		}
		if (_containerTabHintKB != null && (bool)_containerTabHintKB)
		{
			_containerTabHintKB.SetActive(value: false);
		}
		if (_containerTabHintGP != null && (bool)_containerTabHintGP)
		{
			_containerTabHintGP.SetActive(value: false);
		}
		if (_containerBpHintKB != null && (bool)_containerBpHintKB)
		{
			_containerBpHintKB.SetActive(value: false);
		}
		if (_containerDropHintKB != null && (bool)_containerDropHintKB)
		{
			_containerDropHintKB.SetActive(value: false);
		}
	}

	public static void HideAll()
	{
		HideHudHints();
		CleanupInventoryGuiHint();
	}

	private static void CleanupInventoryGuiHint()
	{
		if (InventoryGui.instance != null && InventoryGui.instance.m_player != null)
		{
			Transform transform = InventoryGui.instance.m_player.Find("AB_InventoryKeyHint");
			if (transform != null && (bool)transform.gameObject)
			{
				UnityEngine.Object.Destroy(transform.gameObject);
			}
		}
	}

	public static void UpdateHints(KeyHints keyHints)
	{
		CleanupInventoryGuiHint();
		if (keyHints == null || !InventoryGui.IsVisible())
		{
			HideHudHints();
			return;
		}
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null || !localPlayer.IsBackpackEquipped())
		{
			HideHudHints();
			return;
		}
		bool num = InventoryGui.instance != null && InventoryGui.instance.IsContainerOpen();
		bool flag = InventoryGuiPatches.BackpackIsOpen || (InventoryGui.instance != null && InventoryGui.instance.m_currentContainer != null && InventoryGui.instance.m_currentContainer.IsBackpackProxy());
		string text = ConfigRegistry.HotKeyOpen.Value.MainKey.ToString();
		string text2 = ConfigRegistry.HotKeyDrop.Value.MainKey.ToString();
		if (!num)
		{
			if (keyHints.m_inventoryHints != null && keyHints.m_inventoryHints.activeSelf)
			{
				Transform transform = keyHints.m_inventoryHints.transform;
				UIInputHint component = keyHints.m_inventoryHints.GetComponent<UIInputHint>();
				Transform transform2 = ResolveTransform(transform, "Keyboard", component, isGamepad: false);
				if (transform2 != null)
				{
					_invHintKB = SetupHintRow(transform2, "AB_InventoryBackpackHintKB", ref _invHintLabelKB, ref _invHintKeyKB);
					if (_invHintKB != null)
					{
						string text3 = (flag ? "$vapok_mod_close_backpack" : "$vapok_mod_backpack");
						string text4 = Loc.GameText(text3);
						if (_invHintKeyKB != null)
						{
							_invHintKeyKB.text = text;
						}
						if (_invHintLabelKB != null)
						{
							_invHintLabelKB.text = text4;
						}
						_invHintKB.SetActive(value: true);
					}
					if (ConfigRegistry.OutwardMode.Value)
					{
						_invDropHintKB = SetupHintRow(transform2, "AB_InventoryQuickDropHintKB", ref _invDropHintLabelKB, ref _invDropHintKeyKB);
						if (_invDropHintKB != null)
						{
							string text5 = Loc.GameText("$vapok_mod_drop_backpack");
							if (_invDropHintKeyKB != null)
							{
								_invDropHintKeyKB.text = text2;
							}
							if (_invDropHintLabelKB != null)
							{
								_invDropHintLabelKB.text = text5;
							}
							_invDropHintKB.SetActive(value: true);
						}
					}
					else if (_invDropHintKB != null && (bool)_invDropHintKB)
					{
						_invDropHintKB.SetActive(value: false);
					}
					if (transform2 is RectTransform layoutRoot)
					{
						LayoutRebuilder.ForceRebuildLayoutImmediate(layoutRoot);
					}
				}
			}
			if (_containerTabHintKB != null && (bool)_containerTabHintKB)
			{
				_containerTabHintKB.SetActive(value: false);
			}
			if (_containerTabHintGP != null && (bool)_containerTabHintGP)
			{
				_containerTabHintGP.SetActive(value: false);
			}
			if (_containerBpHintKB != null && (bool)_containerBpHintKB)
			{
				_containerBpHintKB.SetActive(value: false);
			}
			if (_containerDropHintKB != null && (bool)_containerDropHintKB)
			{
				_containerDropHintKB.SetActive(value: false);
			}
			return;
		}
		if (keyHints.m_inventoryWithContainerHints != null && keyHints.m_inventoryWithContainerHints.activeSelf)
		{
			Transform transform3 = keyHints.m_inventoryWithContainerHints.transform;
			UIInputHint component2 = keyHints.m_inventoryWithContainerHints.GetComponent<UIInputHint>();
			Transform transform4 = ResolveTransform(transform3, "Keyboard", component2, isGamepad: false);
			Transform transform5 = ResolveTransform(transform3, "Gamepad", component2, isGamepad: true);
			bool flag2 = ContainerTabs.HasActiveExternalContainer && ConfigRegistry.EnableContainerTabs.Value;
			if (transform4 != null)
			{
				if (flag2)
				{
					_containerTabHintKB = SetupHintRow(transform4, "AB_ContainerTabHintKB", ref _containerTabHintLabelKB, ref _containerTabHintKeyKB);
					if (_containerTabHintKB != null)
					{
						string text6 = Loc.GameText("$vapok_mod_switch_container");
						if (_containerTabHintKeyKB != null)
						{
							_containerTabHintKeyKB.text = "< / >";
						}
						if (_containerTabHintLabelKB != null)
						{
							_containerTabHintLabelKB.text = text6;
						}
						_containerTabHintKB.SetActive(value: true);
					}
				}
				else if (_containerTabHintKB != null && (bool)_containerTabHintKB)
				{
					_containerTabHintKB.SetActive(value: false);
				}
				if (!flag2)
				{
					_containerBpHintKB = SetupHintRow(transform4, "AB_ContainerBpHintKB", ref _containerBpHintLabelKB, ref _containerBpHintKeyKB);
					if (_containerBpHintKB != null)
					{
						string text7 = (flag ? "$vapok_mod_close_backpack" : "$vapok_mod_backpack");
						string text8 = Loc.GameText(text7);
						if (_containerBpHintKeyKB != null)
						{
							_containerBpHintKeyKB.text = text;
						}
						if (_containerBpHintLabelKB != null)
						{
							_containerBpHintLabelKB.text = text8;
						}
						_containerBpHintKB.SetActive(value: true);
					}
				}
				else if (_containerBpHintKB != null && (bool)_containerBpHintKB)
				{
					_containerBpHintKB.SetActive(value: false);
				}
				if (ConfigRegistry.OutwardMode.Value)
				{
					_containerDropHintKB = SetupHintRow(transform4, "AB_ContainerQuickDropHintKB", ref _containerDropHintLabelKB, ref _containerDropHintKeyKB);
					if (_containerDropHintKB != null)
					{
						string text9 = Loc.GameText("$vapok_mod_drop_backpack");
						if (_containerDropHintKeyKB != null)
						{
							_containerDropHintKeyKB.text = text2;
						}
						if (_containerDropHintLabelKB != null)
						{
							_containerDropHintLabelKB.text = text9;
						}
						_containerDropHintKB.SetActive(value: true);
					}
				}
				else if (_containerDropHintKB != null && (bool)_containerDropHintKB)
				{
					_containerDropHintKB.SetActive(value: false);
				}
				if (transform4 is RectTransform layoutRoot2)
				{
					LayoutRebuilder.ForceRebuildLayoutImmediate(layoutRoot2);
				}
			}
			if (transform5 != null)
			{
				string text10 = ((ConfigRegistry.ContainerTabsGamepadButton != null) ? ConfigRegistry.ContainerTabsGamepadButton.Value : "JoyRTrigger + JoyRStick");
				if (flag2 && !string.IsNullOrEmpty(text10) && !text10.Equals("None", StringComparison.OrdinalIgnoreCase) && ContainerTabs.IsContainerGroupActive(InventoryGui.instance))
				{
					_containerTabHintGP = SetupHintRow(transform5, "AB_ContainerTabHintGP", ref _containerTabHintLabelGP, ref _containerTabHintKeyGP);
					if (_containerTabHintGP != null)
					{
						string text11 = Loc.GameText("$vapok_mod_switch_container");
						string gamepadButtonDisplayName = GetGamepadButtonDisplayName(text10);
						if (_containerTabHintLabelGP != null)
						{
							_containerTabHintLabelGP.text = text11;
							if (_containerTabHintKeyGP != null)
							{
								_containerTabHintKeyGP.text = gamepadButtonDisplayName;
							}
						}
						else if (_containerTabHintKeyGP != null)
						{
							_containerTabHintKeyGP.text = (gamepadButtonDisplayName + " " + text11).Trim();
						}
						_containerTabHintGP.SetActive(value: true);
					}
				}
				else if (_containerTabHintGP != null && (bool)_containerTabHintGP)
				{
					_containerTabHintGP.SetActive(value: false);
				}
				if (transform5 is RectTransform layoutRoot3)
				{
					LayoutRebuilder.ForceRebuildLayoutImmediate(layoutRoot3);
				}
			}
		}
		if (_invHintKB != null && (bool)_invHintKB)
		{
			_invHintKB.SetActive(value: false);
		}
		if (_invDropHintKB != null && (bool)_invDropHintKB)
		{
			_invDropHintKB.SetActive(value: false);
		}
	}
}
