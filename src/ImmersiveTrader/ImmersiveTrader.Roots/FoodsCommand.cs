using System;
using System.Linq;
using HarmonyLib;
using UnityEngine;

namespace ImmersiveTrader.Roots;

internal static class FoodsCommand
{
	internal const string Help = "it spawn food [Fxx] [1–20] [tier 1–3] | it spawn raw [1–20] | it spawn seeds|harvest|plants [1–50] | it garden nearby | it spawn garden [1–50] | it list food|plants|garden | it status | it paste <name>|clear | it copyarea <name> <x> <y> <z> [radius] [filter] | it dumpnear [radius] [filter] | it dumploc <location> | it dumpsprites ui|status|items [filter]|sprites <filter>|questitems|screen [seconds]";

	private static readonly string[] SpawnKinds = new string[10] { "food", "raw", "seeds", "seed", "harvest", "fruits", "fruit", "flowers", "plants", "garden" };

	private static readonly string[] Own = new string[7] { "status", "garden", "paste", "copyarea", "dumpnear", "dumploc", "dumpsprites" };

	internal static bool Handle(string[] args, Terminal context)
	{
		if (args.Length == 0)
		{
			return false;
		}
		string text = args[0].ToLowerInvariant();
		if ((!(text == "spawn") || args.Length < 2 || Array.IndexOf(SpawnKinds, args[1].ToLowerInvariant()) < 0) && Array.IndexOf(Own, text) < 0)
		{
			return false;
		}
		if (text == "garden" && args.Length == 1)
		{
			return false;
		}
		Run(args, context);
		return true;
	}

	internal static void ListKind(string kind, Terminal context)
	{
		if (kind == "food")
		{
			Run(new string[1] { "list" }, context);
		}
		else
		{
			Run(new string[1] { kind }, context);
		}
	}

	private static void Run(string[] args, Terminal context)
	{
		if (GardenObjects.Command(args, context) || Plants.Command(args, context) || DumpTools.Command(args, context))
		{
			return;
		}
		FoodDefinition[] all;
		if (args.Length >= 2 && args[0] == "spawn" && args[1] == "raw")
		{
			Player localPlayer = Player.m_localPlayer;
			if (!localPlayer || !ZNetScene.instance)
			{
				context.AddString("Enter a world first.");
				return;
			}
			int result = 1;
			if (args.Length > 2 && (!int.TryParse(args[2], out result) || result < 1 || result > 20))
			{
				context.AddString("it spawn raw [1–20]");
				return;
			}
			int num = 0;
			all = FoodCatalog.All;
			foreach (FoodDefinition foodDefinition in all)
			{
				GameObject prefab = ZNetScene.instance.GetPrefab(foodDefinition.Source);
				if ((bool)prefab)
				{
					Vector3 position = localPlayer.transform.position + localPlayer.transform.forward * 2.5f + localPlayer.transform.right * (((float)(num % 10) - 4.5f) * 0.5f) + localPlayer.transform.forward * ((float)(num / 10) * 0.5f) + Vector3.up * 0.5f;
					ItemDrop component = UnityEngine.Object.Instantiate(prefab, position, Quaternion.identity).GetComponent<ItemDrop>();
					if ((bool)component)
					{
						component.m_itemData.m_stack = Math.Min(result, component.m_itemData.m_shared.m_maxStackSize);
						AccessTools.Method(typeof(ItemDrop), "Save").Invoke(component, null);
						num++;
					}
				}
			}
			context.AddString("Spawned " + num + " raw foods.");
			return;
		}
		FoodCommandRequest request = FoodCommandRequest.Parse(args);
		if (!request.Valid)
		{
			context.AddString("it spawn food [Fxx] [1–20] [tier 1–3] | it spawn raw [1–20] | it spawn seeds|harvest|plants [1–50] | it garden nearby | it spawn garden [1–50] | it list food|plants|garden | it status | it paste <name>|clear | it copyarea <name> <x> <y> <z> [radius] [filter] | it dumpnear [radius] [filter] | it dumploc <location> | it dumpsprites ui|status|items [filter]|sprites <filter>|questitems|screen [seconds]");
			return;
		}
		if (request.Action == "status")
		{
			context.AddString("Foods: " + RootsModule.Registered.Count + "/" + FoodCatalog.All.Length * 3);
			foreach (FoodDefinition item in FoodCatalog.All.Where((FoodDefinition d) => !RootsModule.Registered.ContainsKey(d.Name)))
			{
				context.AddString("Missing: " + item.Id + " — " + item.Name + " (original: " + item.Source + ")");
			}
			Plants.Status(context);
			GardenObjects.Status(context);
			return;
		}
		if (request.Action == "list")
		{
			all = FoodCatalog.All;
			foreach (FoodDefinition foodDefinition2 in all)
			{
				context.AddString(foodDefinition2.Id + " — " + foodDefinition2.Name + " — " + foodDefinition2.Prefab);
			}
			return;
		}
		Player localPlayer2 = Player.m_localPlayer;
		if (!localPlayer2)
		{
			context.AddString("Enter a world first.");
			return;
		}
		FoodDefinition[] array = FoodCatalog.All.Where((FoodDefinition d) => request.Id == null || d.Id.Equals(request.Id, StringComparison.OrdinalIgnoreCase)).ToArray();
		if (array.Length == 0)
		{
			context.AddString("Unknown food ID.");
			return;
		}
		if (!ZNetScene.instance)
		{
			context.AddString("The world is not ready yet. Try again once it has loaded.");
			return;
		}
		int num2 = 0;
		all = array;
		for (int i = 0; i < all.Length; i++)
		{
			FoodDefinition foodDefinition3 = all[i].WithTier(request.Tier);
			if (!RootsModule.Registered.ContainsKey(foodDefinition3.Name))
			{
				context.AddString("Skipped " + foodDefinition3.Id + " — " + foodDefinition3.Name + "; check it status.");
				continue;
			}
			GameObject prefab2 = ZNetScene.instance.GetPrefab(foodDefinition3.Prefab);
			if (!prefab2)
			{
				context.AddString("Missing " + foodDefinition3.Prefab);
				continue;
			}
			Vector3 position2 = localPlayer2.transform.position + localPlayer2.transform.forward * (2f + (float)(num2 / 7) * 0.8f) + localPlayer2.transform.right * ((float)(num2 % 7 - 3) * 0.8f) + Vector3.up * 0.5f;
			try
			{
				ItemDrop component2 = UnityEngine.Object.Instantiate(prefab2, position2, Quaternion.identity).GetComponent<ItemDrop>();
				component2.m_itemData.m_stack = Math.Min(request.Amount, component2.m_itemData.m_shared.m_maxStackSize);
				AccessTools.Method(typeof(ItemDrop), "Save").Invoke(component2, null);
				num2++;
			}
			catch (Exception ex)
			{
				context.AddString("Spawn error " + foodDefinition3.Id + ": " + ex.Message);
				Debug.LogError("[ImmersiveTrader] Roots spawn " + foodDefinition3.Id + ": " + ex);
			}
		}
		context.AddString("Spawned " + num2 + " kinds of food in front of the player.");
	}
}
