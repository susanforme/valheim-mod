using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

namespace LongshipUpgrades;

public class LongshipUpgrades
{
	[HarmonyPatch(typeof(ZoneSystem), "Start")]
	public static class ZoneSystem_Start_FixCustomizableParts
	{
		[HarmonyPriority(0)]
		private static void Postfix()
		{
			ItemNameTokens.UpdateRegisters();
			RegisterShipMapRpcs();
			LongshipCustomizableParts.OnGlobalStart();
		}
	}

	[HarmonyPatch(typeof(ZoneSystem), "OnDestroy")]
	public static class ZoneSystem_OnDestroy_ClearValues
	{
		[HarmonyPriority(0)]
		private static void Postfix()
		{
			ClearShipMapRuntime();
			LongshipCustomizableParts.OnGlobalDestroy();
		}
	}

	[HarmonyPatch(typeof(Ship))]
	public static class Ship_OnTrigger_IgnoreFireWarmthCollider
	{
		private static readonly Dictionary<Ship, Dictionary<Collider, int>> triggerCounter = new Dictionary<Ship, Dictionary<Collider, int>>();

		private static bool IsHeatActive(Ship ship)
		{
			LongshipCustomizableParts parts;
			return LongshipCustomizableParts.TryGetShipComponent(ship, out parts) && parts.IsHeatActive();
		}

		[HarmonyPostfix]
		[HarmonyPatch("OnEnable")]
		public static void OnEnablePostfix(Ship __instance)
		{
			triggerCounter[__instance] = new Dictionary<Collider, int>();
		}

		[HarmonyPostfix]
		[HarmonyPatch("OnDisable")]
		public static void OnDisablePostfix(Ship __instance)
		{
			triggerCounter.Remove(__instance);
		}

		[HarmonyPrefix]
		[HarmonyPatch("OnTriggerEnter")]
		public static bool OnTriggerEnterPrefix(Ship __instance, Collider collider)
		{
			if (!collider.GetComponent<Character>())
			{
				return true;
			}
			if (!triggerCounter.TryGetValue(__instance, out var value))
			{
				return true;
			}
			if (!value.ContainsKey(collider))
			{
				value[collider] = 1;
				return true;
			}
			value[collider]++;
			return false;
		}

		[HarmonyPrefix]
		[HarmonyPatch("OnTriggerExit")]
		public static bool OnTriggerExitPrefix(Ship __instance, Collider collider)
		{
			if (!collider.GetComponent<Character>())
			{
				return true;
			}
			if (!triggerCounter.TryGetValue(__instance, out var value))
			{
				return true;
			}
			if (!value.TryGetValue(collider, out var value2))
			{
				return true;
			}
			if (value2 == 1)
			{
				value.Remove(collider);
				return true;
			}
			value[collider]--;
			return false;
		}
	}

	public class ShipMapDataEntry
	{
		public int Revision;

		public byte[] Data;

		public int Hash;

		public float LastAccessTime;
	}

	[HarmonyPatch]
	public static class ZDOMan_Load_TrackShipMapZdos
	{
		private static IEnumerable<MethodBase> TargetMethods()
		{
			yield return AccessTools.Method(typeof(ZDOMan), "Load");
			yield return AccessTools.Method(typeof(ZDOMan), "LoadChunks");
		}

		public static void Postfix(ZDOMan __instance)
		{
			RebuildTrackedShipZdos(__instance.m_objectsByID.Values);
		}
	}

	[HarmonyPatch(typeof(ZDOMan), "CreateNewZDO", new Type[]
	{
		typeof(Vector3),
		typeof(int)
	})]
	public static class ZDOMan_CreateNewZDO_TrackShipMapZdos
	{
		public static void Postfix(ZDO __result)
		{
			TrackShipZdo(__result);
		}
	}

	[HarmonyPatch(typeof(ZDOMan), "CreateNewZDO", new Type[]
	{
		typeof(ZDOID),
		typeof(Vector3),
		typeof(int)
	})]
	public static class ZDOMan_CreateNewZDO_WithUid_TrackShipMapZdos
	{
		public static void Postfix(ZDO __result)
		{
			TrackShipZdo(__result);
		}
	}

	[HarmonyPatch(typeof(ZDOMan), "HandleDestroyedZDO")]
	public static class ZDOMan_HandleDestroyedZDO_ClearShipMapStore
	{
		public static void Prefix(ZDOID uid)
		{
			RemoveShipMapData(uid);
		}
	}

	[HarmonyPatch(typeof(ZDO), "Deserialize")]
	public static class ZDO_Deserialize_TrackShipMapData
	{
		public static void Postfix(ZDO __instance)
		{
			TrackShipZdo(__instance);
		}
	}

	[HarmonyPatch(typeof(ZDOMan), "PrepareSave")]
	public static class ZDOMan_PrepareSave_InjectShipMapData
	{
		[HarmonyPriority(800)]
		public static void Prefix(ref ShipMapSaveState __state)
		{
			if (!(ZNet.instance == null) && ZNet.instance.IsServer())
			{
				// Always persist previously stored maps, including while the table is disabled.
				{
					__state = new ShipMapSaveState();
					InjectShipMapDataForSave(__state);
				}
			}
		}

		public static Exception Finalizer(ShipMapSaveState __state, Exception __exception)
		{
			try
			{
				RemoveShipMapSaveInjection(__state);
			}
			catch (Exception ex)
			{
				LogWarning($"Ship map save cleanup failed: {ex}");
				return __exception ?? ex;
			}
			return __exception;
		}
	}

	[HarmonyPatch(typeof(ZDOMan), "Update")]
	public static class ZDOMan_Update_PruneClientShipMapStore
	{
		public static void Prefix()
		{

		}

		public static void Postfix()
		{
			PruneClientShipMapStore();
		}
	}

	[HarmonyPatch(typeof(Ship), "UpdateControlls")]
	public static class Ship_UpdateControlls_SpeedLimitWithoutMast
	{
		public static void Prefix(Ship __instance)
		{
			var view = __instance.m_nview;
			if (!view || !view.IsValid() || !__instance.IsSailUp()) return;
			var data = view.GetZDO();
			if (data.GetPrefab() == LongshipCustomizableParts.prefabInt && data.GetBool(LongshipCustomizableParts.s_mastRemoved))
			{
				__instance.m_speed = Ship.Speed.Slow;
			}
		}
	}

	[HarmonyPatch(typeof(Container), "Awake")]
	public static class Container_Awake_CargoUpgrades
	{
		// Container.Awake can precede Ship.Awake. Resolve the saved capacity before
		// Inventory.Load places items, even when further upgrades have been disabled.
		[HarmonyPriority(Priority.First)]
		public static void Prefix(Container __instance)
		{
			if (!IsControlledComponent(__instance)) return;
			var root = __instance.m_rootObjectOverride;
			var view = root ? root.GetComponent<ZNetView>() : __instance.GetComponent<ZNetView>();
			if (!view || !view.IsValid()) return;
			var record = view.GetZDO();
			bool imported = LongshipCustomizableParts.ImportShip(view);
			bool wide = record.GetBool(LongshipCustomizableParts.s_containerUpgradedLvl1) ||
				(!imported && record.GetBool("ContainerUpgradedLvl1"));
			bool tall = record.GetBool(LongshipCustomizableParts.s_containerUpgradedLvl2) ||
				(!imported && record.GetBool("ContainerUpgradedLvl2"));
			if (wide) __instance.m_width = Math.Max(__instance.m_width, Math.Max(
				record.GetInt("Container.m_width"), AllInOne.Settings.Ready ? containerWidth.Value : 0));
			if (tall) __instance.m_height = Math.Max(__instance.m_height, Math.Max(
				record.GetInt("Container.m_height"), AllInOne.Settings.Ready ? containerHeight.Value : 0));
		}
	}

