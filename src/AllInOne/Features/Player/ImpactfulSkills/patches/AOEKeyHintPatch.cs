using HarmonyLib;
using ImpactfulSkills.modules.Multiplant;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ImpactfulSkills.patches;

[HarmonyPatch(typeof(KeyHints), "UpdateHints")]
public static class AOEKeyHintPatch
{
	private static GameObject _hintObj;

	private static TextMeshProUGUI _keyText;

	private static void Postfix(KeyHints __instance)
	{
		if (!PlantGrid.GridPlantingActive || !PlantGrid.HoldingCultivator() || !ValConfig.EnableFarmingMultiPlant.Value)
		{
			if (_hintObj != null)
			{
				_hintObj.SetActive(value: false);
			}
		}
		else if (!(_hintObj == null) || TryCreateHint(__instance))
		{
			_hintObj.SetActive(value: true);
			_keyText.text = ValConfig.AOEToggleHotkey.Value.ToString();
		}
	}

	private static bool TryCreateHint(KeyHints instance)
	{
		if (instance.m_buildHints == null)
		{
			return false;
		}
		Transform transform = instance.m_buildHints.transform.Find("Keyboard");
		if (transform == null)
		{
			Logger.LogWarning("AOE toggle hint: could not find 'Keyboard' build-hint root.");
			return false;
		}
		Transform transform2 = transform.Find("Copy");
		if (transform2 == null)
		{
			Logger.LogWarning("AOE toggle hint: could not find 'Copy' build-hint template.");
			return false;
		}
		_hintObj = Object.Instantiate(transform2.gameObject, transform);
		_hintObj.name = "AOEToggleHint";
		Transform transform3 = _hintObj.transform;
		for (int i = 2; i < transform3.childCount; i++)
		{
			transform3.GetChild(i).gameObject.SetActive(value: false);
		}
		Transform child = transform3.GetChild(0);
		TextMeshProUGUI component = child.GetComponent<TextMeshProUGUI>();
		if (component != null)
		{
			component.text = Localization.instance.Localize("$aoe_features_hint");
		}
		LayoutElement component2 = child.GetComponent<LayoutElement>();
		if (component2 != null)
		{
			component2.preferredWidth = 75f;
		}
		_keyText = transform3.GetChild(1).GetChild(0).GetComponent<TextMeshProUGUI>();
		if (_keyText == null)
		{
			Logger.LogWarning("AOE toggle hint: cloned row is missing its key text component.");
			Object.Destroy(_hintObj);
			_hintObj = null;
			return false;
		}
		return true;
	}
}
