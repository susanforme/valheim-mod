// MSchmoecker VNEI 0.17.6. Keep the original UI component names for the bundled prefabs.
using System;
using System.IO;
using System.Linq;
using BepInEx;
using BepInEx.Bootstrap;
using Jotunn.Managers;
using ServerSync;
using UnityEngine;
using VNEI.Logic;
using VNEI.Patches;
using VNEI.UI;
using Plugin = VNEI.Plugin;

namespace AllInOne.Encyclopedia;

internal static class EncyclopediaModule
{
	private static CustomSyncedValue<string> blacklist;
	private static readonly string FileName = Path.Combine(Paths.ConfigPath, "Anonymous.AllInOne.Encyclopedia.blacklist.txt");
	private static readonly string Legacy = Path.Combine(Paths.ConfigPath, "com.maxsch.valheim.vnei.blacklist.txt");
	private static string Source => File.Exists(FileName) ? FileName : Legacy;
	private static string loadedFrom;
	private static DateTime stamp;
	private static float pollFile;
	private static ZNetScene world;
	private static InventoryGui inventory;
	private static bool registered, indexed, clientFailed, attached, knownOnly, filtered;
	private static string entries, fileContents;

	internal static bool RulesReady => ZNet.instance && world && world == ZNetScene.instance &&
		Settings.Ready && filtered == Plugin.useBlacklist.Value && entries == Plugin.ExtraBlacklist.Value &&
		fileContents != "\n" && fileContents == blacklist.Value;

	internal static bool Active => indexed && Plugin.Enabled.Value && RulesReady && inventory && inventory == InventoryGui.instance && Player.m_localPlayer;

	internal static void Initialize()
	{
		Plugin.Bind();
		blacklist = new CustomSyncedValue<string>(Settings.Sync, NetworkProtocol.EncyclopediaBlacklist, ReadBlacklist());
		if (Settings.Dedicated) return;
		if (Chainloader.PluginInfos.ContainsKey(Plugin.ModGuid))
		{
			AllInOnePlugin.Log.LogWarning(Loc.T("EncyclopediaModule.Standalone_VNEI_detected_Remove_it_and_restart"));
			return;
		}
		Plugin.RegisterClient();
		KnownRecipesPatches.OnUpdateKnownRecipes += Indexing.UpdateKnown;
		Localization.OnLanguageChange += ResetClient;
		registered = true;
	}

	private static string ReadBlacklist()
	{
		try
		{
			loadedFrom = Source;
			stamp = File.GetLastWriteTimeUtc(loadedFrom);
			return File.Exists(loadedFrom) ? string.Join(",", File.ReadAllLines(loadedFrom).Select(name => name.Trim())) : "";
		}
		catch (Exception error)
		{
			AllInOnePlugin.Log.LogError(Loc.T("EncyclopediaModule.Could_not_read_the_blacklist_Encyclopedia_paused") + error.Message);
			return "\n";
		}
	}

	internal static void Tick()
	{
		bool show = registered && Plugin.Enabled.Value;
		if (!ZNet.instance || ZNet.instance.HaveStopped || !ZNetScene.instance || !Settings.Ready ||
			(!show && !ZNet.instance.IsServer()))
		{
			if (!ReferenceEquals(world, null)) Reset();
			return;
		}
		if (Settings.Sync.IsSourceOfTruth && Time.unscaledTime >= pollFile)
		{
			pollFile = Time.unscaledTime + 2f;
			if (blacklist.Value == "\n" || loadedFrom != Source || File.GetLastWriteTimeUtc(loadedFrom) != stamp)
			{
				var list = ReadBlacklist();
				if (list != blacklist.Value) blacklist.Value = list;
			}
		}
		if (world != ZNetScene.instance || entries != Plugin.ExtraBlacklist.Value || fileContents != blacklist.Value ||
			filtered != Plugin.useBlacklist.Value)
		{
			if (world != ZNetScene.instance) Reset();
			else ResetClient();
			world = ZNetScene.instance;
			entries = Plugin.ExtraBlacklist.Value;
			fileContents = blacklist.Value;
			filtered = Plugin.useBlacklist.Value;
			if (fileContents == "\n")
			{
				AllInOnePlugin.Log.LogError(Loc.T("EncyclopediaModule.Encyclopedia_unavailable_Check_the_server_blacklist"));
				return;
			}
			Plugin.LoadBlacklist(fileContents);
		}
		if (!RulesReady) return;
		// Hosts must still serve other players when their own encyclopedia is closed.
		EncyclopediaGrant.Poll();
		if (!show)
		{
			if (indexed || Indexing.InProgress || clientFailed) ResetClient();
			return;
		}
		if (inventory != InventoryGui.instance || attached != Plugin.AttachToCrafting() || knownOnly != Plugin.ShowOnlyKnown)
		{
			ResetClient();
			inventory = InventoryGui.instance;
			attached = Plugin.AttachToCrafting();
			knownOnly = Plugin.ShowOnlyKnown;
		}
		if (clientFailed || !inventory || !Player.m_localPlayer || !ObjectDB.instance || !GUIManager.CustomGUIFront) return;
		try
		{
			if (!indexed)
			{
				Plugin.Instance.LoadAssets();
				if (!Indexing.IndexFrame()) return;
				Plugin.isUiOpen = !Plugin.hideUIAtStartup.Value;
				Indexing.UpdateKnown();
				Plugin.GetMainUI().CreateBaseUI();
				indexed = true;
				if (attached && !Plugin.IsAugaLoaded()) MainVneiHandler.Instance.UpdateTabPosition();
			}
			Plugin.Instance.Update();
		}
		catch (Exception error)
		{
			clientFailed = true;
			Close();
			AllInOnePlugin.Log.LogError(Loc.T("EncyclopediaModule.Encyclopedia_failed_to_load_Check_versions_and") + error);
		}
	}

	private static void Close()
	{
		indexed = false;
		if (!registered) return;
		if (Plugin.IsAugaLoaded()) MainVneiHandlerAuga.Instance.Close();
		else MainVneiHandler.Instance.Close();
		SelectUITest.Close();
		UndoManager.Instance.GetQueue(BaseUI.HistoryQueueKey).Reset();
		Indexing.Reset();
	}

	private static void ResetClient()
	{
		EncyclopediaGrant.CancelPending();
		if (indexed) Close();
		else if (Indexing.InProgress) Indexing.Reset();
		inventory = null;
		clientFailed = false;
	}

	private static void Reset()
	{
		ResetClient();
		EncyclopediaGrant.Reset();
		world = null;
	}

	internal static void Shutdown()
	{
		Reset();
		if (!registered) return;
		Localization.OnLanguageChange -= ResetClient;
		KnownRecipesPatches.OnUpdateKnownRecipes -= Indexing.UpdateKnown;
		Plugin.Instance.Shutdown();
		registered = false;
	}
}