	[HarmonyPatch(typeof(Ladder), "GetHoverText")]
	public static class Ladder_GetHoverText_BoxClimb
	{
		public static bool Prefix(Ladder __instance, ref string __result)
		{
			if (!IsBoxLadder(__instance))
			{
				return true;
			}
			if (__instance.InUseDistance(Player.m_localPlayer) && !Player.m_localPlayer.IsAttached())
			{
				__result = Localization.instance.Localize(__instance.m_name + "\n[<color=yellow><b>$KEY_Use</b></color>] $lu_box_climb");
			}
			else
			{
				__result = "";
			}
			return false;
		}
	}

	[HarmonyPatch(typeof(Ladder), "Interact")]
	public static class Ladder_Interact_BoxClimb
	{
		public static bool Prefix(Ladder __instance, Humanoid character)
		{
			return !IsBoxLadder(__instance) || !character.IsAttached();
		}

		public static void Postfix(Ladder __instance, Humanoid character, bool hold)
		{
			if (IsBoxLadder(__instance) && !hold && __instance.InUseDistance(character) && !character.IsAttached())
			{
				character.SetMoveDir(__instance.m_targetPos.forward);
				character.UpdateWalking(Time.deltaTime);
			}
		}
	}

	[HarmonyPatch(typeof(MapTable), "OnRead", new Type[]
	{
		typeof(Switch),
		typeof(Humanoid),
		typeof(ItemDrop.ItemData),
		typeof(bool)
	})]
	public static class MapTable_OnRead_TrackCompressionContext
	{
		public static bool Prefix(MapTable __instance, ref bool __state)
		{
			__state = false;
			if (!IsShipMapTable(__instance))
			{
				return true;
			}
			if (!ShipMapsEnabled)
			{
				return false;
			}
			if (IsValidMapTable(__instance))
			{
				InjectShipMapDataIntoZdo(__instance.m_nview.GetZDO());
			}
			s_mapTableDataCompressionFlags.Push(IsValidMapTable(__instance) && __instance.m_nview.GetZDO().GetBool(LongshipCustomizableParts.s_mapDataCompressed));
			__state = true;
			return true;
		}

		public static Exception Finalizer(MapTable __instance, bool __state, Exception __exception)
		{
			if (__state)
			{
				if (s_mapTableWriteDepth == 0 && IsValidMapTable(__instance))
				{
					RemoveShipMapDataFromRuntime(__instance.m_nview.GetZDO().m_uid);
				}
				if (s_mapTableDataCompressionFlags.Count > 0)
				{
					s_mapTableDataCompressionFlags.Pop();
				}
			}
			return __exception;
		}
	}

	[HarmonyPatch(typeof(MapTable), "OnWrite")]
	public static class MapTable_OnWrite_ScaleWriteEffects
	{
		public static bool inCall;

		public static bool Prefix(MapTable __instance, ref bool __state)
		{
			__state = false;
			inCall = IsShipMapTable(__instance) && ShipMapsEnabled;
			if (!IsShipMapTable(__instance))
			{
				return true;
			}
			if (!ShipMapsEnabled)
			{
				return false;
			}
			if (IsValidMapTable(__instance))
			{
				InjectShipMapDataIntoZdo(__instance.m_nview.GetZDO());
			}
			s_mapTableDataCompressionFlags.Push(IsValidMapTable(__instance) && __instance.m_nview.GetZDO().GetBool(LongshipCustomizableParts.s_mapDataCompressed));
			s_mapTableWriteDepth++;
			__state = true;
			return true;
		}

		public static Exception Finalizer(MapTable __instance, bool __state, Exception __exception)
		{
			inCall = false;
			if (__state)
			{
				if (IsValidMapTable(__instance))
				{
					RemoveShipMapDataFromRuntime(__instance.m_nview.GetZDO().m_uid);
				}
				if (s_mapTableDataCompressionFlags.Count > 0)
				{
					s_mapTableDataCompressionFlags.Pop();
				}
				s_mapTableWriteDepth = Math.Max(0, s_mapTableWriteDepth - 1);
			}
			return __exception;
		}
	}

	[HarmonyPatch(typeof(MapTable), "RPC_MapData")]
	public static class MapTable_RPC_MapData_MarkCompressed
	{
		public static bool Prefix(MapTable __instance, ref byte[] __state)
		{
			__state = null;
			if (!IsShipMapTable(__instance))
			{
				return true;
			}
			if (!ShipMapsEnabled)
			{
				return false;
			}
			if (!IsValidMapTable(__instance) || !__instance.m_nview.IsOwner())
			{
				return true;
			}
			ZDO zDO = __instance.m_nview.GetZDO();
			InjectShipMapDataIntoZdo(zDO);
			DetachZdoFields(ZDOExtraData.s_byteArrays, zDO.m_uid);
			if (TryGetShipMapData(zDO.m_uid, out var entry) && entry.Data != null)
			{
				__state = (byte[])entry.Data.Clone();
			}
			return true;
		}

		public static void Postfix(MapTable __instance, byte[] __state)
		{
			if (!ShipMapsEnabled || !IsShipMapTable(__instance) || !IsValidMapTable(__instance) || !__instance.m_nview.IsOwner())
			{
				return;
			}
			ZDO zDO = __instance.m_nview.GetZDO();
			byte[] byteArray = zDO.GetByteArray(ZDOVars.s_data);
			bool flag = ((__state == null) ? (byteArray != null) : (byteArray == null || !StructuralComparisons.StructuralEqualityComparer.Equals(__state, byteArray)));
			int num = Math.Max(zDO.GetInt(s_shipMapDataRevision), GetShipMapRevision(zDO.m_uid));
			if (byteArray != null)
			{
				num = (flag ? Math.Max(1, num + 1) : Math.Max(1, num));
				SetShipMapData(zDO.m_uid, num, byteArray);
				SetShipMapInt(zDO, LongshipCustomizableParts.s_mapDataCompressed, 1);
				SyncShipMapRevision(zDO, num);
				if (ZNet.instance != null && !ZNet.instance.IsServer())
				{
					SubmitShipMapDataToServer(zDO, num, byteArray);
				}
			}
			RemoveShipMapDataFromRuntime(zDO.m_uid);
		}
	}

	[HarmonyPatch(typeof(ZDO), "Serialize")]
	public static class ZDO_Serialize_SkipUnchangedShipMapData
	{
		public struct SerializeState
		{
			public bool Removed;

			public byte[] Data;
		}

		public static void Prefix(ZDO __instance, ref SerializeState __state)
		{
			__state = default(SerializeState);
			if (__instance.GetPrefab() == LongshipCustomizableParts.prefabInt)
			{
				BinarySearchDictionary<int, byte[]> value;
				byte[] value2;
				if (__instance.GetBool(LongshipCustomizableParts.s_mapDataCompressed) && ZDOExtraData.s_byteArrays.TryGetValue(__instance.m_uid, out value) && value.TryGetValue(ZDOVars.s_data, out value2) && value2 != null)
				{
					__state.Data = value2;
					__state.Removed = RemoveShipMapDataFromRuntime(__instance.m_uid);
				}
			}
		}

		public static void Finalizer(ZDO __instance, SerializeState __state)
		{
			if (__state.Removed && IsShipZdo(__instance))
			{
				SetShipMapDataInRuntime(__instance.m_uid, __state.Data);
			}
		}
	}

