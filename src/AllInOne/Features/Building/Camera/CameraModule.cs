// Adapted for AllInOne from Azumatt-Build_Camera_Custom_Hammers_Edition. See Modules.md for provenance.
using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Valheim_Build_Camera.Compatibility.WardIsLove;

namespace Valheim_Build_Camera
{

	public class Valheim_Build_CameraPlugin
	{
		internal static ConfigEntry<bool> Enabled;

		public enum Toggle
		{
			On = 1,
			Off = 0
		}

		public enum RestrictionMode
		{
			Off,
			CameraNeedsCoziness,
			CameraPickUpNeedsCoziness
		}

		public enum CameraLightShadows
		{
			Original,
			Off,
			Hard,
			Soft
		}

		internal const string Author = "Azumatt";

		internal static string ConnectionError;

		public static readonly ManualLogSource BuildCameraCHELogger;

		internal static bool BuildCameraActive;

		internal static float CameraYaw;

		internal static float CameraPitch;

		internal static ConfigEntry<float> distanceCanBuildFromAvatar;

		internal static ConfigEntry<float> distanceCanBuildFromWorkbench;

		internal static ConfigEntry<float> resourcePickupRange;

		internal static ConfigEntry<float> cameraRangeMultiplier;

		internal static ConfigEntry<float> cameraMoveSpeedMultiplier;

		internal static ConfigEntry<float> cameraTerrainClearance;

		internal static ConfigEntry<RestrictionMode> restrictionMode;

		internal static ConfigEntry<int> minimumComfortLevel;

		internal static ConfigEntry<Toggle> moveWithRespectToWorld;

		internal static ConfigEntry<KeyboardShortcut> toggleBuildMode;

		internal static ConfigEntry<Toggle> verboseLogging;

		internal static ConfigEntry<Toggle> demisterFollowCamera;

		internal static ConfigEntry<float> demisterRangeMultiplier;

		internal static ConfigEntry<Toggle> followDvergrCircletLight;

		internal static ConfigEntry<float> helmetLightOffsetForward;

		internal static ConfigEntry<float> helmetLightOffsetUp;

		internal static ConfigEntry<float> helmetLightOffsetRight;

		internal static ConfigEntry<float> helmetLightIntensityMultiplier;

		internal static ConfigEntry<float> helmetLightRangeMultiplier;

		internal static ConfigEntry<string> helmetLightColor;

		internal static ConfigEntry<CameraLightShadows> helmetLightShadows;

		internal static ConfigEntry<float> pickupHudX;

		internal static ConfigEntry<float> pickupHudY;

		internal static ConfigEntry<int> pickupHudFontSize;

		internal static ConfigEntry<Toggle> invertControllerLookHorizontal;

		internal static ConfigEntry<Toggle> invertControllerLookVertical;

		internal static ConfigEntry<Toggle> invertMouseLookHorizontal;

		internal static ConfigEntry<Toggle> invertMouseLookVertical;

		internal void Initialize()
		{
			Enabled = AllInOne.Settings.Bind("Camera - General", "Enabled", true, Loc.T("CameraModule.Enabled"), Loc.T("config.CameraModule.Enabled.help"));
			distanceCanBuildFromAvatar = AllInOne.Settings.Bind("Camera - General", "Distance Can Build From Avatar", 100f, Loc.T("CameraModule.Distance_Can_Build_From_Avatar"), Loc.T("config.CameraModule.Distance_Can_Build_From_Avatar.help"));
			distanceCanBuildFromWorkbench = AllInOne.Settings.Bind("Camera - General", "Distance Can Build From Workbench", 100f, Loc.T("CameraModule.Distance_Can_Build_From_Workbench"), Loc.T("config.CameraModule.Distance_Can_Build_From_Workbench.help"));
			resourcePickupRange = AllInOne.Settings.Bind("Camera - General", "Resource Pickup Range", 10f, Loc.T("CameraModule.Resource_Pickup_Range"), Loc.T("config.CameraModule.Resource_Pickup_Range.help"));
			cameraRangeMultiplier = AllInOne.Settings.Bind("Camera - General", "Camera Range Multiplier", 1f, Loc.T("CameraModule.Camera_Range_Multiplier"), Loc.T("config.CameraModule.Camera_Range_Multiplier.help"));
			cameraMoveSpeedMultiplier = AllInOne.Settings.Bind("Camera - General", "Camera Move Speed Multiplier", 3f, Loc.T("CameraModule.Camera_Move_Speed_Multiplier"), Loc.T("config.CameraModule.Camera_Move_Speed_Multiplier.help"));
			cameraTerrainClearance = AllInOne.Settings.Bind("Camera - General", "Camera Terrain Clearance", 1f, Loc.T("CameraModule.Camera_Terrain_Clearance"), Loc.T("config.CameraModule.Camera_Terrain_Clearance.help"), new AcceptableValueRange<float>(0.1f, 2f));
			restrictionMode = AllInOne.Settings.Bind("Camera - General", "Restriction Mode", RestrictionMode.CameraPickUpNeedsCoziness, Loc.T("CameraModule.Restriction_Mode"), Loc.T("config.CameraModule.Restriction_Mode.help"));
			minimumComfortLevel = AllInOne.Settings.Bind("Camera - General", "Minimum Comfort Level", 1, Loc.T("CameraModule.Minimum_Comfort_Level"), Loc.T("config.CameraModule.Minimum_Comfort_Level.help"), new AcceptableValueRange<int>(1, 30));
			moveWithRespectToWorld = AllInOne.Settings.Bind("Camera - General", "Move With Respect To World", Toggle.Off, Loc.T("CameraModule.Move_With_Respect_To_World"), Loc.T("config.CameraModule.Move_With_Respect_To_World.help"));
			toggleBuildMode = AllInOne.Settings.Bind("Camera - Hotkeys", "Toggle build mode", new KeyboardShortcut(KeyCode.B), Loc.T("CameraModule.Toggle_build_mode"), Loc.T("config.CameraModule.Toggle_build_mode.help"));
			verboseLogging = AllInOne.Settings.Bind("Camera - General", "Verbose Logging", Toggle.Off, Loc.T("CameraModule.Verbose_Logging"), Loc.T("config.CameraModule.Verbose_Logging.help"));
			demisterFollowCamera = AllInOne.Settings.Bind("Camera - Mist", "Demister Follow Camera", Toggle.On, Loc.T("CameraModule.Demister_Follow_Camera"), Loc.T("config.CameraModule.Demister_Follow_Camera.help"));
			demisterRangeMultiplier = AllInOne.Settings.Bind("Camera - Mist", "Demister Range Multiplier", 2.5f, Loc.T("CameraModule.Demister_Range_Multiplier"), Loc.T("config.CameraModule.Demister_Range_Multiplier.help"));
			followDvergrCircletLight = AllInOne.Settings.Bind("Camera - Helmet Light", "Follow Dvergr Circlet Light", Toggle.On, Loc.T("CameraModule.Follow_Dvergr_Circlet_Light"), Loc.T("config.CameraModule.Follow_Dvergr_Circlet_Light.help"));
			helmetLightOffsetForward = AllInOne.Settings.Bind("Camera - Helmet Light", "Camera Light Forward/Back Offset", 0.65f, Loc.T("CameraModule.Camera_Light_Forward_Back_Offset"), Loc.T("config.CameraModule.Camera_Light_Forward_Back_Offset.help"), new AcceptableValueRange<float>(-5f, 5f));
			helmetLightOffsetUp = AllInOne.Settings.Bind("Camera - Helmet Light", "Camera Light Up/Down Offset", -0.08f, Loc.T("CameraModule.Camera_Light_Up_Down_Offset"), Loc.T("config.CameraModule.Camera_Light_Up_Down_Offset.help"), new AcceptableValueRange<float>(-5f, 5f));
			helmetLightOffsetRight = AllInOne.Settings.Bind("Camera - Helmet Light", "Camera Light Left/Right Offset", 0f, Loc.T("CameraModule.Camera_Light_Left_Right_Offset"), Loc.T("config.CameraModule.Camera_Light_Left_Right_Offset.help"), new AcceptableValueRange<float>(-5f, 5f));
			helmetLightIntensityMultiplier = AllInOne.Settings.Bind("Camera - Helmet Light", "Camera Light Intensity Multiplier", 1f, Loc.T("CameraModule.Camera_Light_Intensity_Multiplier"), Loc.T("config.CameraModule.Camera_Light_Intensity_Multiplier.help"), new AcceptableValueRange<float>(0f, 5f));
			helmetLightRangeMultiplier = AllInOne.Settings.Bind("Camera - Helmet Light", "Camera Light Range Multiplier", 1f, Loc.T("CameraModule.Camera_Light_Range_Multiplier"), Loc.T("config.CameraModule.Camera_Light_Range_Multiplier.help"), new AcceptableValueRange<float>(0f, 5f));
			helmetLightColor = AllInOne.Settings.Bind("Camera - Helmet Light", "Camera Light Color", "Original", Loc.T("CameraModule.Camera_Light_Color"), Loc.T("config.CameraModule.Camera_Light_Color.help"));
			helmetLightShadows = AllInOne.Settings.Bind("Camera - Helmet Light", "Camera Light Shadows", CameraLightShadows.Original, Loc.T("CameraModule.Camera_Light_Shadows"), Loc.T("config.CameraModule.Camera_Light_Shadows.help"));
			pickupHudX = AllInOne.Settings.Bind("Camera - HUD", "Pickup Blocked HUD X", 0.3f, Loc.T("CameraModule.Pickup_Blocked_HUD_X"), Loc.T("config.CameraModule.Pickup_Blocked_HUD_X.help"), new AcceptableValueRange<float>(0f, 1f));
			pickupHudY = AllInOne.Settings.Bind("Camera - HUD", "Pickup Blocked HUD Y", 0.3f, Loc.T("CameraModule.Pickup_Blocked_HUD_Y"), Loc.T("config.CameraModule.Pickup_Blocked_HUD_Y.help"), new AcceptableValueRange<float>(0f, 1f));
			pickupHudFontSize = AllInOne.Settings.Bind("Camera - HUD", "Pickup Blocked HUD Font Size", 19, Loc.T("CameraModule.Pickup_Blocked_HUD_Font_Size"), Loc.T("config.CameraModule.Pickup_Blocked_HUD_Font_Size.help"), new AcceptableValueRange<int>(12, 32));
			invertControllerLookHorizontal = AllInOne.Settings.Bind("Camera - Controls", "Invert Controller Look Horizontal", Toggle.Off, Loc.T("CameraModule.Invert_Controller_Look_Horizontal"), Loc.T("config.CameraModule.Invert_Controller_Look_Horizontal.help"));
			invertControllerLookVertical = AllInOne.Settings.Bind("Camera - Controls", "Invert Controller Look Vertical", Toggle.Off, Loc.T("CameraModule.Invert_Controller_Look_Vertical"), Loc.T("config.CameraModule.Invert_Controller_Look_Vertical.help"));
			invertMouseLookHorizontal = AllInOne.Settings.Bind("Camera - Controls", "Invert Mouse Look Horizontal", Toggle.Off, Loc.T("CameraModule.Invert_Mouse_Look_Horizontal"), Loc.T("config.CameraModule.Invert_Mouse_Look_Horizontal.help"));
			invertMouseLookVertical = AllInOne.Settings.Bind("Camera - Controls", "Invert Mouse Look Vertical", Toggle.Off, Loc.T("CameraModule.Invert_Mouse_Look_Vertical"), Loc.T("config.CameraModule.Invert_Mouse_Look_Vertical.help"));


		}

