using System;
using System.Reflection;
using System.Threading;
using AdventureBackpacks.Assets;
using AdventureBackpacks.Assets.Factories;
using AdventureBackpacks.Compats;
using AdventureBackpacks.Components;
using AdventureBackpacks.Configuration;
using AdventureBackpacks.Extensions;
using AdventureBackpacks.Features;
using AdventureBackpacks.Patches;
using BepInEx;
using BepInEx.Bootstrap;
using HarmonyLib;
using Vapok.ItemManager;
using Jotunn.Entities;
using Jotunn.Managers;
using Jotunn.Utils;
using UnityEngine;
using Vapok.Common.Abstractions;
using Vapok.Common.Managers;
using Vapok.Common.Managers.Configuration;
using Vapok.Common.Tools;

namespace AdventureBackpacks;

public class AdventureBackpacks : IPluginInfo
{
	public class Waiting
	{
		public event EventHandler StatusChanged;

		public void ValheimIsAwake(bool awakeFlag)
		{
			if (awakeFlag)
			{
				this.StatusChanged?.Invoke(this, EventArgs.Empty);
			}
		}
	}

	private const string _pluginId = "vapok.mods.adventurebackpacks";

	private const string _displayName = "Adventure Backpacks";

	private const string _version = "2.4.11";

	public static bool ValheimAwake;

	public static bool QuickDropping;

	private static bool _bypassMoveProtection;

	private static int _bypassMoveProtectionDepth;

	public static Waiting Waiter;

	private static AdventureBackpacks _instance;

	private static ConfigSyncBase _config;

	private static ILogIt _log;

	private Harmony _harmony;

	public string PluginId => "vapok.mods.adventurebackpacks";

	public string DisplayName => "Adventure Backpacks";

	public string Version => "2.4.11";

	public BaseUnityPlugin Instance => AllInOne.ExtensionSettings.Host;

	public static ILogIt Log => _log;

	public static bool BypassMoveProtection
	{
		get
		{
			if (!_bypassMoveProtection)
			{
				return _bypassMoveProtectionDepth > 0;
			}
			return true;
		}
		set
		{
			_bypassMoveProtection = value;
		}
	}

	public static ConfigSyncBase ActiveConfig => _config;

	public static void PushBypassMoveProtection()
	{
		Interlocked.Increment(ref _bypassMoveProtectionDepth);
	}

	public static void PopBypassMoveProtection()
	{
		if (_bypassMoveProtectionDepth > 0)
		{
			Interlocked.Decrement(ref _bypassMoveProtectionDepth);
		}
	}

	internal void Initialize()
	{
		_instance = this;
		Waiter = new Waiting();
		LogManager.Init(PluginId, out _log);
		Vapok.Common.Managers.StatusEffects.EffectManager.Init();
		Vapok.Common.Managers.PieceManager.MaterialReplacer.Init();
		_config = new ConfigRegistry(_instance);
		Vapok.ItemManager.PrefabManager.Initalized = true;
		_harmony = new Harmony(PluginId);

		if (Chainloader.PluginInfos.ContainsKey("com.chebgonaz.ChebsNecromancy"))
		{
			ChebsNecromancy.SetupNecromancyBackpackUsingApi();
		}
		if (Chainloader.PluginInfos.ContainsKey("com.maxsch.valheim.contentswithin"))
		{
			ContentsWithin.Awake(_harmony, "com.maxsch.valheim.contentswithin");
		}
		QuickTransfer.FeatureInitialized = true;
		CraftFromBackpack.FeatureInitialized = true;
		StoreToBackpack.FeatureInitialized = true;
		ContainerTabs.FeatureInitialized = true;
		InitializeBackpacks(null, EventArgs.Empty);
		Vapok.ItemManager.Item.Patch_FejdStartup();
	}

	internal void Tick()
	{
		if (Player.m_localPlayer == null || ZNetScene.instance == null)
		{
			return;
		}
		Backpacks.FlushChanges();
		if (ConfigRegistry.HotKeyDrop != null && ConfigRegistry.HotKeyDrop.Value.MainKey != KeyCode.None && ConfigRegistry.OutwardMode != null && ConfigRegistry.OutwardMode.Value && (ZInput.GetButton("Forward") || ZInput.GetButton("Backward") || ZInput.GetButton("Left") || ZInput.GetButton("Right")) && ZInput.GetKeyDown(ConfigRegistry.HotKeyDrop.Value.MainKey))
		{
			Player.m_localPlayer.QuickDropBackpack();
		}
		EffectsFactory.Instance?.ToggleEffects();
		InventoryPatches.ProcessItemsAddedQueue();
	}

	public void InitializeBackpacks(object send, EventArgs args)
	{
		if (ValheimAwake)
		{
			return;
		}
		new EffectsFactory(_log, _config).RegisterEffects();
		new BackpackFactory(_log, _config).CreateAssets();
		Backpacks.LoadBackpackTypes(BackpackFactory.BackpackTypes());
		if (!PlayerExtensions.IsDedicatedOrHeadless() && !BoneReorderAlreadyApplied())
		{
			try
			{
				Vapok.Common.Tools.BoneReorder.ApplyOnEquipmentChanged(PluginId);
			}
			catch (Exception ex)
			{
				Log?.Warning("Could not apply bone reordering: " + ex.Message);
			}
		}
		ConfigRegistry.Waiter.ConfigurationComplete(configDone: true);
		ValheimAwake = true;
	}

	private static bool BoneReorderAlreadyApplied()
	{
		try
		{
			MethodInfo methodInfo = AccessTools.Method(typeof(VisEquipment), "SetShoulderEquipped");
			if (methodInfo == null)
			{
				return false;
			}
			HarmonyLib.Patches patchInfo = Harmony.GetPatchInfo(methodInfo);
			if (patchInfo?.Postfixes == null)
			{
				return false;
			}
			foreach (Patch postfix in patchInfo.Postfixes)
			{
				if (!(postfix.PatchMethod?.DeclaringType?.Name != "BoneReorder"))
				{
					Log?.Info("Bone reordering already installed by '" + postfix.owner + "'. Skipping ours.");
					return true;
				}
			}
			return false;
		}
		catch (Exception ex)
		{
			Log?.Warning("Could not inspect shoulder visual patches, applying bone reordering anyway: " + ex.Message);
			return false;
		}
	}

	internal void Shutdown()
	{
		_instance = null;
	}
}