	[HarmonyPatch(typeof(Minimap), "ReadExploredArray")]
	public static class Minimap_ReadExploredArray_CompressedShipMapData
	{
		public static bool Prefix(Minimap __instance, ZPackage pkg, ref List<bool> __result)
		{
			if (!IsCompressedMapDataContext())
			{
				return true;
			}
			int num = pkg.ReadInt();
			if (num != __instance.m_explored.Length)
			{
				ZLog.LogWarning("Map exploration array size missmatch:" + num + " VS " + __instance.m_explored.Length);
				__result = null;
				return false;
			}
			byte[] array = pkg.ReadByteArray();
			BitArray bitArray = new BitArray(array);
			List<bool> list = new List<bool>(num);
			for (int i = 0; i < num; i++)
			{
				list.Add(i < bitArray.Count && bitArray[i]);
			}
			LogInfo($"Ship map data read: explored payload unpacked {array.Length} -> {num} bytes ({Math.Max(0, num - array.Length)} bytes added)");
			__result = list;
			return false;
		}
	}

	[HarmonyPatch(typeof(Minimap), "GetSharedMapData")]
	public static class Minimap_GetSharedMapData_CompressShipMapData
	{
		public static void Postfix(ref byte[] __result)
		{
			if (s_mapTableWriteDepth == 0)
			{
				return;
			}
			ZPackage zPackage = new ZPackage(__result);
			int num = zPackage.ReadInt();
			int num2 = zPackage.ReadInt();
			bool[] array = new bool[num2];
			for (int i = 0; i < num2; i++)
			{
				array[i] = zPackage.ReadBool();
			}
			BitArray bitArray = new BitArray(array);
			byte[] array2 = new byte[(bitArray.Length - 1) / 8 + 1];
			bitArray.CopyTo(array2, 0);
			LogInfo($"Ship map data write: explored payload compressed {num2} -> {array2.Length} bytes ({Math.Max(0, num2 - array2.Length)} bytes saved)");
			ZPackage zPackage2 = new ZPackage();
			zPackage2.Write(num);
			zPackage2.Write(num2);
			zPackage2.Write(array2);
			if (num >= 2)
			{
				int num3 = zPackage.ReadInt();
				zPackage2.Write(num3);
				for (int j = 0; j < num3; j++)
				{
					long data = zPackage.ReadLong();
					string data2 = zPackage.ReadString();
					Vector3 v = zPackage.ReadVector3();
					int data3 = zPackage.ReadInt();
					bool data4 = zPackage.ReadBool();
					string data5 = ((num >= 3) ? zPackage.ReadString() : string.Empty);
					zPackage2.Write(data);
					zPackage2.Write(data2);
					zPackage2.Write(v);
					zPackage2.Write(data3);
					zPackage2.Write(data4);
					if (num >= 3)
					{
						zPackage2.Write(data5);
					}
				}
			}
			__result = zPackage2.GetArray();
		}
	}

	[HarmonyPatch(typeof(EffectList), "Create")]
	public static class EffectList_Create_ScaleWriteEffects
	{
		public static void Prefix(EffectList __instance, ref float scale, ref bool __state)
		{
			if (MapTable_OnWrite_ScaleWriteEffects.inCall)
			{
				scale = 0.1f;
				if (__instance.HasEffects() && !__instance.m_effectPrefabs[0].m_scale)
				{
					__state = true;
					__instance.m_effectPrefabs[0].m_scale = true;
				}
			}
		}

		public static void Finalizer(EffectList __instance, bool __state)
		{
			if (__state)
			{
				__instance.m_effectPrefabs[0].m_scale = false;
			}
		}
	}

	[HarmonyPatch(typeof(MapTable), "Start")]
	public static class MapTable_Start_PreventStartScript
	{
		[HarmonyPriority(800)]
		public static bool Prefix(MapTable __instance)
		{
			return __instance.name != "maptable" || !IsControlledComponent(__instance);
		}
	}

	public sealed class ShipMapSaveState
	{
		internal readonly List<KeyValuePair<ZDOID, byte[]>> InjectedMaps = new List<KeyValuePair<ZDOID, byte[]>>();

		internal readonly Stopwatch Timer = Stopwatch.StartNew();

		internal bool CleanupCompleted;
	}

	public const string pluginID = "shudnal.LongshipUpgrades";

	public const string pluginName = "Longship Upgrades";

	public const string pluginVersion = "1.0.24";

	private readonly Harmony harmony = new Harmony("shudnal.LongshipUpgrades");

	internal static LongshipUpgrades instance;

	internal static ConfigEntry<bool> loggingEnabled;

	internal static ConfigEntry<bool> onlyCreatorUpgrades;

	internal static ConfigEntry<bool> onlyCreatorStand;

	internal static ConfigEntry<Color> hintStationColor;

	internal static ConfigEntry<Color> hintColor;

	internal static ConfigEntry<Color> hintAmountColor;

	internal static ConfigEntry<Color> hintItemColor;

	internal static ConfigEntry<bool> containerEnabled;

	internal static ConfigEntry<int> containerHeight;

	internal static ConfigEntry<int> containerWidth;

	internal static ConfigEntry<string> containerLvl1Station;

	internal static ConfigEntry<int> containerLvl1StationLvl;

	internal static ConfigEntry<int> containerLvl1StationRange;

	internal static ConfigEntry<string> containerLvl1UpgradeRecipe;

	internal static ConfigEntry<string> containerLvl2Station;

	internal static ConfigEntry<int> containerLvl2StationLvl;

	internal static ConfigEntry<int> containerLvl2StationRange;

	internal static ConfigEntry<string> containerLvl2UpgradeRecipe;

	internal static ConfigEntry<bool> healthEnabled;

	internal static ConfigEntry<int> healthUpgradeLvl1;

	internal static ConfigEntry<int> healthUpgradeLvl2;

	internal static ConfigEntry<bool> ashlandsProtection;

	internal static ConfigEntry<string> healthLvl1Station;

	internal static ConfigEntry<int> healthLvl1StationLvl;

	internal static ConfigEntry<int> healthLvl1StationRange;

	internal static ConfigEntry<string> healthUpgradeRecipe;

	internal static ConfigEntry<string> healthLvl2Station;

	internal static ConfigEntry<int> healthLvl2StationLvl;

	internal static ConfigEntry<int> healthLvl2StationRange;

	internal static ConfigEntry<string> ashlandsUpgradeRecipe;

	internal static ConfigEntry<bool> lanternEnabled;

	internal static ConfigEntry<bool> lanternRemovable;

	internal static ConfigEntry<bool> lanternAutoSwtich;

	internal static ConfigEntry<bool> lanternSwitchable;

	internal static ConfigEntry<Color> lanternLightColor;

	internal static ConfigEntry<string> lanternStation;

	internal static ConfigEntry<int> lanternStationLvl;

	internal static ConfigEntry<int> lanternStationRange;

	internal static ConfigEntry<string> lanternUpgradeRecipe;

	internal static ConfigEntry<bool> turretsEnabled;

	internal static ConfigEntry<string> turretsStation;

	internal static ConfigEntry<int> turretsStationLvl;

	internal static ConfigEntry<int> turretsStationRange;

	internal static ConfigEntry<string> turretsUpgradeRecipe;

	internal static ConfigEntry<bool> itemStandEnabled;

	internal static ConfigEntry<bool> itemStandDisableSpeaking;

	internal static ConfigEntry<string> itemStandTrophyRescale;

	internal static ConfigEntry<bool> itemStandForsakenPower;

	internal static ConfigEntry<bool> mastEnabled;

	internal static ConfigEntry<bool> mastRemovable;

	internal static ConfigEntry<string> mastStation;

	internal static ConfigEntry<int> mastStationLvl;

	internal static ConfigEntry<int> mastStationRange;

	internal static ConfigEntry<string> mastUpgradeRecipe;

	internal static ConfigEntry<bool> tentEnabled;

	internal static ConfigEntry<bool> tentHeat;

	internal static ConfigEntry<bool> tentRemovable;

	internal static ConfigEntry<string> tentStation;

	internal static ConfigEntry<int> tentStationLvl;

	internal static ConfigEntry<int> tentStationRange;

	internal static ConfigEntry<string> tentUpgradeRecipe;

