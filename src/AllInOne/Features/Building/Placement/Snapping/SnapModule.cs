// Adapted for AllInOne from Searica-Extra_Snap_Points_Made_Easy. See Modules.md for provenance.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using BepInEx.Configuration;
using ExtraSnapsMadeEasy.Extensions;
using ExtraSnapsMadeEasy.ExtraSnapPoints;
using ExtraSnapsMadeEasy.Models;
using ExtraSnapsMadeEasy.Patches;
using HarmonyLib;
using Logging;
using PlacementRules = AllInOne.PlacementRules;
using ExtraSnapsMadeEasy.SnapKeyHints;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Logging
{
	internal static class Log
	{
		private static AllInOne.ModLog Source => AllInOne.AllInOnePlugin.Log;

		internal static void LogDebug(object data) => Source.LogDebug(data);
		internal static void LogError(object data) => Source.LogError(data);
		internal static void LogFatal(object data) => Source.LogFatal(data);
		internal static void LogMessage(object data) => Source.LogMessage(data);
		internal static void LogWarning(object data) => Source.LogWarning(data);
		internal static void LogInfo(object data) => Source.LogInfo(data);

		internal static void LogGameObject(GameObject prefab, bool includeChildren = false)
		{
			LogInfo("***** " + prefab.name + " *****");
			Component[] components = prefab.GetComponents<Component>();
			for (int i = 0; i < components.Length; i++)
			{
				LogComponent(components[i]);
			}
			if (!includeChildren)
			{
				return;
			}
			LogInfo("***** " + prefab.name + " (children) *****");
			foreach (Transform item in prefab.transform)
			{
				if ((bool)item)
				{
					LogInfo(" - " + item.name);
					components = item.GetComponents<Component>();
					for (int i = 0; i < components.Length; i++)
					{
						LogComponent(components[i]);
					}
				}
			}
		}

		internal static void LogComponent(Component compo)
		{
			if (!compo)
			{
				return;
			}
			try
			{
				LogInfo("--- " + compo.GetType().Name + ": " + compo.name + " ---");
			}
			catch (Exception ex)
			{
				LogError(ex.ToString());
				LogWarning("Could not get type name for component!");
				return;
			}
			try
			{
				foreach (PropertyInfo declaredProperty in AccessTools.GetDeclaredProperties(compo.GetType()))
				{
					try
					{
						LogInfo($" - {declaredProperty.Name} = {declaredProperty.GetValue(compo)}");
					}
					catch (Exception ex2)
					{
						LogError(ex2.ToString());
						LogWarning("Could not get property: " + declaredProperty.Name + " for component!");
					}
				}
			}
			catch (Exception ex3)
			{
				LogError(ex3.ToString());
				LogWarning("Could not get properties for component!");
			}
			try
			{
				foreach (FieldInfo declaredField in AccessTools.GetDeclaredFields(compo.GetType()))
				{
					try
					{
						LogInfo($" - {declaredField.Name} = {declaredField.GetValue(compo)}");
					}
					catch (Exception ex4)
					{
						LogError(ex4.ToString());
						LogWarning("Could not get field: " + declaredField.Name + " for component!");
					}
				}
			}
			catch (Exception ex5)
			{
				LogError(ex5.ToString());
				LogWarning("Could not get fields for component!");
			}
		}
	}
}
namespace ExtraSnapsMadeEasy
{

	internal sealed class ExtraSnapsPlugin
	{
		public const string Author = "Searica";

		internal static ExtraSnapsPlugin Instance;

		private const string MainSection = "Global";

		private const string SnapModeSection = "Manual Snapping";

		private const string ExtraSnapsSection = "Extra Snap Points";

		private const string PrefabSnapSettings = "Individual Snap Point Settings";

		private ConfigEntry<string> excludedPrefabs;
		private readonly HashSet<string> excluded = new HashSet<string>(StringComparer.Ordinal);

		public ConfigEntry<bool> VanillaManualSnapEnabled { get; private set; }

		public ConfigEntry<KeyCode> TogglePreciseSnap { get; private set; }

		public ConfigEntry<KeyCode> ToggleManualSnap { get; private set; }

		public ConfigEntry<KeyCode> ToggleGridSnap { get; private set; }

		public ConfigEntry<KeyCode> CycleGridPrecision { get; private set; }

		public ConfigEntry<KeyCode> ReverseCyclingDirection { get; private set; }

		public ConfigEntry<string> GridPrecisionList { get; private set; }

		public ConfigEntry<KeyCode> IterateSourceSnapPoints { get; private set; }

		public ConfigEntry<KeyCode> IterateTargetSnapPoints { get; private set; }

		public ConfigEntry<bool> ResetSnapsOnNewPiece { get; private set; }

		public ConfigEntry<bool> EnableExtraSnapPoints { get; private set; }

		public ConfigEntry<bool> EnableLineSnapPoints { get; private set; }

		public ConfigEntry<bool> EnableTriangleSnapPoints { get; private set; }

		public ConfigEntry<bool> EnableRect2DSnapPoints { get; private set; }

		public ConfigEntry<bool> EnableRoofTopSnapPoints { get; private set; }

		public ConfigEntry<bool> EnableTerrainOpSnapPoints { get; private set; }

		internal ConfigEntry<MessageHud.MessageType> NotificationType { get; private set; }

		internal bool ShouldUpdateExtraSnaps { get; set; }

		internal bool ShouldUpdateGridSnappingList { get; set; }

		private bool active;
		private KeyHints hints;

		internal void SetActive(bool enabled)
		{
			if (active != enabled)
			{
				active = enabled;
				ShouldUpdateExtraSnaps = enabled;
				ShouldUpdateGridSnappingList = true;
				SnapModeManager.Reset();
				if (!enabled) SnapPointManager.ClearAddedSnapPoints();
			}
			var current = enabled ? KeyHints.instance : null;
			if (ReferenceEquals(hints, current)) return;
			hints = current;
			KeyHintPatches.Bind(current);
		}

		internal void Initialize()
		{
			Instance = this;

			SetUpConfigEntries();
			// A dedicated server has no client prefab list during the configuration handshake.
			excludedPrefabs = AllInOne.Settings.Bind("Snaps - 3 - Extra Snap Points", "ExcludedPrefabs", "", Loc.T("SnapModule.Excluded_Prefabs"), Loc.T("config.SnapModule.ExcludedPrefabs.help"));
			excludedPrefabs.SettingChanged += (_, _) => UpdateExclusions();
			UpdateExclusions();
		}

		private void SetUpConfigEntries()
		{
			VanillaManualSnapEnabled = AllInOne.Settings.Bind("Snaps - 1 - Global", "Vanilla Manual Snapping", false, Loc.T("SnapModule.Vanilla_Manual_Snapping"), Loc.T("config.SnapModule.Vanilla_Manual_Snapping.help"));
			TogglePreciseSnap = AllInOne.Settings.Bind("Snaps - 2 - Manual Snapping", "Toggle Manual+ Snap Mode", KeyCode.CapsLock, Loc.T("SnapModule.Toggle_Manual_Snap_Mode"), Loc.T("config.SnapModule.Toggle_Manual_Snap_Mode.help"));
			ToggleManualSnap = AllInOne.Settings.Bind("Snaps - 2 - Manual Snapping", "Toggle Manual Snap Mode", KeyCode.F3, Loc.T("SnapModule.Toggle_Manual_Snap_Mode_2"), Loc.T("SnapModule.This_key_will_enable_or_disable_manual"));
			ToggleGridSnap = AllInOne.Settings.Bind("Snaps - 2 - Manual Snapping", "Toggle Grid Snap Mode", KeyCode.F4, Loc.T("SnapModule.Toggle_Grid_Snap_Mode"), Loc.T("config.SnapModule.Toggle_Grid_Snap_Mode.help"));
			CycleGridPrecision = AllInOne.Settings.Bind("Snaps - 2 - Manual Snapping", "Cycle Grid Snap Precision", KeyCode.Q, Loc.T("SnapModule.Cycle_Grid_Snap_Precision"), Loc.T("config.SnapModule.Cycle_Grid_Snap_Precision.help"));
			GridPrecisionList = AllInOne.Settings.Bind("Snaps - 2 - Manual Snapping", "Custom Grid Snap Precision List", "", Loc.T("SnapModule.Custom_Grid_Snap_Precision_List"), Loc.T("config.SnapModule.Custom_Grid_Snap_Precision_List.help"));
			GridPrecisionList.SettingChanged += GridSnapListChanged;
			ShouldUpdateGridSnappingList = true;
			IterateSourceSnapPoints = AllInOne.Settings.Bind("Snaps - 2 - Manual Snapping", "Iterate Placing Piece Snap Points", KeyCode.Q, Loc.T("SnapModule.Iterate_Placing_Piece_Snap_Points"), Loc.T("config.SnapModule.Iterate_Placing_Piece_Snap_Points.help"));
			IterateTargetSnapPoints = AllInOne.Settings.Bind("Snaps - 2 - Manual Snapping", "Iterate Targeted Piece Points", KeyCode.E, Loc.T("SnapModule.Iterate_Targeted_Piece_Points"), Loc.T("config.SnapModule.Iterate_Targeted_Piece_Points.help"));
			ReverseCyclingDirection = AllInOne.Settings.Bind("Snaps - 2 - Manual Snapping", "Reverse Cycling Direction", KeyCode.LeftShift, Loc.T("SnapModule.Reverse_Cycling_Direction"), Loc.T("config.SnapModule.Reverse_Cycling_Direction.help"));
			ResetSnapsOnNewPiece = AllInOne.Settings.Bind("Snaps - 2 - Manual Snapping", "Reset Snaps On New Piece", false, Loc.T("SnapModule.Reset_Snaps_On_New_Piece"), Loc.T("config.SnapModule.Reset_Snaps_On_New_Piece.help"));
			NotificationType = AllInOne.Settings.Bind("Snaps - 2 - Manual Snapping", "Notification Type", MessageHud.MessageType.Center, Loc.T("SnapModule.Notification_Type"), Loc.T("config.SnapModule.Notification_Type.help"));
			EnableExtraSnapPoints = AllInOne.Settings.Bind("Snaps - 3 - Extra Snap Points", "Extra Snap Points", true, Loc.T("SnapModule.Extra_Snap_Points"), Loc.T("config.SnapModule.Extra_Snap_Points.help"));
			EnableExtraSnapPoints.SettingChanged += SnapSettingChanged;
			EnableLineSnapPoints = AllInOne.Settings.Bind("Snaps - 3 - Extra Snap Points", "Extra Snap Points: Line", true, Loc.T("SnapModule.Extra_Snap_Points_Line"), Loc.T("config.SnapModule.Extra_Snap_Points_Line.help"));
			EnableLineSnapPoints.SettingChanged += SnapSettingChanged;
			EnableTriangleSnapPoints = AllInOne.Settings.Bind("Snaps - 3 - Extra Snap Points", "Extra Snap Points: Triangle", true, Loc.T("SnapModule.Extra_Snap_Points_Triangle"), Loc.T("config.SnapModule.Extra_Snap_Points_Triangle.help"));
			EnableTriangleSnapPoints.SettingChanged += SnapSettingChanged;
			EnableRect2DSnapPoints = AllInOne.Settings.Bind("Snaps - 3 - Extra Snap Points", "Extra Snap Points: 2D-Rectangle", true, Loc.T("SnapModule.Extra_Snap_Points_2D_Rectangle"), Loc.T("config.SnapModule.Extra_Snap_Points_2D_Rectangle.help"));
			EnableRect2DSnapPoints.SettingChanged += SnapSettingChanged;
			EnableRoofTopSnapPoints = AllInOne.Settings.Bind("Snaps - 3 - Extra Snap Points", "Extra Snap Points: Roof Top", true, Loc.T("SnapModule.Extra_Snap_Points_Roof_Top"), Loc.T("config.SnapModule.Extra_Snap_Points_Roof_Top.help"));
			EnableRoofTopSnapPoints.SettingChanged += SnapSettingChanged;
			EnableTerrainOpSnapPoints = AllInOne.Settings.Bind("Snaps - 3 - Extra Snap Points", "Extra Snap Points: Terrain", false, Loc.T("SnapModule.Extra_Snap_Points_Terrain"), Loc.T("config.SnapModule.Extra_Snap_Points_Terrain.help"));
			EnableTerrainOpSnapPoints.SettingChanged += SnapSettingChanged;
		}

		private void UpdateExclusions()
		{
			excluded.Clear();
			foreach (var prefab in excludedPrefabs.Value.Split(','))
				if (prefab.Trim().Length != 0) excluded.Add(prefab.Trim());
			ShouldUpdateExtraSnaps = true;
		}

		internal bool Allows(GameObject prefab) => !excluded.Contains(prefab.name);

		private void SnapSettingChanged(object o, EventArgs e)
		{
			if (!ShouldUpdateExtraSnaps)
			{
				ShouldUpdateExtraSnaps = true;
			}
		}

		private void GridSnapListChanged(object o, EventArgs e)
		{
			if (!ShouldUpdateGridSnappingList)
			{
				ShouldUpdateGridSnappingList = true;
			}
		}
	}
}
namespace ExtraSnapsMadeEasy.SnapKeyHints
{
	internal sealed class KeyHintInfo
	{
		public enum KeyHintVisibility
		{
			DoNotChange,
			Show,
			Hide
		}

		internal sealed class HorizontalLayoutSettings
		{
			public float minHeight = -1f;

			public float preferredHeight = -1f;

			public float flexibleHeight = -1f;

			public float minWidth = -1f;

			public float preferredWidth = -1f;

			public float flexibleWidth = -1f;
		}

		internal sealed class KeyHintConfig
		{
			internal string TransformPath;

			internal ConfigEntry<KeyCode> KeyCodeConfig;

			internal string RawKeyText;

			internal KeyHintVisibility Visibility;

			public bool ShouldChangeVisibility => Visibility != KeyHintVisibility.DoNotChange;

			public bool ShouldHide => Visibility == KeyHintVisibility.Hide;

			public bool ShouldShow => Visibility == KeyHintVisibility.Show;

			public string KeyText
			{
				get
				{
					if (KeyCodeConfig == null)
					{
						return RawKeyText;
					}
					return KeyCodeConfig.Value.ToString();
				}
			}

			public KeyHintConfig()
			{
			}

			public KeyHintConfig(string transformPath, ConfigEntry<KeyCode> keyConfig, string rawKeyText = "", KeyHintVisibility visibility = KeyHintVisibility.DoNotChange)
			{
				TransformPath = transformPath;
				KeyCodeConfig = keyConfig;
				RawKeyText = rawKeyText;
				Visibility = visibility;
			}
		}

		public GameObject BoundObject;

		public string TransformPath;

		public HorizontalLayoutSettings HoriLayoutSettings = new HorizontalLayoutSettings();

		public Dictionary<string, string> HintText;

		public int PreferredTextWidth = -1;

		public List<KeyHintConfig> KeyHintConfigs;

		public bool IsValid()
		{
			return BoundObject != null;
		}

		private bool subscribed;

		internal void Clone(GameObject template, string name, int index = -1)
		{
			BoundObject = UnityEngine.Object.Instantiate(template, template.transform.parent);
			BoundObject.name = name;
			if (index >= 0) BoundObject.transform.SetSiblingIndex(index);
			if (KeyHintConfigs.Count > 2) CreateKeysIfNeeded();
			UpdateKeyHintUI();
			if (subscribed) return;
			foreach (var key in KeyHintConfigs)
				if (key.KeyCodeConfig != null)
					key.KeyCodeConfig.SettingChanged += (_, _) => UpdateKeyHintUI();
			subscribed = true;
		}

		public void UpdateKeyHintUI()
		{
			if (!IsValid())
			{
				return;
			}
			foreach (KeyValuePair<string, string> item in HintText)
			{
				Transform transform = BoundObject.transform.Find(item.Key);
				if (!(transform == null) && transform.TryGetComponent<TextMeshProUGUI>(out var component))
				{
					component.text = item.Value;
					if (PreferredTextWidth > 0 && transform.TryGetComponent<LayoutElement>(out var component2))
					{
						component2.preferredWidth = PreferredTextWidth;
					}
				}
			}
			foreach (KeyHintConfig keyHintConfig in KeyHintConfigs)
			{
				Transform transform2 = BoundObject.transform.Find(keyHintConfig.TransformPath);
				if (!(transform2 == null) && transform2.TryGetComponent<TextMeshProUGUI>(out var component3))
				{
					component3.text = keyHintConfig.KeyText;
					if (keyHintConfig.ShouldChangeVisibility && TryGetKeyHintTransformPathParent(keyHintConfig, out var keyHintParent))
					{
						keyHintParent.gameObject.SetActive(keyHintConfig.ShouldShow);
					}
				}
			}
		}

