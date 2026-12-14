// Adapted from shudnal My Little UI 1.2.35. See Modules.md.
using System;
using System.Linq;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MyLittleUI;

internal static class InfoBlocks
{
	[HarmonyPatch(typeof(EnvMan), "UpdateTriggers")]
	public static class EnvMan_UpdateTriggers_UpdateDayTime
	{
		private static int Fraction(float dayFraction)
		{
			return (int)(dayFraction * (float)((MyLittleUI.clockTimeType.Value == MyLittleUI.ClockTimeType.Fuzzy && fuzzyTime != null && fuzzyTime.Length != 0) ? 40 : 1000));
		}

		public static void Postfix(float oldDayFraction, float newDayFraction, Heightmap.Biome biome)
		{
			if (MyLittleUI.Enabled && !(Player.m_localPlayer == null) && biome != Heightmap.Biome.None && (Fraction(oldDayFraction) != Fraction(newDayFraction) || newDayFraction < oldDayFraction))
			{
				UpdateClock();
			}
		}
	}

	[HarmonyPatch(typeof(Hud), "Awake")]
	public static class Hud_Awake_AddInfoBlocks
	{
		[HarmonyAfter(new string[] { "Azumatt.MinimalUI", "org.bepinex.plugins.passivepowers" })]
		public static void Postfix(Hud __instance)
		{
			if (MyLittleUI.Enabled)
			{
				if (!__instance.m_rootObject.transform.Find("MyLittleUI_Parent"))
				{
					AddInfoBlocks(__instance.m_rootObject.transform);
					InventoryPanel.AddBlock(parentObject);
				}
				UpdateVisibility();
			}
		}
	}

	[HarmonyPatch(typeof(Hud), "OnDestroy")]
	public static class Hud_OnDestroy_Clear
	{
		public static void Postfix()
		{
			WeatherForecast.Reset();
			minimapHiddenByToggle = false;
			minimapBackground = null;
			clockBackground = null;
			forecastBackground = null;
			windsBackground = null;
			weatherIcon = null;
			parentObject = null;
			clockObject = null;
			clockDayObject = null;
			clockTimeObject = null;
			dayText = null;
			timeText = null;
			forecastObject = null;
			windsObject = null;
			windTemplate = null;
			windsProgress = null;
			windsProgressRect = null;
			windsObjectRect = null;
			weatherText = null;
		}
	}

	[HarmonyPatch(typeof(Player), "OnSpawned")]
	public static class Player_OnSpawned_UpdateInfoBlocksVisibility
	{
		public static void Postfix()
		{
			if (MyLittleUI.Enabled)
			{
				UpdateVisibility();
			}
		}
	}

	[HarmonyPatch(typeof(Minimap), "SetMapMode")]
	public static class Minimap_SetMapMode_UpdateInfoBlocksVisibility
	{
		public static void Postfix()
		{
			if (MyLittleUI.Enabled)
			{
				ApplyMinimapToggle();
				UpdateInfoBlocksVisibility();
			}
		}
	}

	private const string objectRootName = "MyLittleUI_Parent";

	private const string objectClockName = "Clock";

	private const string objectClockDayName = "Day";

	private const string objectClockTimeName = "Time";

	private const string objectForecastName = "Forecast";

	private const string objectForecastWeatherText = "weather_text";

	private const string objectForecastWeatherIcon = "weather_icon";

	private const string objectWindsName = "Winds";

	private const string objectWindsTemplateName = "WindElement";

	private const string objectWindsProgressName = "WindProgress";

	public static GameObject parentObject;

	public static GameObject clockObject;

	public static GameObject clockDayObject;

	public static GameObject clockTimeObject;

	public static TMP_Text dayText;

	public static TMP_Text timeText;

	private static Image minimapBackground;

	private static Image clockBackground;

	private static Image forecastBackground;

	private static Image windsBackground;

	private static Image windsProgressBackground;

	public static GameObject forecastObject;

	public static GameObject windsObject;

	public static GameObject windTemplate;

	private static GameObject windsProgress;

	public static RectTransform windsProgressRect;

	public static RectTransform windsObjectRect;

	public static TMP_Text weatherText;

	public static Image weatherIcon;

	private static bool minimapHiddenByToggle;

	private static string[] fuzzyTime;