		internal void Tick()
		{
			if (!Enabled.Value && Utils.InBuildMode()) Utils.DisableBuildMode();
			PickupBlockedHud.Update();
		}

		internal void Shutdown()
		{
			PickupBlockedHud.Cleanup();
			Utils.DisableBuildMode();
		}

		static Valheim_Build_CameraPlugin()
		{
			ConnectionError = "";
			BuildCameraCHELogger = BepInEx.Logging.Logger.CreateLogSource("BuildCameraCHE");
			distanceCanBuildFromAvatar = null;
			distanceCanBuildFromWorkbench = null;
			resourcePickupRange = null;
			cameraRangeMultiplier = null;
			cameraMoveSpeedMultiplier = null;
			cameraTerrainClearance = null;
			restrictionMode = null;
			minimumComfortLevel = null;
			moveWithRespectToWorld = null;
			toggleBuildMode = null;
			verboseLogging = null;
			demisterFollowCamera = null;
			demisterRangeMultiplier = null;
			followDvergrCircletLight = null;
			helmetLightOffsetForward = null;
			helmetLightOffsetUp = null;
			helmetLightOffsetRight = null;
			helmetLightIntensityMultiplier = null;
			helmetLightRangeMultiplier = null;
			helmetLightColor = null;
			helmetLightShadows = null;
			pickupHudX = null;
			pickupHudY = null;
			pickupHudFontSize = null;
			invertControllerLookHorizontal = null;
			invertControllerLookVertical = null;
			invertMouseLookHorizontal = null;
			invertMouseLookVertical = null;
		}
	}
	internal static class DvergrCircletCameraLight
	{
		private sealed class CustomSlotAdapter
		{
			private readonly MethodInfo? _getEquippedCirclet;

			private readonly MethodInfo? _getCircletVisuals;

			private readonly FieldInfo? _circletObject;

			internal CustomSlotAdapter(string modNamespace)
			{
				Type type = FindLoadedType(modNamespace + ".HumanoidExtension");
				Type type2 = FindLoadedType(modNamespace + ".VisEquipmentExtension");
				Type type3 = FindLoadedType(modNamespace + ".VisEquipmentCirclet");
				_getEquippedCirclet = type?.GetMethod("GetCirclet", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic, null, new Type[1] { typeof(Humanoid) }, null);
				_getCircletVisuals = type2?.GetMethod("GetCircletData", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic, null, new Type[1] { typeof(VisEquipment) }, null);
				_circletObject = type3?.GetField("m_circletItemInstance", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			}

			internal bool TryGetCirclet(Player player, VisEquipment visualEquipment, out ItemDrop.ItemData? item, out GameObject? circletObject)
			{
				item = null;
				circletObject = null;
				if (_getEquippedCirclet == null || _getCircletVisuals == null || _circletObject == null)
				{
					return false;
				}
				try
				{
					SingleArgumentBuffer[0] = player;
					item = _getEquippedCirclet.Invoke(null, SingleArgumentBuffer) as ItemDrop.ItemData;
					SingleArgumentBuffer[0] = visualEquipment;
					object obj = _getCircletVisuals.Invoke(null, SingleArgumentBuffer);
					circletObject = ((obj == null) ? null : (_circletObject.GetValue(obj) as GameObject));
					return item != null && (bool)circletObject;
				}
				catch
				{
					return false;
				}
				finally
				{
					SingleArgumentBuffer[0] = null;
				}
			}

			private static Type? FindLoadedType(string fullName)
			{
				Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
				for (int i = 0; i < assemblies.Length; i++)
				{
					Type type = assemblies[i].GetType(fullName, throwOnError: false);
					if (type != null)
					{
						return type;
					}
				}
				return null;
			}
		}

		private sealed class CameraLightCopy
		{
			internal readonly Light SourceLight;

			internal readonly Light CopiedLight;

			internal readonly GameObject CopiedObject;

			internal int SourceCullingMask;

			internal CameraLightCopy(Light sourceLight, Light copiedLight, GameObject copiedObject)
			{
				SourceLight = sourceLight;
				CopiedLight = copiedLight;
				CopiedObject = copiedObject;
				SourceCullingMask = sourceLight.cullingMask;
			}
		}

		private const float EquipmentRefreshInterval = 0.25f;

		private const float LightSettingsRefreshInterval = 0.1f;

		private const string OriginalColor = "Original";

		private static readonly Dictionary<int, CameraLightCopy> CameraLightCopies = new Dictionary<int, CameraLightCopy>();

		private static readonly HashSet<int> EquippedLightIds = new HashSet<int>();