		public void SetVisibility(bool visible)
		{
			if (IsValid())
			{
				BoundObject.SetActive(visible);
			}
		}

		private bool TryGetKeyHintTransformPathParent(KeyHintConfig keyHintConfig, out Transform keyHintParent)
		{
			string n = keyHintConfig.TransformPath.Split(new char[1] { '/' })[0];
			keyHintParent = BoundObject.transform.Find(n);
			return keyHintParent != null;
		}

		internal void CreateKeysIfNeeded()
		{
			if (!IsValid())
			{
				return;
			}
			Transform keyHintParent = null;
			string text = null;
			foreach (KeyHintConfig keyHintConfig in KeyHintConfigs)
			{
				if ((bool)BoundObject.transform.Find(keyHintConfig.TransformPath) && TryGetKeyHintTransformPathParent(keyHintConfig, out keyHintParent))
				{
					text = keyHintConfig.TransformPath;
					break;
				}
			}
			if ((object)keyHintParent == null)
			{
				Log.LogError("Could not create a template key for " + BoundObject.name);
			}
			foreach (KeyHintConfig keyHintConfig2 in KeyHintConfigs)
			{
				if (keyHintConfig2.TransformPath == text || (bool)BoundObject.transform.Find(keyHintConfig2.TransformPath))
				{
					continue;
				}
				Transform transform = UnityEngine.Object.Instantiate(keyHintParent.gameObject, keyHintParent.parent).transform;
				string[] array = keyHintConfig2.TransformPath.Split(new char[1] { '/' });
				for (int i = 0; i < array.Length; i++)
				{
					if (transform.childCount > 1)
					{
						Log.LogError("TransformPath " + text + " has branching children.");
						throw new ArgumentException("TransformPath " + text + " has branching children.");
					}
					transform.name = array[i];
					if (transform.childCount == 1)
					{
						transform = transform.GetChild(0);
					}
					else if (i != array.Length - 1)
					{
						Log.LogError("TransformPath " + text + " is missing children.");
						throw new ArgumentException("TransformPath " + text + " is missing children.");
					}
				}
			}
		}
	}
	internal static class KeyHintPatches
	{
		private const string ToggleSnapModeHintInternalName = "ToggleSnapMode";

		private const string CurrentSnapModeHintInternalName = "CurrentSnapMode";

		private const string ReverseCyclingDirectionInternalName = "ReverseCyclingDirection";

		private const string CycleGridPrecisionInternalName = "CycleGridPrecision";

		private const string GridPrecisionInternalName = "GridPrecisionHint";

		internal static readonly KeyHintInfo CycleSnapsHintInfo = new KeyHintInfo
		{
			BoundObject = null,
			TransformPath = "BuildHints/Keyboard/Snap",
			HintText = new Dictionary<string, string> { { "Text", Loc.T("SnapModule.Cycle_snap_pointPlacing_Target") } },
			PreferredTextWidth = 140,
			KeyHintConfigs = new List<KeyHintInfo.KeyHintConfig>
			{
				new KeyHintInfo.KeyHintConfig("key_bkg/Key", ExtraSnapsPlugin.Instance.IterateSourceSnapPoints),
				new KeyHintInfo.KeyHintConfig("key_bkg (1)/Key", ExtraSnapsPlugin.Instance.IterateTargetSnapPoints)
			}
		};

		internal static readonly KeyHintInfo AltPlaceHintInfo = new KeyHintInfo
		{
			BoundObject = null,
			TransformPath = "BuildHints/Keyboard/AltPlace",
			HintText = new Dictionary<string, string> { { "Text", Loc.T("SnapModule.Disablesnapping") } },
			PreferredTextWidth = 70,
			KeyHintConfigs = new List<KeyHintInfo.KeyHintConfig>()
		};

		internal static readonly KeyHintInfo ReverseCyclingDirectionHintInfo = new KeyHintInfo
		{
			BoundObject = null,
			TransformPath = "BuildHints/Keyboard/CurrentSnapMode",
			HintText = new Dictionary<string, string> { { "Text", Loc.T("SnapModule.ReverseCycling") } },
			PreferredTextWidth = 70,
			KeyHintConfigs = new List<KeyHintInfo.KeyHintConfig>
			{
				new KeyHintInfo.KeyHintConfig("key_bkg/Key", ExtraSnapsPlugin.Instance.ReverseCyclingDirection)
			}
		};

		internal static readonly KeyHintInfo CycleGridPrecisionHintInfo = new KeyHintInfo
		{
			BoundObject = null,
			TransformPath = "BuildHints/Keyboard/CycleGridPrecision",
			HintText = new Dictionary<string, string> { { "Text", Loc.T("SnapModule.CyclePrecision") } },
			PreferredTextWidth = 70,
			KeyHintConfigs = new List<KeyHintInfo.KeyHintConfig>
			{
				new KeyHintInfo.KeyHintConfig("key_bkg/Key", ExtraSnapsPlugin.Instance.CycleGridPrecision)
			}
		};

		internal static readonly KeyHintInfo ToggleSnapModeHintInfo = new KeyHintInfo
		{
			BoundObject = null,
			TransformPath = "BuildHints/Keyboard/ToggleSnapMode",
			HintText = new Dictionary<string, string> { { "Text", Loc.T("SnapModule.Toggle_snap_modeManual_Manual_Grid") } },
			PreferredTextWidth = 170,
			KeyHintConfigs = new List<KeyHintInfo.KeyHintConfig>
			{
				new KeyHintInfo.KeyHintConfig("key_bkg/Key", ExtraSnapsPlugin.Instance.ToggleManualSnap),
				new KeyHintInfo.KeyHintConfig("key_bkg (1)/Key", ExtraSnapsPlugin.Instance.TogglePreciseSnap),
				new KeyHintInfo.KeyHintConfig("key_bkg (2)/Key", ExtraSnapsPlugin.Instance.ToggleGridSnap)
			}
		};

		internal static readonly KeyHintInfo CurrentSnapModeHintInfo = new KeyHintInfo
		{
			BoundObject = null,
			TransformPath = "BuildHints/Keyboard/CurrentSnapMode",
			HintText = new Dictionary<string, string> { { "Text", Loc.T("SnapModule.SnapMode") } },
			PreferredTextWidth = 50,
			KeyHintConfigs = new List<KeyHintInfo.KeyHintConfig>
			{
				new KeyHintInfo.KeyHintConfig("key_bkg/Key", null, SnapModeManager.CurrentSnapModeName)
			}
		};

		internal static readonly KeyHintInfo GridPrecisionHintInfo = new KeyHintInfo
		{
			BoundObject = null,
			TransformPath = "BuildHints/Keyboard/GridPrecisionHint",
			HintText = new Dictionary<string, string> { { "Text", Loc.T("SnapModule.GridPrecision") } },
			PreferredTextWidth = 75,
			KeyHintConfigs = new List<KeyHintInfo.KeyHintConfig>
			{
				new KeyHintInfo.KeyHintConfig("key_bkg/Key", null, SnapModeManager.GetCurrentGridPrecision().ToString())
			}
		};

		private static readonly KeyHintInfo[] Added =
		{
			AltPlaceHintInfo, CycleSnapsHintInfo, ReverseCyclingDirectionHintInfo, CycleGridPrecisionHintInfo,
			ToggleSnapModeHintInfo, CurrentSnapModeHintInfo, GridPrecisionHintInfo
		};
		private static GameObject alt, snap;
		private static bool altVisible, snapVisible;

		// Only edit copies. Vanilla owns the text, key bindings and visibility of the originals.
		internal static void Bind(KeyHints hints)
		{
			foreach (var info in Added)
			{
				info.SetVisibility(false);
				if (info.BoundObject) UnityEngine.Object.Destroy(info.BoundObject);
				info.BoundObject = null;
			}
			if (alt) alt.SetActive(altVisible);
			if (snap) snap.SetActive(snapVisible);
			alt = snap = null;
			if (!hints) return;
			var a = hints.transform.Find(AltPlaceHintInfo.TransformPath);
			var b = hints.transform.Find(CycleSnapsHintInfo.TransformPath);
			if (!a || !b) return;
			alt = a.gameObject;
			snap = b.gameObject;
			altVisible = alt.activeSelf;
			snapVisible = snap.activeSelf;
			AltPlaceHintInfo.Clone(alt, "AllInOneAltPlace", a.GetSiblingIndex() + 1);
			ReverseCyclingDirectionHintInfo.Clone(alt, ReverseCyclingDirectionInternalName, a.GetSiblingIndex() + 2);
			CycleSnapsHintInfo.Clone(snap, "AllInOneSnap", b.GetSiblingIndex() + 1);
			CycleGridPrecisionHintInfo.Clone(alt, CycleGridPrecisionInternalName, b.GetSiblingIndex() + 2);
			ToggleSnapModeHintInfo.Clone(alt, ToggleSnapModeHintInternalName);
			CurrentSnapModeHintInfo.Clone(alt, CurrentSnapModeHintInternalName);
			GridPrecisionHintInfo.Clone(alt, GridPrecisionInternalName);
			alt.SetActive(false);
			snap.SetActive(false);
			RefreshMode();
		}

		internal static void RefreshMode()
		{
			if (!alt || !snap) return;
			AltPlaceHintInfo.SetVisibility(SnapModeManager.IsAutoSnapMode);
			ReverseCyclingDirectionHintInfo.SetVisibility(!SnapModeManager.IsAutoSnapMode);
			CycleSnapsHintInfo.SetVisibility(!SnapModeManager.IsGridSnapMode);
			CycleGridPrecisionHintInfo.SetVisibility(SnapModeManager.IsGridSnapMode);
			CurrentSnapModeHintInfo.KeyHintConfigs[0].RawKeyText = SnapModeManager.CurrentSnapModeName;
			CurrentSnapModeHintInfo.UpdateKeyHintUI();
			GridPrecisionHintInfo.SetVisibility(SnapModeManager.IsGridSnapMode);
			GridPrecisionHintInfo.KeyHintConfigs[0].RawKeyText = SnapModeManager.GetCurrentGridPrecision().ToString();
			GridPrecisionHintInfo.UpdateKeyHintUI();
		}
	}
}
namespace ExtraSnapsMadeEasy.Patches
{
	[HarmonyPatch]
	internal static class DisableVanillaManualSnapPatches
	{
		[HarmonyPrefix]
		[HarmonyPriority(0)]
		[HarmonyPatch(typeof(Player), "UpdatePlacementGhost")]
		internal static void AllInOne_ResetManualSnap()
		{
			ResetManualSnapPointToAuto();
		}

		internal static void ResetManualSnapPointToAuto()
		{
			if (PlacementRules.Enabled && !ExtraSnapsPlugin.Instance.VanillaManualSnapEnabled.Value && (bool)Player.m_localPlayer)
			{
				Player.m_localPlayer.m_manualSnapPoint = -1;
			}
		}

		[HarmonyTranspiler]
		[HarmonyPatch(typeof(Player), "UpdatePlacementGhost")]
		internal static IEnumerable<CodeInstruction> AllInOne_ResetBeforeSnap(IEnumerable<CodeInstruction> instructions)
		{
			var code = new List<CodeInstruction>(instructions);
			for (int i = 0; i + 2 < code.Count; i++)
			{
				if (code[i].opcode != OpCodes.Ldarg_0 || code[i + 1].opcode != OpCodes.Ldfld ||
					code[i + 1].operand is not FieldInfo { Name: "m_tempSnapPoints1" } ||
					code[i + 2].operand is not MethodInfo { Name: "Clear" }) continue;
				// Vanilla cycle-key branches can jump directly to the list clear.
				var reset = new CodeInstruction(OpCodes.Call, ((Action)ResetManualSnapPointToAuto).Method);
				code.Insert(i, reset.MoveLabelsFrom(code[i]));
				return code;
			}
			throw new InvalidOperationException("Player.UpdatePlacementGhost snap list clear was not found.");
		}
	}
	[HarmonyPatch]
	internal class SnapModeManager
	{
		private static int CurrentSourceSnapCounter = 0;

		private static int CurrentTargetSnapCounter = 0;

		private static int PrevSourceSnapCounter = 0;

		private static int PrevTargetSnapCounter = 0;

		internal static GridSnapping.GridPrecision CurrentGridPrecision;

		internal static int CurrentGridPrecisionFromCustomList = 0;

		private static List<float> CustomGridSnappingList = new List<float>();

		private static float PrevGridPrecisionValue = GridSnapping.GridPrecisionMap[GridSnapping.GridPrecision.Low];

		private static float CurrentGridPrecisionValue = GridSnapping.GridPrecisionMap[GridSnapping.GridPrecision.Low];

		internal static SnapModes.SnapMode CurrentSnapMode;

		private static Transform currentTargetParent;

		private static Transform currentSourceParent;

		private static readonly List<Transform> TempSourceSnapPoints = new List<Transform>();

		internal static Transform CurrentSourceSnapPoint;

		private static readonly List<Transform> TempTargetSnapPoints = new List<Transform>();

		internal static Transform CurrentTargetSnapPoint;

		internal static string CurrentSnapModeName => SnapModes.Name(CurrentSnapMode);

		internal static bool IsAutoSnapMode => CurrentSnapMode == SnapModes.SnapMode.Auto;

		internal static bool IsManualPlusSnapMode => CurrentSnapMode == SnapModes.SnapMode.ManualPlus;

		internal static bool IsManualSnapMode => CurrentSnapMode == SnapModes.SnapMode.Manual;

		internal static bool IsGridSnapMode => CurrentSnapMode == SnapModes.SnapMode.Grid;

		internal static float GetCurrentGridPrecision() => CurrentGridPrecisionValue;

		internal static void Reset()
		{
			CurrentSourceSnapCounter = CurrentTargetSnapCounter = PrevSourceSnapCounter = PrevTargetSnapCounter = 0;
			CurrentSourceSnapPoint = CurrentTargetSnapPoint = currentSourceParent = currentTargetParent = null;
			TempSourceSnapPoints.Clear();
			TempTargetSnapPoints.Clear();
			CurrentSnapMode = SnapModes.SnapMode.Auto;
			CustomGridSnappingList.Clear();
			CurrentGridPrecisionFromCustomList = 0;
			CurrentGridPrecision = GridSnapping.GridPrecision.Low;
			PrevGridPrecisionValue = CurrentGridPrecisionValue = GridSnapping.GridPrecisionMap[CurrentGridPrecision];
		}

		private static void UpdateCustomGridSnapping()
		{
			if (!ExtraSnapsPlugin.Instance.ShouldUpdateGridSnappingList)
			{
				return;
			}
			CustomGridSnappingList.Clear();
			CurrentGridPrecisionFromCustomList = 0;
			string text = ExtraSnapsPlugin.Instance.GridPrecisionList.Value.Trim();
			if (text.Length >= 1)
			{
				string[] array = text.Split(new char[2] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries);
				for (int i = 0; i < array.Length; i++)
				{
					if (float.TryParse(array[i].Trim(), out var result) && result > 0f)
					{
						CustomGridSnappingList.Add(result);
					}
					else
					{
						Log.LogWarning("Invalid value for custom grid snap precision: '" + array[i] + "'");
					}
				}
			}
			if (CustomGridSnappingList.Count > 0)
			{
				CurrentGridPrecisionValue = CustomGridSnappingList[CurrentGridPrecisionFromCustomList];
			}
			ExtraSnapsPlugin.Instance.ShouldUpdateGridSnappingList = false;
		}