	private static void AddInfoBlocks(Transform parentTransform)
	{
		if (!(Minimap.instance?.m_biomeNameSmall))
		{
			MyLittleUI.LogInfo("Minimap is not initialized, skipping clock init");
			return;
		}
		parentObject = new GameObject("MyLittleUI_Parent", typeof(RectTransform))
		{
			layer = MyLittleUI.layerUI
		};
		parentObject.transform.SetParent(parentTransform, worldPositionStays: false);
		RectTransform component = parentObject.GetComponent<RectTransform>();
		component.anchoredPosition = Vector2.zero;
		component.anchorMin = Vector2.zero;
		component.anchorMax = Vector2.one;
		component.sizeDelta = Vector2.zero;
		clockObject = new GameObject("Clock", typeof(RectTransform))
		{
			layer = MyLittleUI.layerUI
		};
		clockObject.transform.SetParent(parentObject.transform, worldPositionStays: false);
		UpdateDayTimeBackground();
		clockDayObject = UnityEngine.Object.Instantiate(Minimap.instance.m_biomeNameSmall.gameObject, clockObject.transform);
		clockDayObject.name = "Day";
		dayText = clockDayObject.GetComponent<TMP_Text>();
		dayText.text = Loc.T("InfoBlocks.Day_0");
		dayText.textWrappingMode = TextWrappingModes.NoWrap;
		dayText.verticalAlignment = VerticalAlignmentOptions.Middle;
		clockTimeObject = UnityEngine.Object.Instantiate(Minimap.instance.m_biomeNameSmall.gameObject, clockObject.transform);
		clockTimeObject.name = "Time";
		timeText = clockTimeObject.GetComponent<TMP_Text>();
		timeText.text = Loc.T("InfoBlocks.Time");
		timeText.textWrappingMode = TextWrappingModes.NoWrap;
		timeText.verticalAlignment = VerticalAlignmentOptions.Middle;
		forecastObject = new GameObject("Forecast", typeof(RectTransform))
		{
			layer = MyLittleUI.layerUI
		};
		forecastObject.transform.SetParent(parentObject.transform, worldPositionStays: false);
		UpdateForecastBackground();
		weatherText = UnityEngine.Object.Instantiate(Minimap.instance.m_biomeNameSmall.gameObject, forecastObject.transform).GetComponent<TMP_Text>();
		weatherText.text = "0:00";
		weatherText.textWrappingMode = TextWrappingModes.NoWrap;
		weatherText.verticalAlignment = VerticalAlignmentOptions.Middle;
		weatherText.horizontalAlignment = HorizontalAlignmentOptions.Left;
		weatherText.gameObject.name = "weather_text";
		weatherIcon = UnityEngine.Object.Instantiate(Minimap.instance.m_windMarker.gameObject, forecastObject.transform).GetComponent<Image>();
		weatherIcon.gameObject.name = "weather_icon";
		windsObject = new GameObject("Winds", typeof(RectTransform))
		{
			layer = MyLittleUI.layerUI
		};
		windsObject.transform.SetParent(parentObject.transform, worldPositionStays: false);
		windsObjectRect = windsObject.GetComponent<RectTransform>();
		windTemplate = UnityEngine.Object.Instantiate(Minimap.instance.m_windMarker.gameObject, parentObject.transform);
		windTemplate.name = "WindElement";
		UpdateWindsBackground();
		UpdateWindsBlock();
		MyLittleUI.LogInfo("Info blocks added to hud");
	}

	internal static void UpdateForecastBackground()
	{
		if ((bool)forecastObject)
		{
			if (minimapBackground == null)
			{
				minimapBackground = Minimap.instance?.m_smallRoot?.GetComponent<Image>();
			}
			if (forecastBackground == null)
			{
				forecastBackground = forecastObject.AddComponent<Image>();
			}
			forecastBackground.enabled = minimapBackground != null && MyLittleUI.forecastShowBackground.Value;
			if (forecastBackground.enabled)
			{
				forecastBackground.color = GetBackgroundColor(MyLittleUI.forecastBackgroundColor.Value);
				forecastBackground.sprite = minimapBackground.sprite;
				forecastBackground.type = minimapBackground.type;
			}
		}
	}

