using System.Text;
using BepInEx.Configuration;
using AllInOne.Terrain.Caves.Patches;
using AllInOne.Terrain.Caves.Util;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AllInOne.Terrain.Caves.Digging;

internal static partial class DigHud
{
	private static void Fade(CanvasGroup? group, bool visible)
	{
		if (!(group == null))
		{
			group.alpha = Mathf.MoveTowards(group.alpha, visible ? 1f : 0f, Time.deltaTime * 8f);
			bool flag = group.alpha > 0.001f;
			if (group.gameObject.activeSelf != flag)
			{
				group.gameObject.SetActive(flag);
			}
		}
	}

	private static void RefreshBar()
	{
		if (_bar == null)
		{
			return;
		}
		bool flag = DigSettings.Shape == CaveSettings.DigShape.Cube;
		bool flag2 = DigSettings.Mode == CaveSettings.DigStyle.Blast;
		SetChip(_shapeSphere, _shapeSphereText, !flag);
		SetChip(_shapeCube, _shapeCubeText, flag);
		SetChip(_modeGradual, _modeGradualText, !flag2);
		SetChip(_modeBlast, _modeBlastText, flag2);
		float num = Mathf.Max(0.001f, DigSettings.MaxRadius);
		if (_radiusFill != null)
		{
			float num2 = Mathf.Clamp01(Shown.Radius / num);
			if (num2 != _barFill)
			{
				_barFill = num2;
				_radiusFill.rectTransform.anchorMax = new Vector2(num2, 1f);
			}
			_radiusFill.color = (ToolCapped ? FillCapped : ChipOn);
		}
		if (_radiusBlocked != null)
		{
			bool flag3 = _radiusCap < DigSettings.MaxRadius;
			if (_radiusBlocked.gameObject.activeSelf != flag3)
			{
				_radiusBlocked.gameObject.SetActive(flag3);
			}
			float num3 = (flag3 ? Mathf.Clamp01(_radiusCap / num) : 1f);
			if (flag3 && num3 != _barBlocked)
			{
				_barBlocked = num3;
				_radiusBlocked.rectTransform.anchorMin = new Vector2(num3, 0f);
			}
		}
		if (_radiusLabel != null)
		{
			_radiusLabel.text = SizeWord();
		}
		if (_radiusText != null)
		{
			_radiusText.text = Across();
		}
		if (_hintText != null)
		{
			_hintText.text = (DigSettings.CustomizationAllowed ? Format("$hearthbelow_dig_hint", KeyLabel(CaveSettings.DigShapeKey), KeyLabel(CaveSettings.DigModeKey), SizeWord()) : global::Localization.instance.Localize("$hearthbelow_dig_locked"));
		}
	}

	private static void RefreshStatus(ItemDrop.ItemData tool, bool held)
	{
		if (_statusText == null)
		{
			return;
		}
		string text = (CaveSettings.DigReadoutToolName.IsOn() ? (global::Localization.instance.Localize(tool.m_shared.m_name) + "   <color=#8C8880>|</color>   ") : "");
		string text2 = global::Localization.instance.Localize((DigSettings.Shape == CaveSettings.DigShape.Cube) ? "$hearthbelow_shape_cube" : "$hearthbelow_shape_sphere");
		string text3 = global::Localization.instance.Localize((DigSettings.Mode == CaveSettings.DigStyle.Blast) ? "$hearthbelow_mode_blast" : "$hearthbelow_mode_gradual");
		string text4 = text + text2 + "   <color=#8C8880>|</color>   " + text3 + "   <color=#8C8880>|</color>   " + Across() + Removed(tool);
		if (held)
		{
			_statusShownAt = Time.time;
		}
		if (text4 != _lastStatus)
		{
			_lastStatus = text4;
			_statusShownAt = Time.time;
		}
		_statusText.text = text4;
		if (_statusHint != null)
		{
			TMP_Text? statusHint = _statusHint;
			string text5;
			if (held)
			{
				text5 = "";
			}
			else
			{
				text5 = (DigSettings.CustomizationAllowed ? Format("$hearthbelow_dig_hold", KeyLabel(CaveSettings.DigControlsModifier), KeyLabel(CaveSettings.DigPreviewToggleKey)) : "");
			}
			statusHint.text = text5;
		}
	}

	private static string Format(string token, params string[] words)
	{
		string text = global::Localization.instance.Localize(token);
		for (int i = 0; i < words.Length; i++)
		{
			text = text.Replace("$" + i, words[i]);
		}
		return text;
	}

	private static string SizeWord()
	{
		return global::Localization.instance.Localize((Shown.Shape == CaveSettings.DigShape.Cube) ? "$hearthbelow_dig_edge" : "$hearthbelow_dig_diameter");
	}

	private static string Across()
	{
		float num = Shown.Radius * 2f;
		string text = ((Shown.Shape == CaveSettings.DigShape.Cube) ? Loc.T("cave.hud.square", num, num) : Loc.T("cave.hud.across", num));
		if (Shown.Mode != CaveSettings.DigStyle.Gradual)
		{
			return text;
		}
		float num2 = Mathf.Clamp(CaveSettings.DigDepthPerHit.Value, 0.25f, 2f) * 2f;
		return Loc.T("cave.hud.deep", text, num2);
	}

	private static string Removed(ItemDrop.ItemData tool)
	{
		float num = DigSettings.CutVolume(Shown.Radius, Shown.Shape, Shown.Mode);
		return Loc.T("cave.hud.volume", num, Stamina(tool));
	}

	private static string Stamina(ItemDrop.ItemData tool)
	{
		Attack attack = tool.m_shared?.m_attack;
		Player localPlayer = Player.m_localPlayer;
		if (attack == null || localPlayer == null || attack.m_attackStamina <= 0f)
		{
			return "";
		}
		float num = attack.m_attackStamina * DigSettings.CostFor(Shown);
		num -= num * 0.33f * localPlayer.GetSkillFactor(tool.m_shared.m_skillType);
		string arg = ((num > localPlayer.GetStamina()) ? "#D46A6A" : "#8C8880");
		return Loc.T("cave.hud.stamina", arg, num);
	}

	private static string KeyLabel(ConfigEntry<KeyboardShortcut> entry)
	{
		StringBuilder stringBuilder = new();
		foreach (KeyCode modifier in entry.Value.Modifiers)
		{
			stringBuilder.Append(PrettyKey(modifier)).Append(" + ");
		}
		return stringBuilder.Append(PrettyKey(entry.Value.MainKey)).ToString();
	}

	private static string PrettyKey(KeyCode key)
	{
		string text = key.ToString();
		if (text.StartsWith("Alpha"))
		{
			return text.Substring(5);
		}
		if (text.StartsWith("Keypad"))
		{
			return Loc.T("cave.hud.num", text.Substring(6));
		}
		if (text.StartsWith("Mouse"))
		{
			return Loc.T("cave.hud.mouse", text.Substring(5));
		}
		StringBuilder stringBuilder = new StringBuilder(text.Length + 4);
		for (int i = 0; i < text.Length; i++)
		{
			if (i > 0 && char.IsUpper(text[i]) && char.IsLower(text[i - 1]))
			{
				stringBuilder.Append(' ');
			}
			stringBuilder.Append(text[i]);
		}
		return stringBuilder.ToString();
	}

	private static void SetChip(Image? chip, TMP_Text? text, bool selected)
	{
		if (chip != null)
		{
			chip.color = (selected ? ChipOn : ChipOff);
		}
		if (text != null)
		{
			text.color = (selected ? TextOn : TextOff);
		}
	}
}
