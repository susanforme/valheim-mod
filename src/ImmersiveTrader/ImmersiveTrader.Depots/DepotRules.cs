using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using HypnoCode;
using ImmersiveTrader.Components;
using ImmersiveTrader.Models;
using TMPro;
using UnityEngine;

namespace ImmersiveTrader.Depots;

internal static class DepotRules
{
	[HarmonyPatch(typeof(Player), "HaveRequirements", new Type[]
	{
		typeof(Recipe),
		typeof(bool),
		typeof(int),
		typeof(int)
	})]
	internal static class OnePerTraderPatch
	{
		private static void Postfix(Player __instance, Recipe recipe, bool discover, ref bool __result)
		{
			if (!(!__result | discover) && Depot.IsRecipe(recipe) && !__instance.NoCostCheat())
			{
				string text = BenchTrader(__instance);
				if (text.Length > 0 && Has(__instance, text))
				{
					__result = false;
				}
			}
		}
	}

	[HarmonyPatch(typeof(InventoryGui), "UpdateRecipe")]
	internal static class DescriptionPatch
	{
		private static void Postfix(InventoryGui __instance, InventoryGui.RecipeDataPair ___m_selectedRecipe)
		{
			try
			{
				Player localPlayer = Player.m_localPlayer;
				if (localPlayer == null || __instance.m_recipeDecription == null)
				{
					return;
				}
				Recipe recipe = ___m_selectedRecipe.Recipe;
				if (!(recipe == null) && Depot.IsRecipe(recipe))
				{
					string text = BenchTrader(localPlayer);
					if (text.Length > 0 && Has(localPlayer, text))
					{
						TMP_Text recipeDecription = __instance.m_recipeDecription;
						recipeDecription.text = recipeDecription.text + "\n\n<color=#ff6a5a>" + Tr.F("You already have the Depot of {0}.", TraderName(text)) + "</color>";
					}
				}
			}
			catch (Exception ex)
			{
				LogLimit.Warn(Plugin.Log, "depot.description", "The Depot's note could not be added: " + ex.Message);
			}
		}
	}

	[HarmonyPatch(typeof(InventoryGui), "DoCrafting")]
	internal static class CraftedPatch
	{
		private static void Postfix(Player player)
		{
			if (player == null)
			{
				return;
			}
			string trader = BenchTrader(player);
			foreach (ItemDrop.ItemData allItem in player.GetInventory().GetAllItems())
			{
				if (Depot.Is(allItem) && Depot.Owner(allItem) == 0L)
				{
					Depot.Mark(allItem, player.GetPlayerID(), trader);
				}
			}
		}
	}

	[HarmonyPatch(typeof(Player), "UpdatePlacementGhost")]
	internal static class GhostPatch
	{
		private static void Prefix(Player __instance)
		{
			placingDepot = Depot.IsPiece(Ghost(__instance));
		}

		private static void Postfix(Player __instance)
		{
			GameObject gameObject = Ghost(__instance);
			if (Depot.IsPiece(gameObject) && gameObject.activeSelf && Denial(__instance, gameObject.transform.position) != null)
			{
				FieldInfo fieldInfo = AccessTools.Field(typeof(Player), "m_placementStatus");
				fieldInfo.SetValue(__instance, Enum.Parse(fieldInfo.FieldType, "Invalid"));
				AccessTools.Method(typeof(Player), "SetPlacementGhostValid").Invoke(__instance, new object[1] { false });
			}
		}

		private static void Finalizer()
		{
			placingDepot = false;
		}
	}

	[HarmonyPatch(typeof(Location), "IsInsideNoBuildLocation")]
	internal static class NoBuildPatch
	{
		private static bool Prefix(ref bool __result)
		{
			if (!placingDepot)
			{
				return true;
			}
			__result = false;
			return false;
		}
	}

	[HarmonyPatch(typeof(Player), "TryPlacePiece")]
	internal static class PlacePatch
	{
		private static void Prefix(Player __instance, Piece piece)
		{
			used = ((piece != null && Depot.IsPiece(piece.gameObject)) ? InHand(__instance) : null);
		}