		[HarmonyPostfix]
		[HarmonyPatch(typeof(Player), "UpdatePlacementGhost")]
		private static void AllInOne_UpdatePlacementGhost(Player __instance)
		{
			if (!PlacementRules.Enabled || !__instance || __instance != Player.m_localPlayer || !__instance.InPlaceMode() || __instance.IsDead())
			{
				return;
			}
			SnapModes.SnapMode currentSnapMode = CurrentSnapMode;
			if (Input.GetKeyDown(ExtraSnapsPlugin.Instance.TogglePreciseSnap.Value))
			{
				CurrentSnapMode = ((!IsManualPlusSnapMode) ? SnapModes.SnapMode.ManualPlus : SnapModes.SnapMode.Auto);
			}
			else if (Input.GetKeyDown(ExtraSnapsPlugin.Instance.ToggleManualSnap.Value))
			{
				CurrentSnapMode = ((!IsManualSnapMode) ? SnapModes.SnapMode.Manual : SnapModes.SnapMode.Auto);
			}
			else if (Input.GetKeyDown(ExtraSnapsPlugin.Instance.ToggleGridSnap.Value))
			{
				CurrentSnapMode = ((!IsGridSnapMode) ? SnapModes.SnapMode.Grid : SnapModes.SnapMode.Auto);
			}
			if (CurrentSnapMode != currentSnapMode)
			{
				KeyHintPatches.RefreshMode();
				__instance.Message(ExtraSnapsPlugin.Instance.NotificationType.Value, Loc.T("SnapModule.Snap_Mode") + CurrentSnapModeName);
			}
			if ((bool)__instance.m_placementGhost && CurrentSnapMode != SnapModes.SnapMode.Auto)
			{
				if (IsManualPlusSnapMode || IsManualSnapMode)
				{
					SnapManually(ref __instance);
				}
				if (IsGridSnapMode)
				{
					SnapToGrid(ref __instance);
				}
			}
		}

		private static void SnapToGrid(ref Player player)
		{
			if (!player || !player.m_placementGhost || !player.m_placementGhost.TryGetComponent<Piece>(out var piece))
			{
				return;
			}
			PrevGridPrecisionValue = CurrentGridPrecisionValue;
			UpdateCustomGridSnapping();
			if (Input.GetKeyDown(ExtraSnapsPlugin.Instance.CycleGridPrecision.Value))
			{
				if (CustomGridSnappingList.Count() > 0)
				{
					if (Input.GetKey(ExtraSnapsPlugin.Instance.ReverseCyclingDirection.Value))
					{
						if (--CurrentGridPrecisionFromCustomList < 0)
						{
							CurrentGridPrecisionFromCustomList = CustomGridSnappingList.Count() - 1;
						}
					}
					else if (++CurrentGridPrecisionFromCustomList >= CustomGridSnappingList.Count())
					{
						CurrentGridPrecisionFromCustomList = 0;
					}
					CurrentGridPrecisionValue = CustomGridSnappingList[CurrentGridPrecisionFromCustomList];
				}
				else
				{
					switch (CurrentGridPrecision)
					{
					case GridSnapping.GridPrecision.Low:
						CurrentGridPrecision = GridSnapping.GridPrecision.High;
						break;
					case GridSnapping.GridPrecision.High:
						CurrentGridPrecision = GridSnapping.GridPrecision.Low;
						break;
					default:
						CurrentGridPrecision = GridSnapping.GridPrecision.Low;
						break;
					}
					CurrentGridPrecisionValue = GridSnapping.GridPrecisionMap[CurrentGridPrecision];
				}
			}
			if (PrevGridPrecisionValue != CurrentGridPrecisionValue)
			{
				player.Message(ExtraSnapsPlugin.Instance.NotificationType.Value, Loc.T("SnapModule.Grid_Precision", CurrentGridPrecisionValue));
				KeyHintPatches.RefreshMode();
			}
			var root = piece.transform;
			var position = root.position;
			// Workshop probes sit 12 cm inside an integer footprint. Recover its
			// full dimensions and round the rotated front corner instead of the pivot.
			var feet = AllInOne.WorksAutomation.Footprint?.Invoke(piece) ?? default;
			var corner = feet.x > 0 && feet.y > 0
				? root.rotation * new Vector3(-.5f * Mathf.Round(2 * feet.x), 0, -.5f * Mathf.Round(2 * feet.y))
				: Vector3.zero;
			if (corner != Vector3.zero && TryGetTargetPiece(player, piece, out var target) &&
				(target.m_usage & Piece.UsageTagFlags.Floor) != 0 && target.transform.up.y > .999f)
			{
				var local = target.transform.InverseTransformPoint(position + corner);
				local.x = local.x.RoundToNearest(CurrentGridPrecisionValue);
				local.z = local.z.RoundToNearest(CurrentGridPrecisionValue);
				var snapped = target.transform.TransformPoint(local) - corner;
				root.position = new Vector3(snapped.x, position.y, snapped.z);
				return;
			}
			position.x = (position.x + corner.x).RoundToNearest(CurrentGridPrecisionValue) - corner.x;
			position.z = (position.z + corner.z).RoundToNearest(CurrentGridPrecisionValue) - corner.z;
			root.position = position;
		}

		private static void SnapManually(ref Player player)
		{
			CurrentSourceSnapPoint = CurrentTargetSnapPoint = null;
			if (!player.m_placementGhost.TryGetComponent<Piece>(out var source) ||
				!TryGetTargetPiece(player, source, out var target)) return;
			if (!TryUpdateSourceSnapPoint(player, source, out CurrentSourceSnapPoint) ||
				!TryUpdateTargetSnapPoint(player, target, out CurrentTargetSnapPoint)) return;
			player.m_placementGhost.transform.position += CurrentTargetSnapPoint.position - CurrentSourceSnapPoint.position;
		}

		private static bool TryUpdateSourceSnapPoint(Player player, Piece sourcePiece, out Transform sourceSnap)
		{
			PrevSourceSnapCounter = CurrentSourceSnapCounter;
			if (currentSourceParent != sourcePiece.transform)
			{
				if (ExtraSnapsPlugin.Instance.ResetSnapsOnNewPiece.Value || CurrentSourceSnapCounter < 0)
				{
					CurrentSourceSnapCounter = 0;
				}
				currentSourceParent = sourcePiece.transform;
			}
			if (Input.GetKeyDown(ExtraSnapsPlugin.Instance.IterateSourceSnapPoints.Value))
			{
				if (Input.GetKey(ExtraSnapsPlugin.Instance.ReverseCyclingDirection.Value))
				{
					CurrentSourceSnapCounter--;
				}
				else
				{
					CurrentSourceSnapCounter++;
				}
			}
			TempSourceSnapPoints.Clear();
			sourcePiece.GetSnapPoints(TempSourceSnapPoints);
			if (TempSourceSnapPoints.Count == 0)
			{
				sourceSnap = null;
				return false;
			}
			if (CurrentSourceSnapCounter >= TempSourceSnapPoints.Count)
			{
				CurrentSourceSnapCounter = 0;
			}
			else if (CurrentSourceSnapCounter < 0)
			{
				CurrentSourceSnapCounter = TempSourceSnapPoints.Count - 1;
			}
			sourceSnap = TempSourceSnapPoints[CurrentSourceSnapCounter];
			if (PrevSourceSnapCounter != CurrentSourceSnapCounter)
			{
				NotifyPlayerSnapPointChanged(player, sourceSnap, CurrentSourceSnapCounter, Loc.T("SnapModule.Placing"));
			}
			return true;
		}

		private static bool TryUpdateTargetSnapPoint(Player player, Piece targetPiece, out Transform targetSnap)
		{
			PrevTargetSnapCounter = CurrentTargetSnapCounter;
			if (currentTargetParent != targetPiece.transform)
			{
				if (ExtraSnapsPlugin.Instance.ResetSnapsOnNewPiece.Value || CurrentTargetSnapCounter < 0)
				{
					CurrentTargetSnapCounter = 0;
				}
				currentTargetParent = targetPiece.transform;
			}
			if (Input.GetKeyDown(ExtraSnapsPlugin.Instance.IterateTargetSnapPoints.Value))
			{
				if (Input.GetKey(ExtraSnapsPlugin.Instance.ReverseCyclingDirection.Value))
				{
					CurrentTargetSnapCounter--;
				}
				else
				{
					CurrentTargetSnapCounter++;
				}
			}
			TempTargetSnapPoints.Clear();
			targetPiece.GetSnapPoints(TempTargetSnapPoints);
			if (TempTargetSnapPoints.Count == 0)
			{
				targetSnap = null;
				return false;
			}
			if (CurrentTargetSnapCounter >= TempTargetSnapPoints.Count)
			{
				CurrentTargetSnapCounter = 0;
			}
			else if (CurrentTargetSnapCounter < 0)
			{
				CurrentTargetSnapCounter = TempTargetSnapPoints.Count - 1;
			}
			switch (CurrentSnapMode)
			{
			case SnapModes.SnapMode.ManualPlus:
				targetSnap = TempTargetSnapPoints[CurrentTargetSnapCounter];
				if (PrevTargetSnapCounter != CurrentTargetSnapCounter)
				{
					NotifyPlayerSnapPointChanged(player, targetSnap, CurrentTargetSnapCounter, Loc.T("SnapModule.Target"));
				}
				return true;
			case SnapModes.SnapMode.Manual:
				if ((bool)player.m_placementMarkerInstance)
				{
					Vector3 markerPosition = player.m_placementMarkerInstance.transform.position;
					targetSnap = TempTargetSnapPoints[0];
					float nearest = (markerPosition - targetSnap.position).sqrMagnitude;
					for (int i = 1; i < TempTargetSnapPoints.Count; i++)
					{
						var candidate = TempTargetSnapPoints[i];
						float distance = (markerPosition - candidate.position).sqrMagnitude;
						if (distance >= nearest) continue;
						nearest = distance;
						targetSnap = candidate;
					}
					return true;
				}
				break;
			}
			targetSnap = null;
			return false;
		}

		private static void NotifyPlayerSnapPointChanged(Player player, Transform snapPoint, int counter, string snapPieceType)
		{
			string text = (HasFriendlySnapName(snapPoint) ? snapPoint.name : Loc.T("SnapModule.Point", counter + 1));
			player.Message(ExtraSnapsPlugin.Instance.NotificationType.Value, Loc.T("snap.point", snapPieceType, text));
		}

		private static bool TryGetTargetPiece(Player player, Piece placementGhostPiece, out Piece targetPiece)
		{
			bool water = placementGhostPiece.m_waterPiece || placementGhostPiece.m_noInWater;
			player.PieceRayTest(out var _, out var _, out targetPiece, out var _, out var _, water);
			return targetPiece;
		}

		private static bool HasFriendlySnapName(Transform snapPoint)
		{
			string name = snapPoint.name;
			if (name != null)
			{
				return !(name == "_snappoint");
			}
			return false;
		}
	}
	[HarmonyPatch(typeof(ZoneSystem))]
	internal class ZoneSystemPatch
	{
		[HarmonyPostfix]
		[HarmonyPriority(0)]
		[HarmonyPatch("Start")]
		public static void Start()
		{
			AllInOne.BuildingCatalog.TablesChanged();
		}
	}
}
namespace ExtraSnapsMadeEasy.Models
{
	internal static class GridSnapping
	{
		internal enum GridPrecision
		{
			Low,
			High
		}

		internal static Dictionary<GridPrecision, float> GridPrecisionMap = new Dictionary<GridPrecision, float>
		{
			{
				GridPrecision.High,
				0.5f
			},
			{
				GridPrecision.Low,
				1f
			}
		};
	}
	internal sealed class NamedSnapPoint
	{
		public Vector3 LocalPosition { get; }

		public string Name { get; }

		public int? RequestedIndex { get; }

		public NamedSnapPoint(Vector3 localPosition, string name, int? requestedIndex = null)
		{
			LocalPosition = localPosition;
			Name = name;
			RequestedIndex = requestedIndex;
		}

		public NamedSnapPoint(float x, float y, float z, string name, int? requestedIndex = null)
		{
			LocalPosition = new Vector3(x, y, z);
			Name = name;
			RequestedIndex = requestedIndex;
		}

		public override string ToString()
		{
			return $"{LocalPosition} [{Name}]";
		}
	}
	internal static class SnapModes
	{
		internal enum SnapMode
		{
			Auto,
			Manual,
			ManualPlus,
			Grid
		}

		internal static string Name(SnapMode mode) => mode switch
		{
			SnapMode.Manual => Loc.T("SnapModule.Manual"),
			SnapMode.ManualPlus => Loc.T("SnapModule.Manual_2"),
			SnapMode.Grid => Loc.T("SnapModule.Grid"),
			_ => Loc.T("SnapModule.Auto")
		};
	}
}
namespace ExtraSnapsMadeEasy.ExtraSnapPoints
{
	internal class ExtraSnapsAdder
	{
		private static readonly NamedSnapPoint[] Empty = Array.Empty<NamedSnapPoint>();

		private static readonly NamedSnapPoint[] OriginSnapPointArray = new NamedSnapPoint[1]
		{
			new NamedSnapPoint(Vector3.zero, "$aio_snap_origin")
		};

		private static readonly HashSet<string> DoNotAddSnapPoints = new HashSet<string> { "piece_dvergr_spiralstair", "piece_dvergr_spiralstair_right" };

		private static readonly string[] SkipIfStartsWithSubstrings = new string[6] { "_", "OLD_", "OLD", "vfx_", "sfx_", "fx_" };

		private static readonly string[] SkipIfHasComponents = new string[25]
		{
			"Projectile", "Humanoid", "AnimalAI", "Character", "CreatureSpawner", "SpawnArea", "Fish", "RandomFlyingBird", "MusicLocation", "Aoe",
			"ItemDrop", "DungeonGenerator", "TerrainModifier", "EventZone", "LocationProxy", "LootSpawner", "Mister", "Ragdoll", "MineRock5", "TombStone",
			"LiquidVolume", "Gibber", "TimedDestruction", "ShipConstructor", "TriggerSpawner"
		};

		internal static void AddExtraSnapPoints(string msg, bool forceUpdate = false)
		{
			if (!PlacementRules.Enabled || AllInOne.Settings.Dedicated || !ZNetScene.instance || SceneManager.GetActiveScene().name != "main" || (!ExtraSnapsPlugin.Instance.ShouldUpdateExtraSnaps && !forceUpdate))
			{
				return;
			}
			Log.LogInfo(msg);
			ExtraSnapsPlugin.Instance.ShouldUpdateExtraSnaps = false;
			SnapPointManager.ClearAddedSnapPoints();
			if (!ExtraSnapsPlugin.Instance.EnableExtraSnapPoints.Value)
			{
				return;
			}
			using var trace = AllInOne.FrameTrace.Measure(AllInOne.Phase.SnapPoints);
			foreach (GameObject item in FindPrefabPieces())
			{
				try
				{
					NamedSnapPoint[] extraSnapPointsFor = GetExtraSnapPointsFor(item);
					SnapPointManager.Register(item, extraSnapPointsFor);
				}
				catch (Exception arg)
				{
					Log.LogWarning($"Failed to add snappoints to {item}: {arg}");
				}
			}
		}

		internal static List<GameObject> FindPrefabPieces()
		{
			return (from piecePrefab in AllInOne.BuildingCatalog.Tables()
				.Where(table => table && table.m_pieces != null).SelectMany(table => table.m_pieces).Distinct()
				where !SkipPrefab(piecePrefab)
				select piecePrefab).ToList();
		}

		private static bool SkipPrefab(GameObject prefab)
		{
			if (!prefab)
			{
				return true;
			}
			if (DoNotAddSnapPoints.Contains(prefab.name))
			{
				return true;
			}
			if (prefab.name.StartsWithAny(SkipIfStartsWithSubstrings) || prefab.HasAnyComponent(SkipIfHasComponents) || (bool)prefab.GetComponentInChildren<Ship>() || (bool)prefab.GetComponentInChildren<Vagon>() || prefab.IsRepairPiece())
			{
				return true;
			}
			return false;
		}

