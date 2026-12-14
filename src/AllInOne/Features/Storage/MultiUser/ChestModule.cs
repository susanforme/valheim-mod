// MultiUserChest 0.6.2 by MSchmoecker. The current container owner remains the only writer.
using System.Runtime.CompilerServices;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.MultiUser
{
	[HarmonyPatch]
	internal static class ChestModule
	{
		private static ConfigEntry<bool> enabled;
		private static ZDOMan world;
		private static ConditionalWeakTable<Inventory, Container> boxes = new();
		private static ConditionalWeakTable<ItemDrop.ItemData, Inventory> sources = new();

		internal static bool Enabled => Settings.Ready && enabled?.Value == true;

		internal static void Initialize()
		{
			enabled = Settings.Module("MultiUserChest", "Enabled", true, Loc.T("ChestModule.Storage_Shared_chests"), Loc.T("ChestModule.Enabled"),
				Loc.T("config.ChestModule.Enabled.help"));
		}

		internal static void Tick()
		{
			if (world != ZDOMan.instance)
			{
				world = ZDOMan.instance;
				ChestAuthority.Clear();
				Client.ChestTransfers.Clear();
				if (world == null) { boxes = new(); sources = new(); }
			}
			if (world == null || !ZNet.instance || !ZNetScene.instance) return;
			if (Settings.Dedicated && Enabled) InventorySize.EnsurePrefabs();
			ChestAuthority.Tick();
			if (!Settings.Dedicated && Settings.Ready) Client.ChestTransfers.Tick();
		}

		internal static bool Shareable(Container box) => box && box.m_inventory != null &&
			box.m_nview && box.m_nview.IsValid() && !box.m_nview.GetZDO().GetBool(SaveKeys.ChestIgnore) &&
			box.GetType().FullName != "OdinShip.ShipContainer";

		// Reading or transferring one stack through the current owner never requires
		// an ownership handoff. A logistics lease, however, is always exclusive.
		internal static bool AllowsNearby(ZDO record, Container live)
		{
			if (Logistics.LogisticsModule.Reserved(record)) return false;
			if (record.GetInt(ZDOVars.s_inUse) == 0 && (!live || !live.IsInUse())) return true;
			return Enabled && (!live || Shareable(live));
		}

		internal static bool Remote(Inventory inventory, out Container box)
		{
			box = null;
			return inventory != null && boxes.TryGetValue(inventory, out box) && Shareable(box) &&
				!box.m_loading && !box.m_nview.IsOwner();
		}

		internal static Inventory Source(ItemDrop.ItemData item) =>
			item != null && sources.TryGetValue(item, out var inventory) ? inventory : null;

		[HarmonyPostfix, HarmonyPatch(typeof(Container), "Awake")]
		private static void Attach(Container __instance)
		{
			if (__instance.m_inventory == null) return;
			boxes.Remove(__instance.m_inventory);
			boxes.Add(__instance.m_inventory, __instance);
			Track(__instance.m_inventory);
		}

		[HarmonyPostfix, HarmonyPatch(typeof(Inventory), "Changed")]
		private static void Track(Inventory __instance)
		{
			if (Settings.Dedicated || !boxes.TryGetValue(__instance, out _)) return;
			foreach (var item in __instance.GetAllItems())
			{
				sources.Remove(item);
				sources.Add(item, __instance);
			}
		}

		[HarmonyPrefix, HarmonyPatch(typeof(Container), "RPC_RequestOpen")]
		private static bool Open(Container __instance, long uid, long playerID) =>
			Grant(__instance, uid, playerID, "RPC_OpenResponse");

		[HarmonyPrefix, HarmonyPatch(typeof(Container), "RPC_RequestStack")]
		private static bool Stack(Container __instance, long uid, long playerID) =>
			Grant(__instance, uid, playerID, "RPC_StackResponse");

		private static bool Grant(Container box, long sender, long id, string response)
		{
			if (!Shareable(box) || !box.m_nview.IsOwner() || (Settings.Ready && !Enabled)) return true;
			var player = Player.GetPlayer(id);
			bool allowed = Enabled && player && !player.IsDead() && player.m_nview && player.m_nview.IsValid() &&
				player.m_nview.GetZDO().GetOwner() == sender && box.CheckAccess(id) &&
				(response != "RPC_OpenResponse" || Vector3.Distance(player.transform.position, box.transform.position) <=
					player.m_maxInteractDistance + 1f + Mathf.Max(0f, box.m_hoverOffset)) &&
				(!box.m_checkGuardStone || WardAccess.Allows(box.transform.position, id));
			// A free box can still be handed off for crafting and automation. Never take
			// ownership away from an active user, cart driver or a pending transaction.
			if (allowed && !box.IsInUse() && !(box.m_wagon && box.m_wagon.InUse()) &&
				string.IsNullOrEmpty(box.m_nview.GetZDO().GetString(SaveKeys.ChestReceipts))) return true;
			if (allowed) ZDOMan.instance.ForceSendZDO(sender, box.m_nview.GetZDO().m_uid);
			box.m_nview.InvokeRPC(sender, response, allowed);
			return false;
		}
	}
}
