// Adapted from shudnal My Little UI 1.2.35. See Modules.md.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace MyLittleUI;

internal static class WeatherForecast
{
	public enum WeatherState
	{
		Clear,
		Rain,
		Snow,
		Thunder,
		Mist,
		RainCinder
	}

	[HarmonyPatch(typeof(EnvMan), "UpdateEnvironment")]
	public static class EnvMan_UpdateEnvironment_UpdateForecast
	{
		public static void Prefix(EnvMan __instance, out long __state)
		{
			__state = __instance.m_environmentPeriod;
		}

		public static void Postfix(EnvMan __instance, long __state)
		{
			if (MyLittleUI.Enabled && MyLittleUI.forecastEnabled.Value && (bool)InfoBlocks.forecastObject)
			{
				if (__instance.m_environmentPeriod == environmentPeriod && __instance.m_environmentPeriod == __state && __instance.m_currentBiome == currentBiome && __instance.m_inAshlandsOrDeepnorth == inAshlandsOrDeepnorth)
				{
					UpdateWeatherTimer();
					return;
				}
				environmentPeriod = __instance.m_environmentPeriod;
				currentBiome = __instance.m_currentBiome;
				inAshlandsOrDeepnorth = __instance.m_inAshlandsOrDeepnorth;
				UpdateNextWeather();
			}
		}
	}

	[HarmonyPatch(typeof(EnvMan), "UpdateWind")]
	public static class EnvMan_UpdateWind_UpdateWindStatus
	{
		public static void Postfix(EnvMan __instance, long timeSec, float dt)
		{
			if (MyLittleUI.Enabled && MyLittleUI.windsEnabled.Value && (bool)InfoBlocks.windsObject)
			{
				if (windPeriod == GetCurrentWindPeriod(timeSec))
				{
					UpdateWindTimer(dt);
					return;
				}
				windPeriod = GetCurrentWindPeriod(timeSec);
				UpdateNextWinds();
			}
		}
	}

	[HarmonyPatch(typeof(Game), "UpdateNoMap")]
	public static class Game_UpdateNoMap_UpdateForecastPosition
	{
		public static void Postfix()
		{
			if (MyLittleUI.Enabled)
			{
				InfoBlocks.UpdateForecastBlock();
				InfoBlocks.UpdateWindsBlock(forceRebuildList: true);
			}
		}
	}

	[HarmonyPatch]
	public static class Humanoid_TooltipUpdate
	{
		private static IEnumerable<MethodBase> TargetMethods()
		{
			yield return AccessTools.Method(typeof(EnvMan), "SetDebugWind");
			yield return AccessTools.Method(typeof(EnvMan), "ResetDebugWind");
		}

		private static void Postfix()
		{
			UpdateNextWinds();
		}
	}

	public static BiomeSector currentBiome;

	public static bool inAshlandsOrDeepnorth;

	public static long environmentPeriod = -1L;

	public static long windPeriod = -1L;

	public static long nextWindChange;

	public static long nextWeatherChange;

	public static WeatherState nextWeatherState;

	public static Sprite iconClear;

	public static Sprite iconRain;

	public static Sprite iconSnow;

	public static Sprite iconThunder;

	public static Sprite iconMist;

	public static Sprite iconRainCinder;

	public static readonly List<GameObject> windList = new List<GameObject>();

	public static readonly List<Vector4> winds = new List<Vector4>();

	public static readonly List<Vector4> windsTransition = new List<Vector4>();

	public const float windsTransitionDuration = 5f;

	public static float windsTransitionTimer = -1f;

	public static void Reset()
	{
		currentBiome = null;
		inAshlandsOrDeepnorth = false;
		environmentPeriod = (windPeriod = -1L);
		nextWeatherChange = (nextWindChange = 0L);
		nextWeatherState = WeatherState.Clear;
		windsTransitionTimer = -1f;
		windList.Clear();
		winds.Clear();
		windsTransition.Clear();
	}

