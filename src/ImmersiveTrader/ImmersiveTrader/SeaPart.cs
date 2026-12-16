using System;
using System.Collections.Generic;
using HarmonyLib;
using HypnoCode.Sea;
using ImmersiveTrader.Quests;
using Jotunn.Managers;
using UnityEngine;

namespace ImmersiveTrader;

internal static class SeaPart
{
	[HarmonyPatch(typeof(ZNetScene), "Awake")]
	internal static class Register
	{
		[HarmonyPriority(0)]
		[HarmonyAfter(new string[] { "com.jotunn.jotunn", "p0kahontazz.coah" })]
		private static void Postfix(ZNetScene __instance)
		{
			if (!on)
			{
				return;
			}
			try
			{
				if (storage == null)
				{
					storage = new GameObject("IT_SeaPrefabs");
					storage.SetActive(value: false);
					UnityEngine.Object.DontDestroyOnLoad(storage);
				}
				SeaMod.Register(__instance, storage);
				DenPart.Register(__instance, storage);
			}
			catch (Exception ex)
			{
				Plugin.Log.LogError("IT sea: registration failed: " + ex);
			}
		}
	}

	[HarmonyPatch(typeof(ZNetScene), "OnDestroy")]
	internal static class Release
	{
		private static void Prefix()
		{
			if (!on)
			{
				return;
			}
			try
			{
				SeaMod.Release();
				DenPart.Release();
				if (storage != null)
				{
					UnityEngine.Object.Destroy(storage);
				}
				storage = null;
			}
			catch (Exception ex)
			{
				Plugin.Log.LogError("IT sea: release failed: " + ex);
			}
		}
	}

	private static bool on;

	private static GameObject storage;

	internal static void Start(Plugin plugin, Harmony harmony)
	{
		SeaSettings.Section = "Settings - Sea Content";
		SeaSettings.Tags = () => new object[1]
		{
			new ConfigurationManagerAttributes()
		};
		SeaSettings.ServerTags = (int order) => new object[1] { ConfigLayout.Attr(order, admin: true) };
		SeaMod.Awake(plugin.gameObject, plugin.Config);
		SeaHost.PlaceKeeper = RowanFisher.AnchorAt;
		SeaHost.ContractCargo = (bool barrel) => (!barrel) ? "IT_SeaPackage" : "IT_SeaBarrel";
		SeaHost.StampCargo = (ZDO zdo, long owner) =>
		{
			zdo.Set("it_owner", owner);
		};
		SeaHost.CargoItem = SeaCargo.Name;
		SeaHost.ContractCleared = (string key) =>
		{
			if (!QuestMerchants.Heard(key))
			{
				SeaContracts.Cleared(key);
			}
		};
		PrefabManager.OnVanillaPrefabsAvailable += SeaCargo.Register;
		Type[] patchTypes = SeaMod.PatchTypes;
		foreach (Type type in patchTypes)
		{
			try
			{
				harmony.CreateClassProcessor(type).Patch();
			}
			catch (Exception ex)
			{
				Plugin.Log.LogError("IT sea: patch " + type.Name + " failed and was skipped: " + ex.Message);
			}
		}
		on = true;
		DenPart.Start(plugin, harmony);
	}

	internal static void Command(string[] args, Terminal context)
	{
		string text = ((args.Length > 1) ? args[1].ToLowerInvariant() : "help");
		switch (text)
		{
		case "den":
			DenPart.Command(args, 2, null, context);
			return;
		case "storm":
		case "calm":
			if (args.Length > 2 && args[2].ToLowerInvariant() == "den")
			{
				DenPart.Command(args, 3, text == "storm", context);
				return;
			}
			break;
		}
		if (text == "help")
		{
			context.AddString("it event [storm|calm] den island1|2|5|6 - a pirate den ahead of you");
		}
		List<string> list = new List<string> { "it", "sea" };
		int num = 2;
		switch (text)
		{
		case "storm":
		case "calm":
			list.Add("event");
			num = 1;
			break;
		case "list":
			list.Add("events");
			break;
		case "ship":
		{
			string item;
			switch ((args.Length > 2) ? args[2].ToLowerInvariant() : "")
			{
			default:
				item = "pirates";
				break;
			case "status":
			case "clear":
			case "diag":
				item = "pirate";
				break;
			}
			list.Add(item);
			break;
		}
		default:
			list.Add(text);
			break;
		}
		for (int i = num; i < args.Length; i++)
		{
			list.Add(args[i]);
		}
		SeaCommands.Run(new SeaArgs(list.ToArray(), context));
	}
}