	internal static void UpdateForecastBlock()
	{
		if ((bool)forecastObject)
		{
			forecastObject.SetActive(MyLittleUI.forecastEnabled.Value);
			weatherText.color = ((MyLittleUI.forecastFontColor.Value == Color.clear) ? Minimap.instance.m_biomeNameSmall.GetComponent<TMP_Text>().color : MyLittleUI.forecastFontColor.Value);
			weatherText.fontSizeMin = ((MyLittleUI.forecastFontSize.Value == 0f) ? Minimap.instance.m_biomeNameSmall.GetComponent<TMP_Text>().fontSizeMin : MyLittleUI.forecastFontSize.Value);
			weatherText.fontSize = ((MyLittleUI.forecastFontSize.Value == 0f) ? weatherText.fontSizeMin : MyLittleUI.forecastFontSize.Value);
			RectTransform component = forecastObject.GetComponent<RectTransform>();
			component.SetAnchor(MyLittleUI.forecastPositionAnchor.Value);
			component.anchoredPosition = (MyLittleUI.UseNomapLayout() ? MyLittleUI.forecastPositionNomap.Value : MyLittleUI.forecastPosition.Value);
			component.sizeDelta = MyLittleUI.forecastSize.Value;
			float y = MyLittleUI.forecastSize.Value.y;
			RectTransform component2 = weatherText.GetComponent<RectTransform>();
			component2.anchorMin = new Vector2(0f, 0.5f);
			component2.anchorMax = new Vector2(0f, 0.5f);
			component2.anchoredPosition = new Vector2(y + MyLittleUI.forecastTextPadding.Value, 1f);
			component2.sizeDelta = Vector2.zero;
			RectTransform component3 = weatherIcon.GetComponent<RectTransform>();
			component3.anchorMin = new Vector2(0f, 0.5f);
			component3.anchorMax = new Vector2(0f, 0.5f);
			component3.sizeDelta = Vector2.one * y;
			component3.anchoredPosition = new Vector2(y / 2f, 0f);
		}
	}

	internal static void UpdateWindsBackground()
	{
		if ((bool)windsObject)
		{
			if (minimapBackground == null)
			{
				minimapBackground = Minimap.instance?.m_smallRoot?.GetComponent<Image>();
			}
			if (windsBackground == null)
			{
				windsBackground = windsObject.AddComponent<Image>();
			}
			windsBackground.enabled = minimapBackground != null && MyLittleUI.windsShowBackground.Value;
			if (windsBackground.enabled)
			{
				windsBackground.color = GetBackgroundColor(MyLittleUI.windsBackgroundColor.Value);
				windsBackground.sprite = minimapBackground.sprite;
				windsBackground.type = minimapBackground.type;
			}
			if (windsProgressBackground == null)
			{
				windsProgress = new GameObject("WindProgress", typeof(RectTransform))
				{
					layer = MyLittleUI.layerUI
				};
				windsProgress.transform.SetParent(windsObject.transform, worldPositionStays: false);
				windsProgressRect = windsProgress.GetComponent<RectTransform>();
				windsProgressRect.anchoredPosition = Vector2.zero;
				windsProgressRect.anchorMin = Vector2.zero;
				windsProgressRect.anchorMax = Vector2.one;
				windsProgressRect.sizeDelta = Vector2.zero;
				windsProgressBackground = windsProgress.AddComponent<Image>();
			}
			windsProgressBackground.enabled = minimapBackground != null && MyLittleUI.windsShowProgress.Value;
			if (windsProgressBackground.enabled)
			{
				windsProgressBackground.color = GetBackgroundColor(MyLittleUI.windsProgressColor.Value);
				windsProgressBackground.sprite = minimapBackground.sprite;
				windsProgressBackground.type = minimapBackground.type;
			}
		}
	}

	private static Color GetBackgroundColor(Color color)
	{
		if (color == Color.clear)
		{
			return minimapBackground.color;
		}
		if (color.a != 0f && color.r == 0f && color.g == 0f && color.b == 0f)
		{
			return new Color(minimapBackground.color.r, minimapBackground.color.g, minimapBackground.color.b, color.a);
		}
		return color;
	}

	internal static void UpdateWindsBlock(bool forceRebuildList = false)
	{
		if ((bool)windsObject)
		{
			windsObject.SetActive(MyLittleUI.windsEnabled.Value);
			windTemplate.SetActive(value: false);
			windsObjectRect.SetAnchor(MyLittleUI.ElementAnchor.TopRight);
			windsObjectRect.anchoredPosition = GetWindsPosition();
			windsObjectRect.sizeDelta = GetWindsSize();
			RectTransform component = windTemplate.GetComponent<RectTransform>();
			component.anchorMin = Vector2.zero;
			component.anchorMax = Vector2.zero;
			Image component2 = windTemplate.GetComponent<Image>();
			if (component2.color != MyLittleUI.windsArrowColor.Value)
			{
				component2.color = MyLittleUI.windsArrowColor.Value;
				forceRebuildList = true;
			}
			if (forceRebuildList)
			{
				WeatherForecast.UpdateNextWinds(forceRebuildList);
			}
		}
	}