	public static void UpdateWeather()
	{
		if ((bool)InfoBlocks.forecastObject)
		{
			InfoBlocks.forecastObject.SetActive(MyLittleUI.Enabled && MyLittleUI.forecastEnabled.Value && nextWeatherChange > 0);
			UpdateWeatherIcon();
			InfoBlocks.UpdateForecastBackground();
			if ((bool)EnvMan.instance)
			{
				UpdateWeatherTimer();
			}
		}
	}

	public static void UpdateWindTimer(float time)
	{
		if (!MyLittleUI.Enabled || !MyLittleUI.windsEnabled.Value || !EnvMan.instance || !InfoBlocks.windsObject)
		{
			return;
		}
		InfoBlocks.windsObject.SetActive(MyLittleUI.windsEnabled.Value && (double)nextWindChange >= EnvMan.instance.m_totalSeconds && !EnvMan.instance.m_debugWind);
		if (!InfoBlocks.windsObject.activeSelf)
		{
			return;
		}
		if (EnvMan.instance.m_totalSeconds % 5.0 <= 0.10000000149011612)
		{
			InfoBlocks.UpdateWindsBackground();
		}
		if (windsTransition.Count > 0)
		{
			if (windsTransition.Count != winds.Count)
			{
				winds.Clear();
				winds.AddRange(windsTransition);
				windsTransitionTimer = -1f;
				SetWindsDirection(1f);
			}
			else if (windsTransitionTimer > 5f)
			{
				windsTransitionTimer = -1f;
				SetWindsDirection(1f);
			}
			else if (windsTransitionTimer >= 0f)
			{
				SetWindsDirection(windsTransitionTimer / 5f);
				windsTransitionTimer += time;
			}
		}
		if ((bool)InfoBlocks.windsProgressRect && (bool)InfoBlocks.windsObjectRect)
		{
			float num = Mathf.Clamp01((float)((double)nextWindChange - EnvMan.instance.m_totalSeconds) / (float)GetWindPeriodDuration()) - 1f;
			InfoBlocks.windsProgressRect.offsetMax = Vector2.zero;
			InfoBlocks.windsProgressRect.offsetMin = Vector2.zero;
			switch (GetWindsListDirection())
			{
			case MyLittleUI.ListDirection.LeftToRight:
				InfoBlocks.windsProgressRect.offsetMax = new Vector2(InfoBlocks.windsObjectRect.rect.width * num, 0f);
				break;
			case MyLittleUI.ListDirection.RightToLeft:
				InfoBlocks.windsProgressRect.offsetMin = new Vector2((0f - InfoBlocks.windsObjectRect.rect.width) * num, 0f);
				break;
			case MyLittleUI.ListDirection.BottomToTop:
				InfoBlocks.windsProgressRect.offsetMax = new Vector2(0f, InfoBlocks.windsObjectRect.rect.height * num);
				break;
			case MyLittleUI.ListDirection.TopToBottom:
				InfoBlocks.windsProgressRect.offsetMin = new Vector2(0f, (0f - InfoBlocks.windsObjectRect.rect.height) * num);
				break;
			}
		}
	}

	public static void SetWindsDirection(float transition)
	{
		for (int i = 0; i < Math.Min(windList.Count, Math.Min(winds.Count, windsTransition.Count)); i++)
		{
			Vector4 vector = Vector4.Lerp(winds[i], windsTransition[i], transition);
			if (!windList[i] || ((Vector3)vector).sqrMagnitude < 0.0001f)
			{
				continue;
			}
			Quaternion quaternion = Quaternion.LookRotation(vector);
			Image component = windList[i].GetComponent<Image>();
			if ((bool)component)
			{
				component.transform.rotation = Quaternion.Euler(0f, 0f, 0f - quaternion.eulerAngles.y);
				if (MyLittleUI.windsAlphaIntensity.Value)
				{
					component.color = new Color(MyLittleUI.windsArrowColor.Value.r, MyLittleUI.windsArrowColor.Value.g, MyLittleUI.windsArrowColor.Value.b, Mathf.Lerp(MyLittleUI.windsMinimumAlpha.Value, MyLittleUI.windsArrowColor.Value.a, vector.w));
				}
				else
				{
					component.color = MyLittleUI.windsArrowColor.Value;
				}
				if (transition >= 1f)
				{
					winds[i] = vector;
				}
			}
		}
	}