		private static void Postfix(Player __instance, Piece piece, bool __result)
		{
			if (!(piece == null) && Depot.IsPiece(piece.gameObject) && !__result)
			{
				used = null;
				GameObject gameObject = Ghost(__instance);
				string text = ((gameObject != null) ? Denial(__instance, gameObject.transform.position) : null);
				if (text != null)
				{
					Say(__instance, text);
				}
			}
		}
	}

	[HarmonyPatch(typeof(Player), "UpdatePlacement")]
	internal static class SpentPatch
	{
		private static void Postfix(Player __instance)
		{
			if (DepotRules.used != null && !(__instance != Player.m_localPlayer))
			{
				ItemDrop.ItemData used = DepotRules.used;
				DepotRules.used = null;
				if (Depot.Is(used))
				{
					__instance.UnequipItem(used, triggerEquipEffects: false);
					__instance.GetInventory().RemoveItem(used);
				}
			}
		}
	}

	[HarmonyPatch(typeof(Piece), "SetCreator")]
	internal static class ClaimPatch
	{
		private static void Postfix(Piece __instance, long __0)
		{
			DepotChest component = __instance.GetComponent<DepotChest>();
			Player localPlayer = Player.m_localPlayer;
			if (!(component == null) && !(localPlayer == null) && __0 == localPlayer.GetPlayerID())
			{
				ItemDrop.ItemData item = InHand(localPlayer);
				string text = (Depot.Is(item) ? Depot.Trader(item) : string.Empty);
				if (text.Length == 0)
				{
					text = CampAt(__instance.transform.position, string.Empty)?.TraderId ?? string.Empty;
				}
				component.Claim(text, localPlayer.GetPlayerName());
			}
		}
	}

	[HarmonyPatch(typeof(Player), "UpdateKnownRecipesList")]
	internal static class KnownPatch
	{
		private static void Prefix(Player __instance)
		{
			if (AccessTools.Field(typeof(Player), "m_knownRecipes")?.GetValue(__instance) is HashSet<string> hashSet)
			{
				hashSet.Add("Depot");
			}
		}
	}

	[HarmonyPatch(typeof(Player), "RemovePiece")]
	internal static class TakeBackPatch
	{
		private static bool Prefix(Player __instance, ref bool __result)
		{
			GameCamera instance = GameCamera.instance;
			if (instance == null)
			{
				return true;
			}
			int value = Traverse.Create(__instance).Field("m_removeRayMask").GetValue<int>();
			if (!Physics.Raycast(instance.transform.position, instance.transform.forward, out var hitInfo, 50f, value) || Vector3.Distance(hitInfo.point, __instance.m_eye.position) >= __instance.m_maxPlaceDistance)
			{
				return true;
			}
			DepotChest componentInParent = hitInfo.collider.GetComponentInParent<DepotChest>();
			if (componentInParent == null)
			{
				return true;
			}
			__result = Take(__instance, componentInParent);
			return false;
		}
	}

	[HarmonyPatch(typeof(Container), "Awake")]
	internal static class ChestSeenPatch
	{
		private static void Postfix(Container __instance)
		{
			Inventory inventory = __instance.GetInventory();
			if (inventory != null && __instance.GetComponent<TombStone>() == null && !Chests.TryGetValue(inventory, out object _))
			{
				Chests.Add(inventory, inventory);
			}
		}
	}

	[HarmonyPatch(typeof(Inventory), "AddItem", new Type[] { typeof(ItemDrop.ItemData) })]
	internal static class AddPatch
	{
		private static bool Prefix(Inventory __instance, ItemDrop.ItemData item, ref bool __result)
		{
			if (!Refused(__instance, item))
			{
				return true;
			}
			__result = false;
			return false;
		}
	}

	[HarmonyPatch(typeof(Inventory), "AddItem", new Type[]
	{
		typeof(ItemDrop.ItemData),
		typeof(Vector2i)
	})]
	internal static class AddAtPatch
	{
		private static bool Prefix(Inventory __instance, ItemDrop.ItemData item, ref bool __result)
		{
			if (!Refused(__instance, item))
			{
				return true;
			}
			__result = false;
			return false;
		}
	}

