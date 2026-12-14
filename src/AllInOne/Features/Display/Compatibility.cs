// Adapted from shudnal My Little UI 1.2.35. See Modules.md.
using System;
using System.Reflection;
using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using HarmonyLib;
using TMPro;
using UnityEngine;

namespace AllInOne.Display;

[HarmonyPatch]
internal static class ChatterCompatibility
{
	internal const string GUID = "redseiko.valheim.chatter";

	private static MethodBase target;

	private static bool Prepare()
	{
		return TargetMethod() != null;
	}

	private static MethodBase TargetMethod()
	{
		if (target != null)
		{
			return target;
		}
		if (!Chainloader.PluginInfos.TryGetValue("redseiko.valheim.chatter", out var value) || value.Instance == null)
		{
			return null;
		}
		Type type = value.Instance.GetType().Assembly.GetType("Chatter.ContentRow");
		target = ((type == null) ? null : AccessTools.Method(type, "AddBodyLabel"));
		return target;
	}

	private static void Postfix(TextMeshProUGUI __result)
	{
		ChatItemLinks.TryRenderLinkLabel(__result);
	}
}

internal static class SeasonsHoverCompatibility
{
	private sealed class HoverOwnership
	{
		internal ConfigEntryBase Entry { get; }

		internal Func<bool> ShouldOwn { get; }

		internal object ReleasedValue { get; set; }

		internal bool Owned { get; set; }

		internal HoverOwnership(ConfigEntryBase entry, Func<bool> shouldOwn)
		{
			Entry = entry;
			ShouldOwn = shouldOwn;
		}
	}

	[HarmonyPatch(typeof(FejdStartup), "Awake")]
	private static class FejdStartup_Awake_Initialize
	{
		private static void Postfix()
		{
			Initialize();
		}
	}

	internal const string GUID = "shudnal.Seasons";

	private static PluginInfo seasonsPlugin;

	private static Type seasonsType;

	private static FieldInfo seasonStateField;

	private static object boundSeasonState;

	private static object failedSeasonState;

	private static Func<Beehive, int, float, double> getSecondsToMakeHoney;

	private static Func<Plant, double> getSecondsToGrowPlant;

	private static Func<Pickable, double> getSecondsToRespawnPickable;

	private static Func<Vector3, bool> isProtectedPosition;

	private static ConfigEntryBase seasonsHoverBeeHive;

	private static ConfigEntryBase seasonsHoverPlant;

	private static ConfigEntryBase seasonsHoverPickable;

	private static ConfigFile seasonsConfig;

	private static HoverOwnership[] hoverOwnerships;

	private static bool initialized;

	private static bool seasonsConfigHandlerBound;

	private static bool myLittleUIConfigHandlerBound;

	private static bool suppressSettingHandler;

	private static bool delegateErrorLogged;

	private static bool invocationErrorLogged;

	internal static void Initialize()
	{
		if (!initialized && DetectSeasons())
		{
			initialized = true;
			EnsureHoverOwnership();
			EnsureDelegates();
		}
	}

	internal static void Shutdown()
	{
		if (!initialized)
		{
			return;
		}
		if (seasonsConfigHandlerBound && seasonsConfig != null)
		{
			seasonsConfig.SettingChanged -= OnSeasonsConfigSettingChanged;
			seasonsConfigHandlerBound = false;
		}
		if (myLittleUIConfigHandlerBound && DisplayModule.instance?.Config != null)
		{
			DisplayModule.instance.Config.SettingChanged -= OnMyLittleUIConfigSettingChanged;
			myLittleUIConfigHandlerBound = false;
		}
		if (hoverOwnerships != null)
		{
			HoverOwnership[] array = hoverOwnerships;
			foreach (HoverOwnership hoverOwnership in array)
			{
				if (hoverOwnership.Owned)
				{
					object releasedValue = hoverOwnership.ReleasedValue;
					hoverOwnership.ReleasedValue = null;
					hoverOwnership.Owned = false;
					SetSeasonsHoverValue(hoverOwnership.Entry, releasedValue);
				}
			}
		}
		hoverOwnerships = null;
		initialized = false;
	}