		private static readonly List<int> LightsToRemove = new List<int>();

		private static readonly List<Light> CircletLights = new List<Light>();

		private static readonly object?[] SingleArgumentBuffer = new object[1];

		private static readonly CustomSlotAdapter[] CustomSlotAdapters = new CustomSlotAdapter[2]
		{
			new CustomSlotAdapter("CircletExtended"),
			new CustomSlotAdapter("RaziCirclet")
		};

		private static float _nextEquipmentRefresh;

		private static float _nextLightSettingsRefresh;

		private static float _nextWarningTime;

		private static string _cachedColorSetting = string.Empty;

		private static bool _cachedColorOverride;

		private static Color _cachedColor;

		internal static void Update(GameCamera camera)
		{
			try
			{
				UpdateLights(camera);
			}
			catch (Exception ex)
			{
				if (Time.time >= _nextWarningTime)
				{
					_nextWarningTime = Time.time + 2f;
					Valheim_Build_CameraPlugin.BuildCameraCHELogger.LogWarning("Dvergr camera light failed: " + ex.Message);
				}
				Cleanup();
			}
		}

		internal static void Cleanup()
		{
			foreach (CameraLightCopy value in CameraLightCopies.Values)
			{
				RestoreSourceLight(value);
			}
			CameraLightCopies.Clear();
			EquippedLightIds.Clear();
			LightsToRemove.Clear();
			CircletLights.Clear();
			SingleArgumentBuffer[0] = null;
			_nextEquipmentRefresh = 0f;
			_nextLightSettingsRefresh = 0f;
			_nextWarningTime = 0f;
		}

		private static void UpdateLights(GameCamera camera)
		{
			Player localPlayer = Player.m_localPlayer;
			if (!camera || !localPlayer || Valheim_Build_CameraPlugin.followDvergrCircletLight.Value != Valheim_Build_CameraPlugin.Toggle.On)
			{
				if (CameraLightCopies.Count != 0)
				{
					Cleanup();
				}
				return;
			}
			float time = Time.time;
			if (time >= _nextEquipmentRefresh)
			{
				_nextEquipmentRefresh = time + 0.25f;
				RefreshEquippedLights(localPlayer);
			}
			if (CameraLightCopies.Count == 0)
			{
				return;
			}
			bool flag = time >= _nextLightSettingsRefresh;
			if (flag)
			{
				_nextLightSettingsRefresh = time + 0.1f;
			}
			Transform transform = camera.transform;
			Vector3 vector = transform.up * Valheim_Build_CameraPlugin.helmetLightOffsetUp.Value;
			vector += transform.forward * Valheim_Build_CameraPlugin.helmetLightOffsetForward.Value;
			vector += transform.right * Valheim_Build_CameraPlugin.helmetLightOffsetRight.Value;
			Vector3 position = transform.position + vector;
			Quaternion rotation = transform.rotation;
			foreach (CameraLightCopy value in CameraLightCopies.Values)
			{
				if (!value.SourceLight)
				{
					_nextEquipmentRefresh = 0f;
				}
				else
				{
					MoveLightToCamera(value, position, rotation, flag);
				}
			}
		}

		private static void RefreshEquippedLights(Player player)
		{
			EquippedLightIds.Clear();
			VisEquipment visEquipment = player.m_visEquipment;
			if ((bool)visEquipment)
			{
				if (IsDvergrCirclet(player.m_helmetItem) && (bool)visEquipment.m_helmetItemInstance)
				{
					AddCircletLights(visEquipment.m_helmetItemInstance);
				}
				CustomSlotAdapter[] customSlotAdapters = CustomSlotAdapters;
				for (int i = 0; i < customSlotAdapters.Length; i++)
				{
					if (customSlotAdapters[i].TryGetCirclet(player, visEquipment, out ItemDrop.ItemData item, out GameObject circletObject) && IsDvergrCirclet(item) && (bool)circletObject)
					{
						AddCircletLights(circletObject);
					}
				}
			}
			RemoveUnequippedLights();
		}

		private static bool IsDvergrCirclet(ItemDrop.ItemData? item)
		{
			if (item == null)
			{
				return false;
			}
			if (!(item.m_dropPrefab ? item.m_dropPrefab.name : string.Empty).StartsWith("HelmetDverger", StringComparison.OrdinalIgnoreCase))
			{
				return item.m_shared.m_name.IndexOf("helmet_dverger", StringComparison.OrdinalIgnoreCase) >= 0;
			}
			return true;
		}

		private static void AddCircletLights(GameObject circletObject)
		{
			CircletLights.Clear();
			circletObject.GetComponentsInChildren(includeInactive: true, CircletLights);
			foreach (Light circletLight in CircletLights)
			{
				if ((bool)circletLight)
				{
					int instanceID = circletLight.GetInstanceID();
					if (EquippedLightIds.Add(instanceID) && !CameraLightCopies.ContainsKey(instanceID))
					{
						CameraLightCopies.Add(instanceID, CreateCameraLightCopy(circletLight));
					}
				}
			}
		}

		private static void RemoveUnequippedLights()
		{
			LightsToRemove.Clear();
			foreach (KeyValuePair<int, CameraLightCopy> cameraLightCopy in CameraLightCopies)
			{
				if (!cameraLightCopy.Value.SourceLight || !EquippedLightIds.Contains(cameraLightCopy.Key))
				{
					LightsToRemove.Add(cameraLightCopy.Key);
				}
			}
			foreach (int item in LightsToRemove)
			{
				RestoreSourceLight(CameraLightCopies[item]);
				CameraLightCopies.Remove(item);
			}
		}

		private static CameraLightCopy CreateCameraLightCopy(Light sourceLight)
		{
			GameObject gameObject = new GameObject("BuildCamera_DvergrLight_" + sourceLight.name)
			{
				hideFlags = HideFlags.HideAndDontSave
			};
			CameraLightCopy cameraLightCopy = new CameraLightCopy(sourceLight, gameObject.AddComponent<Light>(), gameObject);
			SyncLightSettings(cameraLightCopy);
			sourceLight.cullingMask = 0;
			return cameraLightCopy;
		}

		private static void MoveLightToCamera(CameraLightCopy lightCopy, Vector3 position, Quaternion rotation, bool refreshSettings)
		{
			Light sourceLight = lightCopy.SourceLight;
			if (sourceLight.cullingMask != 0)
			{
				lightCopy.SourceCullingMask = sourceLight.cullingMask;
			}
			if (refreshSettings)
			{
				SyncLightSettings(lightCopy);
			}
			sourceLight.cullingMask = 0;
			Transform transform = lightCopy.CopiedObject.transform;
			transform.position = position;
			transform.rotation = rotation;
			lightCopy.CopiedLight.enabled = sourceLight.enabled;
			bool activeInHierarchy = sourceLight.gameObject.activeInHierarchy;
			if (lightCopy.CopiedObject.activeSelf != activeInHierarchy)
			{
				lightCopy.CopiedObject.SetActive(activeInHierarchy);
			}
		}

		private static void SyncLightSettings(CameraLightCopy lightCopy)
		{
			Light sourceLight = lightCopy.SourceLight;
			Light copiedLight = lightCopy.CopiedLight;
			Color color;
			bool flag = TryGetConfiguredColor(out color);
			copiedLight.type = sourceLight.type;
			copiedLight.color = (flag ? color : sourceLight.color);
			copiedLight.colorTemperature = sourceLight.colorTemperature;
			copiedLight.useColorTemperature = sourceLight.useColorTemperature && !flag;
			copiedLight.intensity = sourceLight.intensity * Valheim_Build_CameraPlugin.helmetLightIntensityMultiplier.Value;
			copiedLight.range = sourceLight.range * Valheim_Build_CameraPlugin.helmetLightRangeMultiplier.Value;
			copiedLight.spotAngle = sourceLight.spotAngle;
			copiedLight.cookie = sourceLight.cookie;
			copiedLight.cookieSize = sourceLight.cookieSize;
			copiedLight.shadows = GetConfiguredShadows(sourceLight.shadows);
			copiedLight.shadowStrength = sourceLight.shadowStrength;
			copiedLight.shadowResolution = sourceLight.shadowResolution;
			copiedLight.renderMode = sourceLight.renderMode;
			copiedLight.cullingMask = lightCopy.SourceCullingMask;
		}