		private static NamedSnapPoint[] GetExtraSnapPointsFor(GameObject prefab)
		{
			// The workshop supplies its entire perimeter. Adding an origin would
			// allow odd-sized bases to drift half a tile off the surrounding floor.
			if (!ExtraSnapsPlugin.Instance.Allows(prefab) ||
				AllInOne.WorksAutomation.Footprint?.Invoke(prefab.transform).x > 0)
			{
				return Empty;
			}
			switch (prefab.name)
			{
			case "wood_fence":
				return CreateNamedSnapPoints(new Vector3[14]
				{
					new Vector3(1f, -0.2f, 0f),
					new Vector3(-1f, -0.2f, 0f),
					new Vector3(1f, 0f, 0f),
					new Vector3(-1f, 0f, 0f),
					new Vector3(1f, 0.2f, 0f),
					new Vector3(-1f, 0.2f, 0f),
					new Vector3(1f, 0.4f, 0f),
					new Vector3(-1f, 0.4f, 0f),
					new Vector3(1f, 0.6f, 0f),
					new Vector3(-1f, 0.6f, 0f),
					new Vector3(1f, 0.8f, 0f),
					new Vector3(-1f, 0.8f, 0f),
					new Vector3(1f, 1f, 0f),
					new Vector3(-1f, 1f, 0f)
				}.ApplyZIndexFix());
			case "piece_sharpstakes":
				return CreateNamedSnapPoints(new Vector3[6]
				{
					new Vector3(1.12f, -0.2f, 0f),
					new Vector3(-1.12f, -0.2f, 0f),
					new Vector3(1.12f, 0f, 0f),
					new Vector3(-1.12f, 0f, 0f),
					new Vector3(1.12f, 0.2f, 0f),
					new Vector3(-1.12f, 0.2f, 0f)
				});
			case "piece_dvergr_sharpstakes":
				return CreateNamedSnapPoints(new Vector3[6]
				{
					new Vector3(-0.5f, -0.5f, 2f),
					new Vector3(-0.5f, -0.5f, -2f),
					new Vector3(-0.5f, 0f, 2f),
					new Vector3(-0.5f, 0f, -2f),
					new Vector3(1f, 1f, 2f),
					new Vector3(1f, 1f, -2f)
				});
			case "itemstandh":
				return new NamedSnapPoint[3]
				{
					new NamedSnapPoint(0f, -0.0346f, 0f, "$hud_snappoint_center 1"),
					new NamedSnapPoint(0f, -0.1346f, 0f, "$hud_snappoint_center 2"),
					new NamedSnapPoint(0f, -0.2346f, 0f, "$hud_snappoint_center 3")
				};
			case "itemstand":
				return new NamedSnapPoint[3]
				{
					new NamedSnapPoint(0f, 0f, -0.06f, "$hud_snappoint_center 1"),
					new NamedSnapPoint(0f, 0f, -0.16f, "$hud_snappoint_center 2"),
					new NamedSnapPoint(0f, 0f, -0.26f, "$hud_snappoint_center 3")
				};
			case "piece_chest_wood":
				return new NamedSnapPoint[9]
				{
					new NamedSnapPoint(0f, -0.025f, 0f, "$hud_snappoint_center"),
					new NamedSnapPoint(0.8f, -0.025f, 0.37f, "$hud_snappoint_bottom $hud_snappoint_corner 1"),
					new NamedSnapPoint(0.8f, -0.025f, -0.37f, "$hud_snappoint_bottom $hud_snappoint_corner 2"),
					new NamedSnapPoint(-0.8f, -0.025f, 0.37f, "$hud_snappoint_bottom $hud_snappoint_corner 3"),
					new NamedSnapPoint(-0.8f, -0.025f, -0.37f, "$hud_snappoint_bottom $hud_snappoint_corner 4"),
					new NamedSnapPoint(0.65f, 0.8f, 0.35f, "$hud_snappoint_top $hud_snappoint_corner 1"),
					new NamedSnapPoint(0.65f, 0.8f, -0.35f, "$hud_snappoint_top $hud_snappoint_corner 2"),
					new NamedSnapPoint(-0.65f, 0.8f, 0.35f, "$hud_snappoint_top $hud_snappoint_corner 3"),
					new NamedSnapPoint(-0.65f, 0.8f, -0.35f, "$hud_snappoint_top $hud_snappoint_corner 4")
				};
			case "piece_chest":
				return new NamedSnapPoint[9]
				{
					new NamedSnapPoint(0f, -0.01f, 0f, "$hud_snappoint_center"),
					new NamedSnapPoint(0.9f, -0.01f, 0.47f, "$hud_snappoint_bottom $hud_snappoint_corner 1"),
					new NamedSnapPoint(0.9f, -0.01f, -0.47f, "$hud_snappoint_bottom $hud_snappoint_corner 2"),
					new NamedSnapPoint(-0.9f, -0.01f, 0.47f, "$hud_snappoint_bottom $hud_snappoint_corner 3"),
					new NamedSnapPoint(-0.9f, -0.01f, -0.47f, "$hud_snappoint_bottom $hud_snappoint_corner 4"),
					new NamedSnapPoint(0.7f, 0.99f, 0.47f, "$hud_snappoint_top $hud_snappoint_corner 1"),
					new NamedSnapPoint(0.7f, 0.99f, -0.47f, "$hud_snappoint_top $hud_snappoint_corner 2"),
					new NamedSnapPoint(-0.7f, 0.99f, 0.47f, "$hud_snappoint_top $hud_snappoint_corner 3"),
					new NamedSnapPoint(-0.7f, 0.99f, -0.47f, "$hud_snappoint_top $hud_snappoint_corner 4")
				};
			case "piece_chest_private":
				return new NamedSnapPoint[9]
				{
					new NamedSnapPoint(0f, -0.01f, 0f, "$hud_snappoint_center"),
					new NamedSnapPoint(0.45f, -0.01f, 0.25f, "$hud_snappoint_bottom $hud_snappoint_corner 1"),
					new NamedSnapPoint(0.45f, -0.01f, -0.25f, "$hud_snappoint_bottom $hud_snappoint_corner 2"),
					new NamedSnapPoint(-0.45f, -0.01f, 0.25f, "$hud_snappoint_bottom $hud_snappoint_corner 3"),
					new NamedSnapPoint(-0.45f, -0.01f, -0.25f, "$hud_snappoint_bottom $hud_snappoint_corner 4"),
					new NamedSnapPoint(0.36f, 0.55f, 0.23f, "$hud_snappoint_top $hud_snappoint_corner 1"),
					new NamedSnapPoint(0.36f, 0.55f, -0.23f, "$hud_snappoint_top $hud_snappoint_corner 2"),
					new NamedSnapPoint(-0.36f, 0.55f, 0.23f, "$hud_snappoint_top $hud_snappoint_corner 3"),
					new NamedSnapPoint(-0.36f, 0.55f, -0.23f, "$hud_snappoint_top $hud_snappoint_corner 4")
				};
			case "piece_chest_blackmetal":
				return new NamedSnapPoint[9]
				{
					new NamedSnapPoint(0f, -0.01f, 0f, "$hud_snappoint_center"),
					new NamedSnapPoint(1f, 0f, 0.5f, "$hud_snappoint_bottom $hud_snappoint_corner 1"),
					new NamedSnapPoint(1f, 0f, -0.5f, "$hud_snappoint_bottom $hud_snappoint_corner 2"),
					new NamedSnapPoint(-1f, 0f, 0.5f, "$hud_snappoint_bottom $hud_snappoint_corner 3"),
					new NamedSnapPoint(1f, 0f, -0.5f, "$hud_snappoint_bottom $hud_snappoint_corner 4"),
					new NamedSnapPoint(0.85f, 1f, 0.5f, "$hud_snappoint_top $hud_snappoint_corner 1"),
					new NamedSnapPoint(0.85f, 1f, -0.5f, "$hud_snappoint_top $hud_snappoint_corner 2"),
					new NamedSnapPoint(-0.85f, 1f, 0.5f, "$hud_snappoint_top $hud_snappoint_corner 3"),
					new NamedSnapPoint(-0.85f, 1f, -0.5f, "$hud_snappoint_top $hud_snappoint_corner 4")
				};
			case "piece_walltorch":
				return new NamedSnapPoint[3]
				{
					new NamedSnapPoint(-0.2f, 0f, 0f, "$hud_snappoint_center 1"),
					new NamedSnapPoint(-0.25f, 0f, 0f, "$hud_snappoint_center 2"),
					new NamedSnapPoint(-0.35f, 0f, 0f, "$hud_snappoint_center 3")
				};
			case "piece_dvergr_lantern":
				return new NamedSnapPoint[3]
				{
					new NamedSnapPoint(0f, 0f, 0f, "$hud_snappoint_center 1"),
					new NamedSnapPoint(0.05f, 0f, 0f, "$hud_snappoint_center 2"),
					new NamedSnapPoint(0.1f, 0f, 0f, "$hud_snappoint_center 3")
				};
			case "piece_dvergr_lantern_pole":
				return new NamedSnapPoint[6]
				{
					new NamedSnapPoint(-0.15f, -3f, 0f, "$hud_snappoint_bottom $hud_snappoint_center"),
					new NamedSnapPoint(0.1f, -3f, -0.25f, "$hud_snappoint_corner 1"),
					new NamedSnapPoint(0.1f, -3f, 0.25f, "$hud_snappoint_corner 2"),
					new NamedSnapPoint(-0.35f, -3f, -0.25f, "$hud_snappoint_corner 3"),
					new NamedSnapPoint(-0.35f, -3f, 0.25f, "$hud_snappoint_corner 4"),
					new NamedSnapPoint(-0.15f, 0.5f, 0f, "$hud_snappoint_top")
				};
			case "sign":
				return new NamedSnapPoint[5]
				{
					new NamedSnapPoint(0f, 0f, 0f, "$hud_snappoint_center 1"),
					new NamedSnapPoint(0f, 0f, -0.05f, "$hud_snappoint_center 2"),
					new NamedSnapPoint(0f, 0f, -0.1f, "$hud_snappoint_center 3"),
					new NamedSnapPoint(0f, 0f, -0.2f, "$hud_snappoint_center 4"),
					new NamedSnapPoint(0f, 0f, -0.25f, "$hud_snappoint_center 5")
				};
			case "ArmorStand":
				return CreateNamedSnapPoints(new Vector3[5]
				{
					new Vector3(0f, -0.1f, 0f),
					new Vector3(0.5f, -0.1f, 0f),
					new Vector3(-0.5f, -0.1f, 0f),
					new Vector3(0f, -0.1f, 0.5f),
					new Vector3(0f, -0.1f, -0.5f)
				});
			case "jute_carpet":
				return CreateNamedSnapPoints(new Vector3[10]
				{
					new Vector3(0f, -0.01f, 0f),
					new Vector3(2f, -0.01f, -1.25f),
					new Vector3(2f, -0.01f, 1.25f),
					new Vector3(-2f, -0.01f, -1.25f),
					new Vector3(-2f, -0.01f, 1.25f),
					new Vector3(0f, -0.05f, 0f),
					new Vector3(2f, -0.05f, -1.25f),
					new Vector3(2f, -0.05f, 1.25f),
					new Vector3(-2f, -0.05f, -1.25f),
					new Vector3(-2f, -0.05f, 1.25f)
				});
			case "rug_fur":
				return CreateNamedSnapPoints(new Vector3[10]
				{
					new Vector3(0f, -0.01f, 0f),
					new Vector3(1.25f, -0.01f, -2f),
					new Vector3(1.25f, -0.01f, 2f),
					new Vector3(-1.25f, -0.01f, -2f),
					new Vector3(-1.25f, -0.01f, 2f),
					new Vector3(0f, -0.05f, 0f),
					new Vector3(1.25f, -0.05f, -2f),
					new Vector3(1.25f, -0.05f, 2f),
					new Vector3(-1.25f, -0.05f, -2f),
					new Vector3(-1.25f, -0.05f, 2f)
				});
			case "jute_carpet_blue":
			case "rug_wolf":
			case "rug_deer":
			case "rug_hare":
				return CreateNamedSnapPoints(new Vector3[3]
				{
					new Vector3(0f, -0.01f, 0f),
					new Vector3(0f, -0.05f, 0f),
					new Vector3(0f, -0.1f, 0f)
				});
			case "piece_blackmarble_throne":
			case "piece_chair":
			case "piece_throne01":
			case "piece_throne02":
			case "piece_chair02":
			case "piece_chair03":
				return GetOriginSnapPointIfNeeded(prefab);
			case "piece_logbench01":
			case "piece_bench01":
			case "piece_blackmarble_bench":
				return new NamedSnapPoint[3]
				{
					new NamedSnapPoint(0f, 0f, 0f, "$hud_snappoint_center"),
					new NamedSnapPoint(-1f, 0f, 0f, "$hud_snappoint_edge 1"),
					new NamedSnapPoint(1f, 0f, 0f, "$hud_snappoint_edge 1")
				};
			case "piece_cloth_hanging_door":
			case "piece_banner01":
			case "piece_banner11":
			case "piece_banner02":
			case "piece_banner03":
			case "piece_banner04":
			case "piece_banner05":
			case "piece_banner06":
			case "piece_banner07":
			case "piece_banner08":
			case "piece_banner09":
			case "piece_banner10":
				return new NamedSnapPoint[10]
				{
					new NamedSnapPoint(0f, 0f, 0f, "$hud_snappoint_center"),
					new NamedSnapPoint(0f, 0.1f, 0f, "$hud_snappoint_top $hud_snappoint_center"),
					new NamedSnapPoint(0.136f, 0f, 0f, "$aio_snap_front $hud_snappoint_center 1"),
					new NamedSnapPoint(-0.136f, 0f, 0f, "$aio_snap_back $hud_snappoint_center 1"),
					new NamedSnapPoint(0.136f, 0.1f, 0f, "$hud_snappoint_top $aio_snap_front $hud_snappoint_center 1"),
					new NamedSnapPoint(-0.136f, 0.1f, 0f, "$hud_snappoint_top $aio_snap_back $hud_snappoint_center 1"),
					new NamedSnapPoint(0.236f, 0f, 0f, "$aio_snap_front $hud_snappoint_center 2"),
					new NamedSnapPoint(-0.236f, 0f, 0f, "$aio_snap_back $hud_snappoint_center 2"),
					new NamedSnapPoint(0.236f, 0.1f, 0f, "$hud_snappoint_top $aio_snap_front $hud_snappoint_center 2"),
					new NamedSnapPoint(-0.236f, 0.1f, 0f, "$hud_snappoint_top $aio_snap_back $hud_snappoint_center 2")
				};
			case "piece_cloth_hanging_door_blue2":
				return CreateNamedSnapPoints(new Vector3[11]
				{
					new Vector3(0f, 1.5f, 0f),
					new Vector3(0f, 1.5f, 2f),
					new Vector3(0f, 1.5f, -2f),
					new Vector3(0.28f, 1.5f, 2f),
					new Vector3(0.28f, 1.5f, -2f),
					new Vector3(-0.28f, 1.5f, -2f),
					new Vector3(-0.28f, 1.5f, 2f),
					new Vector3(0.472f, 1.5f, 2f),
					new Vector3(0.472f, 1.5f, -2f),
					new Vector3(-0.472f, 1.5f, -2f),
					new Vector3(-0.472f, 1.5f, 2f)
				});
			case "piece_cloth_hanging_door_blue":
				return CreateNamedSnapPoints(new Vector3[5]
				{
					new Vector3(0f, 4f, 0f),
					new Vector3(0.16f, 4f, 0f),
					new Vector3(-0.16f, 4f, 0f),
					new Vector3(0.36f, 4f, 0f),
					new Vector3(-0.36f, 4f, 0f)
				});
			case "piece_workbench":
				return new NamedSnapPoint[5]
				{
					new NamedSnapPoint(0f, 0f, 0f, "$hud_snappoint_center"),
					new NamedSnapPoint(1.25f, 0f, -0.5f, "$hud_snappoint_corner 1"),
					new NamedSnapPoint(1.25f, 0f, 0.5f, "$hud_snappoint_corner 2"),
					new NamedSnapPoint(-1.25f, 0f, -0.5f, "$hud_snappoint_corner 3"),
					new NamedSnapPoint(-1.25f, 0f, 0.5f, "$hud_snappoint_corner 4")
				};
			case "piece_workbench_ext1":
				return new NamedSnapPoint[5]
				{
					new NamedSnapPoint(0f, 0f, 0f, "$hud_snappoint_center"),
					new NamedSnapPoint(0.25f, 0f, 0f, "$hud_snappoint_corner 1"),
					new NamedSnapPoint(0f, 0f, -0.25f, "$hud_snappoint_corner 2"),
					new NamedSnapPoint(-0.25f, 0f, 0f, "$hud_snappoint_corner 3"),
					new NamedSnapPoint(0f, 0f, 0.25f, "$hud_snappoint_corner 4")
				};
			case "piece_workbench_ext2":
				return new NamedSnapPoint[5]
				{
					new NamedSnapPoint(0f, 0f, 0f, "$hud_snappoint_center"),
					new NamedSnapPoint(1f, 0f, 0f, "$hud_snappoint_corner 1"),
					new NamedSnapPoint(1f, 0f, -1f, "$hud_snappoint_corner 2"),
					new NamedSnapPoint(-1f, 0f, 0f, "$hud_snappoint_corner 3"),
					new NamedSnapPoint(-1f, 0f, -1f, "$hud_snappoint_corner 4")
				};
			case "piece_workbench_ext3":
				return new NamedSnapPoint[7]
				{
					new NamedSnapPoint(0f, 0f, 0f, "$hud_snappoint_center"),
					new NamedSnapPoint(1f, 0f, 0.5f, "$hud_snappoint_corner 1"),
					new NamedSnapPoint(1f, 0f, -0.5f, "$hud_snappoint_corner 2"),
					new NamedSnapPoint(-1f, 0f, 0.5f, "$hud_snappoint_corner 3"),
					new NamedSnapPoint(-1f, 0f, -0.5f, "$hud_snappoint_corner 4"),
					new NamedSnapPoint(1f, 0f, 0f, "$hud_snappoint_edge 1"),
					new NamedSnapPoint(-1f, 0f, 0f, "$hud_snappoint_edge 2")
				};
			case "piece_workbench_ext4":
				return new NamedSnapPoint[5]
				{
					new NamedSnapPoint(0f, 0.25f, -0.125f, "$hud_snappoint_center"),
					new NamedSnapPoint(0.75f, 0.25f, -0.125f, "$hud_snappoint_corner 1"),
					new NamedSnapPoint(0.75f, 1.25f, -0.125f, "$hud_snappoint_corner 2"),
					new NamedSnapPoint(-0.75f, 0.25f, -0.125f, "$hud_snappoint_corner 3"),
					new NamedSnapPoint(-0.75f, 1.25f, -0.125f, "$hud_snappoint_corner 4")
				};
			case "forge":
				return new NamedSnapPoint[5]
				{
					new NamedSnapPoint(0f, 0f, 0f, "$hud_snappoint_center"),
					new NamedSnapPoint(1f, 0f, -0.5f, "$hud_snappoint_corner 1"),
					new NamedSnapPoint(1f, 0f, 0.5f, "$hud_snappoint_corner 2"),
					new NamedSnapPoint(-1f, 0f, -0.5f, "$hud_snappoint_corner 3"),
					new NamedSnapPoint(-1f, 0f, 0.5f, "$hud_snappoint_corner 4")
				};
			case "forge_ext1":
				return new NamedSnapPoint[5]
				{
					new NamedSnapPoint(0f, 0f, 0f, "$hud_snappoint_center"),
					new NamedSnapPoint(0.5f, 0f, -0.75f, "$hud_snappoint_corner 1"),
					new NamedSnapPoint(0.5f, 0f, 0.75f, "$hud_snappoint_corner 2"),
					new NamedSnapPoint(-0.5f, 0f, -0.75f, "$hud_snappoint_corner 3"),
					new NamedSnapPoint(-0.5f, 0f, 0.75f, "$hud_snappoint_corner 4")
				};
			case "forge_ext2":
				return new NamedSnapPoint[5]
				{
					new NamedSnapPoint(0f, 0f, 0f, "$hud_snappoint_center"),
					new NamedSnapPoint(0.25f, 0f, 0f, "$hud_snappoint_corner 1"),
					new NamedSnapPoint(0f, 0f, -0.25f, "$hud_snappoint_corner 2"),
					new NamedSnapPoint(-0.25f, 0f, 0f, "$hud_snappoint_corner 3"),
					new NamedSnapPoint(0f, 0f, 0.25f, "$hud_snappoint_corner 4")
				};
			case "forge_ext3":
				return new NamedSnapPoint[5]
				{
					new NamedSnapPoint(0f, 0f, 0f, "$hud_snappoint_center"),
					new NamedSnapPoint(0.25f, 0f, -0.5f, "$hud_snappoint_corner 1"),
					new NamedSnapPoint(0.25f, 0f, 0.5f, "$hud_snappoint_corner 2"),
					new NamedSnapPoint(-0.25f, 0f, -0.5f, "$hud_snappoint_corner 3"),
					new NamedSnapPoint(-0.25f, 0f, 0.5f, "$hud_snappoint_corner 4")
				};
			case "forge_ext4":
				return new NamedSnapPoint[5]
				{
					new NamedSnapPoint(0f, 0f, 0f, "$hud_snappoint_center"),
					new NamedSnapPoint(0.5f, 0f, 0f, "$hud_snappoint_corner 1"),
					new NamedSnapPoint(0f, 0f, -0.5f, "$hud_snappoint_corner 2"),
					new NamedSnapPoint(-0.5f, 0f, 0f, "$hud_snappoint_corner 3"),
					new NamedSnapPoint(0f, 0f, 0.5f, "$hud_snappoint_corner 4")
				};
			case "forge_ext5":
				return new NamedSnapPoint[5]
				{
					new NamedSnapPoint(0f, 0f, 0f, "$hud_snappoint_center"),
					new NamedSnapPoint(0.5f, 0f, 0f, "$hud_snappoint_corner 1"),
					new NamedSnapPoint(0f, 0f, -0.5f, "$hud_snappoint_corner 2"),
					new NamedSnapPoint(-0.5f, 0f, 0f, "$hud_snappoint_corner 3"),
					new NamedSnapPoint(0f, 0f, 0.5f, "$hud_snappoint_corner 4")
				};
			case "forge_ext6":
				return new NamedSnapPoint[3]
				{
					new NamedSnapPoint(0f, 0f, -0.125f, "$hud_snappoint_center"),
					new NamedSnapPoint(1.25f, 0f, -0.125f, "$hud_snappoint_edge 1"),
					new NamedSnapPoint(-1.25f, 0f, -0.125f, "$hud_snappoint_edge 2")
				};
			case "blackforge":
				return new NamedSnapPoint[6]
				{
					new NamedSnapPoint(0f, 0f, 0f, "$hud_snappoint_center"),
					new NamedSnapPoint(1.5f, 0f, -0.25f, "$hud_snappoint_corner 1"),
					new NamedSnapPoint(1.5f, 0f, 0.75f, "$hud_snappoint_corner 2"),
					new NamedSnapPoint(-1.5f, 0f, -0.25f, "$hud_snappoint_corner 3"),
					new NamedSnapPoint(-1.5f, 0f, 0.75f, "$hud_snappoint_corner 4"),
					new NamedSnapPoint(0f, 0f, -0.75f, "$aio_snap_back")
				};
			case "blackforge_ext1":
				return new NamedSnapPoint[5]
				{
					new NamedSnapPoint(0f, 0f, 0f, "$hud_snappoint_center"),
					new NamedSnapPoint(0.75f, 0f, -0.25f, "$hud_snappoint_corner 1"),
					new NamedSnapPoint(0.75f, 0f, 0.25f, "$hud_snappoint_corner 2"),
					new NamedSnapPoint(-0.75f, 0f, -0.25f, "$hud_snappoint_corner 3"),
					new NamedSnapPoint(-0.75f, 0f, 0.25f, "$hud_snappoint_corner 4")
				};
			case "blackforge_ext2_vise":
				return new NamedSnapPoint[5]
				{
					new NamedSnapPoint(0f, 0f, 0f, "$hud_snappoint_center"),
					new NamedSnapPoint(0.25f, 0f, -0.25f, "$hud_snappoint_corner 1"),
					new NamedSnapPoint(0.25f, 0f, 0.25f, "$hud_snappoint_corner 2"),
					new NamedSnapPoint(-0.25f, 0f, -0.25f, "$hud_snappoint_corner 3"),
					new NamedSnapPoint(-0.25f, 0f, 0.25f, "$hud_snappoint_corner 4")
				};
			case "piece_magetable":
				return new NamedSnapPoint[6]
				{
					new NamedSnapPoint(0f, 0f, 0f, "$hud_snappoint_center"),
					new NamedSnapPoint(1f, 0f, -1f, "$hud_snappoint_corner 1"),
					new NamedSnapPoint(1f, 0f, 1f, "$hud_snappoint_corner 2"),
					new NamedSnapPoint(-1f, 0f, -1f, "$hud_snappoint_corner 3"),
					new NamedSnapPoint(-1f, 0f, 1f, "$hud_snappoint_corner 4"),
					new NamedSnapPoint(0f, 0f, -1.25f, "$aio_snap_back")
				};
			case "piece_magetable_ext":
				return new NamedSnapPoint[5]
				{
					new NamedSnapPoint(0f, 0f, 0f, "$hud_snappoint_center"),
					new NamedSnapPoint(0.5f, 0f, -0.5f, "$hud_snappoint_corner 1"),
					new NamedSnapPoint(0.5f, 0f, 0.5f, "$hud_snappoint_corner 2"),
					new NamedSnapPoint(-0.5f, 0f, -0.5f, "$hud_snappoint_corner 3"),
					new NamedSnapPoint(-0.5f, 0f, 0.5f, "$hud_snappoint_corner 4")
				};
			case "piece_magetable_ext2":
				return new NamedSnapPoint[5]
				{
					new NamedSnapPoint(0f, 0f, 0f, "$hud_snappoint_center"),
					new NamedSnapPoint(0.25f, 0f, -0.25f, "$hud_snappoint_corner 1"),
					new NamedSnapPoint(0.25f, 0f, 0.25f, "$hud_snappoint_corner 2"),
					new NamedSnapPoint(-0.25f, 0f, -0.25f, "$hud_snappoint_corner 3"),
					new NamedSnapPoint(-0.25f, 0f, 0.25f, "$hud_snappoint_corner 4")
				};
			case "piece_cauldron":
				return new NamedSnapPoint[5]
				{
					new NamedSnapPoint(0f, 0f, 0f, "$hud_snappoint_center"),
					new NamedSnapPoint(0.5f, 0f, -0.5f, "$hud_snappoint_corner 1"),
					new NamedSnapPoint(0.5f, 0f, 0.5f, "$hud_snappoint_corner 2"),
					new NamedSnapPoint(-0.5f, 0f, -0.5f, "$hud_snappoint_corner 3"),
					new NamedSnapPoint(-0.5f, 0f, 0.5f, "$hud_snappoint_corner 4")
				};
			case "cauldron_ext1_spice":
				return new NamedSnapPoint[4]
				{
					new NamedSnapPoint(0f, 1.25f, 0f, "$hud_snappoint_top $hud_snappoint_center"),
					new NamedSnapPoint(0f, 0.75f, -0.05f, "$aio_snap_back $hud_snappoint_center"),
					new NamedSnapPoint(1f, 0.75f, -0.05f, "$aio_snap_back $hud_snappoint_edge 1"),
					new NamedSnapPoint(-1f, 0.75f, -0.05f, "$aio_snap_back $hud_snappoint_edge 2")
				};
			case "cauldron_ext3_butchertable":
				return new NamedSnapPoint[5]
				{
					new NamedSnapPoint(0f, 0f, 0f, "$hud_snappoint_center"),
					new NamedSnapPoint(0.5f, 0f, -0.5f, "$hud_snappoint_corner 1"),
					new NamedSnapPoint(0.5f, 0f, 0.5f, "$hud_snappoint_corner 2"),
					new NamedSnapPoint(-0.5f, 0f, -0.5f, "$hud_snappoint_corner 3"),
					new NamedSnapPoint(-0.5f, 0f, 0.5f, "$hud_snappoint_corner 4")
				};
			case "cauldron_ext4_pots":
				return new NamedSnapPoint[5]
				{
					new NamedSnapPoint(0f, 0.5f, 0f, "$hud_snappoint_center"),
					new NamedSnapPoint(1f, 0f, 0f, "$hud_snappoint_corner 1"),
					new NamedSnapPoint(1f, 0.75f, 0f, "$hud_snappoint_corner 2"),
					new NamedSnapPoint(-1f, 0f, 0f, "$hud_snappoint_corner 3"),
					new NamedSnapPoint(-1f, 0.75f, 0f, "$hud_snappoint_corner 4")
				};
			case "cauldron_ext5_mortarandpestle":
				return new NamedSnapPoint[5]
				{
					new NamedSnapPoint(0f, 0f, 0f, "$hud_snappoint_center"),
					new NamedSnapPoint(0.6f, 0f, -0.3f, "$hud_snappoint_corner 1"),
					new NamedSnapPoint(0.6f, 0f, 0.3f, "$hud_snappoint_corner 2"),
					new NamedSnapPoint(-0.6f, 0f, -0.3f, "$hud_snappoint_corner 3"),
					new NamedSnapPoint(-0.6f, 0f, 0.3f, "$hud_snappoint_corner 4")
				};
			case "fermenter":
				return GetOriginSnapPointIfNeeded(prefab);
			case "piece_cookingstation":
				return new NamedSnapPoint[7]
				{
					new NamedSnapPoint(0f, 0f, 0f, "$hud_snappoint_center"),
					new NamedSnapPoint(1f, 0f, -0.25f, "$hud_snappoint_corner 1"),
					new NamedSnapPoint(1f, 0f, 0.25f, "$hud_snappoint_corner 2"),
					new NamedSnapPoint(-1f, 0f, -0.25f, "$hud_snappoint_corner 3"),
					new NamedSnapPoint(-1f, 0f, 0.25f, "$hud_snappoint_corner 4"),
					new NamedSnapPoint(1f, 0f, 0f, "$hud_snappoint_mid $hud_snappoint_edge 1"),
					new NamedSnapPoint(-1f, 0f, 0f, "$hud_snappoint_mid $hud_snappoint_edge 2")
				};
			case "piece_cookingstation_iron":
				return new NamedSnapPoint[7]
				{
					new NamedSnapPoint(0f, 0f, 0f, "$hud_snappoint_center"),
					new NamedSnapPoint(2f, 0f, -0.5f, "$hud_snappoint_corner 1"),
					new NamedSnapPoint(2f, 0f, 0.5f, "$hud_snappoint_corner 2"),
					new NamedSnapPoint(-2f, 0f, -0.5f, "$hud_snappoint_corner 3"),
					new NamedSnapPoint(-2f, 0f, 0.5f, "$hud_snappoint_corner 4"),
					new NamedSnapPoint(2f, 0f, 0f, "$hud_snappoint_mid $hud_snappoint_edge 1"),
					new NamedSnapPoint(-2f, 0f, 0f, "$hud_snappoint_mid $hud_snappoint_edge 2")
				};
			case "hearth":
				return GetOriginSnapPointIfNeeded(prefab);
			case "wood_wall_log":
				return new NamedSnapPoint[5]
				{
					new NamedSnapPoint(0f, -0.25f, 0f, "$hud_snappoint_bottom $hud_snappoint_center"),
					new NamedSnapPoint(Vector3.zero, "$hud_snappoint_center"),
					new NamedSnapPoint(0f, 0.25f, 0f, "$hud_snappoint_top $hud_snappoint_center"),
					new NamedSnapPoint(1f, 0.25f, 0f, "$hud_snappoint_edge $hud_snappoint_center 1"),
					new NamedSnapPoint(-1f, 0.25f, 0f, "$hud_snappoint_edge $hud_snappoint_center 2")
				};
			case "wood_wall_log_4x0.5":
				return new NamedSnapPoint[5]
				{
					new NamedSnapPoint(0f, -0.25f, 0f, "$hud_snappoint_bottom $hud_snappoint_center"),
					new NamedSnapPoint(Vector3.zero, "$hud_snappoint_center"),
					new NamedSnapPoint(0f, 0.25f, 0f, "$hud_snappoint_top $hud_snappoint_center"),
					new NamedSnapPoint(2f, 0.25f, 0f, "$hud_snappoint_edge $hud_snappoint_center 1"),
					new NamedSnapPoint(-2f, 0.25f, 0f, "$hud_snappoint_edge $hud_snappoint_center 2")
				};
			case "bed":
				return new NamedSnapPoint[5]
				{
					new NamedSnapPoint(0f, 0f, 0f, "$hud_snappoint_center"),
					new NamedSnapPoint(0.5f, 0f, -1.5f, "$hud_snappoint_corner 1"),
					new NamedSnapPoint(0.5f, 0f, 1.5f, "$hud_snappoint_corner 2"),
					new NamedSnapPoint(-0.5f, 0f, -1.5f, "$hud_snappoint_corner 3"),
					new NamedSnapPoint(-0.5f, 0f, 1.5f, "$hud_snappoint_corner 4")
				};
			case "piece_bed02":
				return new NamedSnapPoint[5]
				{
					new NamedSnapPoint(0f, 0f, 0f, "$hud_snappoint_center"),
					new NamedSnapPoint(1f, 0f, -1.5f, "$hud_snappoint_corner 1"),
					new NamedSnapPoint(1f, 0f, 1.5f, "$hud_snappoint_corner 2"),
					new NamedSnapPoint(-1f, 0f, -1.5f, "$hud_snappoint_corner 3"),
					new NamedSnapPoint(-1f, 0f, 1.5f, "$hud_snappoint_corner 4")
				};
			case "piece_table":
				return CreateNamedSnapPoints(new Vector3[3]
				{
					Vector3.zero,
					new Vector3(-1f, 0f, 0f),
					new Vector3(1f, 0f, 0f)
				});
			case "piece_blackmarble_table":
				return CreateNamedSnapPoints(new Vector3[3]
				{
					Vector3.zero,
					new Vector3(-1f, 0f, 0f),
					new Vector3(1f, 0f, 0f)
				});
			case "piece_table_round":
				return new NamedSnapPoint[5]
				{
					new NamedSnapPoint(0f, 0f, 0f, "$hud_snappoint_center"),
					new NamedSnapPoint(1.25f, 0f, 0f, "$hud_snappoint_corner 1"),
					new NamedSnapPoint(0f, 0f, -1.25f, "$hud_snappoint_corner 2"),
					new NamedSnapPoint(-1.25f, 0f, 0f, "$hud_snappoint_corner 3"),
					new NamedSnapPoint(0f, 0f, 1.25f, "$hud_snappoint_corner 4")
				};
			case "piece_table_oak":
				return new NamedSnapPoint[5]
				{
					new NamedSnapPoint(0f, 0f, 0f, "$hud_snappoint_center"),
					new NamedSnapPoint(3f, 0f, 0.5f, "$hud_snappoint_corner 1"),
					new NamedSnapPoint(3f, 0f, -0.5f, "$hud_snappoint_corner 2"),
					new NamedSnapPoint(-3f, 0f, 0.5f, "$hud_snappoint_corner 3"),
					new NamedSnapPoint(-3f, 0f, -0.5f, "$hud_snappoint_corner 4")
				};
			case "piece_bathtub":
				return new NamedSnapPoint[5]
				{
					new NamedSnapPoint(0f, 0f, 0f, "$hud_snappoint_center"),
					new NamedSnapPoint(1.5f, 0f, 0f, "$hud_snappoint_corner 1"),
					new NamedSnapPoint(0f, 0f, -1.5f, "$hud_snappoint_corner 2"),
					new NamedSnapPoint(-1.5f, 0f, 0f, "$hud_snappoint_corner 3"),
					new NamedSnapPoint(0f, 0f, 1.5f, "$hud_snappoint_corner 4")
				};
			case "piece_cartographytable":
				return new NamedSnapPoint[5]
				{
					new NamedSnapPoint(0f, 0f, 0f, "$hud_snappoint_center"),
					new NamedSnapPoint(1.5f, 0f, -1f, "$hud_snappoint_corner 1"),
					new NamedSnapPoint(1.5f, 0f, 1f, "$hud_snappoint_corner 2"),
					new NamedSnapPoint(-1.5f, 0f, -1f, "$hud_snappoint_corner 3"),
					new NamedSnapPoint(-1.5f, 0f, 1f, "$hud_snappoint_corner 4")
				};
			case "piece_spinningwheel":
				return new NamedSnapPoint[5]
				{
					new NamedSnapPoint(0f, 0f, 0f, "$hud_snappoint_center"),
					new NamedSnapPoint(1f, 0f, -1f, "$hud_snappoint_corner 1"),
					new NamedSnapPoint(1f, 0f, 1f, "$hud_snappoint_corner 2"),
					new NamedSnapPoint(-1f, 0f, -1f, "$hud_snappoint_corner 3"),
					new NamedSnapPoint(-1f, 0f, 1f, "$hud_snappoint_corner 4")
				};
			case "piece_stonecutter":
				return new NamedSnapPoint[5]
				{
					new NamedSnapPoint(0f, 0f, 0f, "$hud_snappoint_center"),
					new NamedSnapPoint(0.7f, 0f, -0.4f, "$hud_snappoint_corner 1"),
					new NamedSnapPoint(0.7f, 0f, 0.4f, "$hud_snappoint_corner 2"),
					new NamedSnapPoint(-1.5f, 0f, -0.6f, "$hud_snappoint_corner 3"),
					new NamedSnapPoint(-1.5f, 0f, 0.6f, "$hud_snappoint_corner 4")
				};
			case "piece_artisanstation":
				return new NamedSnapPoint[5]
				{
					new NamedSnapPoint(0f, 0f, 0f, "$hud_snappoint_center"),
					new NamedSnapPoint(1.25f, 0f, -0.75f, "$hud_snappoint_corner 1"),
					new NamedSnapPoint(1.25f, 0f, 0.5f, "$hud_snappoint_corner 2"),
					new NamedSnapPoint(-1.25f, 0f, -0.75f, "$hud_snappoint_corner 3"),
					new NamedSnapPoint(-1.25f, 0f, 0.5f, "$hud_snappoint_corner 4")
				};
			case "piece_barber":
				return new NamedSnapPoint[5]
				{
					new NamedSnapPoint(0f, 0f, 0f, "$hud_snappoint_center"),
					new NamedSnapPoint(1f, 0f, -0.75f, "$hud_snappoint_corner 1"),
					new NamedSnapPoint(1f, 0f, 0.75f, "$hud_snappoint_corner 2"),
					new NamedSnapPoint(-1f, 0f, -0.75f, "$hud_snappoint_corner 3"),
					new NamedSnapPoint(-1f, 0f, 0.75f, "$hud_snappoint_corner 4")
				};
			case "piece_wisplure":
				return new NamedSnapPoint[1]
				{
					new NamedSnapPoint(0f, -0.05f, 0f, "$aio_snap_origin")
				};
			case "eitrrefinery":
				return new NamedSnapPoint[5]
				{
					new NamedSnapPoint(0f, -0.005f, 0f, "$hud_snappoint_center"),
					new NamedSnapPoint(2.75f, -0.005f, -1f, "$hud_snappoint_corner 1"),
					new NamedSnapPoint(2.75f, -0.005f, 1f, "$hud_snappoint_corner 2"),
					new NamedSnapPoint(-2.75f, -0.005f, -1f, "$hud_snappoint_corner 3"),
					new NamedSnapPoint(-2.75f, -0.005f, 1f, "$hud_snappoint_corner 4")
				};
			case "windmill":
				return new NamedSnapPoint[5]
				{
					new NamedSnapPoint(0f, -0.005f, 0f, "$hud_snappoint_center"),
					new NamedSnapPoint(2f, -0.005f, -2f, "$hud_snappoint_corner 1"),
					new NamedSnapPoint(2f, -0.005f, 2f, "$hud_snappoint_corner 2"),
					new NamedSnapPoint(-2f, -0.005f, -2f, "$hud_snappoint_corner 3"),
					new NamedSnapPoint(-2f, -0.005f, 2f, "$hud_snappoint_corner 4")
				};
			case "smelter":
				return new NamedSnapPoint[5]
				{
					new NamedSnapPoint(0f, -0.05f, 0f, "$hud_snappoint_center"),
					new NamedSnapPoint(1f, -0.05f, -1f, "$hud_snappoint_corner 1"),
					new NamedSnapPoint(1f, -0.05f, 1f, "$hud_snappoint_corner 2"),
					new NamedSnapPoint(-1f, -0.05f, -1f, "$hud_snappoint_corner 3"),
					new NamedSnapPoint(-1f, -0.05f, 1f, "$hud_snappoint_corner 4")
				};
			case "blastfurnace":
				return new NamedSnapPoint[5]
				{
					new NamedSnapPoint(0f, -0.05f, 0f, "$hud_snappoint_center"),
					new NamedSnapPoint(2f, -0.05f, -1.25f, "$hud_snappoint_corner 1"),
					new NamedSnapPoint(2f, -0.05f, 1.25f, "$hud_snappoint_corner 2"),
					new NamedSnapPoint(-1.75f, -0.05f, -1.25f, "$hud_snappoint_corner 3"),
					new NamedSnapPoint(-1.75f, -0.05f, 1.25f, "$hud_snappoint_corner 4")
				};
			case "Piece_grausten_pillarbase_tapered":
				return new NamedSnapPoint[2]
				{
					new NamedSnapPoint(0f, 0.75f, 0f, "$hud_snappoint_center"),
					new NamedSnapPoint(0f, 0.5f, 0f, "$aio_snap_floor_height $hud_snappoint_center")
				};
			case "portal_wood":
				return new NamedSnapPoint[3]
				{
					new NamedSnapPoint(0f, -0.05f, 0f, "$hud_snappoint_center"),
					new NamedSnapPoint(1.5f, -0.05f, 0f, "$hud_snappoint_edge 1"),
					new NamedSnapPoint(-1.5f, -0.05f, 0f, "$hud_snappoint_edge 2")
				};
			case "portal_stone":
				return new NamedSnapPoint[7]
				{
					new NamedSnapPoint(0f, -0.25f, 0f, "$hud_snappoint_center"),
					new NamedSnapPoint(3.5f, -0.25f, 0f, "$hud_snappoint_edge 1"),
					new NamedSnapPoint(-3.5f, -0.25f, 0f, "$hud_snappoint_edge 2"),
					new NamedSnapPoint(1.5f, -0.25f, 1.5f, "$hud_snappoint_inner $hud_snappoint_corner 1"),
					new NamedSnapPoint(-1.5f, -0.25f, 1.5f, "$hud_snappoint_inner $hud_snappoint_corner 2"),
					new NamedSnapPoint(1.5f, -0.25f, -1.5f, "$hud_snappoint_inner $hud_snappoint_corner 3"),
					new NamedSnapPoint(-1.5f, -0.25f, -1.5f, "$hud_snappoint_inner $hud_snappoint_corner 4")
				};
			case "portal":
				return new NamedSnapPoint[7]
				{
					new NamedSnapPoint(0f, 0f, 0f, "$hud_snappoint_center"),
					new NamedSnapPoint(1.5f, 0f, 0f, "$hud_snappoint_edge 1"),
					new NamedSnapPoint(-1.5f, 0f, 0f, "$hud_snappoint_edge 2"),
					new NamedSnapPoint(1.5f, 0f, 1.5f, "$hud_snappoint_corner 1"),
					new NamedSnapPoint(-1.5f, 0f, 1.5f, "$hud_snappoint_corner 2"),
					new NamedSnapPoint(1.5f, 0f, -1.5f, "$hud_snappoint_corner 3"),
					new NamedSnapPoint(-1.5f, 0f, -1.5f, "$hud_snappoint_corner 4")
				};
			case "Grausten_Floor_4x4":
			{
				List<Vector3> list = new List<Vector3>();
				for (float num = -0.5f; num <= 0.5f; num += 1f)
				{
					for (int i = -2; i <= 2; i++)
					{
						for (int j = -2; j <= 2; j++)
						{
							list.Add(new Vector3(i, num, j));
						}
					}
				}
				return CreateNamedSnapPoints(list);
			}
			case "ashwood_stair":
			{
				// Supply the missing left edge without moving any vanilla transform.
				var stairs = new List<NamedSnapPoint>(GetCalculatedSnapPointsOrEmpty(prefab));
				foreach (var name in new[] { "$hud_snappoint_top 1", "$hud_snappoint_bottom 1" })
				{
					var point = prefab.transform.Find(name);
					if (!point || Mathf.Approximately(point.localPosition.x, -.5f)) continue;
					stairs.Add(new NamedSnapPoint(-.5f, point.localPosition.y, point.localPosition.z, name));
				}
				return stairs.ToArray();
			}
			default:
				return GetCalculatedSnapPointsOrEmpty(prefab);
			}
		}

