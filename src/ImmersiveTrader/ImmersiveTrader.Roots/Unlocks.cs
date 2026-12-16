using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace ImmersiveTrader.Roots;

internal static class Unlocks
{
	[HarmonyPatch(typeof(Player), "HaveRequirements", new Type[]
	{
		typeof(Piece),
		typeof(Player.RequirementMode)
	})]
	private static class PiecePatch
	{
		private static void Postfix(Player __instance, Piece piece, Player.RequirementMode mode, ref bool __result)
		{
			if (mode == Player.RequirementMode.IsKnown && (bool)piece)
			{
				string prefabName = Utils.GetPrefabName(piece.gameObject);
				string value;
				if (prefabName == "IT_ScrewPress")
				{
					__result = KnowsStation(__instance, "piece_preptable");
				}
				else if (PieceKey.TryGetValue(prefabName, out value))
				{
					__result = Knows(__instance, value) && KnowsStationOf(__instance, piece);
				}
			}
		}
	}

	[HarmonyPatch(typeof(Player), "AddKnownPiece")]
	private static class QuietSaplingPatch
	{
		[HarmonyPriority(800)]
		private static bool Prefix(Player __instance, Piece piece)
		{
			if (!piece || !Saplings.Contains(Utils.GetPrefabName(piece.gameObject)))
			{
				return true;
			}
			if (KnownRecipes?.GetValue(__instance) is HashSet<string> hashSet && hashSet.Add(piece.m_name) && (bool)Hud.instance && (bool)Hud.instance.m_buildUi)
			{
				Hud.instance.m_buildUi.AddRecentPiece(piece);
			}
			return false;
		}
	}

	[HarmonyPatch(typeof(Player), "AddKnownItem")]
	private static class SeedsWithFlowerPatch
	{
		private static void Postfix(Player __instance, ItemDrop.ItemData item)
		{
			if (item?.m_shared == null || !ObjectDB.instance)
			{
				return;
			}
			string name = item.m_shared.m_name;
			PlantItem plantItem;
			if (name == PlantCatalog.Items[1].Name)
			{
				plantItem = PlantCatalog.Items[0];
			}
			else
			{
				plantItem = ((name == PlantCatalog.Items[3].Name) ? PlantCatalog.Items[2] : null);
			}
			if (plantItem != null)
			{
				GameObject itemPrefab = ObjectDB.instance.GetItemPrefab(plantItem.Prefab);
				ItemDrop itemDrop = (itemPrefab ? itemPrefab.GetComponent<ItemDrop>() : null);
				if ((bool)itemDrop)
				{
					__instance.AddKnownItem(itemDrop.m_itemData);
				}
			}
		}
	}

	private static readonly Dictionary<string, string> PieceKey = new Dictionary<string, string>
	{
		{ "IT_Smokehouse", "IT_Clay" },
		{ "IT_DryingRack", "IT_Clay" },
		{ "IT_SaltPan", "IT_Clay" },
		{ "IT_MosquitoTrap", "IT_MosquitoNet" },
		{ "IT_RosemaryPlanter", "IT_RosemaryRoot" },
		{ "IT_FlytrapPlanter", "IT_LiveFlytrap" },
		{ "IT_OysterWall", "IT_OysterMycelium" },
		{ "IT_RowanSapling", "IT_RowanBunch" }
	};

	private const string Press = "IT_ScrewPress";

	private const string PrepTable = "piece_preptable";

	internal static readonly HashSet<string> Saplings = new HashSet<string>();

	private static readonly FieldInfo KnownRecipes = AccessTools.Field(typeof(Player), "m_knownRecipes");

	private static readonly FieldInfo Stations = AccessTools.Field(typeof(Player), "m_knownStations");

	private static bool Knows(Player player, string prefab)
	{
		GameObject gameObject = (ObjectDB.instance ? ObjectDB.instance.GetItemPrefab(prefab) : null);
		ItemDrop itemDrop = (gameObject ? gameObject.GetComponent<ItemDrop>() : null);
		if ((bool)itemDrop)
		{
			return player.IsMaterialKnown(itemDrop.m_itemData.m_shared.m_name);
		}
		return false;
	}

	private static bool KnowsStation(Player player, string prefab)
	{
		GameObject gameObject = (ZNetScene.instance ? ZNetScene.instance.GetPrefab(prefab) : null);
		CraftingStation craftingStation = (gameObject ? gameObject.GetComponent<CraftingStation>() : null);
		if ((bool)craftingStation && Stations?.GetValue(player) is Dictionary<string, int> dictionary)
		{
			return dictionary.ContainsKey(craftingStation.m_name);
		}
		return false;
	}

	private static bool KnowsStationOf(Player player, Piece piece)
	{
		if ((bool)piece.m_craftingStation)
		{
			if (Stations?.GetValue(player) is Dictionary<string, int> dictionary)
			{
				return dictionary.ContainsKey(piece.m_craftingStation.m_name);
			}
			return false;
		}
		return true;
	}
}