		private static bool TryGetConfiguredColor(out Color color)
		{
			string text = Valheim_Build_CameraPlugin.helmetLightColor.Value ?? string.Empty;
			if (text != _cachedColorSetting)
			{
				CacheConfiguredColor(text);
			}
			color = _cachedColor;
			return _cachedColorOverride;
		}

		private static void CacheConfiguredColor(string setting)
		{
			_cachedColorSetting = setting;
			string text = setting.Trim();
			if (string.IsNullOrEmpty(text) || text.Equals("Original", StringComparison.OrdinalIgnoreCase))
			{
				_cachedColorOverride = false;
				return;
			}
			if (!text.StartsWith("#", StringComparison.Ordinal))
			{
				text = "#" + text;
			}
			_cachedColorOverride = ColorUtility.TryParseHtmlString(text, out _cachedColor);
		}

		private static LightShadows GetConfiguredShadows(LightShadows sourceShadows)
		{
			return Valheim_Build_CameraPlugin.helmetLightShadows.Value switch
			{
				Valheim_Build_CameraPlugin.CameraLightShadows.Off => LightShadows.None,
				Valheim_Build_CameraPlugin.CameraLightShadows.Hard => LightShadows.Hard,
				Valheim_Build_CameraPlugin.CameraLightShadows.Soft => LightShadows.Soft,
				_ => sourceShadows,
			};
		}

		private static void RestoreSourceLight(CameraLightCopy lightCopy)
		{
			if ((bool)lightCopy.SourceLight)
			{
				lightCopy.SourceLight.cullingMask = lightCopy.SourceCullingMask;
			}
			if ((bool)lightCopy.CopiedObject)
			{
				UnityEngine.Object.Destroy(lightCopy.CopiedObject);
			}
		}
	}
	[HarmonyPatch(typeof(Localization), "SetupLanguage")]
	internal static class Localization_SetupLanguage_Patch
	{
		private static void Postfix(Localization __instance)
		{
			PickupBlockedHud.LanguageChanged();
		}
	}
	[HarmonyPatch(typeof(CraftingStation), "HaveBuildStationInRange")]
	internal static class CraftingStation_HaveBuildStationInRange_Patch
	{
		private static void Postfix(string name, Vector3 point, ref CraftingStation __result)
		{
			if (!__result && Utils.InBuildMode())
			{
				CraftingStation craftingStation = Utils.FindCameraStation(name, point);
				if ((object)craftingStation != null)
				{
					__result = craftingStation;
				}
			}
		}
	}
	[HarmonyPatch]
	internal static class Player_BuildCameraPlacementDistance_Patch
	{
		private static IEnumerable<MethodBase> TargetMethods()
		{
			yield return AccessTools.DeclaredMethod(typeof(Player), "PieceRayTest");
			yield return AccessTools.DeclaredMethod(typeof(Player), "UpdateWearNTearHover");
			yield return AccessTools.DeclaredMethod(typeof(Player), "CopyPiece");
			yield return AccessTools.DeclaredMethod(typeof(Player), "RemovePiece");
		}

		private static void Prefix(ref float ___m_maxPlaceDistance, out float __state)
		{
			__state = ___m_maxPlaceDistance;
			if (Utils.InBuildMode())
			{
				___m_maxPlaceDistance = Mathf.Max(___m_maxPlaceDistance, Valheim_Build_CameraPlugin.distanceCanBuildFromAvatar.Value);
			}
		}

		private static Exception Finalizer(Exception __exception, ref float ___m_maxPlaceDistance, float __state)
		{
			___m_maxPlaceDistance = __state;
			return __exception;
		}
	}
	[HarmonyPatch(typeof(Player), "SetLocalPlayer")]
	internal static class Player_SetLocalPlayer_Patch
	{
		private static void Postfix()
		{
			PickupBlockedHud.Cleanup();
			Utils.DisableBuildMode();
		}
	}
	[HarmonyPatch(typeof(Player), "Update")]
	internal static class Player_Update_Patch
	{
		private static readonly string[] HotbarButtons = new string[8] { "Hotbar1", "Hotbar2", "Hotbar3", "Hotbar4", "Hotbar5", "Hotbar6", "Hotbar7", "Hotbar8" };

		private static void Prefix(Player __instance, ref bool __runOriginal)
		{
			if (!Utils.IsLocalPlayer(in __instance) || !Utils.InBuildMode())
			{
				__runOriginal = true;
				return;
			}
			if (!Utils.CanUseCamera())
			{
				Utils.ShowComfortMessage();
				Utils.DisableBuildMode();
				__runOriginal = true;
				return;
			}
			if (Utils.ShouldDeactivateBuildMode(in __instance))
			{
				Utils.DisableBuildMode();
				__runOriginal = true;
				return;
			}
			__runOriginal = false;
			if (!__instance.TakeInput())
			{
				return;
			}
			for (int i = 0; i < HotbarButtons.Length; i++)
			{
				if (Input.GetKeyDown((KeyCode)(49 + i)) || ZInput.GetButtonDown(HotbarButtons[i]))
				{
					__instance.UseHotbarItem(i + 1);
				}
			}
			bool flag = ZInput.GetButtonDown("JoyHide") && ZInput.InputLayout == InputLayout.Default;
			if ((ZInput.GetButtonDown("Hide") || flag) && (__instance.GetRightItem() != null || __instance.GetLeftItem() != null) && !__instance.InAttack())
			{
				__instance.HideHandItems();
			}
			__instance.UpdatePlacement(takeInput: true, Time.deltaTime);
		}

		private static void Postfix(Player __instance)
		{
			if (!AllInOne.Settings.Ready || !Valheim_Build_CameraPlugin.Enabled.Value ||
				!Utils.IsLocalPlayer(in __instance) || !Valheim_Build_CameraPlugin.toggleBuildMode.Value.IsDown())
			{
				return;
			}
			if (Utils.InBuildMode())
			{
				if (__instance.TakeInput())
				{
					Utils.DisableBuildMode();
				}
			}
			else if (!__instance.TakeInput())
			{
				Utils.LogWhenVerbose("Build Mode not enabled because chat, console, menu, inventory, map, or similar is open.");
			}
			else if (!Utils.ToolIsEquipped(in __instance))
			{
				Utils.LogWhenVerbose("Build Mode not enabled because hammer is not equipped.");
			}
			else if (!Utils.BuildStationInRange(in __instance))
			{
				Utils.LogWhenVerbose("Build Mode not enabled because no build station (e.g. workbench) is in range.");
			}
			else if (!Utils.CanUseCamera())
			{
				Utils.ShowComfortMessage();
				Utils.LogWhenVerbose("Build Mode not enabled because the cozy and comfort requirement is not met.");
			}
			else
			{
				Utils.EnableBuildMode();
			}
		}
	}
	[HarmonyPatch(typeof(PlayerController), "TakeInput")]
	internal static class PlayerController_TakeInput_Patch
	{
		private static void Prefix(ref bool __result, ref bool __runOriginal)
		{
			if (!Utils.InBuildMode())
			{
				__runOriginal = true;
				return;
			}
			__result = false;
			__runOriginal = false;
		}
	}
	[HarmonyPatch(typeof(GameCamera), "UpdateCamera")]
	[HarmonyBefore(new string[] { "Azumatt.FirstPersonMode" })]
	[HarmonyPriority(700)]
	internal static class GameCamera_UpdateCamera_Patch
	{
		private const float PickupScanInterval = 0.1f;

		private static float _nextPickupScan;

		private static void Prefix(float dt, GameCamera __instance, ref bool __runOriginal)
		{
			if (!Utils.InBuildMode())
			{
				_nextPickupScan = 0f;
				__runOriginal = true;
				return;
			}
			Utils.UpdateBuildCamera(dt, __instance);
			if (Time.time >= _nextPickupScan)
			{
				_nextPickupScan = Time.time + 0.1f;
				if (Utils.TryGetAutoPickupPlayer(out Player player) && WardAccess.Check(player.GetPlayerID(), __instance.transform.position))
				{
					Utils.AutoPickup(__instance, player);
				}
			}
			__runOriginal = false;
		}