	public static long GetWindPeriodDuration()
	{
		return Math.Max(1L, EnvMan.instance ? (EnvMan.instance.m_windPeriodDuration / 8) : 1);
	}

	public static long GetWeatherPeriodDuration()
	{
		return Math.Max(1L, EnvMan.instance ? EnvMan.instance.m_environmentDuration : 1);
	}

	public static long GetCurrentWindPeriod(double sec)
	{
		return (long)sec / GetWindPeriodDuration();
	}

	public static long GetCurrentWeatherPeriod(double sec)
	{
		return (long)sec / GetWeatherPeriodDuration();
	}

	public static void UpdateWeatherTimer()
	{
		if (nextWeatherChange > 0)
		{
			InfoBlocks.weatherText?.SetText(GetNextWeatherTimer());
		}
	}

	public static void UpdateWeatherIcon()
	{
		if (nextWeatherChange > 0 && InfoBlocks.weatherIcon != null)
		{
			InfoBlocks.weatherIcon.overrideSprite = GetWeatherSprite();
		}
	}

	public static Sprite GetWeatherSprite()
	{
		WeatherState weatherState = nextWeatherState;
		Sprite result = weatherState switch
		{
			WeatherState.Rain => iconRain,
			WeatherState.Snow => iconSnow,
			WeatherState.Thunder => iconThunder,
			WeatherState.Mist => iconMist,
			WeatherState.RainCinder => iconRainCinder,
			_ => iconClear,
		};
		return result;
	}

	private static string GetNextWeatherTimer()
	{
		if ((double)nextWeatherChange < EnvMan.instance.m_totalSeconds)
		{
			return "";
		}
		return GetWeatherTimerString((double)nextWeatherChange - EnvMan.instance.m_totalSeconds);
	}

	private static string GetWeatherTimerString(double seconds)
	{
		if (seconds < 60.0)
		{
			return DateTime.FromBinary(599266080000000000L).AddSeconds(seconds).ToString("ss\\s");
		}
		TimeSpan timeSpan = TimeSpan.FromSeconds(seconds);
		if (timeSpan.Hours > 0)
		{
			return string.Format(((int)seconds % 2 == 0) ? "{0:d2}:{1:d2}" : "{0:d2}<alpha=#00>:<alpha=#ff>{1:d2}", (int)timeSpan.TotalHours, timeSpan.Minutes);
		}
		return timeSpan.ToString("mm\\:ss");
	}

	private static string TimerString(double seconds)
	{
		if (seconds < 60.0)
		{
			return DateTime.FromBinary(599266080000000000L).AddSeconds(seconds).ToString("ss\\s");
		}
		TimeSpan timeSpan = TimeSpan.FromSeconds(seconds);
		if (timeSpan.TotalHours > 24.0)
		{
			return $"{(int)timeSpan.TotalHours:d2}:{timeSpan.Minutes:d2}:{timeSpan.Seconds:d2}";
		}
		return timeSpan.ToString((timeSpan.Hours > 0) ? "hh\\:mm\\:ss" : "mm\\:ss");
	}

