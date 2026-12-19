// Adapted from PlantEasily 2.3.1, Copyright © Advize 2022. See Modules.md.
using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AllInOne.Planting;

[HarmonyPatch]
internal static class HoverTextPatches
{
	private static string CurrentModifierKey
	{
		get
		{
			if (!ZInput.GamepadActive)
			{
				return KeyHintPatches.KeyboardHarvestModifierKeyLocalized ?? ModContext.config.KeyboardHarvestModifierKey.ToString();
			}
			return "$KEY_AltKeys";
		}
	}

	private static bool ShouldShowHints()
	{
		if (ModContext.config.ModActive && ModContext.config.EnableBulkHarvest)
		{
			return ModContext.config.ShowHoverKeyHints;
		}
		return false;
	}

	private static string BuildAreaHint(string actionText)
	{
		// Valheim's token delimiters do not include full-width punctuation.
		// Resolve the action before placing it next to localized text.
		return Loc.T("Hints.area", CurrentModifierKey, Loc.GameText(actionText));
	}

	[HarmonyPatch(typeof(Beehive), "GetHoverText")]
	private static void Postfix(Beehive __instance, ref string __result)
	{
		if (ShouldShowHints())
		{
			bool num = !PrivateArea.CheckAccess(__instance.transform.position, 0f, flash: false);
			bool flag = __instance.GetHoneyLevel() > 0;
			if (!num && flag)
			{
				string text = BuildAreaHint(__instance.m_extractText);
				__result += Localization.instance.Localize(text);
			}
		}
	}

	[HarmonyPatch(typeof(Pickable), "GetHoverText")]
	private static void Postfix(Pickable __instance, ref string __result)
	{
		if (ModContext.config.ModActive && !__instance.GetPicked() && __instance.GetEnabled != 0)
		{
			string text = ShouldShowHints() ? BuildAreaHint("$inventory_pickup") : "";
			if (ModContext.config.ReplantOnHarvest && ModContext.config.ShowHoverReplantHint &&
				ReplantDB.Registry.ContainsKey(Utils.GetPrefabName(__instance.gameObject)) &&
				ReplantDB.Registry.TryGetValue(ModUtils.GetReplantPrefabKey(__instance), out var value))
			{
				text += Loc.T("Hints.Replant_as", value.Pickable.GetHoverName());
			}
			__result += Localization.instance.Localize(text);
		}
	}
}
[HarmonyPatch]
internal static class KeyHintPatches
{
	internal static string KeyboardHarvestModifierKeyLocalized;

	private static GameObject _keyboardHint;

	private static GameObject _gamepadHint;

	private static readonly Dictionary<string, string> _inputBindingPathToButtonDefNames = new Dictionary<string, string>();

	internal static void UpdateKeyHintText()
	{
		if ((bool)_keyboardHint)
		{
			UpdateKeyboardHints();
		}
		if ((bool)_gamepadHint)
		{
			UpdateGamepadHints();
		}
	}

	[HarmonyPatch(typeof(KeyHints), "Start")]
	[HarmonyPostfix]
	private static void Start()
	{
		CreateKeyBoardHints();
	}

	[HarmonyPatch(typeof(KeyHints), "ApplySettings")]
	[HarmonyPrefix]
	private static void ApplySettings()
	{
		UpdateKeyHintText();
	}

	[HarmonyPatch(typeof(KeyHints), "SetGamePadBindings")]
	[HarmonyPostfix]
	private static void SetGamePadBindings()
	{
		if (!_gamepadHint)
		{
			CreateGamepadHints();
		}
		UpdateGamepadHints();
	}

	[HarmonyPatch(typeof(KeyHints), "UpdateHints")]
	[HarmonyPostfix]
	private static void UpdateHints() => SetKeyHintsActive();

	[HarmonyPatch(typeof(ZInput), "AddButton", new Type[]
	{
		typeof(string),
		typeof(string),
		typeof(bool),
		typeof(bool),
		typeof(bool),
		typeof(float),
		typeof(float)
	})]
	[HarmonyPrefix]
	private static void AddButton(string name, string path)
	{
		if (!string.IsNullOrEmpty(path)) _inputBindingPathToButtonDefNames[path] = name;
	}

	private static void CreateKeyBoardHints()
	{
		Transform transform = KeyHints.m_instance.m_buildHints.transform.Find("Keyboard");
		if (!transform || !transform.Find("Copy") || transform.Find("Copy").childCount < 4) return;
		_keyboardHint = UnityEngine.Object.Instantiate(transform.Find("Copy").gameObject, transform);
		_keyboardHint.name = "Resize Grid";
		Transform transform2 = _keyboardHint.transform;
		Transform child = transform2.GetChild(0);
		transform2.SetSiblingIndex(3);
		child.GetComponent<TextMeshProUGUI>().text = Loc.T("MainConfig.Grid_Size");
		child.GetComponent<LayoutElement>().preferredWidth = 75f;
		GameObject gameObject = transform2.GetChild(1).gameObject;
		for (int i = 0; i < 3; i++)
		{
			UnityEngine.Object.Instantiate(gameObject, transform2);
		}
		UpdateKeyboardHints();
	}

	private static void CreateGamepadHints()
	{
		Transform transform = KeyHints.m_instance.m_buildHints.transform.Find("Gamepad");
		if (!transform) return;
		var template = transform.GetComponentsInChildren<Transform>(true)
			.FirstOrDefault(x => x.gameObject.name == "Text - Copy Alt1/2");
		if (!template) return;
		_gamepadHint = UnityEngine.Object.Instantiate(template.gameObject, transform);
		_gamepadHint.name = "Resize Grid";
		_gamepadHint.transform.SetSiblingIndex(3);
	}