		private static void Postfix(GameCamera __instance)
		{
			if (Utils.InBuildMode())
			{
				DvergrCircletCameraLight.Update(__instance);
			}
		}
	}
	internal static class PickupBlockedHud
	{
		private const float VisibilityCheckInterval = 0.2f;

		private const float PanelWidth = 460f;

		private const float HorizontalPadding = 18f;

		private const float TopPadding = 12f;

		private const float BottomPadding = 14f;

		private const float TextSpacing = 4f;

		private static GameObject _panel = null;

		private static RectTransform _panelRect = null;

		private static TextMeshProUGUI _titleText = null;

		private static TextMeshProUGUI _bodyText = null;

		private static float _nextVisibilityCheck;

		private static float _lastHudX = float.NaN;

		private static float _lastHudY = float.NaN;

		private static int _lastComfortLevel = -1;

		private static int _lastFontSize = -1;

		internal static void Update()
		{
			if (Time.time < _nextVisibilityCheck)
			{
				return;
			}
			_nextVisibilityCheck = Time.time + 0.2f;
			if (Hud.IsUserHidden() || !Utils.ShouldShowPickupWarning())
			{
				Hide();
				return;
			}
			if (!_panel)
			{
				_panelRect = null;
				_titleText = null;
				_bodyText = null;
				if (!CreatePanel())
				{
					return;
				}
			}
			GameObject panel = _panel;
			if ((bool)panel)
			{
				bool num = !panel.activeSelf;
				if (num || NeedsRefresh())
				{
					RefreshPanel();
				}
				if (num)
				{
					panel.SetActive(value: true);
				}
			}
		}

		internal static void LanguageChanged()
		{
			_lastComfortLevel = -1;
		}

		internal static void Cleanup()
		{
			if ((bool)_panel)
			{
				UnityEngine.Object.Destroy(_panel);
			}
			_panel = null;
			_panelRect = null;
			_titleText = null;
			_bodyText = null;
			_nextVisibilityCheck = 0f;
			_lastHudX = float.NaN;
			_lastHudY = float.NaN;
			_lastComfortLevel = -1;
			_lastFontSize = -1;
		}

		private static bool CreatePanel()
		{
			MessageHud instance = MessageHud.instance;
			Hud instance2 = Hud.instance;
			if (!instance || !instance2 || !instance.m_messageText || !instance.m_messageText.font)
			{
				return false;
			}
			_panel = new GameObject("BuildCamera_PickupBlocked", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
			_panel.SetActive(value: false);
			_panel.transform.SetParent(instance.transform, worldPositionStays: false);
			_panel.transform.SetAsLastSibling();
			_panelRect = (RectTransform)_panel.transform;
			Image component = _panel.GetComponent<Image>();
			component.raycastTarget = false;
			ApplyPanelStyle(component, instance2);
			_titleText = CreateText("Title", instance.m_messageText);
			_bodyText = CreateText("Body", instance.m_messageText);
			_titleText.fontStyle = FontStyles.Bold;
			_titleText.alignment = TextAlignmentOptions.TopLeft;
			_bodyText.alignment = TextAlignmentOptions.TopLeft;
			_bodyText.textWrappingMode = TextWrappingModes.Normal;
			return true;
		}

		private static TextMeshProUGUI CreateText(string name, TMP_Text fontSource)
		{
			GameObject gameObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer));
			gameObject.transform.SetParent(_panel.transform, worldPositionStays: false);
			TextMeshProUGUI textMeshProUGUI = gameObject.AddComponent<TextMeshProUGUI>();
			textMeshProUGUI.font = fontSource.font;
			textMeshProUGUI.fontSharedMaterial = fontSource.fontSharedMaterial;
			textMeshProUGUI.color = fontSource.color;
			textMeshProUGUI.raycastTarget = false;
			textMeshProUGUI.enableAutoSizing = false;
			textMeshProUGUI.overflowMode = TextOverflowModes.Overflow;
			return textMeshProUGUI;
		}

		private static void ApplyPanelStyle(Image background, Hud hud)
		{
			Image image = null;
			if ((bool)hud.m_pieceSelectionWindow)
			{
				Transform transform = hud.m_pieceSelectionWindow.transform.Find("Bkg2");
				if ((bool)transform)
				{
					image = transform.GetComponent<Image>();
				}
			}
			if ((bool)image)
			{
				background.sprite = image.sprite;
				background.type = image.type;
				background.color = image.color;
				background.pixelsPerUnitMultiplier = image.pixelsPerUnitMultiplier;
			}
			else
			{
				background.color = new Color(0.06f, 0.055f, 0.045f, 0.92f);
			}
		}

		private static bool NeedsRefresh()
		{
			if (_lastComfortLevel != Valheim_Build_CameraPlugin.minimumComfortLevel.Value)
			{
				return true;
			}
			if (_lastFontSize != Valheim_Build_CameraPlugin.pickupHudFontSize.Value)
			{
				return true;
			}
			if (!Mathf.Approximately(_lastHudX, Valheim_Build_CameraPlugin.pickupHudX.Value))
			{
				return true;
			}
			return !Mathf.Approximately(_lastHudY, Valheim_Build_CameraPlugin.pickupHudY.Value);
		}

		private static void RefreshPanel()
		{
			_lastComfortLevel = Valheim_Build_CameraPlugin.minimumComfortLevel.Value;
			_lastFontSize = Valheim_Build_CameraPlugin.pickupHudFontSize.Value;
			_lastHudX = Valheim_Build_CameraPlugin.pickupHudX.Value;
			_lastHudY = Valheim_Build_CameraPlugin.pickupHudY.Value;
			_titleText.text = Localization.instance.Localize("$buildcamera_pickup_blocked_title");
			_bodyText.text = Localization.instance.Localize("$buildcamera_pickup_blocked", _lastComfortLevel.ToString());
			_titleText.fontSize = Mathf.Max(18, _lastFontSize + 2);
			_bodyText.fontSize = _lastFontSize;
			float num = _titleText.fontSize + 6f;
			float num2 = Mathf.Max(_bodyText.fontSize * 2.4f, _bodyText.GetPreferredValues(_bodyText.text, 424f, 0f).y);
			float y = 12f + num + 4f + num2 + 14f;
			Vector2 vector = new Vector2(_lastHudX, _lastHudY);
			_panelRect.anchorMin = vector;
			_panelRect.anchorMax = vector;
			_panelRect.pivot = vector;
			_panelRect.anchoredPosition = Vector2.zero;
			_panelRect.sizeDelta = new Vector2(460f, y);
			_panelRect.localScale = Vector3.one;
			RectTransform rectTransform = _titleText.rectTransform;
			rectTransform.anchorMin = new Vector2(0f, 1f);
			rectTransform.anchorMax = new Vector2(1f, 1f);
			rectTransform.pivot = new Vector2(0.5f, 1f);
			rectTransform.anchoredPosition = new Vector2(0f, -12f);
			rectTransform.sizeDelta = new Vector2(-36f, num);
			RectTransform rectTransform2 = _bodyText.rectTransform;
			rectTransform2.anchorMin = new Vector2(0f, 1f);
			rectTransform2.anchorMax = new Vector2(1f, 1f);
			rectTransform2.pivot = new Vector2(0.5f, 1f);
			rectTransform2.anchoredPosition = new Vector2(0f, -12f - num - 4f);
			rectTransform2.sizeDelta = new Vector2(-36f, num2);
		}

		private static void Hide()
		{
			if ((bool)_panel && _panel.activeSelf)
			{
				_panel.SetActive(value: false);
			}
		}
	}
	[HarmonyPatch(typeof(SE_Demister), "UpdateStatusEffect")]
	public static class SE_DemisterCameraPatch
	{
		private static GameObject _trackedBall;

		private static ParticleSystemForceField _trackedForceField;