		private static NamedSnapPoint[] GetOriginSnapPointIfNeeded(GameObject prefab)
		{
			if (!prefab.HasOriginSnapPoint())
			{
				return OriginSnapPointArray;
			}
			return Empty;
		}

		private static NamedSnapPoint[] GetCalculatedSnapPointsOrEmpty(GameObject prefab)
		{
			List<Transform> snapPoints = prefab.GetSnapPoints();
			if (snapPoints.Count == 1 || ShapeClassifier.IsCross(snapPoints))
			{
				return Empty;
			}
			if (!ExtraSnapsPlugin.Instance.EnableTerrainOpSnapPoints.Value && prefab.IsTerrainOp())
			{
				return Empty;
			}
			if (snapPoints.Count == 0)
			{
				if (prefab.IsCeilingBrazier())
				{
					return new NamedSnapPoint[2]
					{
						new NamedSnapPoint(0f, 2f, 0f, "$aio_snap_chain_top"),
						new NamedSnapPoint(0f, 1.5f, 0f, "$aio_snap_extra")
					};
				}
				if (prefab.IsFloorBrazier())
				{
					return new NamedSnapPoint[2]
					{
						new NamedSnapPoint(0f, -1f, 0f, "$aio_snap_base $hud_snappoint_center"),
						new NamedSnapPoint(0f, -0.25f, 0f, "$hud_snappoint_top")
					};
				}
				if (prefab.IsTorch(out var castleKit))
				{
					if (!castleKit)
					{
						return new NamedSnapPoint[2]
						{
							new NamedSnapPoint(Vector3.zero, "$aio_snap_origin"),
							new NamedSnapPoint(0f, -0.7f, 0f, "$hud_snappoint_bottom")
						};
					}
					return new NamedSnapPoint[2]
					{
						new NamedSnapPoint(Vector3.zero, "$hud_snappoint_bottom"),
						new NamedSnapPoint(0f, 0.7f, 0f, "$aio_snap_origin")
					};
				}
			}
			else
			{
				if (ExtraSnapsPlugin.Instance.EnableLineSnapPoints.Value && ShapeClassifier.FormsLine(snapPoints))
				{
					return ExtraSnapsCalculator.GetExtraPointsForLine(snapPoints, 1);
				}
				if (ExtraSnapsPlugin.Instance.EnableTriangleSnapPoints.Value && ShapeClassifier.FormsTriangle(snapPoints))
				{
					return ExtraSnapsCalculator.GetExtraSnapPointsForTriangle(snapPoints);
				}
				if (ExtraSnapsPlugin.Instance.EnableRect2DSnapPoints.Value && ShapeClassifier.FormsRectangle(snapPoints))
				{
					return ExtraSnapsCalculator.GetSnapPointsForRectangle(snapPoints);
				}
				if (ExtraSnapsPlugin.Instance.EnableRoofTopSnapPoints.Value && prefab.IsRoof() && ShapeClassifier.IsWedge3D(snapPoints))
				{
					return ExtraSnapsCalculator.GetExtraSnapPointsForRoofTop(snapPoints, prefab.name);
				}
			}
			if (!snapPoints.ContainsOriginSnapPoint())
			{
				return OriginSnapPointArray;
			}
			return Empty;
		}