	private static bool DetectSeasons()
	{
		if (!Chainloader.PluginInfos.TryGetValue("shudnal.Seasons", out seasonsPlugin) || seasonsPlugin?.Instance == null)
		{
			return false;
		}
		seasonsType = AccessTools.TypeByName("Seasons.Seasons");
		seasonStateField = ((seasonsType == null) ? null : AccessTools.Field(seasonsType, "seasonState"));
		seasonsConfig = seasonsPlugin.Instance.Config;
		return seasonsType != null && seasonStateField != null;
	}

	private static ConfigEntryBase GetSeasonsConfigEntry(string fieldName)
	{
		return (seasonsType == null) ? null : (AccessTools.Field(seasonsType, fieldName)?.GetValue(null) as ConfigEntryBase);
	}

	private static void SetSeasonsHoverValue(ConfigEntryBase entry, object value)
	{
		if (entry == null || value == null || object.Equals(entry.BoxedValue, value))
		{
			return;
		}
		bool save = seasonsConfig.SaveOnConfigSet;
		try
		{
			seasonsConfig.SaveOnConfigSet = false;
			suppressSettingHandler = true;
			entry.BoxedValue = value;
		}
		finally
		{
			suppressSettingHandler = false;
			seasonsConfig.SaveOnConfigSet = save;
		}
	}

	private static void EnforceVanilla(ConfigEntryBase entry)
	{
		if (entry != null && entry.BoxedValue != null && !(entry.BoxedValue.ToString() == "Vanilla"))
		{
			DisplayModule.LogWarning("Seasons hover '" + entry.Definition.Key + "' was reset to Vanilla because My Little UI controls this hover.");
			SetSeasonsHoverValue(entry, Enum.Parse(entry.SettingType, "Vanilla"));
		}
	}

	private static void ReconcileHoverOwnership(HoverOwnership ownership)
	{
		if (ownership?.Entry == null)
		{
			return;
		}
		if (DisplayModule.Enabled && ownership.ShouldOwn())
		{
			if (!ownership.Owned)
			{
				ownership.ReleasedValue = ownership.Entry.BoxedValue;
				ownership.Owned = true;
			}
			EnforceVanilla(ownership.Entry);
		}
		else if (ownership.Owned)
		{
			object releasedValue = ownership.ReleasedValue;
			ownership.ReleasedValue = null;
			ownership.Owned = false;
			SetSeasonsHoverValue(ownership.Entry, releasedValue);
		}
	}

	internal static void ReconcileHoverOwnerships()
	{
		if (hoverOwnerships != null)
		{
			HoverOwnership[] array = hoverOwnerships;
			foreach (HoverOwnership ownership in array)
			{
				ReconcileHoverOwnership(ownership);
			}
		}
	}

	private static HoverOwnership FindHoverOwnership(ConfigEntryBase entry)
	{
		if (entry == null || hoverOwnerships == null)
		{
			return null;
		}
		HoverOwnership[] array = hoverOwnerships;
		foreach (HoverOwnership hoverOwnership in array)
		{
			if (entry == hoverOwnership.Entry)
			{
				return hoverOwnership;
			}
		}
		return null;
	}

	private static bool IsMyLittleUIOwnershipSetting(ConfigEntryBase entry)
	{
		return entry == DisplayModule.modEnabled || entry == DisplayModule.hoverBeeHiveEnabled || entry == DisplayModule.hoverBeeHive || entry == DisplayModule.hoverPlantEnabled || entry == DisplayModule.hoverPlant || entry == DisplayModule.hoverPickableEnabled || entry == DisplayModule.hoverPickable;
	}

	private static void OnSeasonsConfigSettingChanged(object sender, SettingChangedEventArgs args)
	{
		if (suppressSettingHandler || args?.ChangedSetting == null)
		{
			return;
		}
		HoverOwnership hoverOwnership = FindHoverOwnership(args.ChangedSetting);
		if (hoverOwnership != null)
		{
			if (hoverOwnership.Owned)
			{
				hoverOwnership.ReleasedValue = hoverOwnership.Entry.BoxedValue;
			}
			ReconcileHoverOwnership(hoverOwnership);
		}
	}