		private static float _originalForceFieldRange;

		public static bool Prefix(SE_Demister __instance, float dt)
		{
			Player player = __instance.m_character as Player;
			GameCamera instance = GameCamera.instance;
			if (!player || !instance || !Utils.IsLocalPlayer(in player) || !Utils.InBuildMode() || Valheim_Build_CameraPlugin.demisterFollowCamera.Value != Valheim_Build_CameraPlugin.Toggle.On)
			{
				RestoreNormalForceField();
				return true;
			}
			UpdateForceFieldRange(__instance);
			UpdateDemisterForCamera(__instance, player, instance.transform, dt);
			return false;
		}

		private static void UpdateForceFieldRange(SE_Demister instance)
		{
			GameObject ballInstance = instance.m_ballInstance;
			if (!ballInstance)
			{
				return;
			}
			if (_trackedBall != ballInstance || !_trackedForceField)
			{
				RestoreNormalForceField();
				ParticleSystemForceField componentInChildren = ballInstance.GetComponentInChildren<ParticleSystemForceField>();
				if (!componentInChildren)
				{
					return;
				}
				_trackedBall = ballInstance;
				_trackedForceField = componentInChildren;
				_originalForceFieldRange = componentInChildren.endRange;
			}
			_trackedForceField.endRange = _originalForceFieldRange * Valheim_Build_CameraPlugin.demisterRangeMultiplier.Value;
		}

		private static void RestoreNormalForceField()
		{
			if ((bool)_trackedForceField)
			{
				_trackedForceField.endRange = _originalForceFieldRange;
			}
			_trackedBall = null;
			_trackedForceField = null;
			_originalForceFieldRange = 0f;
		}

		private static void UpdateDemisterForCamera(SE_Demister instance, Player player, Transform camera, float dt)
		{
			Vector3 position = camera.position;
			Vector3 forward = camera.forward;
			if (!instance.m_ballInstance)
			{
				instance.m_ballInstance = UnityEngine.Object.Instantiate(instance.m_ballPrefab, position + forward * 0.5f, Quaternion.identity);
				return;
			}
			bool num = IsUnderRoof(instance, position);
			Transform transform = instance.m_ballInstance.transform;
			Vector3 vector = transform.position;
			Vector3 vector2 = (num ? instance.m_offsetInterior : instance.m_offset);
			float num2 = (num ? instance.m_noiseDistanceInterior : instance.m_noiseDistance);
			Vector3 vector3 = camera.right * vector2.x + camera.up * vector2.y + forward * vector2.z;
			Vector3 vector4 = position + vector3;
			float num3 = Time.time * instance.m_noiseSpeed;
			Vector3 vector5 = new Vector3(Mathf.Sin(num3 * 4f), Mathf.Sin(num3 * 2f) * instance.m_noiseDistanceYScale, Mathf.Cos(num3 * 5f)) * num2;
			Vector3 vector6 = vector4 + vector5;
			Vector3 vector7 = vector6 - vector;
			float sqrMagnitude = vector7.sqrMagnitude;
			float num4 = instance.m_maxDistance * instance.m_maxDistance;
			if (sqrMagnitude > num4 * 4f)
			{
				vector = vector6;
			}
			else if (sqrMagnitude > num4)
			{
				vector = vector6 - vector7 * (instance.m_maxDistance / Mathf.Sqrt(sqrMagnitude));
			}
			vector7 = vector6 - vector;
			float sqrMagnitude2 = vector7.sqrMagnitude;
			if (sqrMagnitude2 > 1E-06f)
			{
				instance.m_ballVel += vector7 * (instance.m_ballAcceleration * dt / Mathf.Sqrt(sqrMagnitude2));
			}
			float sqrMagnitude3 = instance.m_ballVel.sqrMagnitude;
			float num5 = instance.m_ballMaxSpeed * instance.m_ballMaxSpeed;
			if (sqrMagnitude3 > num5)
			{
				instance.m_ballVel *= instance.m_ballMaxSpeed / Mathf.Sqrt(sqrMagnitude3);
			}
			if (!num)
			{
				instance.m_ballVel += player.GetVelocity() * instance.m_characterVelocityFactor * dt;
			}
			instance.m_ballVel -= instance.m_ballVel * instance.m_ballFriction;
			transform.position = vector + instance.m_ballVel * dt;
			transform.rotation *= Quaternion.Euler(instance.m_rotationSpeed, 0f, instance.m_rotationSpeed * 0.5321f);
		}

		private static bool IsUnderRoof(SE_Demister instance, Vector3 cameraPosition)
		{
			RaycastHit hitInfo;
			return Physics.Raycast(cameraPosition, Vector3.up, out hitInfo, 4f, instance.m_coverRayMask);
		}

		internal static void CleanupBall(GameObject ball)
		{
			if (_trackedBall == ball)
			{
				RestoreNormalForceField();
			}
		}

		internal static void Cleanup()
		{
			RestoreNormalForceField();
		}
	}
	[HarmonyPatch(typeof(SE_Demister), "RemoveEffects")]
	public static class SE_DemisterCleanupPatch
	{
		[HarmonyPrefix]
		public static void RemoveEffects_Prefix(SE_Demister __instance)
		{
			SE_DemisterCameraPatch.CleanupBall(__instance.m_ballInstance);
		}
	}
	public static class Utils
	{
		private const float ComfortRefreshInterval = 0.2f;

		private static readonly Collider[] NearbyPickupColliders = new Collider[128];

		private static readonly HashSet<int> NearbyPickupItemIds = new HashSet<int>();

		private static readonly Dictionary<string, CraftingStation> CameraStationsByName = new Dictionary<string, CraftingStation>();

		private static readonly int TerrainMask = LayerMask.GetMask("terrain");

		private static CraftingStation? _cameraStation;

		private static Vector3 _lastSafeCameraPosition;

		private static bool _hasLastSafeCameraPosition;

		private static Player? _comfortPlayer;

		private static bool _hasRequiredComfort;

		private static float _nextComfortRefresh;

		private static float _nextComfortMessageTime;

		internal static void LogWhenVerbose(string message)
		{
			if (Valheim_Build_CameraPlugin.verboseLogging.Value == Valheim_Build_CameraPlugin.Toggle.On)
			{
				Player.m_localPlayer.Message(MessageHud.MessageType.TopLeft, message);
				Valheim_Build_CameraPlugin.BuildCameraCHELogger.LogInfo(message);
			}
		}

		public static bool InBuildMode()
		{
			if ((bool)Player.m_localPlayer)
			{
				return Valheim_Build_CameraPlugin.BuildCameraActive;
			}
			return false;
		}

		internal static void DisableBuildMode()
		{
			Valheim_Build_CameraPlugin.BuildCameraActive = false;
			_cameraStation = null;
			CameraStationsByName.Clear();
			_hasLastSafeCameraPosition = false;
			_comfortPlayer = null;
			_hasRequiredComfort = false;
			_nextComfortRefresh = 0f;
			_nextComfortMessageTime = 0f;
			DvergrCircletCameraLight.Cleanup();
			SE_DemisterCameraPatch.Cleanup();
		}

		internal static void EnableBuildMode()
		{
			if ((bool)Player.m_localPlayer && TryFindCameraStation(Player.m_localPlayer.transform.position, out _cameraStation))
			{
				Valheim_Build_CameraPlugin.BuildCameraActive = true;
				Quaternion rotation = Player.m_localPlayer.m_eye.transform.rotation;
				Valheim_Build_CameraPlugin.CameraPitch = rotation.eulerAngles.x;
				Valheim_Build_CameraPlugin.CameraYaw = rotation.eulerAngles.y;
				if ((bool)GameCamera.instance)
				{
					_lastSafeCameraPosition = GameCamera.instance.transform.position;
					_hasLastSafeCameraPosition = true;
				}
				Player.m_localPlayer.Message(MessageHud.MessageType.TopLeft, Loc.T("CameraModule.Entering_Build_Mode"));
			}
		}

		internal static bool IsLocalPlayer(in Player player)
		{
			if ((bool)Player.m_localPlayer)
			{
				return player == Player.m_localPlayer;
			}
			return false;
		}