		private static NamedSnapPoint[] CreateNamedSnapPoints(Vector3[] positions, string prefix = "$aio_snap_extra", int startNumber = 1)
		{
			NamedSnapPoint[] array = new NamedSnapPoint[positions.Length];
			for (int i = 0; i < array.Length; i++)
			{
				array[i] = new NamedSnapPoint(positions[i], $"{prefix} {startNumber + i}");
			}
			return array;
		}

		private static NamedSnapPoint[] CreateNamedSnapPoints(IEnumerable<Vector3> positions, string prefix = "$aio_snap_extra", int startNumber = 1)
		{
			NamedSnapPoint[] array = new NamedSnapPoint[positions.Count()];
			for (int i = 0; i < array.Length; i++)
			{
				array[i] = new NamedSnapPoint(positions.ElementAt(i), $"{prefix} {startNumber + i}");
			}
			return array;
		}
	}
	internal class ExtraSnapsCalculator
	{
		private const string DefaultSnapPointName = "_snappoint";

		internal static NamedSnapPoint[] GetExtraPointsForLine(List<Transform> snapPoints, int nrPointsToAdd)
		{
			if (snapPoints.Count != 2)
			{
				throw new ArgumentException("GetExtraPointsForLine called with more than 2 snappoints.", "snapPoints");
			}
			Vector3 localPosition = snapPoints[0].transform.localPosition;
			Vector3 vector = (snapPoints[1].transform.localPosition - localPosition) / (nrPointsToAdd + 1);
			NamedSnapPoint[] array = new NamedSnapPoint[nrPointsToAdd];
			for (int i = 0; i < nrPointsToAdd; i++)
			{
				array[i] = new NamedSnapPoint(localPosition + vector * (i + 1), string.Format("{0} $aio_snap_line {1}/{2}", "$hud_snappoint_center", i + 1, nrPointsToAdd + 1));
			}
			return array;
		}