	public static void UpdateNextWeather()
	{
		nextWeatherState = WeatherState.Clear;
		nextWeatherChange = 0L;
		Camera mainCamera = Utils.GetMainCamera();
		if (MyLittleUI.Enabled && MyLittleUI.forecastEnabled.Value && (bool)EnvMan.instance && (bool)mainCamera && environmentPeriod >= 0 && (string.IsNullOrEmpty(EnvMan.instance.m_forceEnv) || EnvMan.instance.GetEnv(EnvMan.instance.m_forceEnv) == null))
		{
			Vector3 position = mainCamera.transform.position;
			bool isAshlands = WorldGenerator.IsAshlands(position.x, position.z);
			bool isDeepNorth = WorldGenerator.IsDeepnorth(position.x, position.y);
			WeatherState weatherState = GetWeatherState(EnvMan.instance.m_nextEnv ?? EnvMan.instance.GetCurrentEnvironment());
			for (int i = 1; i <= 30; i++)
			{
				WeatherState weatherState2 = GetWeatherState(GetEnvironment(environmentPeriod + i, currentBiome, isAshlands, isDeepNorth));
				if (weatherState != weatherState2)
				{
					nextWeatherState = weatherState2;
					nextWeatherChange = (environmentPeriod + i) * GetWeatherPeriodDuration();
					break;
				}
			}
		}
		UpdateWeather();
		UpdateNextWinds();
	}

	public static void UpdateNextWinds(bool forceRebuildList = false)
	{
		if (!MyLittleUI.Enabled || !MyLittleUI.windsEnabled.Value || !EnvMan.instance || !InfoBlocks.windsObject || !InfoBlocks.windTemplate)
		{
			return;
		}
		nextWindChange = 0L;
		if ((bool)InfoBlocks.windTemplate && (GetWindsCount() != windList.Count || forceRebuildList || windList.Any((GameObject wind) => !wind)))
		{
			foreach (GameObject wind in windList)
			{
				UnityEngine.Object.Destroy(wind);
			}
			RectTransform component = InfoBlocks.windsObject.GetComponent<RectTransform>();
			windList.Clear();
			for (int num = 0; num < GetWindsCount(); num++)
			{
				GameObject gameObject = UnityEngine.Object.Instantiate(InfoBlocks.windTemplate, InfoBlocks.windsObject.transform);
				gameObject.SetActive(value: true);
				SetWindPosition(gameObject.GetComponent<RectTransform>(), num, component);
				windList.Add(gameObject);
			}
		}
		if (windPeriod >= 0)
		{
			windsTransition.Clear();
			windsTransitionTimer = 0f;
			for (int num2 = 1; num2 <= windList.Count; num2++)
			{
				if (num2 == 1)
				{
					nextWindChange = (windPeriod + num2) * GetWindPeriodDuration();
				}
				windsTransition.Add(GetWind(num2));
			}
		}
		InfoBlocks.UpdateWindsBackground();
	}

	private static int GetWindsCount()
	{
		return MyLittleUI.UseNomapLayout() ? MyLittleUI.windsCountNomap.Value : MyLittleUI.windsCount.Value;
	}

	private static float GetWindsSpacing()
	{
		return MyLittleUI.UseNomapLayout() ? MyLittleUI.windsPositionSpacingNomap.Value : MyLittleUI.windsPositionSpacing.Value;
	}

	public static MyLittleUI.ListDirection GetWindsListDirection()
	{
		return MyLittleUI.UseNomapLayout() ? MyLittleUI.windsFillingDirectionNomap.Value : MyLittleUI.windsFillingDirection.Value;
	}

	internal static bool IsWindListVertical()
	{
		MyLittleUI.ListDirection windsListDirection = GetWindsListDirection();
		bool result = windsListDirection switch
		{
			MyLittleUI.ListDirection.TopToBottom => true,
			MyLittleUI.ListDirection.BottomToTop => true,
			_ => false,
		};
		return result;
	}

