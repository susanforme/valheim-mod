// Adapted from shudnal My Little UI 1.2.35. See Modules.md.
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using TMPro;
using UnityEngine;

namespace AllInOne.Display;

internal static class CustomStatusEffectsList
{
	[HarmonyPatch(typeof(Hud), "Awake")]
	public static class Hud_Awake_CustomTemplate
	{
		[HarmonyBefore(new string[] { "Azumatt.MinimalUI", "org.bepinex.plugins.passivepowers" })]
		public static void Postfix()
		{
			UpdateStatusEffectList();
		}
	}

	[HarmonyPatch(typeof(Hud), "OnDestroy")]
	public static class Hud_OnDestroy_CustomTemplate
	{
		public static void Prefix()
		{
			m_statusEffectTemplate = null;
			m_statusEffectTemplateOriginal = null;
			m_shipWindIndicatorRootPositionOriginal = Vector2.zero;
			m_shipWindIconRootPositionOriginal = Vector2.zero;
		}
	}

	[HarmonyPatch(typeof(Hud), "UpdateStatusEffects")]
	public static class Hud_UpdateStatusEffects_Patch
	{
		[HarmonyAfter(new string[] { "Azumatt.MinimalUI", "org.bepinex.plugins.passivepowers" })]
		public static void Postfix(Hud __instance, List<StatusEffect> statusEffects, List<RectTransform> ___m_statusEffects)
		{
			if (!DisplayModule.Enabled || !GetStatusEffectsPositionEnabled())
			{
				return;
			}
			for (int i = 0; i < ___m_statusEffects.Count; i++)
			{
				___m_statusEffects[i].anchoredPosition = GetStatusEffectPosition(i);
				if (GetStatusEffectsElementEnabled())
				{
					TMP_Text component = ___m_statusEffects[i].Find("TimeText").GetComponent<TMP_Text>();
					bool flag = !component.gameObject.activeSelf;
					TMP_Text component2 = ___m_statusEffects[i].Find("Name").GetComponent<TMP_Text>();
					if (string.IsNullOrWhiteSpace(component2.text) && i < statusEffects.Count)
					{
						component2.SetText(Localization.instance.Localize(statusEffects[i].m_name));
					}
					component2.verticalAlignment = (flag ? VerticalAlignmentOptions.Middle : VerticalAlignmentOptions.Top);
					component2.textWrappingMode = (flag ? TextWrappingModes.Normal : TextWrappingModes.NoWrap);
					component2.overflowMode = ((!flag) ? TextOverflowModes.Truncate : TextOverflowModes.Overflow);
					component.verticalAlignment = ((!flag && string.IsNullOrWhiteSpace(component2.text)) ? VerticalAlignmentOptions.Middle : VerticalAlignmentOptions.Bottom);
				}
			}
			Transform transform = __instance.m_statusEffectListRoot.Find("WeightSE");
			if (transform != null)
			{
				transform.GetComponent<RectTransform>().anchoredPosition = GetStatusEffectPosition(___m_statusEffects.Count);
				transform.Find("TimeText").GetComponent<TMP_Text>().verticalAlignment = VerticalAlignmentOptions.Middle;
			}
		}
	}

	[HarmonyPatch(typeof(Game), "UpdateNoMap")]
	public static class Game_UpdateNoMap_UpdateForecastPosition
	{
		public static void Postfix()
		{
			if (DisplayModule.Enabled)
			{
				UpdateStatusEffectList();
			}
		}
	}

	private const string templateName = "SE_Template_MLU";

	private static RectTransform m_statusEffectTemplateOriginal;

	private static Vector2 m_statusEffectListRootPositionOriginal = Vector2.zero;

	private static RectTransform m_statusEffectTemplate;

	private static Vector2 m_shipWindIndicatorRootPositionOriginal = Vector2.zero;

	private static Vector2 m_shipWindIconRootPositionOriginal = Vector2.zero;

