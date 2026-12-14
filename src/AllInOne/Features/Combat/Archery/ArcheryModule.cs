using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Networking;

namespace AllInOne.Combat;

public static class ArcheryModule
{
	public enum ZoomState
	{
		Fixed,
		ZoomingIn,
		ZoomingOut
	}

	public const int QuiverUseSlotCount = 3;

	public static bool ZoomSfx;

	public static Dictionary<string, Dictionary<string, AudioClip>> CustomSfxDict = new Dictionary<string, Dictionary<string, AudioClip>>();

	private static readonly Dictionary<string, AudioClip[]> _customSfxClipCache = new Dictionary<string, AudioClip[]>();

	private static readonly Dictionary<string, AudioSource> _customSfxAudioSources = new Dictionary<string, AudioSource>();

	public static bool SpeedReduction;

	public static bool IsContainerOpen;

	public static float ZoomInTimer = 0.1f;

	public static float ZoomOutTimer;

	public static float ZoomOutDelayTimer = 0f;

	public static float __BaseFov;

	public static float __LastZoomFov;

	public static float __NewZoomFov = 0f;

	public static ZoomState __ZoomState;

	public static int QuiverRowIndex = 0;

	public static ConfigEntry<KeyboardShortcut> HoldingKeyCode;

	public static ConfigEntry<KeyboardShortcut>[] KeyCodes = new ConfigEntry<KeyboardShortcut>[3];

	public static ConfigEntry<string> ArrowRetrieveList;

	public static readonly Dictionary<string, Arrow> ArrowRetrieves = new Dictionary<string, Arrow>();

	public static ConfigEntry<float> ArrowDisappearTime;

	public static ConfigEntry<bool> ArrowDisappearOnHit;

	public static ConfigEntry<bool> ArrowRetrieveSolidCollider;

	public static ConfigEntry<bool> ArrowAutoPickup;

	public static ConfigEntry<float> UnlistedAmmoRetrieveChance;

	public static ConfigEntry<Vector3> QuiverModelRotation;

	public static ConfigEntry<Vector3> QuiverModelScale;

	public static ConfigEntry<Vector3> QuiverModelPosition;

	public static ConfigEntry<float> ArrowVelocity;

	public static ConfigEntry<float> ArrowGravity;

	public static ConfigEntry<float> ArrowAccuracy;

	public static ConfigEntry<Vector3> ArrowAimDir;

	public static ConfigEntry<bool> ConfigQuiverEnabled;

	public static ConfigEntry<bool> ConfigArrowImprovementsEnabled;

	public static ConfigEntry<bool> ConfigRetrievableArrowsEnabled;

	public static ConfigEntry<bool> ConfigBowZoomEnabled;

	public static ConfigEntry<KeyboardShortcut> BowDrawCancelKey;

	public static ConfigEntry<bool> BowDrawCancelEnabled;

	public static ConfigEntry<string> BowDrawCancelGamepadButton;

	public static ConfigEntry<float> BowZoomFactor;

	public static ConfigEntry<bool> AutomaticBowZoom;

	public static ConfigEntry<KeyboardShortcut> BowZoomKey;

	public static ConfigEntry<float> BowZoomConstantTime;

	public static ConfigEntry<bool> BowZoomSFXEnabled;

	public static ConfigEntry<float> StayInZoomTime;

	public static ConfigEntry<bool> IsCrosshairVisible;

	public static ConfigEntry<bool> IsBowCrosshairVisible;

	public static ConfigEntry<bool> ShowSneakDamage;

	public static ConfigEntry<bool> BowDrawMovementSpeedReductionEnabled;

	public static ConfigEntry<bool> ConfigCrouchBowDrawEnabled;

	public static ConfigEntry<bool> NockedArrowEnabled;

	public static ConfigEntry<bool> BowKickEnabled;

	public const string CrouchBowDrawClipName = "Bow Aim Idle 01";

	public const string CrouchBowDrawStateName = "staff_charge_loop";

	public static readonly Vector3 NockedArrowPosition = new Vector3(-0.01f, 0f, 0f);

	public static readonly Vector3 NockedArrowRotation = new Vector3(-1f, 0f, 0f);

	public const float NockedArrowScale = 1f;

	public const float NockedArrowYaw = 6f;

