using System.Collections;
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
	private readonly record struct Request(int Revision, bool Skill, float Until);
	private readonly record struct Delivery(Pickable Crop, long Sender, Vector3 Feet);
	private static readonly ConditionalWeakTable<Pickable, Dictionary<long, Request>> Requests = new();
	private static Delivery current;

	// Limit exclusivity to a short handover. A disconnected player must
	// never leave a permanent lock on a saved world drop.
	internal static bool InTransit(ZDO record)
	{
		if (record == null || record.GetLong(SaveKeys.HarvestRecipient) == 0 || !ZNet.instance) return false;
		long spawned = record.GetLong(ZDOVars.s_spawnTime);
		long age = ZNet.instance.GetTime().Ticks - spawned;
		return spawned > 0 && age >= -System.TimeSpan.TicksPerSecond && age < 8 * System.TimeSpan.TicksPerSecond;
	}

	internal static bool InTransit(ItemDrop drop) =>
		drop && drop.m_nview && drop.m_nview.IsValid() && InTransit(drop.m_nview.GetZDO());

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
		// Two players can send preferences before the first vanilla pick arrives.
		var requests = Requests.GetOrCreateValue(crop);
		if (requests.Count >= 64 && !requests.ContainsKey(sender)) return;
		requests[sender] = new Request(crop.m_nview.GetZDO().OwnerRevision, skill, Time.unscaledTime + 3f);
	}

	[HarmonyPrefix, HarmonyPatch(typeof(Pickable), "Interact")]
	private static void AllInOne_RequestDelivery(Pickable __instance, Humanoid character, bool alt, bool __runOriginal)
	{
		if (!__runOriginal || Settings.Dedicated || !Settings.Ready || character != Player.m_localPlayer ||
			!character || !character.IsOwner() || __instance.GetPicked() || __instance.GetEnabled == 0) return;
		var config = ModContext.config;
		bool bulk = config.ModActive && config.EnableBulkHarvest &&
			(AreaHarvest.Sweeping || alt || ZInput.GetKey(config.KeyboardHarvestModifierKey, logWarning: false));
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
	private static void AllInOne_BeginDelivery(Pickable __instance, long sender, out Delivery __state)
	{
		__state = current;
		current = default;
		var view = __instance.m_nview;
		if (!Settings.Ready || sender == 0 || !view || !view.IsValid() || !view.IsOwner() || __instance.GetPicked()) return;
		Request request = default;
		bool area = Requests.TryGetValue(__instance, out var requests) && requests.TryGetValue(sender, out request) &&
			request.Until >= Time.unscaledTime && request.Revision == view.GetZDO().OwnerRevision;
		Requests.Remove(__instance);
		float radius;
		if (!area)
		{
			// Ordinary close-range crop picks need no extra RPC. Leave unrelated
			// objects (trophies, dungeon loot, etc.) to the normal drop path.
			if (!ModContext.config.AllowDirectHarvest || !__instance.m_itemPrefab ||
				(__instance.m_pickRaiseSkill != Skills.SkillType.Farming && !ModUtils.IsMushroom(__instance.m_itemPrefab))) return;
			radius = 0;
		}
		else if (!request.Skill)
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
		var target = __instance.transform.position;
		if (ZNet.instance.IsServer())
		{
			if (WorldAccess.PlayerFor(sender, out var id, out var position) &&
				WorldAccess.Within(position, target, 6f + radius) && WorldAccess.CanChange(target, id))
				current = new Delivery(__instance, sender, position);
			return;
		}
		foreach (var player in Player.GetAllPlayers())
		{
			if (!player || player.IsDead() || player.IsTeleporting() || !player.m_nview || !player.m_nview.IsValid() ||
				player.m_nview.GetZDO().GetOwner() != sender) continue;
			if (WorldAccess.Within(player.transform.position, target, player.m_maxInteractDistance + radius + 1f) &&
				WardAccess.Allows(target, player.GetPlayerID())) current = new Delivery(__instance, sender, player.transform.position);
			return;
		}
	}

	[HarmonyFinalizer, HarmonyPatch(typeof(Pickable), "RPC_Pick")]
	private static void AllInOne_EndDelivery(Delivery __state) => current = __state;

	[HarmonyPrefix, HarmonyPatch(typeof(Pickable), "Drop")]
	private static bool AllInOne_Deliver(Pickable __instance, GameObject prefab, ref int stack)
	{
		if (current.Sender == 0 || current.Crop != __instance || !prefab || stack <= 0 ||
			!prefab.TryGetComponent(out ItemDrop drop) || drop.m_itemData.m_shared.m_questItem ||
			stack > drop.m_itemData.m_shared.m_maxStackSize) return true;
		var item = CreateStack(drop, prefab, stack);
		bool local = current.Sender == ZNet.GetUID();
		if (local)
		{
			var player = Player.m_localPlayer;
			if (!player || !player.IsOwner() || player.IsDead() || player.IsTeleporting()) return true;
			stack -= Give(player, item);
			if (stack <= 0) return false;
			// Inventory.AddItem may have kept or mutated the original instance.
			item = CreateStack(drop, prefab, stack);
		}

		// Only the player's peer can modify its inventory. Transfer the real
		// item, not a grant RPC. Disconnects leave that same item in the world.
		var transfer = ItemDrop.DropItem(item, stack, current.Feet + Vector3.up * 0.35f, Quaternion.identity);
		if (!transfer || local || !transfer.m_nview || !transfer.m_nview.IsValid()) return !transfer;
		var zdo = transfer.m_nview.GetZDO();
		if (!zdo.IsOwner()) return false;
		// Keep simulating the drop until its recipient requests ownership.
		zdo.Set(SaveKeys.HarvestRecipient, current.Sender);
		ZDOMan.instance.ForceSendZDO(zdo.m_uid);
		return false;
	}

	private static ItemDrop.ItemData CreateStack(ItemDrop drop, GameObject prefab, int stack)
	{
		var item = drop.m_itemData.Clone();
		item.m_dropPrefab = prefab;
		item.m_worldLevel = (byte)Game.m_worldLevel;
		item.m_stack = stack;
		return item;
	}

	[HarmonyPostfix, HarmonyPatch(typeof(ItemDrop), "Start")]
	private static void AllInOne_ReceiveDelivery(ItemDrop __instance)
	{
		if (!Settings.Dedicated && __instance.isActiveAndEnabled && InTransit(__instance) &&
			__instance.m_nview.GetZDO().GetLong(SaveKeys.HarvestRecipient) == ZNet.GetUID())
			__instance.StartCoroutine(Receive(__instance));
	}

	private static IEnumerator Receive(ItemDrop drop)
	{
		float until = Time.unscaledTime + 4f;
		var delay = new WaitForSecondsRealtime(0.15f);
		while (Time.unscaledTime < until && InTransit(drop) && !TryReceive(drop)) yield return delay;
	}

	// A late ZDO update or sector handover can arrive after Start. Only
	// the current owner may consume the stamp, before inventory callbacks.
	[HarmonyPostfix, HarmonyPatch(typeof(ItemDrop), "SlowUpdate")]
	private static void AllInOne_LateDelivery(ItemDrop __instance)
	{
		if (!Settings.Dedicated && InTransit(__instance)) TryReceive(__instance);
	}

	private static bool TryReceive(ItemDrop drop)
	{
		var record = drop.m_nview.GetZDO();
		if (record.GetLong(SaveKeys.HarvestRecipient) != ZNet.GetUID()) return true;
		var player = Player.m_localPlayer;
		if (!Settings.Ready || !player || !player.IsOwner() || player.IsDead() || player.IsTeleporting() ||
			!WorldAccess.Within(player.transform.position, drop.transform.position, player.m_maxInteractDistance + 2f) ||
			drop.m_pickupRequester || Logistics.LogisticsModule.Reserved(record)) return false;
		if (!drop.m_nview.IsOwner())
		{
			drop.RequestOwn();
			return false;
		}
		drop.Load();
		record.Set(SaveKeys.HarvestRecipient, 0L);
		var item = drop.m_itemData;
		if (item.m_shared.m_questItem || item.m_stack <= 0 || item.m_stack > item.m_shared.m_maxStackSize) return true;
		int received = Give(player, item.Clone());
		if (received == item.m_stack) ZNetScene.instance.Destroy(drop.gameObject);
		else if (received > 0) drop.SetStack(item.m_stack - received);
		return true;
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