	[HarmonyPatch(typeof(Inventory), "AddItem", new Type[]
	{
		typeof(ItemDrop.ItemData),
		typeof(int),
		typeof(int),
		typeof(int),
		typeof(bool)
	})]
	internal static class AddSomeAtPatch
	{
		private static bool Prefix(Inventory __instance, ItemDrop.ItemData item, ref bool __result)
		{
			if (!Refused(__instance, item))
			{
				return true;
			}
			__result = false;
			return false;
		}
	}

	[HarmonyPatch(typeof(Inventory), "MoveItemToThis", new Type[]
	{
		typeof(Inventory),
		typeof(ItemDrop.ItemData)
	})]
	internal static class MovePatch
	{
		private static bool Prefix(Inventory __instance, ItemDrop.ItemData item)
		{
			return !Refused(__instance, item);
		}
	}

	[HarmonyPatch(typeof(Inventory), "MoveItemToThis", new Type[]
	{
		typeof(Inventory),
		typeof(ItemDrop.ItemData),
		typeof(int),
		typeof(int),
		typeof(int)
	})]
	internal static class MoveAtPatch
	{
		private static bool Prefix(Inventory __instance, ItemDrop.ItemData item, ref bool __result)
		{
			if (!Refused(__instance, item))
			{
				return true;
			}
			__result = false;
			return false;
		}
	}

	[HarmonyPatch(typeof(InventoryGrid), "DropItem")]
	internal static class SwapPatch
	{
		private static bool Prefix(InventoryGrid __instance, Inventory fromInventory, ItemDrop.ItemData item, Vector2i pos, ref bool __result)
		{
			Inventory inventory = __instance.GetInventory();
			if (inventory == null || item == null)
			{
				return true;
			}
			ItemDrop.ItemData itemAt = inventory.GetItemAt(pos.x, pos.y);
			if (!Refused(inventory, item) && (itemAt == null || itemAt == item || !Refused(fromInventory, itemAt)))
			{
				return true;
			}
			__result = false;
			return false;
		}
	}

	[HarmonyPatch(typeof(ItemDrop), "CanPickup")]
	internal static class CanPickupPatch
	{
		private static void Postfix(ItemDrop __instance, ref bool __result)
		{
			if (__result && Anothers(__instance.m_itemData))
			{
				__result = false;
			}
		}
	}

	[HarmonyPatch(typeof(Humanoid), "Pickup")]
	internal static class PickupPatch
	{
		private static bool Prefix(Humanoid __instance, GameObject go, ref bool __result)
		{
			ItemDrop itemDrop = ((go != null) ? go.GetComponent<ItemDrop>() : null);
			if (itemDrop == null || __instance != Player.m_localPlayer || !Anothers(itemDrop.m_itemData))
			{
				return true;
			}
			Say((Player)__instance, Tr.T("This is not your Depot."));
			__result = false;
			return false;
		}
	}

	private static bool placingDepot;

	private static ItemDrop.ItemData? used;

	private static readonly ConditionalWeakTable<Inventory, object> Chests = new ConditionalWeakTable<Inventory, object>();

	private static string TraderName(string id)
	{
		TraderDefinition traderDefinition = TraderRegistry.Traders.FirstOrDefault((TraderDefinition t) => t.Id == id);
		if (!(traderDefinition != null))
		{
			return id;
		}
		return Tr.T(traderDefinition.Name);
	}

	private static void Say(Player player, string text)
	{
		player.Message(MessageHud.MessageType.Center, text);
	}

	private static ItemDrop.ItemData? InHand(Player player)
	{
		return Traverse.Create(player).Method("GetRightItem").GetValue<ItemDrop.ItemData>();
	}

	private static TraderCampBlueprint? CampAt(Vector3 point, string trader)
	{
		return TraderCampBlueprint.Loaded().FirstOrDefault((TraderCampBlueprint c) => (trader.Length == 0 || c.TraderId == trader) && c.InDome(point));
	}