	private static void SetWindPosition(RectTransform rtWind, int i, RectTransform rtParent)
	{
		float num = (IsWindListVertical() ? InfoBlocks.GetWindsSize().x : InfoBlocks.GetWindsSize().y) - 1f;
		rtWind.sizeDelta = Vector2.one * num;
		float num2 = GetWindsSpacing() * (1f - (float)i) + num * ((float)i + 0.5f);
		MyLittleUI.ListDirection windsListDirection = GetWindsListDirection();
		Vector3 vector = windsListDirection switch
		{
			MyLittleUI.ListDirection.LeftToRight => new Vector3(num2, num / 2f, 0f),
			MyLittleUI.ListDirection.RightToLeft => new Vector3(rtParent.rect.width - num2, num / 2f, 0f),
			MyLittleUI.ListDirection.TopToBottom => new Vector3(num / 2f, rtParent.rect.height - num2, 0f),
			MyLittleUI.ListDirection.BottomToTop => new Vector3(num / 2f, num2, 0f),
			_ => new Vector3(num2, num / 2f, 0f),
		};
		rtWind.anchoredPosition = vector;
	}

	private static Vector4 GetWind(int period)
	{
		if (!EnvMan.instance)
		{
			return Vector4.zero;
		}
		UnityEngine.Random.State state = UnityEngine.Random.state;
		try
		{
			float angle = 0f;
			float intensity = 0.5f;
			long timeSec = (windPeriod + period) * GetWindPeriodDuration();
			EnvMan.instance.AddWindOctave(timeSec, 1, ref angle, ref intensity);
			EnvMan.instance.AddWindOctave(timeSec, 2, ref angle, ref intensity);
			EnvMan.instance.AddWindOctave(timeSec, 4, ref angle, ref intensity);
			EnvMan.instance.AddWindOctave(timeSec, 8, ref angle, ref intensity);
			return new Vector4(Mathf.Sin(angle), 0f, Mathf.Cos(angle), Mathf.Clamp(intensity, 0.05f, 1f));
		}
		finally
		{
			UnityEngine.Random.state = state;
		}
	}

	private static WeatherState GetWeatherState(EnvSetup env)
	{
		if (env == null)
		{
			return WeatherState.Clear;
		}
		if (IsInList(env, MyLittleUI.forecastListRainCinder.Value.Split(',')))
		{
			return WeatherState.RainCinder;
		}
		if (IsInList(env, MyLittleUI.forecastListMist.Value.Split(',')))
		{
			return WeatherState.Mist;
		}
		if (IsInList(env, MyLittleUI.forecastListThunder.Value.Split(',')))
		{
			return WeatherState.Thunder;
		}
		if (IsInList(env, MyLittleUI.forecastListSnow.Value.Split(',')))
		{
			return WeatherState.Snow;
		}
		if (IsInList(env, MyLittleUI.forecastListRain.Value.Split(',')))
		{
			return WeatherState.Rain;
		}
		return WeatherState.Clear;
	}

	private static bool IsInList(EnvSetup env, string[] environmentSystems)
	{
		return (env.m_envObject != null && Enumerable.Contains(environmentSystems, env.m_envObject.name)) || (env.m_psystems != null && env.m_psystems.Any((GameObject ps) => (bool)ps && Enumerable.Contains(environmentSystems, ps.name)));
	}

	private static EnvSetup GetEnvironment(long period, BiomeSector biome, bool isAshlands, bool isDeepNorth)
	{
		UnityEngine.Random.State state = UnityEngine.Random.state;
		try
		{
			UnityEngine.Random.InitState((int)period);
			return GetAvailableEnvironment(biome, isAshlands, isDeepNorth);
		}
		finally
		{
			UnityEngine.Random.state = state;
		}
	}

	private static EnvSetup GetAvailableEnvironment(BiomeSector biome, bool isAshlands, bool isDeepNorth)
	{
		List<EnvEntry> availableEnvironments = EnvMan.instance.GetAvailableEnvironments(biome);
		if (availableEnvironments != null && availableEnvironments.Count > 0)
		{
			EnvSetup result = EnvMan.instance.SelectWeightedEnvironment(availableEnvironments);
			foreach (EnvEntry item in availableEnvironments)
			{
				if (item.m_ashlandsOverride && isAshlands)
				{
					result = item.m_env;
				}
				if (item.m_deepnorthOverride && isDeepNorth)
				{
					result = item.m_env;
				}
			}
			return result;
		}
		return null;
	}
}