		internal static NamedSnapPoint[] GetExtraSnapPointsForTriangle(List<Transform> snapPoints)
		{
			if (snapPoints.Count != 3)
			{
				throw new ArgumentException("GetExtraSnapPointsForTriangle called on a list that does not have exactly 3 snap points.", "snapPoints");
			}
			Vector3 center = snapPoints.GetCenter();
			Vector3 localPosition = (snapPoints[0].localPosition + snapPoints[1].localPosition) / 2f;
			Vector3 localPosition2 = (snapPoints[0].localPosition + snapPoints[2].localPosition) / 2f;
			Vector3 localPosition3 = (snapPoints[1].localPosition + snapPoints[2].localPosition) / 2f;
			return new NamedSnapPoint[4]
			{
				new NamedSnapPoint(localPosition, "$hud_snappoint_mid " + snapPoints[0].name + " - " + snapPoints[1].name, 1),
				new NamedSnapPoint(localPosition3, "$hud_snappoint_mid " + snapPoints[1].name + " - " + snapPoints[2].name, 3),
				new NamedSnapPoint(localPosition2, "$hud_snappoint_mid " + snapPoints[0].name + " - " + snapPoints[2].name, 5),
				new NamedSnapPoint(center, "$hud_snappoint_center", 6)
			};
		}

		internal static NamedSnapPoint[] GetSnapPointsForRectangle(List<Transform> snapPoints)
		{
			if (snapPoints.Count != 4)
			{
				throw new InvalidOperationException(string.Format("{0} called with {1} points instead of 4", "GetSnapPointsForRectangle", snapPoints.Count));
			}
			List<NamedSnapPoint> list = new List<NamedSnapPoint>(5);
			Vector3 center = snapPoints.GetCenter();
			for (int i = 0; i < snapPoints.Count - 1; i++)
			{
				Transform transform = snapPoints[i];
				for (int j = i + 1; j < snapPoints.Count; j++)
				{
					Transform transform2 = snapPoints[j];
					Vector3 vector = (transform.transform.localPosition + transform2.transform.localPosition) / 2f;
					if (!(vector != center))
					{
						continue;
					}
					string name = "$aio_snap_extra";
					if (transform.name.StartsWith("$hud_snappoint_top") && transform2.name.StartsWith("$hud_snappoint_top"))
					{
						name = "$hud_snappoint_top $hud_snappoint_center";
					}
					else if (transform.name.StartsWith("$hud_snappoint_bottom") && transform2.name.StartsWith("$hud_snappoint_bottom"))
					{
						name = "$hud_snappoint_bottom $hud_snappoint_center";
					}
					else if ((transform.name.StartsWith("$hud_snappoint_top") && transform2.name.StartsWith("$hud_snappoint_bottom")) || (transform.name.StartsWith("$hud_snappoint_bottom") && transform2.name.StartsWith("$hud_snappoint_top")))
					{
						if (int.TryParse(transform.name.Substring(transform.name.IndexOf(' ')), out var result) && int.TryParse(transform2.name.Substring(transform2.name.IndexOf(' ')), out var result2) && result == result2)
						{
							name = string.Format("{0} {1} {2}", "$hud_snappoint_edge", result, "$hud_snappoint_center");
						}
					}
					else if (transform.name != "_snappoint" && transform2.name != "_snappoint")
					{
						name = "$hud_snappoint_mid " + transform.name + " - " + transform2.name;
					}
					list.Add(new NamedSnapPoint(vector, name));
				}
			}
			list.Add(new NamedSnapPoint(center, "$hud_snappoint_center"));
			return list.ToArray();
		}

		internal static NamedSnapPoint[] GetExtraSnapPointsForRoofTop(List<Transform> snapPoints, string name)
		{
			Vector3 vector = ShapeClassifier.SolveMinimumsOf(snapPoints);
			Vector3 vector2 = ShapeClassifier.SolveMaximumsOf(snapPoints);
			Vector3 vector3 = (vector + vector2) / 2f;
			List<Vector3> list = new List<Vector3>();
			int num = -1;
			foreach (Transform snapPoint in snapPoints)
			{
				for (int i = 0; i < 3; i++)
				{
					float num2 = snapPoint.localPosition[i];
					if (!num2.Equals(vector[i]) && !num2.Equals(vector2[i]))
					{
						if (!num2.Equals(vector3[i]))
						{
							Log.LogError(name + " is not a RoofTop piece");
						}
						if (num == -1)
						{
							num = i;
						}
						else if (num != i)
						{
							Log.LogWarning("Invalid front axis for RoofTop piece: " + name + ", will not add extra snap points.");
							return Array.Empty<NamedSnapPoint>();
						}
						list.Add(snapPoint.localPosition);
					}
				}
			}
			if (list.Count != 2)
			{
				Log.LogError(name + " is not a RoofTop piece");
			}
			Vector3 normalized = (list[1].normalized - list[0].normalized).normalized;
			int num3 = -1;
			for (int j = 0; j < 3; j++)
			{
				if (!normalized[j].Equals(0f))
				{
					if (num3 == -1)
					{
						num3 = j;
					}
					else if (num3 != j)
					{
						Log.LogWarning("Invalid ridge axis for RoofTop piece: " + name + ", will not add extra snap points.");
						return Array.Empty<NamedSnapPoint>();
					}
				}
			}
			int index = 3 - num3 - num;
			Vector3 localPosition = (list[0] + list[1]) / 2f;
			Vector3 vector4 = new Vector3
			{
				[num] = vector[num],
				[num3] = vector3[num3]
			};
			if (list[0][index].Equals(vector2[index]))
			{
				vector4[index] = vector[index];
			}
			else
			{
				vector4[index] = vector2[index];
			}
			Vector3 localPosition2 = vector4;
			localPosition2[num] = vector2[num];
			return new NamedSnapPoint[3]
			{
				new NamedSnapPoint(localPosition, "$hud_snappoint_top $hud_snappoint_center"),
				new NamedSnapPoint(vector4, "$hud_snappoint_mid 1"),
				new NamedSnapPoint(localPosition2, "$hud_snappoint_mid 2")
			};
		}
	}
	internal static class ShapeClassifier
	{
		internal static bool FormsLine(List<Transform> snapPoints)
		{
			if (snapPoints.Count == 2)
			{
				return snapPoints[0].localPosition != snapPoints[1].localPosition;
			}
			return false;
		}

		internal static bool FormsTriangle(List<Transform> snapPoints)
		{
			if (snapPoints.Count == 3)
			{
				return !snapPoints.AreCollinear();
			}
			return false;
		}

		internal static bool FormsRectangle(List<Transform> snapPoints)
		{
			if (snapPoints.Count != 4 || !snapPoints.AreCoplanar())
			{
				return false;
			}
			Vector3 localPosition = snapPoints[0].localPosition;
			Vector3 localPosition2 = snapPoints[1].localPosition;
			Vector3 localPosition3 = snapPoints[2].localPosition;
			Vector3 localPosition4 = snapPoints[3].localPosition;
			float num = Vector3.Distance(localPosition, localPosition2);
			float num2 = Vector3.Distance(localPosition, localPosition3);
			float num3 = Vector3.Distance(localPosition, localPosition4);
			float num4 = Vector3.Distance(localPosition2, localPosition3);
			float num5 = Vector3.Distance(localPosition2, localPosition4);
			float num6 = Vector3.Distance(localPosition3, localPosition4);
			if (num == num6 && num2 == num5)
			{
				return num3 == num4;
			}
			return false;
		}

		internal static bool IsCube(List<Transform> snapPoints)
		{
			if (snapPoints.Count == 8)
			{
				return EverySnapPointLiesOnExtrema(snapPoints);
			}
			return false;
		}

		internal static bool IsCross(List<Transform> snapPoints)
		{
			if (snapPoints.Count != 5)
			{
				return false;
			}
			Vector3 center = snapPoints.GetCenter();
			Vector3 minimums = SolveMinimumsOf(snapPoints);
			Vector3 maximums = SolveMaximumsOf(snapPoints);
			int num = 0;
			int num2 = 0;
			foreach (Transform snapPoint in snapPoints)
			{
				if (!LiesOnExtrema(snapPoint.localPosition, minimums, maximums))
				{
					if (snapPoint.localPosition == center)
					{
						num2++;
					}
				}
				else
				{
					num++;
				}
			}
			if (num == 4)
			{
				return num2 == 1;
			}
			return false;
		}

		internal static bool IsWedge3D(List<Transform> snapPoints)
		{
			if (snapPoints.Count != 6)
			{
				return false;
			}
			Vector3 minimums = SolveMinimumsOf(snapPoints);
			Vector3 maximums = SolveMaximumsOf(snapPoints);
			int num = 0;
			int num2 = 0;
			foreach (Transform snapPoint in snapPoints)
			{
				if (LiesOnExtrema(snapPoint.localPosition, minimums, maximums))
				{
					num++;
				}
				if (LiesOnEdgeMidPoint(snapPoint.localPosition, minimums, maximums))
				{
					num2++;
				}
			}
			if (num == 4)
			{
				return num2 == 2;
			}
			return false;
		}

		private static bool EverySnapPointLiesOnExtrema(List<Transform> snapPoints)
		{
			Vector3 minimums = SolveMinimumsOf(snapPoints);
			Vector3 maximums = SolveMaximumsOf(snapPoints);
			foreach (Transform snapPoint in snapPoints)
			{
				if (!LiesOnExtrema(snapPoint.localPosition, minimums, maximums))
				{
					return false;
				}
			}
			return true;
		}

		internal static Vector3 SolveMinimumsOf(List<Transform> snapPoints)
		{
			float num = float.PositiveInfinity;
			float num2 = float.PositiveInfinity;
			float num3 = float.PositiveInfinity;
			foreach (Transform snapPoint in snapPoints)
			{
				Vector3 localPosition = snapPoint.localPosition;
				num = ((num > localPosition.x) ? localPosition.x : num);
				num2 = ((num2 > localPosition.y) ? localPosition.y : num2);
				num3 = ((num3 > localPosition.z) ? localPosition.z : num3);
			}
			return new Vector3(num, num2, num3);
		}

		internal static Vector3 SolveMaximumsOf(List<Transform> snapPoints)
		{
			float num = float.NegativeInfinity;
			float num2 = float.NegativeInfinity;
			float num3 = float.NegativeInfinity;
			foreach (Transform snapPoint in snapPoints)
			{
				Vector3 localPosition = snapPoint.localPosition;
				num = ((num < localPosition.x) ? localPosition.x : num);
				num2 = ((num2 < localPosition.y) ? localPosition.y : num2);
				num3 = ((num3 < localPosition.z) ? localPosition.z : num3);
			}
			return new Vector3(num, num2, num3);
		}

		private static bool LiesOnExtrema(Vector3 snapPoint, Vector3 minimums, Vector3 maximums)
		{
			if (!snapPoint.x.Equals(minimums.x) && !snapPoint.x.Equals(maximums.x))
			{
				return false;
			}
			if (!snapPoint.y.Equals(minimums.y) && !snapPoint.y.Equals(maximums.y))
			{
				return false;
			}
			if (!snapPoint.z.Equals(minimums.z) && !snapPoint.z.Equals(maximums.z))
			{
				return false;
			}
			return true;
		}

		private static bool LiesOnEdgeMidPoint(Vector3 snapPoint, Vector3 minimums, Vector3 maximums)
		{
			int num = 0;
			if (snapPoint.x.Equals(minimums.x) || snapPoint.x.Equals(maximums.x))
			{
				num++;
			}
			if (snapPoint.y.Equals(minimums.y) || snapPoint.y.Equals(maximums.y))
			{
				num++;
			}
			if (snapPoint.z.Equals(minimums.z) || snapPoint.z.Equals(maximums.z))
			{
				num++;
			}
			if (num != 2)
			{
				return false;
			}
			Vector3 vector = (minimums + maximums) / 2f;
			int num2 = 0;
			if (snapPoint.x.Equals(vector.x))
			{
				num2++;
			}
			if (snapPoint.y.Equals(vector.y))
			{
				num2++;
			}
			if (snapPoint.z.Equals(vector.z))
			{
				num2++;
			}
			if (num2 != 1)
			{
				return false;
			}
			return true;
		}
	}
	[HarmonyPatch(typeof(Piece))]
	internal static class SnapPointManager
	{
		private static readonly Dictionary<string, (int PrefabId, NamedSnapPoint[] Points)> Definitions = new(StringComparer.Ordinal);
		private static readonly Dictionary<Piece, (List<Transform> Custom, Transform[] Generated)> Instances = new();

		internal static void Register(GameObject prefab, NamedSnapPoint[] points)
		{
			if (points.Length > 0) Definitions[prefab.name] = (prefab.GetInstanceID(), points);
		}

		// The static radius query also calls this overload, sometimes several times
		// per piece. Cache misses as well as hits; never scan the world on a toggle.
		[HarmonyPostfix]
		[HarmonyPatch(nameof(Piece.GetSnapPoints), typeof(List<Transform>))]
		private static void AllInOne_AppendSnapPoints(Piece __instance, List<Transform> points)
		{
			if (!PlacementRules.Enabled) return;
			if (!Instances.TryGetValue(__instance, out var extra))
			{
				if (__instance.TryGetComponent<BuildingPieces.SnapPoints.SupplementalPoints>(out var custom))
					extra.Custom = custom.Points;
				// Blueprint tools may query the actual prefab. Never add children there.
				var item = __instance.gameObject;
				if (Definitions.TryGetValue(global::Utils.GetPrefabName(item), out var definition) &&
					item.GetInstanceID() != definition.PrefabId)
				{
					extra.Generated = new Transform[definition.Points.Length];
					for (int i = 0; i < definition.Points.Length; i++)
						extra.Generated[i] = CreatePoint(__instance, definition.Points[i].LocalPosition, definition.Points[i].Name);
				}
				Instances.Add(__instance, extra);
			}
			if (extra.Custom != null) points.AddRange(extra.Custom);
			if (extra.Generated != null) points.AddRange(extra.Generated);
		}

		private static Transform CreatePoint(Piece piece, Vector3 position, string name)
		{
			// Untagged, so an existing ghost cannot leak extra snaps into vanilla
			// even when a rule changes between two queries in the same frame.
			var point = new GameObject(name);
			point.SetActive(false);
			point.transform.SetParent(piece.transform, false);
			point.transform.localPosition = position;
			return point.transform;
		}

		[HarmonyPostfix]
		[HarmonyPatch("OnDestroy")]
		private static void AllInOne_ReleaseSnapPoints(Piece __instance)
		{
			if (Instances.Count != 0) Instances.Remove(__instance);
		}

		internal static void ClearAddedSnapPoints()
		{
			Definitions.Clear();
			foreach (var extra in Instances.Values)
			{
				if (extra.Generated == null) continue;
				foreach (var point in extra.Generated)
					if (point) UnityEngine.Object.Destroy(point.gameObject);
			}
			Instances.Clear();
		}
	}
}
namespace ExtraSnapsMadeEasy.Extensions
{
	internal static class FloatExtensions
	{
		private const float Tolerance = 1E-06f;

		internal static bool Equals(this float x, float y, float eps = 1E-06f)
		{
			float num = Mathf.Abs(x - y);
			if (!(num <= eps))
			{
				return num <= Mathf.Max(Mathf.Abs(x), Mathf.Abs(y)) * eps;
			}
			return true;
		}

		internal static float RoundToNearest(this float x, float precision)
		{
			if ((double)precision == 0.0)
			{
				return x;
			}
			return Mathf.Sign(x) * Mathf.Floor(Mathf.Abs(x) / precision + 0.5f) * precision;
		}
	}
	internal static class ListOfTransformExtensions
	{
		private const float Epsilon = 0.0001f;