	private static bool Placed(long owner, string trader)
	{
		return DepotChest.All.Any((DepotChest c) => c != null && c.Owner == owner && c.Trader == trader);
	}

	private static bool Has(Player player, string trader)
	{
		if (!player.GetInventory().GetAllItems().Any((ItemDrop.ItemData i) => Depot.Is(i) && Depot.Trader(i) == trader))
		{
			return Placed(player.GetPlayerID(), trader);
		}
		return true;
	}

	private static string? Denial(Player player, Vector3 point)
	{
		ItemDrop.ItemData item = InHand(player);
		if (!Depot.Is(item))
		{
			return null;
		}
		long num = Depot.Owner(item);
		if (num != 0L && num != player.GetPlayerID())
		{
			return Tr.T("This is not your Depot.");
		}
		string text = Depot.Trader(item);
		TraderCampBlueprint traderCampBlueprint = CampAt(point, text);
		if (traderCampBlueprint == null)
		{
			if (text.Length <= 0)
			{
				return Tr.T("A Depot can only stand inside a trader's dome.");
			}
			return Tr.F("This Depot can only stand inside the dome of {0}.", TraderName(text));
		}
		if (!Placed(player.GetPlayerID(), traderCampBlueprint.TraderId))
		{
			return null;
		}
		return Tr.T("Your Depot already stands in this camp.");
	}

	private static string BenchTrader(Player player)
	{
		return TraderTable.TraderHere(player);
	}

	private static GameObject? Ghost(Player player)
	{
		return Traverse.Create(player).Field("m_placementGhost").GetValue<GameObject>();
	}

	private static bool Take(Player player, DepotChest chest)
	{
		Piece component = chest.GetComponent<Piece>();
		Container component2 = chest.GetComponent<Container>();
		ZNetView component3 = chest.GetComponent<ZNetView>();
		if (component == null || component2 == null || component3 == null || !component3.IsValid())
		{
			return false;
		}
		if (!PrivateArea.CheckAccess(component.transform.position))
		{
			Say(player, "$msg_privatezone");
			return false;
		}
		if (chest.Owner != player.GetPlayerID())
		{
			Say(player, Tr.T("This is not your Depot."));
			return false;
		}
		if (component2.IsInUse() || component2.GetInventory().NrOfItems() > 0)
		{
			Say(player, Tr.T("Empty your Depot first."));
			return false;
		}
		GameObject itemPrefab = ObjectDB.instance.GetItemPrefab("IT_Depot");
		ItemDrop itemDrop = ((itemPrefab != null) ? itemPrefab.GetComponent<ItemDrop>() : null);
		if (itemDrop == null)
		{
			return false;
		}
		ItemDrop.ItemData itemData = itemDrop.m_itemData.Clone();
		itemData.m_dropPrefab = itemPrefab;
		itemData.m_stack = 1;
		itemData.m_customData = new Dictionary<string, string>();
		Depot.Mark(itemData, player.GetPlayerID(), chest.Trader);
		if (!player.GetInventory().CanAddItem(itemData, 1) || !player.GetInventory().AddItem(itemData))
		{
			Say(player, Tr.T("No room in your backpack."));
			return false;
		}
		component.m_placeEffect?.Create(component.transform.position, component.transform.rotation, component.transform);
		component3.ClaimOwnership();
		ZNetScene.instance.Destroy(chest.gameObject);
		return true;
	}

	private static bool Refused(Inventory target, ItemDrop.ItemData? item)
	{
		if (!Depot.Is(item) || target == null)
		{
			return false;
		}
		if (Chests.TryGetValue(target, out object _))
		{
			return true;
		}
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer != null && target == localPlayer.GetInventory())
		{
			return Anothers(item);
		}
		return false;
	}

	private static bool Anothers(ItemDrop.ItemData? item)
	{
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null || !Depot.Is(item))
		{
			return false;
		}
		long num = Depot.Owner(item);
		if (num != 0L)
		{
			return num != localPlayer.GetPlayerID();
		}
		return false;
	}
}