	public const string NockedArrowFlipped = "ArrowCarapace,BoltCarapace";

	public static ConfigEntry<int> DebugLevel;

	public static RecipesConfig Recipes;

	public static ConfigEntry<bool> WoodenArrowEverywhereEnabled;

	public static readonly Dictionary<string, GameObject> Prefabs = new Dictionary<string, GameObject>();

	public static GameObject QuiverGO;

	public static AudioSource PlayerAudioSource;


	public const string EquipmentAndQuickSlotsGuid = "randyknapp.mods.equipmentandquickslots";

	private static int eaqsPresent = -1;

	public const string ProjectAugaGuid = "randyknapp.mods.auga";

	private static int augaPresent = -1;

	public const string ExtendedPlayerInventoryGuid = "aedenthorn.ExtendedPlayerInventory";

	private static int epiPresent = -1;

	public const int NoQuiverRow = -1;

	public static bool isEquipmentAndQuickSlotsPresent
	{
		get
		{
			if (eaqsPresent < 0)
			{
				eaqsPresent = (Chainloader.PluginInfos.ContainsKey("randyknapp.mods.equipmentandquickslots") ? 1 : 0);
			}
			return eaqsPresent == 1;
		}
	}

	public static bool isProjectAugaPresent
	{
		get
		{
			if (augaPresent < 0)
			{
				augaPresent = (Chainloader.PluginInfos.ContainsKey("randyknapp.mods.auga") ? 1 : 0);
			}
			return augaPresent == 1;
		}
	}

	public static bool isExtendedPlayerInventoryPresent
	{
		get
		{
			if (epiPresent < 0)
			{
				epiPresent = (Chainloader.PluginInfos.ContainsKey("aedenthorn.ExtendedPlayerInventory") ? 1 : 0);
			}
			return epiPresent == 1;
		}
	}

	public static bool isInventoryExpansionModPresent => isEquipmentAndQuickSlotsPresent || isExtendedPlayerInventoryPresent;

	internal static bool ServerPatch(Type type) =>
		type == typeof(ArcheryRegistration) || type == typeof(ZNetScene_Awake_Patch) || type == typeof(QuiverPatches);