	private static Vector3 GetStatusEffectPosition(int i)
	{
		float num = i * (DisplayModule.UseNomapLayout() ? (DisplayModule.statusEffectsPositionSpacingNomap.Value + DisplayModule.statusEffectsElementSizeNomap.Value) : (DisplayModule.statusEffectsPositionSpacing.Value + DisplayModule.statusEffectsElementSize.Value));
		DisplayModule.ListDirection listDirection = (DisplayModule.UseNomapLayout() ? DisplayModule.statusEffectsFillingDirectionNomap.Value : DisplayModule.statusEffectsFillingDirection.Value);
		Vector3 result = listDirection switch
		{
			DisplayModule.ListDirection.LeftToRight => new Vector3(num, 0f, 0f),
			DisplayModule.ListDirection.RightToLeft => new Vector3(0f - num, 0f, 0f),
			DisplayModule.ListDirection.TopToBottom => new Vector3(0f, 0f - num, 0f),
			DisplayModule.ListDirection.BottomToTop => new Vector3(0f, num, 0f),
			_ => new Vector3(0f - num, 0f, 0f),
		};
		return result;
	}

	public static void UpdateStatusEffectList()
	{
		InitializeStatusEffectTemplate();
		ChangeSailingIndicator();
	}

	public static void InitializeStatusEffectTemplate()
	{
		if (!(Hud.instance == null))
		{
			if (m_statusEffectTemplateOriginal == null)
			{
				m_statusEffectTemplateOriginal = Hud.instance.m_statusEffectTemplate;
				m_statusEffectListRootPositionOriginal = Hud.instance.m_statusEffectListRoot.anchoredPosition;
			}
			if (m_statusEffectTemplate == null)
			{
				m_statusEffectTemplate = UnityEngine.Object.Instantiate(m_statusEffectTemplateOriginal, Hud.instance.m_statusEffectListRoot);
			}
			m_statusEffectTemplate.gameObject.SetActive(value: false);
			m_statusEffectTemplate.name = "SE_Template_MLU";
			int num = (DisplayModule.UseNomapLayout() ? DisplayModule.statusEffectsElementSizeNomap.Value : DisplayModule.statusEffectsElementSize.Value);
			RectTransform component = m_statusEffectTemplate.Find("Icon").GetComponent<RectTransform>();
			component.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, num);
			component.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, num);
			component.anchoredPosition = new Vector2(-num, 0f);
			RectTransform component2 = m_statusEffectTemplate.Find("Cooldown").GetComponent<RectTransform>();
			component2.sizeDelta = component.sizeDelta;
			component2.anchoredPosition = component.anchoredPosition;
			RectTransform component3 = m_statusEffectTemplate.Find("Name").GetComponent<RectTransform>();
			component3.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, num + 4);
			component3.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, 200f);
			component3.anchorMin = Vector2.one;
			component3.anchorMax = Vector2.one;
			component3.localPosition = new Vector2(64f, component.localPosition.y);
			TextMeshProUGUI component4 = component3.GetComponent<TextMeshProUGUI>();
			component4.alignment = TextAlignmentOptions.TopLeft;
			component4.textWrappingMode = TextWrappingModes.NoWrap;
			component4.fontSizeMax = num / 2;
			component4.fontSizeMin = num / 2;
			RectTransform component5 = m_statusEffectTemplate.Find("TimeText").GetComponent<RectTransform>();
			component5.sizeDelta = component3.sizeDelta;
			component5.anchorMin = component3.anchorMin;
			component5.anchorMax = component3.anchorMax;
			component5.localPosition = component3.localPosition;
			TextMeshProUGUI component6 = component5.GetComponent<TextMeshProUGUI>();
			component6.alignment = TextAlignmentOptions.BottomLeft;
			component6.textWrappingMode = component4.textWrappingMode;
			component6.fontSizeMax = component4.fontSizeMax;
			component6.fontSizeMin = component4.fontSizeMin;
			if (Hud.instance.m_statusEffects.Count > 0)
			{
				UnityEngine.Object.Destroy(Hud.instance.m_statusEffects.Last().gameObject);
				Hud.instance.m_statusEffects.RemoveAt(Hud.instance.m_statusEffects.Count - 1);
			}
			Hud.instance.m_statusEffectListRoot.anchoredPosition = ((DisplayModule.Enabled && GetStatusEffectsPositionEnabled()) ? GetStatusEffectsPositionAnchor() : m_statusEffectListRootPositionOriginal);
			Hud.instance.m_statusEffectTemplate = ((DisplayModule.Enabled && GetStatusEffectsElementEnabled()) ? m_statusEffectTemplate : m_statusEffectTemplateOriginal);
		}
	}

	public static void ChangeSailingIndicator()
	{
		if (!(Hud.instance == null))
		{
			if (m_shipWindIndicatorRootPositionOriginal == Vector2.zero)
			{
				m_shipWindIndicatorRootPositionOriginal = Hud.instance.m_shipWindIndicatorRoot.anchoredPosition;
				m_shipWindIconRootPositionOriginal = Hud.instance.m_shipHudRoot.transform.Find("PowerIcon").GetComponent<RectTransform>().anchoredPosition;
			}
			Hud.instance.m_shipWindIndicatorRoot.anchoredPosition = ((DisplayModule.Enabled && GetSailingIndicatorEnabled()) ? GetSailingIndicatorWindIndicatorPosition() : m_shipWindIndicatorRootPositionOriginal);
			Hud.instance.m_shipWindIndicatorRoot.localScale = Vector3.one * ((DisplayModule.Enabled && GetSailingIndicatorEnabled()) ? GetSailingIndicatorWindIndicatorScale() : 1f);
			Hud.instance.m_shipHudRoot.transform.Find("PowerIcon").GetComponent<RectTransform>().anchoredPosition = ((DisplayModule.Enabled && GetSailingIndicatorEnabled()) ? GetSailingIndicatorPowerIconPosition() : m_shipWindIconRootPositionOriginal);
			Hud.instance.m_shipHudRoot.transform.Find("PowerIcon").GetComponent<RectTransform>().localScale = Vector3.one * ((DisplayModule.Enabled && GetSailingIndicatorEnabled()) ? GetSailingIndicatorPowerIconScale() : 1f);
		}
	}

	private static Vector2 GetStatusEffectsPositionAnchor()
	{
		if (DisplayModule.fixStatusEffectAndForecastPosition.Value && DisplayModule.statusEffectsPositionAnchor.Value == new Vector2(-170f, -240f))
		{
			DisplayModule.statusEffectsPositionAnchor.Value = (Vector2)DisplayModule.statusEffectsPositionAnchor.DefaultValue;
		}
		return DisplayModule.UseNomapLayout() ? DisplayModule.statusEffectsPositionAnchorNomap.Value : DisplayModule.statusEffectsPositionAnchor.Value;
	}

	private static bool GetSailingIndicatorEnabled()
	{
		return DisplayModule.UseNomapLayout() ? DisplayModule.sailingIndicatorEnabledNomap.Value : DisplayModule.sailingIndicatorEnabled.Value;
	}

	private static Vector2 GetSailingIndicatorWindIndicatorPosition()
	{
		return DisplayModule.UseNomapLayout() ? DisplayModule.sailingIndicatorWindIndicatorPositionNomap.Value : DisplayModule.sailingIndicatorWindIndicatorPosition.Value;
	}

	private static float GetSailingIndicatorWindIndicatorScale()
	{
		// Apply the compact base size once, including for existing map and no-map preferences.
		float scale = DisplayModule.UseNomapLayout() ? DisplayModule.sailingIndicatorWindIndicatorScaleNomap.Value : DisplayModule.sailingIndicatorWindIndicatorScale.Value;
		return .85f * scale;
	}

	private static Vector2 GetSailingIndicatorPowerIconPosition()
	{
		return DisplayModule.UseNomapLayout() ? DisplayModule.sailingIndicatorPowerIconPositionNomap.Value : DisplayModule.sailingIndicatorPowerIconPosition.Value;
	}

	private static float GetSailingIndicatorPowerIconScale()
	{
		return DisplayModule.UseNomapLayout() ? DisplayModule.sailingIndicatorPowerIconScaleNomap.Value : DisplayModule.sailingIndicatorPowerIconScale.Value;
	}

	private static bool GetStatusEffectsPositionEnabled()
	{
		return DisplayModule.UseNomapLayout() ? DisplayModule.statusEffectsPositionEnabledNomap.Value : DisplayModule.statusEffectsPositionEnabled.Value;
	}

	private static bool GetStatusEffectsElementEnabled()
	{
		return DisplayModule.UseNomapLayout() ? DisplayModule.statusEffectsElementEnabledNomap.Value : DisplayModule.statusEffectsElementEnabled.Value;
	}
}