	internal static ConfigEntry<bool> wispEnabled;

	internal static ConfigEntry<string> wispStation;

	internal static ConfigEntry<int> wispStationLvl;

	internal static ConfigEntry<int> wispStationRange;

	internal static ConfigEntry<string> wispUpgradeRecipe;

	internal static ConfigEntry<bool> mapTableEnabled;

	internal static ConfigEntry<string> mapTableStation;

	internal static ConfigEntry<int> mapTableStationLvl;

	internal static ConfigEntry<int> mapTableStationRange;

	internal static ConfigEntry<string> mapTableUpgradeRecipe;

	internal static ConfigEntry<bool> changeHead;

	internal static ConfigEntry<bool> changeShields;

	internal static ConfigEntry<bool> changeTent;

	internal static ConfigEntry<bool> changeSail;

	internal static ConfigEntry<int> maxShields;

	internal static ConfigEntry<int> maxTents;

	internal static ConfigEntry<int> maxSails;

	public static string configDirectory;

	public const string tentsDirectory = "tents";

	public const string sailsDirectory = "sails";

	public const string shieldsDirectory = "shields";

	private const string shipMapRequestRpc = AllInOne.NetworkProtocol.ShipMapRequest;

	private const string shipMapResponseRpc = AllInOne.NetworkProtocol.ShipMapResponse;

	private const string shipMapSubmitRpc = AllInOne.NetworkProtocol.ShipMapSubmit;

	private static readonly Dictionary<ZDOID, ShipMapDataEntry> s_shipMapStore = new Dictionary<ZDOID, ShipMapDataEntry>();

	private static readonly HashSet<ZDOID> s_trackedShipZdos = new HashSet<ZDOID>();

	private static bool s_shipMapRpcsRegistered = false;

	private static float s_nextClientShipMapPruneTime = 0f;

	private static readonly Stack<bool> s_mapTableDataCompressionFlags = new Stack<bool>();

	private static int s_mapTableWriteDepth = 0;

	private static readonly int s_shipMapDataRevision = (AllInOne.SaveKeys.ShipPrefix + "ShipMapDataRevision").GetStableHashCode();

	internal static bool ShipMapsEnabled => mapTableEnabled == null || mapTableEnabled.Value;

	internal void Initialize()
	{
		instance = this;
		ConfigInit();
		configDirectory = Path.Combine(Paths.ConfigPath, "AllInOne", "LongshipUpgrades");
		if (!Directory.Exists(configDirectory))
		{
			var legacy = Path.Combine(Paths.ConfigPath, "shudnal.LongshipUpgrades");
			foreach (var folder in new[] { "", "tents", "sails", "shields" })
			{
				var old = Path.Combine(legacy, folder);
				if (!Directory.Exists(old)) continue;
				foreach (string image in Directory.EnumerateFiles(old, "*.png"))
				{
					var target = Directory.CreateDirectory(Path.Combine(configDirectory, folder));
					File.Copy(image, Path.Combine(target.FullName, Path.GetFileName(image)), false);
				}
			}
		}
		Game.isModded = true;
		LoadTextures();
	}