	internal static void Initialize()
	{
		ConfigQuiverEnabled = AllInOne.ExtensionSettings.Archery("Quiver", "Enable Quiver", defaultValue: true, string.Empty);
		QuiverModelRotation = AllInOne.ExtensionSettings.Archery("Quiver", "Change Quiver Model Rotation", new Vector3(270f, 90f, -10f), string.Empty);
		QuiverModelScale = AllInOne.ExtensionSettings.Archery("Quiver", "Change Quiver Model Scale", new Vector3(2f, 2f, 2f), string.Empty);
		QuiverModelPosition = AllInOne.ExtensionSettings.Archery("Quiver", "Change Quiver Model Position", new Vector3(0.001f, 0f, 0.003f), string.Empty);
		QuiverModelRotation.SettingChanged += delegate
		{
			QuiverPatches.RefreshQuiverVisualTransforms();
		};
		QuiverModelScale.SettingChanged += delegate
		{
			QuiverPatches.RefreshQuiverVisualTransforms();
		};
		QuiverModelPosition.SettingChanged += delegate
		{
			QuiverPatches.RefreshQuiverVisualTransforms();
		};
		HoldingKeyCode = AllInOne.ExtensionSettings.Archery("Quiver", "Quiver slot hotkey holding key", new KeyboardShortcut(KeyCode.LeftAlt), string.Empty);
		KeyCodes[0] = AllInOne.ExtensionSettings.Archery("Quiver", "Quiver slot hotkey 1", new KeyboardShortcut(KeyCode.Alpha1), string.Empty);
		KeyCodes[1] = AllInOne.ExtensionSettings.Archery("Quiver", "Quiver slot hotkey 2", new KeyboardShortcut(KeyCode.Alpha2), string.Empty);
		KeyCodes[2] = AllInOne.ExtensionSettings.Archery("Quiver", "Quiver slot hotkey 3", new KeyboardShortcut(KeyCode.Alpha3), string.Empty);
		ConfigArrowImprovementsEnabled = AllInOne.ExtensionSettings.Archery("Arrow Improvements", "Enable Arrow Improvements", defaultValue: true, string.Empty);
		ArrowVelocity = AllInOne.ExtensionSettings.Archery("Arrow Improvements", "Set Arrow Velocity", 70f, string.Empty);
		ArrowGravity = AllInOne.ExtensionSettings.Archery("Arrow Improvements", "Set Arrow Gravity", 15f, string.Empty);
		ArrowAccuracy = AllInOne.ExtensionSettings.Archery("Arrow Improvements", "Set Arrow Accuracy", 0f, string.Empty);
		ArrowAimDir = AllInOne.ExtensionSettings.Archery("Arrow Improvements", "Set Aim Direction", new Vector3(0f, 0.05f, 0f), string.Empty);
		ConfigBowZoomEnabled = AllInOne.ExtensionSettings.Archery("Bow Zoom", "Enable Bow Zoom", defaultValue: true, string.Empty);
		AutomaticBowZoom = AllInOne.ExtensionSettings.Archery("Bow Zoom", "Automatic Bow Zoom", defaultValue: false, string.Empty);
		BowZoomSFXEnabled = AllInOne.ExtensionSettings.Archery("Bow Zoom", "Enable Bow Zoom SFX", defaultValue: true, string.Empty);
		BowZoomFactor = AllInOne.ExtensionSettings.Archery("Bow Zoom", "Zoom Factor", 2f, string.Empty);
		BowZoomConstantTime = AllInOne.ExtensionSettings.Archery("Bow Zoom", "Bow Zoom Constant Time", -1f, string.Empty);
		BowZoomKey = AllInOne.ExtensionSettings.Archery("Bow Zoom", "Bow Zoom Hotkey", new KeyboardShortcut(KeyCode.Mouse1), string.Empty);
		BowDrawCancelKey = AllInOne.ExtensionSettings.Archery("Bow Zoom", "Bow Draw Cancel Hotkey", new KeyboardShortcut(KeyCode.E), string.Empty);
		BowDrawCancelEnabled = AllInOne.ExtensionSettings.Archery("Bow Zoom", "Enable Bow Draw Cancel", defaultValue: true, string.Empty);
		BowDrawCancelGamepadButton = AllInOne.ExtensionSettings.Archery("Bow Zoom", "Bow Draw Cancel Gamepad Button", "JoyBlock", string.Empty);
		StayInZoomTime = AllInOne.ExtensionSettings.Archery("Bow Zoom", "Stay In-Zoom Time", 2f, string.Empty);
		IsCrosshairVisible = AllInOne.ExtensionSettings.Archery("Other", "Enable Crosshair", defaultValue: true, string.Empty);
		IsBowCrosshairVisible = AllInOne.ExtensionSettings.Archery("Other", "Enable Bow Crosshair", defaultValue: true, string.Empty);
		ShowSneakDamage = AllInOne.ExtensionSettings.Archery("Other", "Enable Sneak Damage Showing", defaultValue: true, string.Empty);
		BowDrawMovementSpeedReductionEnabled = AllInOne.ExtensionSettings.Archery("Other", "Enable Bow Draw Movement Speed Reduction", defaultValue: true, string.Empty);
		ConfigCrouchBowDrawEnabled = AllInOne.ExtensionSettings.Archery("Other", "Enable Crouch Bow Draw", defaultValue: true, string.Empty);
		NockedArrowEnabled = AllInOne.ExtensionSettings.Archery("Other", "Enable Nocked Arrow", defaultValue: true, string.Empty);
		BowKickEnabled = AllInOne.ExtensionSettings.Archery("Other", "Enable Bow Kick", defaultValue: true, string.Empty);
		WoodenArrowEverywhereEnabled = AllInOne.ExtensionSettings.Archery("Other", "Enable Crafting Wooden Arrow Everywhere", defaultValue: true, string.Empty);
		ConfigRetrievableArrowsEnabled = AllInOne.ExtensionSettings.Archery("Retrievable Arrows", "Enable Retrievable Arrows", defaultValue: true, string.Empty);
		ArrowDisappearTime = AllInOne.ExtensionSettings.Archery("Retrievable Arrows", "Arrow Disappear Time", 60f, string.Empty);
		ArrowDisappearOnHit = AllInOne.ExtensionSettings.Archery("Retrievable Arrows", "Arrow Disappear On Hit", defaultValue: false, string.Empty);
		ArrowRetrieveSolidCollider = AllInOne.ExtensionSettings.Archery("Retrievable Arrows", "Retrievable Arrow Solid Collider", defaultValue: false, string.Empty);
		ArrowAutoPickup = AllInOne.ExtensionSettings.Archery("Retrievable Arrows", "Arrow Auto Pickup", defaultValue: false, string.Empty);
		ArrowRetrieveList = AllInOne.ExtensionSettings.Archery("Retrievable Arrows", "Arrow Retrieve List", "ArrowWood=0.2;ArrowFlint=0.3;ArrowBronze=0.5;ArrowIron=0.7;ArrowObsidian=0.7;ArrowNeedle=0.1;ArrowFire=0;ArrowPoison=0.7>ArrowObsidian;ArrowSilver=0.5;ArrowFrost=0.7>ArrowObsidian;ArrowCarapace=0.7;ArrowCharred=0.7;ArrowBloodGold=0;BoltBone=0.3;BoltIron=0.5;BoltBlackmetal=0.7;BoltCarapace=0.7;BoltCharred=0.7", string.Empty);
		ArrowRetrieveList.SettingChanged += delegate
		{
			RebuildArrowRetrieves();
		};
		UnlistedAmmoRetrieveChance = AllInOne.ExtensionSettings.Archery("Retrievable Arrows", "Unlisted Ammo Retrieve Chance", 0f, string.Empty);
		DebugLevel = AllInOne.ExtensionSettings.Archery("Other", "Set Debug Log Level", 1, string.Empty);
		RebuildArrowRetrieves();
		Recipes = AllInOne.ArcheryRecipes.Read();
		// Existing characters must be able to resolve the item even if crafting is disabled.
		var bundle = LoadAssetBundle("quiverassets");
		if (bundle != null)
		{
			Prefabs["LeatherQuiver"] = bundle.LoadAsset<GameObject>("LeatherQuiver");
			bundle.Unload(false);
		}
	}

