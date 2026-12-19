using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using AllInOne.InventoryFeatures;
using AllInOne.SkillFeatures;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.Planting;

// A delivery preference never harvests the plant or names a reward. Only
// the winning vanilla RPC_Pick can call Drop, including bonus and extra drops.
[HarmonyPatch]
internal static class HarvestDelivery
{
	private sealed class Request
	{
		internal long Sender;
		internal int Revision;
		internal bool Skill;
		internal float Until;
	}

	private static readonly ConditionalWeakTable<Pickable, Request> Requests = new();
	private static (Pickable Crop, Player Actor) current;

	[HarmonyPostfix, HarmonyPatch(typeof(Pickable), "Awake")]
	private static void AllInOne_AttachDelivery(Pickable __instance)
	{
		var view = __instance.m_nview;
		if (!view || !view.IsValid()) return;
		view.Register<ZPackage>(NetworkProtocol.HarvestDelivery, (sender, packet) =>
		{
			if (!view || !view.IsValid() || !view.IsOwner() || !Settings.Ready || packet == null ||
				packet.Size() != 9 || !NetworkProtocol.TryReadHeader(packet) ||
				packet.ReadInt() != view.GetZDO().OwnerRevision || __instance.GetPicked()) return;
			Remember(__instance, sender, packet.ReadBool());
		});
	}

	private static void Remember(Pickable crop, long sender, bool skill)
	{
		var request = Requests.GetValue(crop, static _ => new Request());
		request.Sender = sender;
		request.Revision = crop.m_nview.GetZDO().OwnerRevision;
		request.Skill = skill;
		request.Until = Time.unscaledTime + 1;
	}

	[HarmonyPrefix, HarmonyPatch(typeof(Pickable), "Interact")]
	private static void AllInOne_RequestDelivery(Pickable __instance, Humanoid character, bool alt, bool __runOriginal)
	{
		if (!__runOriginal || Settings.Dedicated || !Settings.Ready || character != Player.m_localPlayer ||
			!character || !character.IsOwner() || __instance.GetPicked() || __instance.GetEnabled == 0) return;
		var config = ModContext.config;
		bool bulk = config.ModActive && config.EnableBulkHarvest &&
			(alt || ZInput.GetKey(config.KeyboardHarvestModifierKey, logWarning: false));
		if (!bulk && !Gathering.AreaPickup(__instance, Player.m_localPlayer)) return;
		var view = __instance.m_nview;
		if (!view || !view.IsValid()) return;
		if (view.IsOwner())
		{
			Remember(__instance, ZNet.GetUID(), !bulk);
			return;
		}
		var packet = NetworkProtocol.CreatePacket();
		packet.Write((int)view.GetZDO().OwnerRevision);
		packet.Write(!bulk);
		view.InvokeRPC(NetworkProtocol.HarvestDelivery, packet);
	}