	public void ConfigInit()
	{
		loggingEnabled = config("General", "Logging enabled", defaultValue: false, string.Empty, synchronizedSetting: false);
		onlyCreatorUpgrades = serverConfig("General", "Only creator can upgrade ship", defaultValue: true, string.Empty);
		onlyCreatorStand = serverConfig("General", "Only creator can change trophy", defaultValue: true, string.Empty);
		hintStationColor = config("Hint", "Station color", new Color(0.75f, 1f, 0.75f, 1f), string.Empty, synchronizedSetting: false);
		hintColor = config("Hint", "Hint color", new Color(0.678f, 0.847f, 0.902f, 1f), string.Empty, synchronizedSetting: false);
		hintAmountColor = config("Hint", "Entry amount color", Color.yellow, string.Empty, synchronizedSetting: false);
		hintItemColor = config("Hint", "Entry item name color", new Color(0.85f, 0.85f, 0.85f, 1f), string.Empty, synchronizedSetting: false);
		containerEnabled = serverConfig("Container", "Enable upgrades", defaultValue: true, string.Empty);
		containerWidth = serverConfig("Container", "Upgrade - Lvl 1 - Container Width", 7, string.Empty);
		containerLvl1Station = serverConfig("Container", "Upgrade - Lvl 1 - Station name", "$piece_workbench", string.Empty);
		containerLvl1StationLvl = serverConfig("Container", "Upgrade - Lvl 1 - Station level", 4, string.Empty);
		containerLvl1StationRange = serverConfig("Container", "Upgrade - Lvl 1 - Station range", 100, string.Empty);
		containerLvl1UpgradeRecipe = serverConfig("Container", "Upgrade - Lvl 1 - Recipe", "ElderBark:20,Silver:5,Obsidian:10", string.Empty);
		containerHeight = serverConfig("Container", "Upgrade - Lvl 2 - Container Height", 4, string.Empty);
		containerLvl2Station = serverConfig("Container", "Upgrade - Lvl 2 - Station name", "$piece_artisanstation", string.Empty);
		containerLvl2StationLvl = serverConfig("Container", "Upgrade - Lvl 2 - Station level", 1, string.Empty);
		containerLvl2StationRange = serverConfig("Container", "Upgrade - Lvl 2 - Station range", 100, string.Empty);
		containerLvl2UpgradeRecipe = serverConfig("Container", "Upgrade - Lvl 2 - Recipe", "BlackMetal:20,YggdrasilWood:20,FineWood:20", string.Empty);
		healthEnabled = serverConfig("Hull", "Enable upgrades", defaultValue: true, string.Empty);
		healthUpgradeLvl1 = serverConfig("Hull", "Upgrade - Lvl 1 - Health", 1500, string.Empty);
		healthLvl1Station = serverConfig("Hull", "Upgrade - Lvl 1 - Station name", "$piece_forge", string.Empty);
		healthLvl1StationLvl = serverConfig("Hull", "Upgrade - Lvl 1 - Station level", 7, string.Empty);
		healthLvl1StationRange = serverConfig("Hull", "Upgrade - Lvl 1 - Station range", 100, string.Empty);
		healthUpgradeRecipe = serverConfig("Hull", "Upgrade - Lvl 1 - Recipe", "FineWood:20,BlackMetal:10,Raspberry:2,Blueberries:2,Coal:2", string.Empty);
		healthUpgradeLvl2 = serverConfig("Hull", "Upgrade - Lvl 2 - Health", 2000, string.Empty);
		ashlandsProtection = serverConfig("Hull", "Upgrade - Lvl 2 - Ashlands protection", defaultValue: true, string.Empty);
		healthLvl2Station = serverConfig("Hull", "Upgrade - Lvl 2 - Station name", "$piece_blackforge", string.Empty);
		healthLvl2StationLvl = serverConfig("Hull", "Upgrade - Lvl 2 - Station level", 3, string.Empty);
		healthLvl2StationRange = serverConfig("Hull", "Upgrade - Lvl 2 - Station range", 100, string.Empty);
		ashlandsUpgradeRecipe = serverConfig("Hull", "Upgrade - Lvl 2 - Recipe", "CeramicPlate:20,Tar:20,YggdrasilWood:20,IronNails:50", string.Empty);
		lanternEnabled = serverConfig("Lantern", "Enable upgrades", defaultValue: true, string.Empty);
		lanternRemovable = serverConfig("Lantern", "Make removable", defaultValue: true, string.Empty);
		lanternAutoSwtich = serverConfig("Lantern", "Light auto enabled and disabled", defaultValue: true, string.Empty);
		lanternSwitchable = serverConfig("Lantern", "Light switch enabled", defaultValue: true, string.Empty);
		lanternLightColor = config("Lantern", "Light color", new Color(0.96f, 0.78f, 0.68f, 1f), string.Empty);
		lanternUpgradeRecipe = serverConfig("Lantern", "Recipe", "SurtlingCore:3,BronzeNails:10,FineWood:6,Chain:1", string.Empty);
		lanternStation = serverConfig("Lantern", "Station name", "$piece_forge", string.Empty);
		lanternStationLvl = serverConfig("Lantern", "Station level", 4, string.Empty);
		lanternStationRange = serverConfig("Lantern", "Station range", 100, string.Empty);
		mastEnabled = serverConfig("Mast", "Enable upgrades", defaultValue: true, string.Empty);
		mastRemovable = serverConfig("Mast", "Make removable", defaultValue: true, string.Empty);
		mastUpgradeRecipe = serverConfig("Mast", "Recipe", "RoundLog:2,IronNails:10,FineWood:4,Raspberry:2,Blueberries:2,Coal:2", string.Empty);
		mastStation = serverConfig("Mast", "Station name", "$piece_workbench", string.Empty);
		mastStationLvl = serverConfig("Mast", "Station level", 4, string.Empty);
		mastStationRange = serverConfig("Mast", "Station range", 100, string.Empty);
		tentEnabled = serverConfig("Tent", "Enable upgrades", defaultValue: true, string.Empty);
		tentHeat = serverConfig("Tent", "Heat enabled", defaultValue: true, string.Empty);
		tentRemovable = serverConfig("Tent", "Make removable", defaultValue: true, string.Empty);
		tentUpgradeRecipe = serverConfig("Tent", "Recipe", "JuteRed:2,LoxPelt:2,LinenThread:6,RoundLog:2", string.Empty);
		tentStation = serverConfig("Tent", "Station name", "$piece_workbench", string.Empty);
		tentStationLvl = serverConfig("Tent", "Station level", 4, string.Empty);
		tentStationRange = serverConfig("Tent", "Station range", 100, string.Empty);
		wispEnabled = serverConfig("Wisp torch", "Enable upgrades", defaultValue: true, string.Empty);
		wispUpgradeRecipe = serverConfig("Wisp torch", "Recipe", "YggdrasilWood:10,Wisp:5,Eitr:5", string.Empty);
		wispStation = serverConfig("Wisp torch", "Station name", "$piece_magetable", string.Empty);
		wispStationLvl = serverConfig("Wisp torch", "Station level", 1, string.Empty);
		wispStationRange = serverConfig("Wisp torch", "Station range", 100, string.Empty);
		turretsEnabled = serverConfig("Turrets", "Enable upgrades", defaultValue: true, string.Empty);
		turretsUpgradeRecipe = serverConfig("Turrets", "Recipe", "BlackMetal:15,YggdrasilWood:15,MechanicalSpring:5", string.Empty);
		turretsStation = serverConfig("Turrets", "Station name", "$piece_artisanstation", string.Empty);
		turretsStationLvl = serverConfig("Turrets", "Station level", 1, string.Empty);
		turretsStationRange = serverConfig("Turrets", "Station range", 100, string.Empty);
		itemStandEnabled = serverConfig("Item stand", "Enabled", defaultValue: true, string.Empty);
		itemStandDisableSpeaking = config("Item stand", "Trophy speaking disabled", defaultValue: false, string.Empty);
		itemStandTrophyRescale = config("Item stand", "Trophy rescale", "TrophyBonemass:0,7;TrophyBonemawSerpent:0,7;TrophySeekerQueen:0,7;TrophyGoblinKing:0,7", string.Empty);
		itemStandForsakenPower = serverConfig("Item stand", "Forsaken power enabled", defaultValue: true, string.Empty);
		mapTableEnabled = serverConfig("Map table", "Enable upgrades", defaultValue: true, string.Empty);
		mapTableUpgradeRecipe = serverConfig("Map table", "Recipe", "FineWood:10,Bronze:2,LeatherScraps:5,Raspberry:4", string.Empty);
		mapTableStation = serverConfig("Map table", "Station name", "$piece_forge", string.Empty);
		mapTableStationLvl = serverConfig("Map table", "Station level", 3, string.Empty);
		mapTableStationRange = serverConfig("Map table", "Station range", 100, string.Empty);
		changeHead = serverConfig("Style", "Change heads", defaultValue: true, string.Empty);
		changeShields = serverConfig("Style", "Change shields color", defaultValue: true, string.Empty);
		changeTent = serverConfig("Style", "Change tent color", defaultValue: true, string.Empty);
		changeSail = serverConfig("Style", "Change sail color", defaultValue: true, string.Empty);
		maxShields = serverConfig("Style", "Max shields amount", 0, string.Empty);
		maxTents = serverConfig("Style", "Max tents amount", 0, string.Empty);
		maxSails = serverConfig("Style", "Max sails amount", 0, string.Empty);
	}

	internal void Shutdown()
	{
		PrefabAudio.Clear();
		instance = null;
		harmony?.UnpatchSelf();
	}

	public static void LogInfo(object data)
	{
		if (loggingEnabled.Value)
		{
			AllInOne.AllInOnePlugin.Log.LogInfo(data);
		}
	}

	public static void LogWarning(object data)
	{
		AllInOne.AllInOnePlugin.Log.LogWarning(data);
	}

	private ConfigEntry<T> config<T>(string group, string name, T defaultValue, ConfigDescription description, bool synchronizedSetting = true)
	{
		return AllInOne.ExtensionSettings.Bind("LongshipUpgrades", group, name, defaultValue, description.AcceptableValues, !synchronizedSetting);
	}

	private ConfigEntry<T> config<T>(string group, string name, T defaultValue, string description, bool synchronizedSetting = true)
	{
		return config(group, name, defaultValue, new ConfigDescription(string.Empty, null), synchronizedSetting);
	}

	private ConfigEntry<T> serverConfig<T>(string group, string name, T defaultValue, ConfigDescription description)
	{
		return AllInOne.ExtensionSettings.Bind("LongshipUpgrades", group, name, defaultValue, description.AcceptableValues);
	}

	private ConfigEntry<T> serverConfig<T>(string group, string name, T defaultValue, string description)
	{
		return serverConfig(group, name, defaultValue, new ConfigDescription(string.Empty, null));
	}