	public static void RebuildArrowRetrieves()
	{
		ArrowRetrieves.Clear();
		string text = ArrowRetrieveList?.Value;
		if (string.IsNullOrEmpty(text))
		{
			return;
		}
		string[] array = text.Split(new char[1] { ';' });
		foreach (string text2 in array)
		{
			string text3 = text2.Trim();
			if (text3.Length == 0)
			{
				continue;
			}
			string[] array2 = text3.Split(new char[1] { '=' });
			if (array2.Length != 2)
			{
				Log("Invalid arrow retrieve entry (expected Ammo=chance>Spawn): '" + text3 + "'", 1);
				continue;
			}
			string text4 = array2[0].Trim();
			string text5 = array2[1];
			string text6 = text5;
			string text7 = text4;
			int num = text5.IndexOf('>');
			if (num >= 0)
			{
				text6 = text5.Substring(0, num);
				text7 = text5.Substring(num + 1).Trim();
			}
			if (text4.Length == 0 || text7.Length == 0 || !float.TryParse(text6.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var result))
			{
				Log("Invalid arrow retrieve entry: '" + text3 + "'", 1);
				continue;
			}
			ArrowRetrieves[text4] = new Arrow
			{
				Name = text4,
				SpawnChance = Mathf.Clamp01(result),
				SpawnArrow = text7
			};
		}
		Log($"Loaded {ArrowRetrieves.Count} retrievable ammo entries.", 3);
	}

	internal static void Tick()
	{
		if (Settings.Dedicated || !Settings.Ready) return;
		Player localPlayer = Player.m_localPlayer;
		CrouchBowDrawOverlay.Update(localPlayer);
		NockedArrow.Update(localPlayer);
		if (localPlayer && ConfigQuiverEnabled.Value && Input.anyKeyDown && localPlayer.TakeInput())
		{
			for (int i = 0; i < 3; i++)
			{
				CheckQuiverUseInput(localPlayer, i);
			}
		}
	}

	internal static void Shutdown()
	{
		NockedArrow.Clear();
		foreach (GameObject value in Prefabs.Values)
		{
			UnityEngine.Object.Destroy(value);
		}
		Prefabs.Clear();
	}