	// Vanilla uses the local character for the pick effect even when a
	// headless server temporarily owns the crop during a zone handover.
	[HarmonyTranspiler, HarmonyPatch(typeof(Pickable), "RPC_Pick")]
	private static IEnumerable<CodeInstruction> AllInOne_PickEffect(IEnumerable<CodeInstruction> instructions)
	{
		var local = typeof(Player).GetField(nameof(Player.m_localPlayer), BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
		var id = typeof(Character).GetMethod(nameof(Character.GetZDOID));
		bool fromLocal = false;
		foreach (var op in instructions)
		{
			if (fromLocal && op.Calls(id))
			{
				op.opcode = OpCodes.Call;
				op.operand = typeof(HarvestDelivery).GetMethod(nameof(EffectActor), BindingFlags.Static | BindingFlags.NonPublic);
			}
			fromLocal = op.LoadsField(local);
			yield return op;
		}
	}

	private static ZDOID EffectActor(Character local) => local ? local.GetZDOID() : ZDOID.None;

	[HarmonyPrefix, HarmonyPatch(typeof(Pickable), "RPC_Pick")]
	private static void AllInOne_BeginDelivery(Pickable __instance, long sender, out (Pickable, Player) __state)
	{
		__state = current;
		current = default;
		var view = __instance.m_nview;
		if (!Settings.Ready || !view || !view.IsValid() || !view.IsOwner() || __instance.GetPicked() ||
			!Requests.TryGetValue(__instance, out var request) || request.Sender != sender) return;
		Requests.Remove(__instance);
		if (request.Until < Time.unscaledTime || request.Revision != view.GetZDO().OwnerRevision) return;
		float radius;
		if (!request.Skill)
		{
			if (!ModContext.config.AllowBulkHarvest) return;
			radius = ModContext.config.HarvestRadius;
		}
		else if (PerkConfig.EnableGathering?.Value == true && PerkConfig.EnableGatheringAOE?.Value == true)
			radius = PerkConfig.GatheringRangeFactor.Value;
		else
		{
			var settings = SkillServices.Settings;
			if (settings?.FarmingEnhancementsEnabled.Value != true || !settings.ForagingAoeHarvestEnabled.Value) return;
			radius = Mathf.Max(settings.ForagingAoeRadiusAtUnlock.Value, settings.ForagingAoeRadiusAt100.Value);
		}
		foreach (var player in Player.GetAllPlayers())
		{
			if (!player || player.IsDead() || player.IsTeleporting() || !player.m_nview || !player.m_nview.IsValid() ||
				player.m_nview.GetZDO().GetOwner() != sender) continue;
			var target = __instance.transform.position;
			if (WorldAccess.Within(player.transform.position, target, player.m_maxInteractDistance + radius + 1f) &&
				WardAccess.Allows(target, player.GetPlayerID())) current = (__instance, player);
			return;
		}
	}

	[HarmonyFinalizer, HarmonyPatch(typeof(Pickable), "RPC_Pick")]
	private static void AllInOne_EndDelivery((Pickable, Player) __state) => current = __state;

	[HarmonyPrefix, HarmonyPatch(typeof(Pickable), "Drop")]
	private static bool AllInOne_Deliver(Pickable __instance, GameObject prefab, ref int stack)
	{
		var player = current.Actor;
		if (!player || current.Crop != __instance || !prefab || stack <= 0 ||
			!prefab.TryGetComponent(out ItemDrop drop) || drop.m_itemData.m_shared.m_questItem ||
			stack > drop.m_itemData.m_shared.m_maxStackSize) return true;
		var item = drop.m_itemData.Clone();
		item.m_dropPrefab = prefab;
		item.m_worldLevel = (byte)Game.m_worldLevel;
		item.m_stack = stack;
		if (player == Player.m_localPlayer)
		{
			int received = Give(player, item);
			stack -= received;
			return stack > 0;
		}

		// Only the player's peer can modify its inventory. Transfer the real
		// item, not a grant RPC. Disconnects leave that same item in the world.
		var transfer = ItemDrop.DropItem(item, stack, player.GetCenterPoint(), Quaternion.identity);
		if (!transfer || !transfer.m_nview || !transfer.m_nview.IsValid()) return !transfer;
		var zdo = transfer.m_nview.GetZDO();
		if (!zdo.IsOwner()) return false;
		long recipient = player.m_nview.GetZDO().GetOwner();
		zdo.Set(SaveKeys.HarvestRecipient, recipient);
		zdo.SetOwner(recipient);
		ZDOMan.instance.ForceSendZDO(zdo.m_uid);
		return false;
	}

	[HarmonyPostfix, HarmonyPatch(typeof(ItemDrop), "Start")]
	private static void AllInOne_ReceiveDelivery(ItemDrop __instance)
	{
		var view = __instance.m_nview;
		if (Settings.Dedicated || !Settings.Ready || !view || !view.IsValid() || !view.IsOwner()) return;
		var record = view.GetZDO();
		long recipient = record.GetLong(SaveKeys.HarvestRecipient);
		if (recipient == 0 || recipient != ZNet.GetUID()) return;
		record.Set(SaveKeys.HarvestRecipient, 0L);
		var player = Player.m_localPlayer;
		if (!player || player.IsDead() || player.IsTeleporting() || !player.IsOwner() ||
			!WorldAccess.Within(player.transform.position, __instance.transform.position,
				player.m_maxInteractDistance + 2f)) return;
		var item = __instance.m_itemData;
		if (item.m_shared.m_questItem || item.m_stack <= 0 || item.m_stack > item.m_shared.m_maxStackSize) return;
		int received = Give(player, item.Clone());
		if (received == item.m_stack) ZNetScene.instance.Destroy(__instance.gameObject);
		else if (received > 0) __instance.SetStack(item.m_stack - received);
	}

	private static int Give(Player player, ItemDrop.ItemData item)
	{
		var inventory = player.GetInventory();
		float available = CarryWeight.PickupLimit(player) - inventory.GetTotalWeight();
		int count = item.m_stack;
		if (item.GetWeight(count) > available || !inventory.CanAddItem(item, count))
		{
			int upper = count - 1;
			count = 0;
			while (count < upper)
			{
				int middle = count + (upper - count + 1) / 2;
				if (item.GetWeight(middle) <= available && inventory.CanAddItem(item, middle)) count = middle;
				else upper = middle - 1;
			}
		}
		if (count == 0) return 0;
		item.m_stack = count;
		if (!ManualPickup.AddItem(inventory, item)) count -= item.m_stack;
		if (count > 0) player.ShowPickupMessage(item, count);
		return count;
	}
}