		private static bool IsTool(in ItemDrop.ItemData itemData)
		{
			return itemData?.m_shared.m_buildPieces;
		}

		internal static bool ToolIsEquipped(in Player player)
		{
			return IsTool(in player.m_rightItem);
		}

		internal static bool ShouldDeactivateBuildMode(in Player player)
		{
			return !ToolIsEquipped(in player);
		}

		internal static bool BuildStationInRange(in Player player)
		{
			CraftingStation station;
			return TryFindCameraStation(player.transform.position, out station);
		}

		private static bool TryFindCameraStation(Vector3 point, out CraftingStation? station)
		{
			station = null;
			float num = float.MaxValue;
			foreach (CraftingStation allStation in CraftingStation.m_allStations)
			{
				if ((bool)allStation)
				{
					float num2 = HorizontalDistanceSquared(allStation.transform.position, point);
					float cameraStationRange = GetCameraStationRange(allStation);
					if (num2 <= cameraStationRange * cameraStationRange && num2 < num)
					{
						station = allStation;
						num = num2;
					}
				}
			}
			return station;
		}

		internal static CraftingStation? FindCameraStation(string name, Vector3 point)
		{
			if (CameraStationsByName.TryGetValue(name, out CraftingStation value) && IsCameraStationInRange(value, name, point))
			{
				return value;
			}
			CraftingStation craftingStation = null;
			float num = float.MaxValue;
			foreach (CraftingStation allStation in CraftingStation.m_allStations)
			{
				if ((bool)allStation && !(allStation.m_name != name))
				{
					float num2 = HorizontalDistanceSquared(allStation.transform.position, point);
					float cameraStationRange = GetCameraStationRange(allStation);
					if (num2 < cameraStationRange * cameraStationRange && num2 < num)
					{
						craftingStation = allStation;
						num = num2;
					}
				}
			}
			if ((bool)craftingStation)
			{
				CameraStationsByName[name] = craftingStation;
			}
			else
			{
				CameraStationsByName.Remove(name);
			}
			return craftingStation;
		}

		private static bool IsCameraStationInRange(CraftingStation station, string name, Vector3 point)
		{
			if (!station || station.m_name != name)
			{
				return false;
			}
			float cameraStationRange = GetCameraStationRange(station);
			return HorizontalDistanceSquared(station.transform.position, point) < cameraStationRange * cameraStationRange;
		}

		private static float GetCameraStationRange(CraftingStation station)
		{
			return Mathf.Max(station.GetStationBuildRange(), Valheim_Build_CameraPlugin.distanceCanBuildFromWorkbench.Value);
		}

		private static float HorizontalDistanceSquared(Vector3 first, Vector3 second)
		{
			float num = first.x - second.x;
			float num2 = first.z - second.z;
			return num * num + num2 * num2;
		}

		private static Vector3 ClampToStationRange(Vector3 position)
		{
			if (!_cameraStation)
			{
				DisableBuildMode();
				return position;
			}
			Vector3 position2 = _cameraStation.transform.position;
			float num = GetCameraStationRange(_cameraStation) * Valheim_Build_CameraPlugin.cameraRangeMultiplier.Value;
			Vector3 vector = position - position2;
			float sqrMagnitude = vector.sqrMagnitude;
			if (!(sqrMagnitude <= num * num))
			{
				return position2 + vector * (num / Mathf.Sqrt(sqrMagnitude));
			}
			return position;
		}

		private static Vector3 ClampToTerrain(Vector3 currentPosition, Vector3 wantedPosition)
		{
			float value = Valheim_Build_CameraPlugin.cameraTerrainClearance.Value;
			Vector3 vector = wantedPosition - currentPosition;
			float sqrMagnitude = vector.sqrMagnitude;
			if (sqrMagnitude <= 1E-06f)
			{
				return currentPosition;
			}
			float num = Mathf.Sqrt(sqrMagnitude);
			Vector3 vector2 = vector / num;
			if (Physics.SphereCast(currentPosition, value, vector2, out var hitInfo, num, TerrainMask, QueryTriggerInteraction.Ignore))
			{
				wantedPosition = currentPosition + vector2 * Mathf.Max(0f, hitInfo.distance - 0.02f);
			}
			if (Physics.CheckSphere(wantedPosition, value, TerrainMask, QueryTriggerInteraction.Ignore))
			{
				if (_hasLastSafeCameraPosition && !Physics.CheckSphere(_lastSafeCameraPosition, value, TerrainMask, QueryTriggerInteraction.Ignore))
				{
					return _lastSafeCameraPosition;
				}
				return currentPosition;
			}
			_lastSafeCameraPosition = wantedPosition;
			_hasLastSafeCameraPosition = true;
			return wantedPosition;
		}

		private static Quaternion UpdateBuildCameraViewDirection(float dt)
		{
			float num = ((Valheim_Build_CameraPlugin.invertMouseLookHorizontal.Value == Valheim_Build_CameraPlugin.Toggle.On) ? (-1f) : 1f);
			float num2 = ((Valheim_Build_CameraPlugin.invertControllerLookHorizontal.Value == Valheim_Build_CameraPlugin.Toggle.On) ? (-1f) : 1f);
			Valheim_Build_CameraPlugin.CameraYaw += num * PlayerController.m_mouseSens * Input.GetAxis("Mouse X") + num2 * ZInput.GetJoyRightStickX() * 110f * dt;
			float num3 = (PlayerController.m_invertMouse ? (-1f) : 1f);
			float num4 = ((Valheim_Build_CameraPlugin.invertMouseLookVertical.Value == Valheim_Build_CameraPlugin.Toggle.On) ? (0f - num3) : num3);
			float num5 = ((Valheim_Build_CameraPlugin.invertControllerLookVertical.Value == Valheim_Build_CameraPlugin.Toggle.On) ? (-1f) : 1f);
			Valheim_Build_CameraPlugin.CameraPitch = Mathf.Clamp(Valheim_Build_CameraPlugin.CameraPitch - (num4 * PlayerController.m_mouseSens * Input.GetAxis("Mouse Y") - num5 * ZInput.GetJoyRightStickY() * 110f * dt), -89f, 89f);
			return Quaternion.Euler(0f, Valheim_Build_CameraPlugin.CameraYaw, 0f) * Quaternion.Euler(Valheim_Build_CameraPlugin.CameraPitch, 0f, 0f);
		}

		private static Vector3 GetMovementInput(float dt)
		{
			Vector3 zero = Vector3.zero;
			if (ZInput.GetButton("Left"))
			{
				zero -= Vector3.right;
			}
			if (ZInput.GetButton("Right"))
			{
				zero += Vector3.right;
			}
			if (ZInput.GetButton("Forward"))
			{
				zero += Vector3.forward;
			}
			if (ZInput.GetButton("Backward"))
			{
				zero -= Vector3.forward;
			}
			Character.takeInputDelay = Mathf.Max(0f, Character.takeInputDelay - dt);
			if (ZInput.GetButton("Jump") || (ZInput.GetButton("JoyJump") && Character.takeInputDelay <= 0f && !Hud.IsPieceSelectionVisible()))
			{
				zero += Vector3.up;
			}
			if (ZInput.GetButton("Crouch") || ZInput.GetButtonPressedTimer("JoyCrouch") > 0.33f)
			{
				zero -= Vector3.up;
			}
			zero.Normalize();
			zero += Vector3.right * ZInput.GetJoyLeftStickX();
			zero -= Vector3.forward * ZInput.GetJoyLeftStickY();
			float num = (ZInput.GetButton("Run") ? Player.m_localPlayer.m_runSpeed : Player.m_localPlayer.m_walkSpeed);
			return zero * (dt * num * Valheim_Build_CameraPlugin.cameraMoveSpeedMultiplier.Value);
		}