	public static void Log(string str = "", int warningType = 2)
	{
		int num = ((DebugLevel == null) ? 1 : DebugLevel.Value);
		if (num == 0)
		{
			return;
		}
		if (warningType == 0)
		{
			Debug.LogError("[" + typeof(ArcheryModule).Namespace + "]: " + str);
		}
		if (num > 1)
		{
			if (warningType == 1)
			{
				Debug.LogWarning("[" + typeof(ArcheryModule).Namespace + "]: " + str);
			}
			if (num > 2 && warningType == 2)
			{
				Debug.Log("[" + typeof(ArcheryModule).Namespace + "]: " + str);
			}
		}
	}

	public static string GetBindingLabel(int index)
	{
		index = Mathf.Clamp(index, 0, 2);
		KeyCode bindingKeycode = GetBindingKeycode(index);
		if (bindingKeycode.ToString().Contains("Alpha"))
		{
			return bindingKeycode.ToString().Replace("Alpha", "");
		}
		return bindingKeycode.ToString().ToUpperInvariant();
	}

	public static KeyCode GetBindingKeycode(int index)
	{
		index = Mathf.Clamp(index, 0, 2);
		return KeyCodes[index].Value.MainKey;
	}

	public static bool IsBowZoomHeld()
	{
		return BowZoomKey != null && Input.GetKey(BowZoomKey.Value.MainKey);
	}

	public static bool IsBowDrawCancelPressed()
	{
		if (BowDrawCancelKey != null && Input.GetKey(BowDrawCancelKey.Value.MainKey))
		{
			return true;
		}
		string value = BowDrawCancelGamepadButton?.Value;
		if (!string.IsNullOrEmpty(value) && ZInput.IsGamepadActive())
		{
			try
			{
				if (ZInput.GetButton(value))
				{
					return true;
				}
			}
			catch
			{
			}
		}
		return false;
	}

	public static int GetBonusInventoryRowIndex()
	{
		if ((bool)Player.m_localPlayer && QuiverRowIndex > 0)
		{
			return QuiverRowIndex;
		}
		return -1;
	}

	public static int GetBaseInventoryRows()
	{
		return (QuiverRowIndex > 0) ? (QuiverRowIndex - 1) : 4;
	}

	public static void CheckQuiverUseInput(Player player, int index)
	{
		KeyCode bindingKeycode = GetBindingKeycode(index);
		var modifier = HoldingKeyCode.Value.MainKey;
		if (!Input.GetKeyDown(bindingKeycode) || (modifier != KeyCode.None && !Input.GetKey(modifier)))
		{
			return;
		}
		var slots = ExtraSlots.API.GetAmmoSlots();
		if (index < slots.Count && slots[index].IsActive && IsQuiverEquipped())
		{
			var pos = slots[index].GridPosition;
			var item = player.GetInventory().GetItemAt(pos.x, pos.y);
			if (item != null) player.UseItem(null, item, false);
		}
	}

