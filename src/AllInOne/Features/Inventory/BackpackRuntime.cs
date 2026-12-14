using AllInOne.InventoryFeatures.Compatibility;
using AllInOne.InventoryFeatures.Equipment;
using AllInOne.InventoryFeatures.Interaction;
using AllInOne.InventoryFeatures.Interface;
using AllInOne.InventoryFeatures.Items;
using AllInOne.InventoryFeatures.Recipes;
using AllInOne.InventoryFeatures.Storage;
using System;
using System.Reflection;
using AdventureBackpacks.Assets;
using AdventureBackpacks.Assets.Factories;
using AdventureBackpacks.Configuration;
using AdventureBackpacks.Extensions;
using BepInEx.Bootstrap;
using HarmonyLib;
using UnityEngine;
using Vapok.Common.Managers;
using Vapok.Common.Managers.PieceManager;
using Vapok.Common.Managers.StatusEffects;
using Vapok.Common.Tools;
using Bags = AdventureBackpacks.AdventureBackpacks;

namespace AllInOne;

internal static partial class BackpackRuntime
{
	private static bool initialized;

	internal static bool OwnPatches(Type type) => type.Namespace?.StartsWith("Vapok.", StringComparison.Ordinal) == true;
	internal static bool ServerPatch(Type type) => type.Namespace is
		"AllInOne.InventoryFeatures.Equipment" or "AllInOne.InventoryFeatures.Recipes" or
		"AllInOne.InventoryFeatures.Storage" or "AllInOne.InventoryFeatures.Items" or
		"AllInOne.InventoryFeatures.Interface" or "AllInOne.InventoryFeatures.Interaction";

	internal static void Initialize(Harmony harmony)
	{
		if (initialized) return;
		Bags.Waiter = new Bags.Waiting();
		Bags.ActiveConfig = new ConfigRegistry(new Bags());
		EffectManager.Install(harmony);
		Vapok.ItemManager.PrefabManager.Install(harmony);
		ItemInfo.Install(harmony);
		if (!Settings.Dedicated) MaterialReplacer.Install(harmony);
		if (Chainloader.PluginInfos.ContainsKey("com.chebgonaz.ChebsNecromancy"))
			ChebsNecromancy.SetupNecromancyBackpackUsingApi();
		if (!Settings.Dedicated && Chainloader.PluginInfos.ContainsKey("com.maxsch.valheim.contentswithin"))
			ContentsWithin.Awake(harmony, "com.maxsch.valheim.contentswithin");

		// These types subscribe to the configuration completion event.
		QuickTransfer.FeatureInitialized = true;
		CraftFromBackpack.FeatureInitialized = true;
		StoreToBackpack.FeatureInitialized = true;
		ContainerTabs.FeatureInitialized = true;
		RegisterAssets();
		if (!Settings.Dedicated && !BoneReorderAlreadyApplied())
		{
			try { BoneReorder.ApplyOnEquipmentChanged(harmony); }
			catch (Exception ex) { Bags.Log.Warning("Could not apply bone reordering: " + ex.Message); }
		}
		Vapok.ItemManager.Item.Patch_FejdStartup();
		initialized = true;
	}

	internal static void RegisterAssets()
	{
		if (Bags.ValheimAwake || Bags.ActiveConfig == null) return;
		new EffectsFactory(Bags.Log, Bags.ActiveConfig).RegisterEffects();
		new BackpackFactory(Bags.Log, Bags.ActiveConfig).CreateAssets();
		Backpacks.LoadBackpackTypes(BackpackFactory.BackpackTypes());
		ConfigRegistry.Waiter.ConfigurationComplete(configDone: true);
		Bags.ValheimAwake = true;
	}

	internal static void Tick()
	{
		if (!initialized || Settings.Dedicated || !Settings.Ready || Player.m_localPlayer == null || !ZNetScene.instance) return;
		Backpacks.FlushChanges();
		if (ConfigRegistry.OutwardMode.Value && ConfigRegistry.HotKeyDrop.Value.MainKey != KeyCode.None &&
			ZInput.instance != null && ZInput.GetKeyDown(ConfigRegistry.HotKeyDrop.Value.MainKey) &&
			(ZInput.GetButton("Forward") || ZInput.GetButton("Backward") || ZInput.GetButton("Left") || ZInput.GetButton("Right")))
			Player.m_localPlayer.QuickDropBackpack();
		EffectsFactory.Instance?.ToggleEffects();
		InventoryPatches.ProcessItemsAddedQueue();
	}

	internal static void ResetSession()
	{
		if (!initialized) return;
		CraftingContext.Reset();
		Bags.ResetMovement();
		InventoryPatches.ResetSession();
		QuickTransfer.ResetSession();
		EquipmentEffectCache.ActiveEffects.Clear();
		PlayerExtensions.Proxy = null;
		if (Settings.Dedicated) return;
		ContainerTabs.ResetSession();
		InventoryGuiPatches.ResetSession();
	}

	internal static void Shutdown()
	{
		ResetSession();
		initialized = false;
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
					Bags.Log?.Info("Bone reordering already installed by '" + postfix.owner + "'. Skipping ours.");
					return true;
				}
			}
			return false;
		}
		catch (Exception ex)
		{
			Bags.Log?.Warning("Could not inspect shoulder visual patches, applying bone reordering anyway: " + ex.Message);
			return false;
		}
	}

}