	private void LoadTextures()
	{
		LoadTexture("ashlands_hull.png", ref LongshipCustomizableParts.s_ashlandsHull);
		LoadTexture("ashlands_hull_damaged.png", ref LongshipCustomizableParts.s_ashlandsHullDamaged);
		Directory.CreateDirectory(configDirectory);
		string path = Path.Combine(configDirectory, "sail_original.png");
		string path2 = Path.Combine(configDirectory, "tent_original.png");
		string path3 = Path.Combine(configDirectory, "shields_original.png");
		if (!File.Exists(path) || !File.Exists(path2) || !File.Exists(path3))
		{
			if (!File.Exists(path)) File.WriteAllBytes(path, GetEmbeddedFileData("sail_original.png"));
			if (!File.Exists(path2)) File.WriteAllBytes(path2, GetEmbeddedFileData("tent_original.png"));
			if (!File.Exists(path3)) File.WriteAllBytes(path3, GetEmbeddedFileData("shields_original.png"));
		}
		string text = Path.Combine(configDirectory, "tents");
		if (!Directory.Exists(text))
		{
			Directory.CreateDirectory(text);
			File.WriteAllBytes(Path.Combine(text, "tent_01.png"), GetEmbeddedFileData("tent_01.png"));
			File.WriteAllBytes(Path.Combine(text, "tent_02.png"), GetEmbeddedFileData("tent_02.png"));
			File.WriteAllBytes(Path.Combine(text, "tent_03.png"), GetEmbeddedFileData("tent_03.png"));
			File.WriteAllBytes(Path.Combine(text, "tent_04.png"), GetEmbeddedFileData("tent_04.png"));
			File.WriteAllBytes(Path.Combine(text, "tent_05.png"), GetEmbeddedFileData("tent_05.png"));
		}
		string text2 = Path.Combine(configDirectory, "sails");
		if (!Directory.Exists(text2))
		{
			Directory.CreateDirectory(text2);
			File.WriteAllBytes(Path.Combine(text2, "sail_01.png"), GetEmbeddedFileData("sail_01.png"));
			File.WriteAllBytes(Path.Combine(text2, "sail_02.png"), GetEmbeddedFileData("sail_02.png"));
			File.WriteAllBytes(Path.Combine(text2, "sail_03.png"), GetEmbeddedFileData("sail_03.png"));
			File.WriteAllBytes(Path.Combine(text2, "sail_04.png"), GetEmbeddedFileData("sail_04.png"));
			File.WriteAllBytes(Path.Combine(text2, "sail_05.png"), GetEmbeddedFileData("sail_05.png"));
		}
		string text3 = Path.Combine(configDirectory, "shields");
		if (!Directory.Exists(text3))
		{
			Directory.CreateDirectory(text3);
			File.WriteAllBytes(Path.Combine(text3, "shields_01.png"), GetEmbeddedFileData("shields_01.png"));
		}
		foreach (FileInfo item in from file in new DirectoryInfo(text).EnumerateFiles()
			orderby file.Name
			select file)
		{
			LongshipCustomizableParts.AddCustomTent(Path.Combine("tents", item.Name));
		}
		foreach (FileInfo item2 in from file in new DirectoryInfo(text2).EnumerateFiles()
			orderby file.Name
			select file)
		{
			LongshipCustomizableParts.AddCustomSail(Path.Combine("sails", item2.Name));
		}
		foreach (FileInfo item3 in from file in new DirectoryInfo(text3).EnumerateFiles()
			orderby file.Name
			select file)
		{
			LongshipCustomizableParts.AddCustomShields(Path.Combine("shields", item3.Name));
		}
	}