	private static void UpdateKeyboardHints()
	{
		KeyboardHarvestModifierKeyLocalized = KeyCodeToLocalizableString(ModContext.config.KeyboardHarvestModifierKey);
		Localization instance = Localization.instance;
		Transform transform = _keyboardHint.transform;
		transform.GetChild(1).GetChild(0).GetComponent<TextMeshProUGUI>()
			.text = instance.Localize(KeyCodeToLocalizableString(ModContext.config.KeyboardModifierKey));
		transform.GetChild(3).GetChild(0).GetComponent<TextMeshProUGUI>()
			.text = instance.Localize(KeyCodeToLocalizableString(ModContext.config.DecreaseXKey));
		transform.GetChild(4).GetChild(0).GetComponent<TextMeshProUGUI>()
			.text = instance.Localize(KeyCodeToLocalizableString(ModContext.config.IncreaseYKey));
		transform.GetChild(5).GetChild(0).GetComponent<TextMeshProUGUI>()
			.text = instance.Localize(KeyCodeToLocalizableString(ModContext.config.IncreaseXKey));
		transform.GetChild(6).GetChild(0).GetComponent<TextMeshProUGUI>()
			.text = instance.Localize(KeyCodeToLocalizableString(ModContext.config.DecreaseYKey));
	}

	private static string KeyCodeToLocalizableString(KeyCode keyCode)
	{
		string text = ZInput.KeyCodeToPath(keyCode);
		if (string.IsNullOrEmpty(text)) return keyCode.ToString();
		string text2 = ZInput.instance.MapKeyFromPath(text);
		if (string.IsNullOrEmpty(text2)) return keyCode.ToString();
		string text3 = text2.Substring(0, 1).ToLower() + text2.Substring(1);
		string value;
		string name = (_inputBindingPathToButtonDefNames.TryGetValue(text, out value) ? value : "");
		string text4 = ZInput.instance.GetBoundKeyString(name, emptyStringOnMissing: true);
		if (text3.EndsWith("Arrow"))
		{
			switch (text3)
			{
			case "upArrow":
				text4 = "↑";
				break;
			case "rightArrow":
				text4 = "→";
				break;
			case "downArrow":
				text4 = "↓";
				break;
			case "leftArrow":
				text4 = "←";
				break;
			}
		}
		string value2;
		if (text4 == "")
		{
			return ZInput.s_keyLocalizationMap.TryGetValue(text3, out value2) ? value2 : ZInput.KeyCodeToDisplayName(keyCode);
		}
		return text4;
	}

	private static void UpdateGamepadHints()
	{
		string key = ZInput.KeyCodeToPath(ModContext.config.GamepadModifierKey);
		if (!_gamepadHint) return;
		string boundKeyString = key != null && _inputBindingPathToButtonDefNames.TryGetValue(key, out var name)
			? ZInput.instance.GetBoundKeyString(name) : ModContext.config.GamepadModifierKey.ToString();
		if (_gamepadHint.TryGetComponent<TextMeshProUGUI>(out var component))
		{
			string[] array = new string[4] { "JoyDPadLeft", "JoyDPadUp", "JoyDPadRight", "JoyDPadDown" };
			string full = "";
			Array.ForEach(array, delegate(string gamepadKey)
			{
				full += ZInput.instance.GetBoundKeyString(gamepadKey);
			});
			component.text = Loc.T("Hints.Grid_Size") + boundKeyString + " + " + full;
			Localization.instance.Localize(component.transform);
		}
	}

	private static void SetKeyHintsActive()
	{
		bool active = ModContext.config.ModActive && ModContext.config.ShowHUDKeyHints && ModUtils.HoldingCultivator;
		if (_keyboardHint) _keyboardHint.SetActive(active);
		if (_gamepadHint) _gamepadHint.SetActive(active);
	}
}

[HarmonyPatch]
internal static class UIPatches
{
	[HarmonyPostfix, HarmonyPatch(typeof(Hud), "SetupPieceInfo")]
	private static void AllInOne_GridShortage(Hud __instance, Piece piece)
	{
		if (!ModContext.config.ModActive || !ModUtils.HoldingCultivator || !PlacementState.PlacementGhost ||
			!piece || piece != Player.m_localPlayer.GetSelectedPiece() || GhostGrid.Rebuilding ||
			GhostGrid.MaxActiveGhosts < 1 || GhostGrid.Affordable > GhostGrid.MaxActiveGhosts) return;
		__instance.m_pieceDescription.text += "\n" + Loc.T("Planting.gridShortage", GhostGrid.MaxActiveGhosts + 1, GhostGrid.Affordable);
	}

	[HarmonyPatch(typeof(InventoryGui), "SetupRequirement")]
	[HarmonyPriority(0)]
	private static void Postfix(Transform elementRoot, Piece.Requirement req)
	{
		if (ModContext.config.ModActive && ModUtils.HoldingCultivator && PlacementState.PlacementGhost && GhostGrid.MaxActiveGhosts >= 1 && ModContext.config.ShowCost)
		{
			var amount = elementRoot.transform.Find("res_amount");
			if (!amount || !amount.TryGetComponent<TMP_Text>(out var component)) return;
			int num = Mathf.Min(ModContext.config.Rows * ModContext.config.Columns, ModContext.config.MaxConcurrentPlacements);
			string text = ((ModContext.config.CostDisplayStyle != CostDisplayStyle.TotalCount) ? $"({req.m_amount * num})" : ((ModContext.config.CostDisplayLocation == CostDisplayLocation.LeftSide) ? $"{num}x" : $"x{num}"));
			component.text = ((ModContext.config.CostDisplayLocation == CostDisplayLocation.LeftSide) ? (text + component.text) : (component.text + text));
		}
	}
}