	internal static Vector2 GetWindsSize()
	{
		return MyLittleUI.UseNomapLayout() ? MyLittleUI.windsSizeNomap.Value : MyLittleUI.windsSize.Value;
	}

	private static Vector2 GetWindsPosition()
	{
		return MyLittleUI.UseNomapLayout() ? MyLittleUI.windsPositionNomap.Value : MyLittleUI.windsPosition.Value;
	}

	internal static void UpdateDayTimeBackground()
	{
		if ((bool)clockObject)
		{
			if (minimapBackground == null)
			{
				minimapBackground = Minimap.instance?.m_smallRoot?.GetComponent<Image>();
			}
			if (clockBackground == null)
			{
				clockBackground = clockObject.AddComponent<Image>();
			}
			clockBackground.enabled = minimapBackground != null && MyLittleUI.clockShowBackground.Value;
			if (clockBackground.enabled)
			{
				clockBackground.color = GetBackgroundColor(MyLittleUI.clockBackgroundColor.Value);
				clockBackground.sprite = minimapBackground.sprite;
				clockBackground.type = minimapBackground.type;
			}
		}
	}

	internal static void UpdateDayTimeText()
	{
		if ((bool)clockObject && (bool)clockTimeObject && (bool)clockDayObject && (bool)timeText && (bool)dayText && (bool)Minimap.instance)
		{
			clockObject.SetActive(MyLittleUI.clockShowTime.Value || MyLittleUI.clockShowDay.Value);
			clockTimeObject.SetActive(MyLittleUI.clockShowTime.Value);
			clockDayObject.SetActive(MyLittleUI.clockShowDay.Value);
			timeText.horizontalAlignment = ((!MyLittleUI.clockShowDay.Value) ? HorizontalAlignmentOptions.Center : (MyLittleUI.clockSwapDayTime.Value ? HorizontalAlignmentOptions.Left : HorizontalAlignmentOptions.Right));
			timeText.color = ((MyLittleUI.clockFontColor.Value == Color.clear) ? Minimap.instance.m_biomeNameSmall.GetComponent<TMP_Text>().color : MyLittleUI.clockFontColor.Value);
			timeText.fontSizeMin = ((MyLittleUI.clockFontSize.Value == 0f) ? Minimap.instance.m_biomeNameSmall.GetComponent<TMP_Text>().fontSizeMin : MyLittleUI.clockFontSize.Value);
			timeText.fontSize = ((MyLittleUI.clockFontSize.Value == 0f) ? timeText.fontSizeMin : MyLittleUI.clockFontSize.Value);
			dayText.horizontalAlignment = ((!MyLittleUI.clockShowTime.Value) ? HorizontalAlignmentOptions.Center : ((!MyLittleUI.clockSwapDayTime.Value) ? HorizontalAlignmentOptions.Left : HorizontalAlignmentOptions.Right));
			dayText.color = ((MyLittleUI.clockFontColor.Value == Color.clear) ? timeText.color : MyLittleUI.clockFontColor.Value);
			dayText.fontSizeMin = ((MyLittleUI.clockFontSize.Value == 0f) ? timeText.fontSizeMin : MyLittleUI.clockFontSize.Value);
			dayText.fontSize = ((MyLittleUI.clockFontSize.Value == 0f) ? dayText.fontSizeMin : MyLittleUI.clockFontSize.Value);
			RectTransform component = clockObject.GetComponent<RectTransform>();
			component.SetAnchor(MyLittleUI.clockPositionAnchor.Value);
			component.anchoredPosition = MyLittleUI.clockPosition.Value;
			component.sizeDelta = MyLittleUI.clockSize.Value;
			RectTransform component2 = clockDayObject.GetComponent<RectTransform>();
			component2.anchorMin = Vector2.zero;
			component2.anchorMax = Vector2.one;
			component2.anchoredPosition = new Vector2((float)((!MyLittleUI.clockSwapDayTime.Value) ? 1 : (-1)) * ((MyLittleUI.clockShowDay.Value && MyLittleUI.clockShowTime.Value) ? MyLittleUI.clockTextPadding.Value : 0f), 1f);
			component2.sizeDelta = Vector2.zero;
			RectTransform component3 = clockTimeObject.GetComponent<RectTransform>();
			component3.anchorMin = Vector2.zero;
			component3.anchorMax = Vector2.one;
			component3.anchoredPosition = new Vector2((float)(MyLittleUI.clockSwapDayTime.Value ? 1 : (-1)) * ((MyLittleUI.clockShowDay.Value && MyLittleUI.clockShowTime.Value) ? MyLittleUI.clockTextPadding.Value : 0f), 1f);
			component3.sizeDelta = Vector2.zero;
		}
	}