		internal static bool AreCoplanar(this List<Transform> transforms)
		{
			if (transforms.Count < 4)
			{
				return true;
			}
			Vector3 localPosition = transforms[0].localPosition;
			Vector3 localPosition2 = transforms[1].localPosition;
			Vector3 lhs = Vector3.Cross(rhs: transforms[2].localPosition - localPosition, lhs: localPosition2 - localPosition);
			for (int i = 3; i < transforms.Count; i++)
			{
				if (Mathf.Abs(Vector3.Dot(lhs, transforms[i].localPosition - localPosition)) > 0.0001f)
				{
					return false;
				}
			}
			return true;
		}

		internal static bool AreCollinear(this List<Transform> transforms)
		{
			int count = transforms.Count;
			if (count < 3)
			{
				return true;
			}
			Vector3 localPosition = transforms[0].localPosition;
			Vector3 lhs = transforms[1].localPosition - localPosition;
			for (int i = 2; i < count; i++)
			{
				Vector3 rhs = transforms[i].localPosition - localPosition;
				if (Vector3.Cross(lhs, rhs).magnitude >= 0.0001f)
				{
					return false;
				}
			}
			return true;
		}

		internal static bool ContainsOriginSnapPoint(this List<Transform> snapPoints)
		{
			for (int i = 0; i < snapPoints.Count; i++)
			{
				if (snapPoints[i].localPosition == Vector3.zero)
				{
					return true;
				}
			}
			return false;
		}

		internal static Vector3 GetCenter(this List<Transform> snapPoints)
		{
			if (snapPoints.Count == 0)
			{
				throw new ArgumentException("Cannot get the center of 0 SnapPoints", "snapPoints");
			}
			Vector3 zero = Vector3.zero;
			foreach (Transform snapPoint in snapPoints)
			{
				zero += snapPoint.transform.localPosition;
			}
			return zero / snapPoints.Count;
		}
	}
	internal static class PrefabExtensions
	{
		private const string SnapPointTag = "snappoint";

		private const string RoofTag = "roof";

		private static readonly string[] TorchNameSubstrings = new string[2] { "torch", "demister" };

		private static readonly string[] TorchChildNames = new string[6] { "FireWarmth", "fx_Torch_Basic", "fx_Torch_Blue", "fx_Torch_Green", "demister_ball", "demister_ball (1)" };

		private static readonly HashSet<string> TorchPrefabNames = new HashSet<string> { "piece_groundtorch", "piece_groundtorch_green", "piece_groundtorch_blue", "piece_groundtorch_mist", "CastleKit_groundtorch_green", "CastleKit_groundtorch_blue", "dverger_demister", "dverger_demister_large" };

		internal static bool IsDemister(this GameObject prefab)
		{
			return prefab.GetComponentInChildren<Demister>(includeInactive: true);
		}

		internal static bool IsTerrainOp(this GameObject prefab)
		{
			return prefab.GetComponent<TerrainOp>();
		}

		internal static bool IsRepairPiece(this GameObject prefab)
		{
			if (prefab.TryGetComponent<Piece>(out var component))
			{
				return component.m_repairPiece;
			}
			return false;
		}

		internal static List<Transform> GetSnapPoints(this GameObject prefab)
		{
			Transform transform = prefab.transform;
			int childCount = transform.childCount;
			List<Transform> list = new List<Transform>(childCount);
			for (int i = 0; i < childCount; i++)
			{
				Transform child = transform.GetChild(i);
				if (child.CompareTag("snappoint"))
				{
					list.Add(child);
				}
			}
			if (prefab.TryGetComponent<BuildingPieces.SnapPoints.SupplementalPoints>(out var custom))
				list.AddRange(custom.Points);
			return list;
		}

		internal static bool HasOriginSnapPoint(this GameObject prefab)
		{
			if (prefab.TryGetComponent<BuildingPieces.SnapPoints.SupplementalPoints>(out var custom))
				foreach (var point in custom.Points)
					if (point.localPosition == Vector3.zero) return true;
			Transform transform = prefab.transform;
			for (int i = 0; i < transform.childCount; i++)
			{
				Transform child = transform.GetChild(i);
				if (child.CompareTag("snappoint") && child.transform.localPosition == Vector3.zero)
				{
					return true;
				}
			}
			return false;
		}

		internal static bool IsFloorBrazier(this GameObject prefab)
		{
			if (prefab.name.Contains("brazier"))
			{
				return !prefab.name.Contains("ceiling");
			}
			return false;
		}

		internal static bool IsCeilingBrazier(this GameObject prefab)
		{
			if (prefab.name.Contains("brazier"))
			{
				return prefab.name.Contains("ceiling");
			}
			return false;
		}

		internal static bool IsTorch(this GameObject prefab, out bool castleKit)
		{
			bool flag = prefab.IsTorch();
			castleKit = flag && prefab.name.ToLower().Contains("castlekit");
			return flag;
		}

		internal static bool IsTorch(this GameObject prefab)
		{
			if (TorchPrefabNames.Contains(prefab.name))
			{
				return true;
			}
			if (!prefab.name.ToLower().ContainsAny(TorchNameSubstrings))
			{
				return false;
			}
			string[] torchChildNames = TorchChildNames;
			foreach (string childName in torchChildNames)
			{
				if ((bool)prefab.FindDeepChild(childName))
				{
					return true;
				}
			}
			return false;
		}

		internal static bool IsRoof(this GameObject prefab)
		{
			Collider[] componentsInChildren = prefab.GetComponentsInChildren<Collider>();
			for (int i = 0; i < componentsInChildren.Length; i++)
			{
				if (componentsInChildren[i].CompareTag("roof"))
				{
					return true;
				}
			}
			return false;
		}
	}
	internal static class SafeInvokeEventExtensions
	{
		public static void SafeInvoke(this Action events)
		{
			if (events == null)
			{
				return;
			}
			Delegate[] invocationList = events.GetInvocationList();
			for (int i = 0; i < invocationList.Length; i++)
			{
				Action action = (Action)invocationList[i];
				try
				{
					action();
				}
				catch (Exception ex)
				{
					Log.LogWarning(string.Format("Exception thrown at event {0} in {1}.{2}:\n{3}", new object[4]
					{
						new StackFrame(1).GetMethod().Name,
						action.Method.DeclaringType.Name,
						action.Method.Name,
						ex
					}));
				}
			}
		}

		public static void SafeInvoke<TArg1>(this Action<TArg1> events, TArg1 arg1)
		{
			if (events == null)
			{
				return;
			}
			Delegate[] invocationList = events.GetInvocationList();
			for (int i = 0; i < invocationList.Length; i++)
			{
				Action<TArg1> action = (Action<TArg1>)invocationList[i];
				try
				{
					action(arg1);
				}
				catch (Exception ex)
				{
					Log.LogWarning(string.Format("Exception thrown at event {0} in {1}.{2}:\n{3}", new object[4]
					{
						new StackFrame(1).GetMethod().Name,
						action.Method.DeclaringType.Name,
						action.Method.Name,
						ex
					}));
				}
			}
		}

		public static void SafeInvoke<TArg1, TArg2>(this Action<TArg1, TArg2> events, TArg1 arg1, TArg2 arg2)
		{
			if (events == null)
			{
				return;
			}
			Delegate[] invocationList = events.GetInvocationList();
			for (int i = 0; i < invocationList.Length; i++)
			{
				Action<TArg1, TArg2> action = (Action<TArg1, TArg2>)invocationList[i];
				try
				{
					action(arg1, arg2);
				}
				catch (Exception ex)
				{
					Log.LogWarning(string.Format("Exception thrown at event {0} in {1}.{2}:\n{3}", new object[4]
					{
						new StackFrame(1).GetMethod().Name,
						action.Method.DeclaringType.Name,
						action.Method.Name,
						ex
					}));
				}
			}
		}

		public static void SafeInvoke<TEventArg>(this EventHandler<TEventArg> events, object sender, TEventArg arg1)
		{
			if (events == null)
			{
				return;
			}
			Delegate[] invocationList = events.GetInvocationList();
			for (int i = 0; i < invocationList.Length; i++)
			{
				EventHandler<TEventArg> eventHandler = (EventHandler<TEventArg>)invocationList[i];
				try
				{
					eventHandler(sender, arg1);
				}
				catch (Exception ex)
				{
					Log.LogWarning(string.Format("Exception thrown at event {0} in {1}.{2}:\n{3}", new object[4]
					{
						new StackFrame(1).GetMethod().Name,
						eventHandler.Method.DeclaringType.Name,
						eventHandler.Method.Name,
						ex
					}));
				}
			}
		}
	}
	internal static class StringExtensions
	{
		internal static bool ContainsAny(this string str, params string[] substrings)
		{
			foreach (string value in substrings)
			{
				if (str.Contains(value))
				{
					return true;
				}
			}
			return false;
		}

		internal static bool EndsWithAny(this string str, params string[] suffixes)
		{
			foreach (string value in suffixes)
			{
				if (str.EndsWith(value))
				{
					return true;
				}
			}
			return false;
		}

		internal static bool StartsWithAny(this string str, params string[] suffixes)
		{
			foreach (string value in suffixes)
			{
				if (str.StartsWith(value))
				{
					return true;
				}
			}
			return false;
		}

		internal static string RemoveSuffix(this string s, string suffix)
		{
			if (s.EndsWith(suffix))
			{
				return s.Substring(0, s.Length - suffix.Length);
			}
			return s;
		}

		internal static string RemovePrefix(this string s, string prefix)
		{
			if (s.StartsWith(prefix))
			{
				return s.Substring(prefix.Length, s.Length - prefix.Length);
			}
			return s;
		}

		internal static string CapitalizeFirstLetter(this string s)
		{
			if (s.Length == 0)
			{
				return s;
			}
			if (s.Length == 1)
			{
				return $"{char.ToUpper(s[0])}";
			}
			return char.ToUpper(s[0]) + s.Substring(1);
		}
	}
	internal static class GameObjectExtensions
	{
		public static Transform FindDeepChild(this GameObject gameObject, string childName, Utils.IterativeSearchType searchType = Utils.IterativeSearchType.BreadthFirst)
		{
			return gameObject.transform.FindDeepChild(childName, searchType);
		}

		public static bool HasAnyComponent(this GameObject gameObject, params Type[] components)
		{
			foreach (Type type in components)
			{
				if ((bool)gameObject.GetComponent(type))
				{
					return true;
				}
			}
			return false;
		}

		public static bool HasAnyComponent(this GameObject gameObject, params string[] componentNames)
		{
			foreach (string type in componentNames)
			{
				if ((bool)gameObject.GetComponent(type))
				{
					return true;
				}
			}
			return false;
		}
	}
	public static class TransformExtensions
	{
		public static Transform FindDeepChild(this Transform transform, string childName, Utils.IterativeSearchType searchType = Utils.IterativeSearchType.BreadthFirst)
		{
			return Utils.FindChild(transform, childName, searchType);
		}
	}
	internal static class Vector3ArrayExtensions
	{
		public static Vector3[] ApplyZIndexFix(this Vector3[] positions)
		{
			Vector3[] array = new Vector3[positions.Length];
			float num = 0f;
			for (int i = 0; i < positions.Length; i++)
			{
				Vector3 vector = positions[i];
				array[i] = new Vector3(vector.x, vector.y, vector.z + num);
				num += 0.0001f;
			}
			return array;
		}
	}
}
namespace ExtraSnapsMadeEasy.API
{
	public static class ExtraSnapsMadeEasyInfo
	{
		public const string PluginGUID = "Searica.Valheim.ExtraSnapsMadeEasy";
	}
	public static class ExtraSnapsMadeEasyAPI
	{
		private delegate TResult TryGetFunc<TInput, out TResult>(out TInput input);

		private const string ReceiverTypeName = "ExtraSnapsMadeEasy.API.APIReceiver";

		private const string ReceiverAssemblyName = "ExtraSnapsMadeEasy";

		private static readonly Type APIReceiver;

		private static readonly List<string> Unbound;

		private static readonly Func<int> getApiVersion;

		private static readonly Func<bool> reInitExtraSnapPoints;

		private static readonly TryGetFunc<Transform, bool> tryGetSelectedSourceSnap;

		private static readonly TryGetFunc<Transform, bool> tryGetSelectedTargetSnap;

		public static bool IsAvailable => APIReceiver != null;

		public static int ReceiverApiVersion
		{
			get
			{
				if (getApiVersion == null)
				{
					return 0;
				}
				return getApiVersion();
			}
		}

		static ExtraSnapsMadeEasyAPI()
		{
			Unbound = new List<string>();
			APIReceiver = FindReceiver();
			if (!(APIReceiver == null))
			{
				getApiVersion = Bind<Func<int>>("GetApiVersion");
				reInitExtraSnapPoints = Bind<Func<bool>>("ReInitExtraSnapPoints");
				tryGetSelectedSourceSnap = Bind<TryGetFunc<Transform, bool>>("TryGetSelectedSourceSnapPoint");
				tryGetSelectedTargetSnap = Bind<TryGetFunc<Transform, bool>>("TryGetSelectedTargetSnapPoint");
			}
		}

		private static Type FindReceiver()
		{
			Type type = null;
			try
			{
				type = Type.GetType("ExtraSnapsMadeEasy.API.APIReceiver, ExtraSnapsMadeEasy", throwOnError: false);
			}
			catch (Exception)
			{
			}
			if (type != null)
			{
				return type;
			}
			Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
			foreach (Assembly assembly in assemblies)
			{
				if (!(assembly.GetName().Name != "ExtraSnapsMadeEasy"))
				{
					type = assembly.GetType("ExtraSnapsMadeEasy.API.APIReceiver", throwOnError: false);
					if (type != null)
					{
						return type;
					}
				}
			}
			return null;
		}

		private static T Bind<T>(string name) where T : class
		{
			MethodInfo method = typeof(T).GetMethod("Invoke");
			ParameterInfo[] parameters = method.GetParameters();
			Type[] array = new Type[parameters.Length];
			for (int i = 0; i < parameters.Length; i++)
			{
				array[i] = parameters[i].ParameterType;
			}
			MethodInfo method2 = APIReceiver.GetMethod(name, BindingFlags.Static | BindingFlags.Public, null, array, null);
			T obj = ((method2 != null && method2.ReturnType == method.ReturnType) ? (Delegate.CreateDelegate(typeof(T), method2, throwOnBindFailure: false) as T) : null);
			if (obj == null)
			{
				Unbound.Add(name);
			}
			return obj;
		}

		public static bool TryReInitExtraSnapPoints()
		{
			if (reInitExtraSnapPoints == null)
			{
				return false;
			}
			return reInitExtraSnapPoints();
		}

		public static bool TryGetSelectedSourceSnapPoint(out Transform snapPoint)
		{
			snapPoint = null;
			if (tryGetSelectedSourceSnap == null)
			{
				return false;
			}
			return tryGetSelectedSourceSnap(out snapPoint);
		}

		public static bool TryGetSelectedTargetSnapPoint(out Transform snapPoint)
		{
			snapPoint = null;
			if (tryGetSelectedTargetSnap == null)
			{
				return false;
			}
			return tryGetSelectedTargetSnap(out snapPoint);
		}
	}
}
namespace AdvancedHeightMap.API
{
	public static class APIReceiver
	{
		internal const int ApiVersion = 1;

		public static int GetApiVersion()
		{
			return 1;
		}

		public static bool ReInitExtraSnapPoints()
		{
			if (!PlacementRules.Enabled || AllInOne.Settings.Dedicated) return false;
			ExtraSnapsAdder.AddExtraSnapPoints("External mod triggered a re-initialization, updating extra snap points", forceUpdate: true);
			return true;
		}

		public static bool TryGetSelectedSourceSnapPoint(out Transform snapPoint)
		{
			if (!PlacementRules.Enabled || (!SnapModeManager.IsManualSnapMode && !SnapModeManager.IsManualPlusSnapMode))
			{
				snapPoint = null;
				return false;
			}
			snapPoint = SnapModeManager.CurrentSourceSnapPoint;
			return snapPoint;
		}

		public static bool TryGetSelectedTargetSnapPoint(out Transform snapPoint)
		{
			if (!PlacementRules.Enabled || (!SnapModeManager.IsManualSnapMode && !SnapModeManager.IsManualPlusSnapMode))
			{
				snapPoint = null;
				return false;
			}
			snapPoint = SnapModeManager.CurrentTargetSnapPoint;
			return snapPoint;
		}
	}
}