	private static void OnMyLittleUIConfigSettingChanged(object sender, SettingChangedEventArgs args)
	{
		if (args?.ChangedSetting != null && IsMyLittleUIOwnershipSetting(args.ChangedSetting))
		{
			ReconcileHoverOwnerships();
		}
	}

	private static void EnsureHoverOwnership()
	{
		if (seasonsHoverBeeHive == null)
		{
			seasonsHoverBeeHive = GetSeasonsConfigEntry("hoverBeeHive");
		}
		if (seasonsHoverPlant == null)
		{
			seasonsHoverPlant = GetSeasonsConfigEntry("hoverPlant");
		}
		if (seasonsHoverPickable == null)
		{
			seasonsHoverPickable = GetSeasonsConfigEntry("hoverPickable");
		}
		if (hoverOwnerships == null)
		{
			hoverOwnerships = new HoverOwnership[3]
			{
				new HoverOwnership(seasonsHoverBeeHive, delegate
				{
					ConfigEntry<bool> hoverBeeHiveEnabled = DisplayModule.hoverBeeHiveEnabled;
					int result;
					if (hoverBeeHiveEnabled != null && hoverBeeHiveEnabled.Value)
					{
						ConfigEntry<DisplayModule.StationHover> hoverBeeHive = DisplayModule.hoverBeeHive;
						result = ((hoverBeeHive == null || hoverBeeHive.Value != DisplayModule.StationHover.Vanilla) ? 1 : 0);
					}
					else
					{
						result = 0;
					}
					return (byte)result != 0;
				}),
				new HoverOwnership(seasonsHoverPlant, delegate
				{
					ConfigEntry<bool> hoverPlantEnabled = DisplayModule.hoverPlantEnabled;
					int result;
					if (hoverPlantEnabled != null && hoverPlantEnabled.Value)
					{
						ConfigEntry<DisplayModule.StationHover> hoverPlant = DisplayModule.hoverPlant;
						result = ((hoverPlant == null || hoverPlant.Value != DisplayModule.StationHover.Vanilla) ? 1 : 0);
					}
					else
					{
						result = 0;
					}
					return (byte)result != 0;
				}),
				new HoverOwnership(seasonsHoverPickable, delegate
				{
					ConfigEntry<bool> hoverPickableEnabled = DisplayModule.hoverPickableEnabled;
					int result;
					if (hoverPickableEnabled != null && hoverPickableEnabled.Value)
					{
						ConfigEntry<DisplayModule.StationHover> hoverPickable = DisplayModule.hoverPickable;
						result = ((hoverPickable == null || hoverPickable.Value != DisplayModule.StationHover.Vanilla) ? 1 : 0);
					}
					else
					{
						result = 0;
					}
					return (byte)result != 0;
				})
			};
		}
		ReconcileHoverOwnerships();
		if (!seasonsConfigHandlerBound && seasonsConfig != null)
		{
			seasonsConfig.SettingChanged += OnSeasonsConfigSettingChanged;
			seasonsConfigHandlerBound = true;
		}
		if (!myLittleUIConfigHandlerBound && DisplayModule.instance?.Config != null)
		{
			DisplayModule.instance.Config.SettingChanged += OnMyLittleUIConfigSettingChanged;
			myLittleUIConfigHandlerBound = true;
		}
	}

