using System;
using BepInEx;
using BepInEx.Configuration;
using DreadRifts.Runtime;
using HarmonyLib;
using Jotunn.Managers;
using Jotunn.Utils;
using UnityEngine;

namespace DreadRifts;

[BepInDependency(ValheimCommon.CommonPlugin.Guid, ValheimCommon.CommonPlugin.Version)]
[BepInPlugin("ketanol.dreadrifts", "DreadRifts", "0.1.25")]
[BepInDependency("com.jotunn.jotunn", BepInDependency.DependencyFlags.HardDependency)]
[BepInDependency("randyknapp.mods.epicloot", BepInDependency.DependencyFlags.SoftDependency)]
[NetworkCompatibility(CompatibilityLevel.EveryoneMustHaveMod, VersionStrictness.Patch)]
public sealed class Plugin : BaseUnityPlugin
{
	public const string Guid = "ketanol.dreadrifts";
	public const string Version = "0.1.25";
	public const string DisplayName = "DreadRifts";
	internal static Plugin Instance;
	internal RiftServer Server;
	internal RiftClient Client;
	internal RiftWire Wire;
	internal ConfigEntry<KeyboardShortcut> MenuKey;
	internal ConfigEntry<float> EffectsIntensity;
	private Harmony harmony;
	private void Awake()
	{
		Instance = this;
		MenuKey = Config.Bind("Controls", "Expedition menu", new KeyboardShortcut(KeyCode.F8), "Open your current expedition. The gate also opens this menu.");
		EffectsIntensity = Config.Bind("Visuals", "Effects intensity", 1f, new ConfigDescription("Local particle density and light intensity for DreadRifts objects. Does not change combat or other world objects.", new AcceptableValueRange<float>(0f, 1.5f)));
		ValheimCommon.ConfigLabels.Register(this);
		Wire = new RiftWire();
		Server = new RiftServer(this);
		Client = new RiftClient(this);
		RiftLocalization.Invalidate();
		Localization.OnLanguageChange += RiftLocalization.Invalidate;
		PrefabManager.OnVanillaPrefabsAvailable += RiftAssets.Register;
		harmony = new Harmony("ketanol.dreadrifts");
		harmony.PatchAll(typeof(Plugin).Assembly);
		Logger.LogInfo("DreadRifts local build 0.1.25");
	}

	private void Update()
	{
		Client.TickUI();
		try
		{
			if (!ZNet.instance || !ZNetScene.instance || !ObjectDB.instance)
			{
				Server.Reset();
				Client.Reset();
				return;
			}
			if (ZNet.instance.IsServer())
			{
				Server.Tick();
			}
			FortressCargoRuntime.Tick();
			Client.Tick();
		}
		catch (Exception error)
		{
			Fail(error);
		}
	}

	internal void Fail(Exception error)
	{
		Logger.LogError(RiftLocalization.Text(error.ToString()));
	}

	internal void LogInfo(string message)
	{
		Logger.LogInfo(RiftLocalization.Text(message));
	}

	private void OnDisable()
	{
		Client?.Close();
	}

	private void OnDestroy()
	{
		Localization.OnLanguageChange -= RiftLocalization.Invalidate;
		PrefabManager.OnVanillaPrefabsAvailable -= RiftAssets.Register;
		Client?.Reset();
		Server?.Reset();
		harmony?.UnpatchSelf();
		Instance = null;
	}
}