	internal static void UpdateInfoBlocksVisibility()
	{
		parentObject?.SetActive(MyLittleUI.Enabled && (bool)Minimap.instance && (MyLittleUI.UseNomapLayout() ? (Minimap.instance.m_mode != Minimap.MapMode.Large) : (Minimap.instance.m_mode == Minimap.MapMode.Small)));
	}

	internal static void ApplyMinimapToggle()
	{
		if (!Minimap.instance || Game.m_noMap)
		{
			return;
		}
		if (MyLittleUI.Enabled && MyLittleUI.disableMinimap.Value && Minimap.instance.m_mode == Minimap.MapMode.Small)
		{
			minimapHiddenByToggle = true;
			Minimap.instance.m_smallRoot?.SetActive(value: false);
		}
		else if (minimapHiddenByToggle)
		{
			minimapHiddenByToggle = false;
			if (Minimap.instance.m_mode == Minimap.MapMode.Small)
			{
				Minimap.instance.m_smallRoot?.SetActive(value: true);
			}
		}
	}

	internal static void UpdateVisibility()
	{
		ApplyMinimapToggle();
		UpdateInfoBlocksVisibility();
		UpdateDayTimeText();
		UpdateClock();
		UpdateForecastBlock();
		UpdateWindsBlock();
		WeatherForecast.UpdateWeather();
		WeatherForecast.UpdateNextWinds();
	}

	internal static void UpdateClock()
	{
		if ((bool)EnvMan.instance && (bool)clockObject && clockObject.activeSelf)
		{
			dayText?.SetText(Localization.instance.Localize("$msg_newday", EnvMan.instance.GetCurrentDay().ToString()));
			timeText?.SetText(GetTimeString());
			UpdateDayTimeBackground();
		}
	}

	internal static void FuzzyWordsOnChange()
	{
		fuzzyTime = null;
		UpdateClock();
	}

	internal static string GetRealTime()
	{
		return DateTime.Now.ToString(MyLittleUI.clockTimeFormat24h.Value ? "HH:mm" : "hh:mm tt");
	}

	internal static string GetGameTime()
	{
		float smoothDayFraction = EnvMan.instance.m_smoothDayFraction;
		int num = Mathf.CeilToInt(smoothDayFraction * 24f);
		int num2 = 5 * (Mathf.CeilToInt((smoothDayFraction * 24f - (float)num) * 60f) / 5);
		return DateTime.MinValue.AddMonths(2).AddDays(EnvMan.instance.GetCurrentDay()).AddHours(num)
			.AddMinutes(num2)
			.ToString(MyLittleUI.clockTimeFormat24h.Value ? "HH:mm" : "hh:mm tt");
	}

	internal static string GetTimeString()
	{
		if (MyLittleUI.clockTimeType.Value == MyLittleUI.ClockTimeType.Fuzzy)
		{
			if (fuzzyTime == null)
			{
				fuzzyTime = (from str in MyLittleUI.clockFuzzy.Value.Split(',')
					select str.Trim()).ToArray();
			}
			if (fuzzyTime.Length != 0)
			{
				float num = EnvMan.instance.m_smoothDayFraction + 1f / (float)(fuzzyTime.Length * 2);
				return (num >= 1f) ? fuzzyTime[0] : fuzzyTime[Mathf.Clamp((int)(num * (float)fuzzyTime.Length), 0, fuzzyTime.Length - 1)];
			}
		}
		else
		{
			if (MyLittleUI.clockTimeType.Value == MyLittleUI.ClockTimeType.RealTime)
			{
				return GetRealTime();
			}
			if (MyLittleUI.clockTimeType.Value == MyLittleUI.ClockTimeType.GameTime)
			{
				return GetGameTime();
			}
		}
		return string.Format(MyLittleUI.clockFormatGameAndRealTime.Value, GetGameTime(), GetRealTime());
	}
}