	public static bool IsQuiverEquipped()
	{
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null)
		{
			return false;
		}
		if (CustomSlotCreator.IsSlotOccupied(localPlayer, "quiver"))
		{
			return true;
		}
		return localPlayer.GetInventory()?.GetEquippedItems().Any((ItemDrop.ItemData item) => CustomSlotCreator.IsCustomSlotItem(item) && CustomSlotCreator.GetCustomSlotName(item) == "quiver") ?? false;
	}

	public static AssetBundle LoadAssetBundle(string filename)
	{
		Assembly callingAssembly = typeof(ArcheryModule).Assembly;
		AssetBundle result = AssetBundle.LoadFromStream(callingAssembly.GetManifestResourceStream("BetterArchery." + filename));
		Log("Loaded AssetBundle (" + filename + ").", 3);
		Log(callingAssembly.GetName().Name);
		return result;
	}

	public static void TryCreateCustomSlot(ZNetScene zNetScene)
	{
		if (zNetScene != null)
		{
			GameObject prefab = zNetScene.GetPrefab("LeatherQuiver");
			CustomSlotCreator.ApplyCustomSlotItem(prefab, "quiver");
		}
	}

	public static void TryCreateCustomSFX()
	{
		if (AllInOne.Settings.Dedicated || !ConfigBowZoomEnabled.Value || !BowZoomSFXEnabled.Value)
		{
			return;
		}
		AllInOne.ArcheryAudio.Load(CustomSfxDict);
	}

	private static AudioSource CreateChildSfxSource(string name)
	{
		GameObject gameObject = new GameObject("BA_SFX_" + name);
		gameObject.transform.SetParent(PlayerAudioSource.transform, worldPositionStays: false);
		AudioSource audioSource = gameObject.AddComponent<AudioSource>();
		audioSource.outputAudioMixerGroup = PlayerAudioSource.outputAudioMixerGroup;
		audioSource.spatialBlend = PlayerAudioSource.spatialBlend;
		audioSource.rolloffMode = PlayerAudioSource.rolloffMode;
		audioSource.minDistance = PlayerAudioSource.minDistance;
		audioSource.maxDistance = PlayerAudioSource.maxDistance;
		audioSource.dopplerLevel = PlayerAudioSource.dopplerLevel;
		audioSource.playOnAwake = false;
		audioSource.loop = false;
		audioSource.volume = PlayerAudioSource.volume;
		return audioSource;
	}

	public static void PlayCustomSFX(string name, bool checkIfPlaying = true)
	{
		if (PlayerAudioSource == null || !BowZoomSFXEnabled.Value)
		{
			return;
		}
		if (!CustomSfxDict.TryGetValue(name, out var value) || value.Count == 0)
		{
			Log("SFX not found.", 0);
			return;
		}
		try
		{
			if (!_customSfxAudioSources.TryGetValue(name, out var value2) || value2 == null)
			{
				value2 = CreateChildSfxSource(name);
				_customSfxAudioSources[name] = value2;
			}
			if (checkIfPlaying && value2.isPlaying)
			{
				return;
			}
			if (!_customSfxClipCache.TryGetValue(name, out var value3) || value3 == null || value3.Length != value.Count)
			{
				value3 = value.Values.Where((AudioClip c) => c != null).ToArray();
				_customSfxClipCache[name] = value3;
				if (value3.Length == 0)
				{
					return;
				}
			}
			AudioClip clip = value3[UnityEngine.Random.Range(0, value3.Length)];
			value2.pitch = 1f;
			value2.PlayOneShot(clip);
		}
		catch (Exception ex)
		{
			Log("Error while playing custom SFX: " + ex.Message, 0);
		}
	}

	public static void TryRegisterPrefabs(ZNetScene zNetScene)
	{
		if (zNetScene == null)
		{
			return;
		}
		foreach (GameObject value in Prefabs.Values)
		{
			if (!zNetScene.m_prefabs.Contains(value))
			{
				zNetScene.m_prefabs.Add(value);
			}
		}
	}

	public static bool IsObjectDBReady()
	{
		return ObjectDB.instance != null && ObjectDB.instance.m_items.Count != 0 && ObjectDB.instance.GetItemPrefab("Amber") != null;
	}

	public static void TryRegisterItems()
	{
		if (!IsObjectDBReady())
		{
			return;
		}
		foreach (GameObject value in Prefabs.Values)
		{
			ItemDrop component = value.GetComponent<ItemDrop>();
			if (!(component == null))
			{
				if (ObjectDB.instance.GetItemPrefab(value.name.GetStableHashCode()) == null)
				{
					component.m_itemData.m_dropPrefab = value;
					ObjectDB.instance.m_items.Add(value);
				}
			}
		}
		ObjectDB.instance.UpdateRegisters();
	}

	private static readonly List<Recipe> registeredRecipes = new();

	public static void TryRegisterRecipes()
	{
		if (!IsObjectDBReady()) return;
		var db = ObjectDB.instance;
		foreach (var old in registeredRecipes)
		{
			db.m_recipes.Remove(old);
			if (old) UnityEngine.Object.Destroy(old);
		}
		registeredRecipes.Clear();
		PrefabCreator.Reset();
		foreach (var recipe in Recipes.recipes)
		{
			if (!recipe.enabled || (!ConfigQuiverEnabled.Value && recipe.item.Contains("Quiver")) ||
				(!WoodenArrowEverywhereEnabled.Value && recipe.name == "Recipe_ArrowWoodAnywhere")) continue;
			var added = PrefabCreator.AddNewRecipe(recipe.name, recipe.item, recipe);
			if (added) registeredRecipes.Add(added);
		}
	}
}