	internal static void LoadIcon(string filename, ref Sprite icon)
	{
		Texture2D tex = new Texture2D(2, 2);
		if (LoadTexture(filename, ref tex))
		{
			icon = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), Vector2.zero);
		}
	}

	internal static bool LoadTextureFromConfigDirectory(string filename, ref Texture2D tex)
	{
		string path = Path.Combine(configDirectory, filename);
		if (!File.Exists(path))
		{
			return false;
		}
		LogInfo("Loaded image from config folder: " + filename);
		return AllInOne.UiImages.LoadImage(tex, File.ReadAllBytes(path));
	}

	internal static bool LoadTexture(string filename, ref Texture2D tex)
	{
		if (LoadTextureFromConfigDirectory(filename, ref tex))
		{
			return true;
		}
		tex.name = Path.GetFileNameWithoutExtension(filename);
		return AllInOne.UiImages.LoadImage(tex, GetEmbeddedFileData(filename));
	}

	internal static byte[] GetEmbeddedFileData(string filename)
	{
		Assembly executingAssembly = Assembly.GetExecutingAssembly();
		string text = "LongshipUpgrades.Assets." + filename;
		Stream manifestResourceStream = executingAssembly.GetManifestResourceStream(text);
		byte[] array = new byte[manifestResourceStream.Length];
		manifestResourceStream.Read(array, 0, array.Length);
		return array;
	}

	internal static Piece.Requirement[] ParseRequirements(string recipe)
	{
		List<Piece.Requirement> list = new List<Piece.Requirement>();
		string[] array = recipe.Split(new char[1] { ',' }, StringSplitOptions.RemoveEmptyEntries);
		foreach (string text in array)
		{
			string[] array2 = text.Split(new char[1] { ':' }, StringSplitOptions.RemoveEmptyEntries);
			if (array2.Length == 2 && int.TryParse(array2[1].Trim(), out var result) && result > 0)
			{
				string text2 = array2[0].Trim();
				if (!ItemNameTokens.TryGetItemPrefab(text2, out var prefab) || !prefab.TryGetComponent<ItemDrop>(out var component))
				{
					LogWarning("Upgrade recipe item '" + text2 + "' was not found.");
					continue;
				}
				list.Add(new Piece.Requirement
				{
					m_amount = result,
					m_resItem = component,
					m_recover = true
				});
			}
		}
		return list.ToArray();
	}

	private static bool IsControlledComponent(Component component)
	{
		return Utils.GetPrefabName(component.transform.root.gameObject) == "VikingShip";
	}

	private static int GetShipMapHash(byte[] data)
	{
		if (data == null)
		{
			return 0;
		}
		int num = 17;
		for (int i = 0; i < data.Length; i++)
		{
			num = num * 31 + data[i];
		}
		return num;
	}

	private static bool IsShipZdo(ZDO zdo)
	{
		return zdo != null && zdo.GetPrefab() == LongshipCustomizableParts.prefabInt;
	}

	private static bool IsShipZdo(ZDOID id)
	{
		return ZDOMan.instance != null && IsShipZdo(ZDOMan.instance.GetZDO(id));
	}

	public static bool IsValidMapTable(MapTable mapTable)
	{
		return (bool)mapTable.m_nview && mapTable.m_nview.IsValid();
	}

	internal static void RegisterShipMapRpcs()
	{
		if (!s_shipMapRpcsRegistered && ZRoutedRpc.instance != null)
		{
			ZRoutedRpc.instance.Register<ZPackage>(AllInOne.NetworkProtocol.ShipMapRequest, RPC_RequestShipMapData);
			ZRoutedRpc.instance.Register<ZPackage>(AllInOne.NetworkProtocol.ShipMapResponse, RPC_ShipMapDataResponse);
			ZRoutedRpc.instance.Register<ZPackage>(AllInOne.NetworkProtocol.ShipMapSubmit, RPC_SubmitShipMapData);
			s_shipMapRpcsRegistered = true;
		}
	}

	internal static bool TryGetShipMapData(ZDOID id, out ShipMapDataEntry entry)
	{
		if (ShipMapsEnabled && s_shipMapStore.TryGetValue(id, out entry) && entry != null && entry.Data != null)
		{
			entry.LastAccessTime = Time.time;
			return true;
		}
		entry = null;
		return false;
	}

	internal static int GetShipMapRevision(ZDOID id)
	{
		ShipMapDataEntry value;
		return (ShipMapsEnabled && s_shipMapStore.TryGetValue(id, out value)) ? value.Revision : 0;
	}

	internal static int SyncShipMapRevision(ZDO zdo, int? preferredRevision = null)
	{
		if (!ShipMapsEnabled || !IsShipZdo(zdo))
		{
			return 0;
		}
		int num = preferredRevision ?? Math.Max(zdo.GetInt(s_shipMapDataRevision), GetShipMapRevision(zdo.m_uid));
		if (num <= 0)
		{
			num = 1;
		}
		SetShipMapInt(zdo, s_shipMapDataRevision, num);
		if (s_shipMapStore.TryGetValue(zdo.m_uid, out var value))
		{
			value.Revision = Math.Max(value.Revision, num);
		}
		return num;
	}

	private static bool RemoveShipMapDataFromRuntime(ZDOID id)
	{
		return RemoveDetachedZdoField(ZDOExtraData.s_byteArrays, id, ZDOVars.s_data);
	}

	internal static bool InjectShipMapDataIntoZdo(ZDO zdo)
	{
		if (!ShipMapsEnabled || !IsShipZdo(zdo) || !TryGetShipMapData(zdo.m_uid, out var entry))
		{
			return false;
		}
		SetShipMapDataInRuntime(zdo.m_uid, entry.Data);
		return true;
	}

	internal static bool ExtractShipMapDataFromZdo(ZDO zdo, bool removeFromRuntime = true)
	{
		if (!IsShipZdo(zdo))
		{
			return false;
		}
		if (!ShipMapsEnabled)
		{

			return false;
		}
		byte[] byteArray = zdo.GetByteArray(ZDOVars.s_data);
		if (byteArray == null)
		{
			return false;
		}
		int saved = zdo.GetInt(s_shipMapDataRevision);
		if (saved <= 0 && !zdo.GetBool(LongshipCustomizableParts.importedKey)) saved = zdo.GetInt("ShipMapDataRevision");
		int revision = SyncShipMapRevision(zdo, Math.Max(saved, GetShipMapRevision(zdo.m_uid)));
		SetShipMapData(zdo.m_uid, revision, byteArray);
		if (removeFromRuntime)
		{
			RemoveShipMapDataFromRuntime(zdo.m_uid);
		}
		return true;
	}

	internal static bool SetShipMapData(ZDOID id, int revision, byte[] data)
	{
		if (!ShipMapsEnabled || data == null || revision <= 0)
		{
			return false;
		}
		if (s_shipMapStore.TryGetValue(id, out var value) && revision < value.Revision)
		{
			return false;
		}
		byte[] array = (byte[])data.Clone();
		int shipMapHash = GetShipMapHash(array);
		if (s_shipMapStore.TryGetValue(id, out var value2))
		{
			if (revision < value2.Revision)
			{
				return false;
			}
			if (revision == value2.Revision && value2.Hash == shipMapHash && StructuralComparisons.StructuralEqualityComparer.Equals(value2.Data, array))
			{
				value2.LastAccessTime = Time.time;
				return false;
			}
			value2.Revision = revision;
			value2.Data = array;
			value2.Hash = shipMapHash;
			value2.LastAccessTime = Time.time;
			return true;
		}
		s_shipMapStore[id] = new ShipMapDataEntry
		{
			Revision = revision,
			Data = array,
			Hash = shipMapHash,
			LastAccessTime = Time.time
		};
		return true;
	}

	internal static void RemoveShipMapData(ZDOID id)
	{
		s_trackedShipZdos.Remove(id);
		s_shipMapStore.Remove(id);
		RemoveShipMapDataFromRuntime(id);
	}

	internal static void ClearShipMapRuntime()
	{
		s_shipMapStore.Clear();
		s_trackedShipZdos.Clear();
		s_shipMapRpcsRegistered = false;
		s_nextClientShipMapPruneTime = 0f;
	}

	internal static void TrackShipZdo(ZDO zdo, bool extractFromRuntime = true)
	{
		if (IsShipZdo(zdo))
		{
			s_trackedShipZdos.Add(zdo.m_uid);
			if (extractFromRuntime)
			{
				ExtractShipMapDataFromZdo(zdo);
			}
		}
	}

	internal static void RebuildTrackedShipZdos(IEnumerable<ZDO> zdos)
	{
		s_trackedShipZdos.Clear();
		foreach (ZDO zdo in zdos)
		{
			TrackShipZdo(zdo);
		}
	}

	internal static bool RequestShipMapDataFromServer(ZDO zdo, int currentRevision)
	{
		if (!ShipMapsEnabled || !IsShipZdo(zdo) || !zdo.IsValid() || currentRevision <= 0 || ZRoutedRpc.instance == null || ZNet.instance == null || ZNet.instance.IsServer())
		{
			return false;
		}
		ZPackage zPackage = new ZPackage();
		zPackage.Write(zdo.m_uid);
		zPackage.Write(currentRevision);
		ZRoutedRpc.instance.InvokeRoutedRPC(AllInOne.NetworkProtocol.ShipMapRequest, zPackage);
		LogInfo($"Ship map data requested for {zdo}");
		return true;
	}

	private static void SubmitShipMapDataToServer(ZDO zdo, int revision, byte[] data)
	{
		if (ShipMapsEnabled && IsShipZdo(zdo) && revision > 0 && data != null && ZRoutedRpc.instance != null && (!(ZNet.instance != null) || !ZNet.instance.IsServer()))
		{
			ZPackage zPackage = new ZPackage();
			zPackage.Write(zdo.m_uid);
			zPackage.Write(revision);
			zPackage.Write(data);
			ZRoutedRpc.instance.InvokeRoutedRPC(AllInOne.NetworkProtocol.ShipMapSubmit, zPackage);
			LogInfo($"Ship map data submitted to server for {zdo}");
		}
	}

	private static void PruneClientShipMapStore()
	{
		if (ZNet.instance == null || ZNet.instance.IsServer() || ZDOMan.instance == null || Time.time < s_nextClientShipMapPruneTime)
		{
			return;
		}
		s_nextClientShipMapPruneTime = Time.time + 10f;
		foreach (ZDOID item in s_shipMapStore.Keys.ToList())
		{
			if (ZDOMan.instance.GetZDO(item) == null)
			{
				RemoveShipMapData(item);
			}
		}
	}

	private static void RPC_RequestShipMapData(long sender, ZPackage pkg)
	{
		if (ShipMapsEnabled && !(ZNet.instance == null) && ZNet.instance.IsServer() && pkg != null)
		{
			ZDOID zDOID = pkg.ReadZDOID();
			int num = pkg.ReadInt();
			if (IsShipZdo(zDOID) && num > 0 && TryGetShipMapData(zDOID, out var entry) && entry.Revision >= num)
			{
				ZPackage zPackage = new ZPackage();
				zPackage.Write(zDOID);
				zPackage.Write(entry.Revision);
				zPackage.Write(entry.Data);
				ZRoutedRpc.instance.InvokeRoutedRPC(sender, AllInOne.NetworkProtocol.ShipMapResponse, zPackage);
				LogInfo($"Ship map data for {zDOID} sent to {sender}");
			}
		}
	}

	private static void RPC_ShipMapDataResponse(long sender, ZPackage pkg)
	{
		if (!ShipMapsEnabled || ZNet.instance == null || ZNet.instance.IsServer() || pkg == null || ZNet.instance.GetServerPeer()?.m_uid != sender || pkg.Size() > 4194304)
		{
			return;
		}
		ZDOID zDOID = pkg.ReadZDOID();
		int num = pkg.ReadInt();
		ZDO zDO = ZDOMan.instance?.GetZDO(zDOID);
		if (IsShipZdo(zDO) && zDO.GetBool(LongshipCustomizableParts.s_mapDataCompressed) && num > GetShipMapRevision(zDOID))
		{
			byte[] array = pkg.ReadByteArray();
			if (array != null)
			{
				SetShipMapData(zDOID, num, array);
				LogInfo($"Ship map data response for {zDOID} from {sender}");
			}
		}
	}

	private static void RPC_SubmitShipMapData(long sender, ZPackage pkg)
	{
		if (!ShipMapsEnabled || ZNet.instance == null || !ZNet.instance.IsServer() || pkg == null)
		{
			return;
		}
		ZDOID zDOID = pkg.ReadZDOID();
		int num = pkg.ReadInt();
		ZDO zDO = ZDOMan.instance?.GetZDO(zDOID);
		if (zDO == null || !IsShipZdo(zDO) || zDO.GetOwner() != sender || pkg.Size() > 4194304 || num <= 0 || num < GetShipMapRevision(zDOID))
		{
			return;
		}
		byte[] array = pkg.ReadByteArray();
		if (array != null && SetShipMapData(zDOID, num, array))
		{
			if (zDO != null)
			{
				SetShipMapInt(zDO, LongshipCustomizableParts.s_mapDataCompressed, 1);
				SyncShipMapRevision(zDO, num);
				ZDOMan.instance.SetDirtySector(zDO);
				RemoveShipMapDataFromRuntime(zDOID);
			}
			LogInfo($"Ship map data for {zDOID} submitted from {sender}");
		}
	}

	private static bool IsBoxLadder(Ladder ladder)
	{
		return ladder.m_name == "$lu_box_name";
	}

	private static bool IsShipMapTable(MapTable mapTable)
	{
		return mapTable.name == "maptable" && IsControlledComponent(mapTable);
	}

	private static bool IsCompressedMapDataContext()
	{
		return s_mapTableDataCompressionFlags.Count > 0 && s_mapTableDataCompressionFlags.Peek();
	}

	public static void FixMeshRendererProperties(MeshRenderer renderer)
	{
		renderer.sharedMaterial = DeepCopyMaterial(renderer.sharedMaterial);
		MeshFilter component = renderer.GetComponent<MeshFilter>();
		if ((object)component != null)
		{
			FixSharedMesh(component);
		}
	}

	private static Texture2D CopyTexture(Texture2D source)
	{
		if (source == null)
		{
			return null;
		}
		Texture2D texture2D = new Texture2D(source.width, source.height, TextureFormat.RGBA32, source.mipmapCount > 1);
		RenderTexture temporary = RenderTexture.GetTemporary(source.width, source.height, 0, RenderTextureFormat.Default, RenderTextureReadWrite.Default);
		try
		{
			Graphics.Blit(source, temporary);
			RenderTexture.active = temporary;
			texture2D.ReadPixels(new Rect(0f, 0f, source.width, source.height), 0, 0);
			texture2D.Apply(updateMipmaps: true, makeNoLongerReadable: true);
			texture2D.filterMode = source.filterMode;
		}
		finally
		{
			RenderTexture.active = null;
			RenderTexture.ReleaseTemporary(temporary);
		}
		return texture2D;
	}

	private static Material DeepCopyMaterial(Material original)
	{
		Material material = new Material(original.shader);
		material.CopyPropertiesFromMaterial(original);
		string[] texturePropertyNames = original.GetTexturePropertyNames();
		foreach (string propertyName in texturePropertyNames)
		{
			CopyTextureIfExists(original, material, propertyName);
		}
		return material;
	}

	private static void CopyTextureIfExists(Material original, Material copy, string propertyName)
	{
		if (original.HasProperty(propertyName))
		{
			Texture2D texture2D = original.GetTexture(propertyName) as Texture2D;
			if (!(texture2D == null))
			{
				copy.SetTexture(propertyName, CopyTexture(texture2D));
			}
		}
	}

	private static void FixSharedMesh(MeshFilter meshFilter)
	{
		if (!(meshFilter.sharedMesh == null))
		{
			Mesh mesh = new Mesh
			{
				vertices = meshFilter.sharedMesh.vertices,
				triangles = meshFilter.sharedMesh.triangles,
				normals = meshFilter.sharedMesh.normals,
				uv = meshFilter.sharedMesh.uv,
				uv2 = meshFilter.sharedMesh.uv2,
				tangents = meshFilter.sharedMesh.tangents,
				colors = meshFilter.sharedMesh.colors,
				bindposes = meshFilter.sharedMesh.bindposes,
				boneWeights = meshFilter.sharedMesh.boneWeights,
				subMeshCount = meshFilter.sharedMesh.subMeshCount
			};
			for (int i = 0; i < meshFilter.sharedMesh.subMeshCount; i++)
			{
				mesh.SetTriangles(meshFilter.sharedMesh.GetTriangles(i), i);
			}
			mesh.RecalculateBounds();
			meshFilter.mesh = mesh;
			meshFilter.sharedMesh = mesh;
		}
	}

	private static BinarySearchDictionary<int, T> CopyZdoFields<T>(BinarySearchDictionary<int, T> source, int additionalCapacity = 0)
	{
		BinarySearchDictionary<int, T> binarySearchDictionary = new BinarySearchDictionary<int, T>();
		binarySearchDictionary.Reserve((source?.Count ?? 0) + additionalCapacity);
		if (source != null)
		{
			foreach (KeyValuePair<int, T> item in source)
			{
				binarySearchDictionary.Add(item.Key, item.Value);
			}
		}
		return binarySearchDictionary;
	}

	private static void DetachZdoFields<T>(Dictionary<ZDOID, BinarySearchDictionary<int, T>> container, ZDOID id)
	{
		if (container.TryGetValue(id, out var value) && value != null)
		{
			container[id] = CopyZdoFields(value);
		}
	}

	private static bool RemoveDetachedZdoField<T>(Dictionary<ZDOID, BinarySearchDictionary<int, T>> container, ZDOID id, int hash)
	{
		if (!container.TryGetValue(id, out var value) || value == null || !value.ContainsKey(hash))
		{
			return false;
		}
		if (value.Count == 1)
		{
			container.Remove(id);
			return true;
		}
		BinarySearchDictionary<int, T> binarySearchDictionary = new BinarySearchDictionary<int, T>();
		binarySearchDictionary.Reserve(value.Count - 1);
		foreach (KeyValuePair<int, T> item in value)
		{
			if (item.Key != hash)
			{
				binarySearchDictionary.Add(item.Key, item.Value);
			}
		}
		container[id] = binarySearchDictionary;
		return true;
	}

	private static void SetShipMapDataInRuntime(ZDOID id, byte[] data)
	{
		ZDOExtraData.s_byteArrays.TryGetValue(id, out var value);
		if (value == null || !value.TryGetValue(ZDOVars.s_data, out var value2) || value2 != data)
		{
			BinarySearchDictionary<int, byte[]> binarySearchDictionary = CopyZdoFields(value, 1);
			binarySearchDictionary[ZDOVars.s_data] = data;
			ZDOExtraData.s_byteArrays[id] = binarySearchDictionary;
		}
	}

	private static void SetShipMapInt(ZDO zdo, int hash, int value)
	{
		if (zdo.GetInt(hash) != value)
		{
			DetachZdoFields(ZDOExtraData.s_ints, zdo.m_uid);
			zdo.Set(hash, value);
		}
	}

	private static void InjectShipMapDataForSave(ShipMapSaveState state)
	{
		LogInfo($"Ship map save preparation started: {s_shipMapStore.Count} cached map(s).");
		long num = 0L;
		foreach (ZDOID item in s_shipMapStore.Keys.ToList())
		{
			ZDO zDO = ZDOMan.instance?.GetZDO(item);
			if (IsShipZdo(zDO) && s_shipMapStore.TryGetValue(item, out var value) && value?.Data != null && zDO.GetByteArray(ZDOVars.s_data) == null)
			{
				state.InjectedMaps.Add(new KeyValuePair<ZDOID, byte[]>(item, value.Data));
				SetShipMapDataInRuntime(item, value.Data);
				num += value.Data.LongLength;
			}
		}
		LogInfo($"Ship map save injection ready: {state.InjectedMaps.Count} map(s), {num} payload bytes, {state.Timer.Elapsed.TotalMilliseconds:F2} ms. Entering world snapshot preparation.");
	}

	private static void RemoveShipMapSaveInjection(ShipMapSaveState state)
	{
		if (state == null || state.CleanupCompleted)
		{
			return;
		}
		state.CleanupCompleted = true;
		foreach (KeyValuePair<ZDOID, byte[]> injectedMap in state.InjectedMaps)
		{
			if (ZDOExtraData.s_byteArrays.TryGetValue(injectedMap.Key, out var value) && value != null && value.TryGetValue(ZDOVars.s_data, out var value2) && value2 == injectedMap.Value)
			{
				RemoveShipMapDataFromRuntime(injectedMap.Key);
			}
			DetachZdoFields(ZDOExtraData.s_ints, injectedMap.Key);
		}
		state.Timer.Stop();
		LogInfo($"Ship map save injection cleared: {state.InjectedMaps.Count} map(s); total PrepareSave scope {state.Timer.Elapsed.TotalMilliseconds:F2} ms (including game and other patches).");
	}
}