		internal static void UpdateBuildCamera(float dt, GameCamera camera)
		{
			if (!Console.IsVisible() && Player.m_localPlayer.TakeInput() && !Hud.IsPieceSelectionVisible())
			{
				Vector3 vector = GetMovementInput(dt);
				Transform transform = camera.transform;
				if (Valheim_Build_CameraPlugin.moveWithRespectToWorld.Value != Valheim_Build_CameraPlugin.Toggle.On)
				{
					vector = transform.TransformVector(vector);
				}
				Vector3 wantedPosition = ClampToStationRange(transform.position + vector);
				transform.position = ClampToTerrain(transform.position, wantedPosition);
				transform.rotation = UpdateBuildCameraViewDirection(dt);
			}
		}

		private static bool HasRequiredComfort()
		{
			Player localPlayer = Player.m_localPlayer;
			if (!localPlayer)
			{
				return false;
			}
			if (localPlayer == _comfortPlayer && Time.time < _nextComfortRefresh)
			{
				return _hasRequiredComfort;
			}
			_comfortPlayer = localPlayer;
			_nextComfortRefresh = Time.time + 0.2f;
			_hasRequiredComfort = CalculateComfort(localPlayer);
			return _hasRequiredComfort;
		}

		private static bool CalculateComfort(Player player)
		{
			if (player.GetComfortLevel() < Valheim_Build_CameraPlugin.minimumComfortLevel.Value)
			{
				return false;
			}
			SEMan sEMan = player.GetSEMan();
			if (sEMan == null)
			{
				return false;
			}
			if (sEMan.HaveStatusEffect(SEMan.s_statusEffectResting))
			{
				return true;
			}
			bool num = sEMan.HaveStatusEffect(SEMan.s_statusEffectCampFire);
			bool flag = player.InShelter() || player.IsSitting();
			bool flag2 = EffectArea.IsPointInsideArea(player.transform.position, EffectArea.Type.WarmCozyArea, 1f);
			bool flag3 = sEMan.HaveStatusEffect(SEMan.s_statusEffectWet) && !flag2;
			bool flag4 = sEMan.HaveStatusEffect(SEMan.s_statusEffectCold) || sEMan.HaveStatusEffect(SEMan.s_statusEffectFreezing);
			if (num && flag && !player.IsSensed() && !flag3 && !flag4)
			{
				return !sEMan.HaveStatusEffect(SEMan.s_statusEffectBurning);
			}
			return false;
		}

		internal static bool CanUseCamera()
		{
			if (Valheim_Build_CameraPlugin.restrictionMode.Value == Valheim_Build_CameraPlugin.RestrictionMode.CameraNeedsCoziness)
			{
				return HasRequiredComfort();
			}
			return true;
		}

		internal static bool CanPickUpFromCamera()
		{
			if (Valheim_Build_CameraPlugin.restrictionMode.Value == Valheim_Build_CameraPlugin.RestrictionMode.CameraPickUpNeedsCoziness)
			{
				return HasRequiredComfort();
			}
			return true;
		}

		internal static void ShowComfortMessage()
		{
			if ((bool)Player.m_localPlayer && !(Time.time < _nextComfortMessageTime))
			{
				_nextComfortMessageTime = Time.time + 1.5f;
				string msg = Localization.instance.Localize("$buildcamera_needs_cozy", Valheim_Build_CameraPlugin.minimumComfortLevel.Value.ToString());
				Player.m_localPlayer.Message(MessageHud.MessageType.Center, msg);
			}
		}

		internal static bool ShouldShowPickupWarning()
		{
			if (InBuildMode() && !CanPickUpFromCamera())
			{
				return HasNearbyPickup();
			}
			return false;
		}

		private static bool HasNearbyPickup()
		{
			if (!GameCamera.instance || !Player.m_localPlayer)
			{
				return false;
			}
			int num = Physics.OverlapSphereNonAlloc(GameCamera.instance.transform.position + Vector3.up, Valheim_Build_CameraPlugin.resourcePickupRange.Value, NearbyPickupColliders, Player.m_localPlayer.m_autoPickupMask);
			try
			{
				for (int i = 0; i < num; i++)
				{
					if (TryFindItemDrop(NearbyPickupColliders[i], out ItemDrop item) && item.m_autoPickup && !item.IsPiece())
					{
						return true;
					}
				}
				return false;
			}
			finally
			{
				Array.Clear(NearbyPickupColliders, 0, num);
			}
		}

		internal static bool TryGetAutoPickupPlayer(out Player player)
		{
			player = Player.m_localPlayer;
			if ((bool)player && !player.IsTeleporting() && Player.m_enableAutoPickup)
			{
				return CanPickUpFromCamera();
			}
			return false;
		}

		internal static void AutoPickup(GameCamera camera, Player player)
		{
			int num = Physics.OverlapSphereNonAlloc(camera.transform.position + Vector3.up, Valheim_Build_CameraPlugin.resourcePickupRange.Value, NearbyPickupColliders, player.m_autoPickupMask);
			NearbyPickupItemIds.Clear();
			try
			{
				for (int i = 0; i < num; i++)
				{
					if (!TryFindItemDrop(NearbyPickupColliders[i], out ItemDrop item) || !item.m_autoPickup || item.IsPiece() || player.HaveUniqueKey(item.m_itemData.m_shared.m_name) || !NearbyPickupItemIds.Add(item.GetInstanceID()))
					{
						continue;
					}
					ZNetView nview = item.m_nview;
					if (!nview || !nview.IsValid())
					{
						continue;
					}
					if (!item.CanPickup())
					{
						item.RequestOwn();
					}
					else if (!item.InTar())
					{
						item.Load();
						if (player.m_inventory.CanAddItem(item.m_itemData) && !(item.m_itemData.GetWeight() + player.m_inventory.GetTotalWeight() > player.GetMaxCarryWeight()))
						{
							player.Pickup(item.gameObject);
						}
					}
				}
			}
			finally
			{
				Array.Clear(NearbyPickupColliders, 0, num);
				NearbyPickupItemIds.Clear();
			}
		}

		private static bool TryFindItemDrop(Collider collider, out ItemDrop item)
		{
			item = null;
			if (!collider || !collider.attachedRigidbody)
			{
				return false;
			}
			Rigidbody attachedRigidbody = collider.attachedRigidbody;
			item = attachedRigidbody.GetComponent<ItemDrop>();
			if ((bool)item)
			{
				return true;
			}
			FloatingTerrainDummy component = attachedRigidbody.GetComponent<FloatingTerrainDummy>();
			if (!component || !component.m_parent)
			{
				return false;
			}
			item = component.m_parent.GetComponent<ItemDrop>();
			return item;
		}

	}
}
namespace Valheim_Build_Camera.Compatibility.WardIsLove
{
	internal static class WardAccess
	{
		private delegate bool CheckAccessHandler(long playerId, Vector3 point, float radius, bool flash);

		private const string PluginGuid = "Azumatt.WardIsLove";

		private static readonly System.Version MinimumVersion = new System.Version(2, 3, 3);

		private static readonly bool WardIsLoveLoaded = Chainloader.PluginInfos.TryGetValue("Azumatt.WardIsLove", out var value) && value.Metadata.Version.CompareTo(MinimumVersion) >= 0;

		private static readonly CheckAccessHandler? WardIsLoveCheck = (WardIsLoveLoaded ? ResolveWardIsLoveCheck() : null);

		internal static bool Check(long playerId, Vector3 point)
		{
			if (!WardIsLoveLoaded)
			{
				return PrivateArea.CheckAccess(point, 0f, flash: false, wardCheck: true);
			}
			return WardIsLoveCheck?.Invoke(playerId, point, 0f, flash: false) ?? false;
		}

		private static CheckAccessHandler? ResolveWardIsLoveCheck()
		{
			try
			{
				MethodInfo methodInfo = Type.GetType("WardIsLove.Util.CustomCheck, WardIsLove", throwOnError: false)?.GetMethod("CheckAccess", BindingFlags.Static | BindingFlags.Public, null, new Type[4]
				{
					typeof(long),
					typeof(Vector3),
					typeof(float),
					typeof(bool)
				}, null);
				return (methodInfo == null) ? null : ((CheckAccessHandler)Delegate.CreateDelegate(typeof(CheckAccessHandler), methodInfo));
			}
			catch
			{
				return null;
			}
		}
	}
}
