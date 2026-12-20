// Adapted from UnderHeiz-CraftFromContainers 4.1.0 for AllInOne.
using System;
using System.Collections.Generic;
using HarmonyLib;

namespace AllInOne;

internal static partial class CraftFromContainers
{
	// Manual use only. Never reorder the shared conversion list used by automation.
	internal static IEnumerable<ItemDrop> ManualInputs(Smelter furnace, string selected)
	{
		if (!string.IsNullOrEmpty(selected))
		{
			foreach (var recipe in furnace.m_conversion)
				if (recipe?.m_from && recipe.m_from.gameObject.name == selected && StationRecipeMenu.Known(recipe.m_from))
				{
					yield return recipe.m_from;
					break;
				}
		}
		foreach (var recipe in furnace.m_conversion)
			if (recipe?.m_from && recipe.m_from.gameObject.name != selected) yield return recipe.m_from;
	}

	[HarmonyPatch(typeof(Smelter), "OnAddOre")]
	public static class Smelter_OnAddOre_Patch
	{
		[HarmonyPrefix]
		public static bool AllInOne_AddOre(Smelter __instance, Humanoid user, ref ItemDrop.ItemData item, ZNetView ___m_nview, ref bool __result, bool __runOriginal)
		{
			if (!__runOriginal) return false;
			var player = Player.m_localPlayer;
			if (!player || user != player) return ___m_nview && ___m_nview.IsValid() && ___m_nview.IsOwner() && Settings.Ready;
			bool Reject(string message)
			{
				user.Message(MessageHud.MessageType.Center, message);
				return false;
			}
			__result = false;
			if (!___m_nview || !___m_nview.IsValid() || !Settings.Ready) return Reject(Loc.T("production.recipe.sync"));
			var record = ___m_nview.GetZDO();
			if (player.IsDead() || player.IsTeleporting() || LineDispatch.Reserved(record) ||
				!WorldAccess.Within(player.transform.position, record.GetPosition(), StationState.Reach) ||
				!WorldAccess.CanChange(record, player.GetPlayerID()) ||
				item != null && (item.m_stack <= 0 || !player.GetInventory().GetAllItems().Contains(item)))
				return Reject(Loc.T("production.recipe.retry"));
			int capacity = __instance.m_maxOre - __instance.GetQueueSize();
			if (capacity <= 0) return Reject("$msg_itsfull");
			if (!___m_nview.IsOwner())
			{
				if (!Stations.ManualOre.RequestControl(__instance, player, item, FillOre))
					return Reject(Loc.T("production.recipe.retry"));
				return false;
			}
			var selected = record.GetString(SaveKeys.StationInput);
			// Explicit stacks go through vanilla's recipe check unchanged.
			if (item != null || selected.Length == 0 && !HandlesOre) return true;
			bool fill = FillOre;
			var inventory = user.GetInventory();
			int limit = fill ? capacity : 1;
			int sent = 0;
			string first = null;
			bool mixed = false;
			void Send(ItemDrop.ItemData ore, int count)
			{
				first ??= ore.m_shared.m_name;
				mixed |= first != ore.m_shared.m_name;
				for (int i = 0; i < count; ++i) ___m_nview.InvokeRPC("RPC_AddOre", ore.m_dropPrefab.name, ore.m_cheated);
				sent += count;
			}

			// Exhaust usable carried inputs before searching nearby boxes, even
			// when a box contains the preferred ore and the player carries another.
			var inputs = ManualInputs(__instance, selected);
			var blocked = fill ? oreDisallowTypes.Value.Split(',') : null;
			if (fill) ResourceTurn.ManualStation(__instance);
			foreach (var input in inputs)
			{
				var name = input.m_itemData.m_shared.m_name;
				if (Storage.KeptItems.Contains(name)) continue;
				var carried = inventory.GetItem(name);
				if (carried?.m_dropPrefab == null || carried.m_dropPrefab.name != input.gameObject.name ||
					!__instance.IsItemAllowed(carried.m_dropPrefab.name)) continue;
				if (!fill)
				{
					item = carried;
					return true;
				}
				if (Array.IndexOf(blocked, carried.m_dropPrefab.name) >= 0) continue;
				int take = Math.Min(limit - sent, inventory.CountItems(name));
				if (take <= 0) continue;
				inventory.RemoveItem(name, take);
				Send(carried, take);
				if (sent == limit) break;
			}
			if (!HandlesOre)
			{
				// The separate FeedFromContainers path still lets vanilla try
				// other inputs when the preferred one cannot be pulled.
				if (selected.Length != 0 && __instance.IsItemAllowed(selected) && StationRecipeMenu.Known(StationRecipeMenu.Find(selected)))
				{
					bool Matches(ItemDrop.ItemData candidate) => candidate?.m_dropPrefab?.name == selected;
					if (StationFeed.PullOne(inventory, Matches)) item = inventory.GetAllItems().Find(Matches);
				}
				return true;
			}
			if (sent < limit)
			{
				if (!fill) ResourceTurn.ManualStation(__instance);
				var center = user.transform.position;
				var boxes = GetNearbyContainers(center, ordered: true, use: MaterialUse.Feed);
				blocked ??= oreDisallowTypes.Value.Split(',');
				foreach (var input in inputs)
				{
					var prefab = input.gameObject.name;
					if (Array.IndexOf(blocked, prefab) >= 0 || StationFeed.IsRareWoodPrefab(prefab) ||
						!__instance.IsItemAllowed(prefab)) continue;
					var name = input.m_itemData.m_shared.m_name;
					foreach (var box in boxes)
					{
						var ore = box.GetInventory().GetItem(name);
						if (ore?.m_dropPrefab?.name != prefab) continue;
						int take = GetPullAmount(box.GetInventory(), name, limit - sent);
						if (!Take(box, center, name, take, record, selected, prefab)) continue;
						Send(ore, take);
						if (sent == limit) break;
					}
					if (sent == limit) break;
				}
			}
			if (sent == 0) return true;
			user.Message(MessageHud.MessageType.Center, mixed ? Loc.T("production.recipe.mixed", sent) :
				Loc.T("production.recipe.added", Loc.GameText(first), sent));
			__result = true;
			return false;
		}
	}
}