	private static bool EnsureDelegates()
	{
		if (!initialized)
		{
			Initialize();
		}
		if (!initialized)
		{
			return false;
		}
		object value = seasonStateField.GetValue(null);
		if (value == null || failedSeasonState == value)
		{
			return false;
		}
		if (boundSeasonState == value && getSecondsToMakeHoney != null && getSecondsToGrowPlant != null && getSecondsToRespawnPickable != null && isProtectedPosition != null)
		{
			return true;
		}
		boundSeasonState = value;
		failedSeasonState = null;
		getSecondsToMakeHoney = null;
		getSecondsToGrowPlant = null;
		getSecondsToRespawnPickable = null;
		isProtectedPosition = null;
		try
		{
			Type type = value.GetType();
			MethodInfo methodInfo = AccessTools.Method(type, "GetSecondsToMakeHoney", new Type[3]
			{
				typeof(Beehive),
				typeof(int),
				typeof(float)
			});
			MethodInfo methodInfo2 = AccessTools.Method(type, "GetSecondsToGrowPlant", new Type[1] { typeof(Plant) });
			MethodInfo methodInfo3 = AccessTools.Method(type, "GetSecondsToRespawnPickable", new Type[1] { typeof(Pickable) });
			MethodInfo methodInfo4 = AccessTools.Method(seasonsType, "IsProtectedPosition", new Type[1] { typeof(Vector3) });
			if (methodInfo == null || methodInfo2 == null || methodInfo3 == null || methodInfo4 == null)
			{
				throw new MissingMethodException("Required Seasons hover timing methods were not found.");
			}
			getSecondsToMakeHoney = (Func<Beehive, int, float, double>)Delegate.CreateDelegate(typeof(Func<Beehive, int, float, double>), value, methodInfo);
			getSecondsToGrowPlant = (Func<Plant, double>)Delegate.CreateDelegate(typeof(Func<Plant, double>), value, methodInfo2);
			getSecondsToRespawnPickable = (Func<Pickable, double>)Delegate.CreateDelegate(typeof(Func<Pickable, double>), value, methodInfo3);
			isProtectedPosition = (Func<Vector3, bool>)Delegate.CreateDelegate(typeof(Func<Vector3, bool>), methodInfo4);
			delegateErrorLogged = false;
			invocationErrorLogged = false;
			return true;
		}
		catch (Exception arg)
		{
			failedSeasonState = value;
			if (!delegateErrorLogged)
			{
				delegateErrorLogged = true;
				DisplayModule.LogWarning($"Failed to initialize Seasons hover timing delegates.{Environment.NewLine}{arg}");
			}
			return false;
		}
	}

	private static double InvocationFailed(string methodName, double fallback, Exception exception)
	{
		if (!invocationErrorLogged)
		{
			invocationErrorLogged = true;
			DisplayModule.LogWarning($"Failed to call Seasons.{methodName}; using the vanilla duration.{Environment.NewLine}{exception}");
		}
		return fallback;
	}

	internal static double GetSecondsToMakeHoney(Beehive beehive, int amount, float product, double fallback)
	{
		if (!EnsureDelegates())
		{
			return fallback;
		}
		try
		{
			return getSecondsToMakeHoney(beehive, amount, product);
		}
		catch (Exception exception)
		{
			return InvocationFailed("GetSecondsToMakeHoney", fallback, exception);
		}
	}

	internal static double GetSecondsToGrowPlant(Plant plant, double fallback)
	{
		if (!EnsureDelegates())
		{
			return fallback;
		}
		try
		{
			return getSecondsToGrowPlant(plant);
		}
		catch (Exception exception)
		{
			return InvocationFailed("GetSecondsToGrowPlant", fallback, exception);
		}
	}

	internal static double GetSecondsToRespawnPickable(Pickable pickable, double fallback)
	{
		if (!EnsureDelegates())
		{
			return fallback;
		}
		try
		{
			if (isProtectedPosition(pickable.transform.position))
			{
				return fallback;
			}
			double num = getSecondsToRespawnPickable(pickable);
			if (double.IsNaN(num) || num < 0.0)
			{
				return fallback;
			}
			if (double.IsPositiveInfinity(num))
			{
				return num;
			}
			long num2 = pickable.m_nview.GetZDO().GetLong(ZDOVars.s_pickedTime, 0L);
			if (num2 <= 1)
			{
				return fallback;
			}
			double totalSeconds = (ZNet.instance.GetTime() - new DateTime(num2)).TotalSeconds;
			return Math.Max(0.0, totalSeconds) + num;
		}
		catch (Exception exception)
		{
			return InvocationFailed("GetSecondsToRespawnPickable", fallback, exception);
		}
	}
}
