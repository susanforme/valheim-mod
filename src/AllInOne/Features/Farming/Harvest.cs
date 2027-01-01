// PlantEasily 2.3.1 (Advize) area harvest, with owner-confirmed replanting for AllInOne.
using System.Collections;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.Planting;

[HarmonyPatch(typeof(Player), "Interact")]
internal static class AreaHarvest
{
	private static Player worker;
	internal static bool Sweeping { get; private set; }

	[HarmonyPrefix]
	private static void AllInOne_AreaHarvest(Player __instance, GameObject go, bool hold, bool alt, bool __runOriginal)
	{
		// HarmonyX still runs this prefix when a hive rename consumed alternate use.
		if (!__runOriginal) return;
		var config = ModContext.config;
		if (worker || !config.ModActive || !config.EnableBulkHarvest || !go || __instance != Player.m_localPlayer ||
			!__instance.IsOwner() || __instance.InAttack() || __instance.InDodge() ||
			(hold && Time.time - __instance.m_lastHoverInteractTime < 0.2f) ||
			(!alt && !ZInput.GetKey(config.KeyboardHarvestModifierKey, logWarning: false))) return;

		var source = go.GetComponentInParent<Interactable>() as Component;
		if (source is not (Pickable or Beehive) && !(source is ItemDrop drop && ModUtils.LooseMushroom(drop))) return;
		if (config.HarvestRadius <= 0f ||
			!WorldAccess.Within(__instance.transform.position, source.transform.position, __instance.m_maxInteractDistance + 1f) ||
			!PrivateArea.CheckAccess(source.transform.position, 0f, flash: false)) return;
		var targets = ModUtils.FindResourcesInRadius(source);
		if (targets.Count > 0) __instance.StartCoroutine(Sweep(__instance, source.transform.position, targets));
	}

	private static IEnumerator Sweep(Player player, Vector3 origin, HashSet<Interactable> targets)
	{
		worker = player;
		try
		{
			// Let the targeted plant run first, then limit bursts of pick RPCs.
			int count = 0;
			foreach (var other in targets)
			{
				if (count++ % 8 == 0) yield return null;
				var config = ModContext.config;
				if (!player || player != Player.m_localPlayer || !player.IsOwner() || player.IsDead() || player.IsTeleporting() ||
					!config.ModActive || !config.EnableBulkHarvest ||
					!WorldAccess.Within(player.transform.position, origin, player.m_maxInteractDistance + 1f)) yield break;
				if (other is not Component target || !target || !target.gameObject.activeInHierarchy ||
					!WorldAccess.Within(origin, target.transform.position, config.HarvestRadius) ||
					!PrivateArea.CheckAccess(target.transform.position, 0f, flash: false)) continue;
				if (other is Pickable crop && (!crop.m_nview || !crop.m_nview.IsValid() || crop.GetPicked() ||
					crop.GetEnabled == 0 || !crop.CanBePicked())) continue;
				if (other is Beehive hive && hive.GetHoneyLevel() < 1) continue;
				if (other is ItemDrop drop && (!ModUtils.LooseMushroom(drop) ||
					!WorldAccess.Within(player.transform.position, drop.transform.position, player.m_maxInteractDistance))) continue;
				Sweeping = true;
				try { other.Interact(player, false, false); }
				finally { Sweeping = false; }
			}
		}
		finally { if (worker == player) worker = null; }
	}
}

// Vanilla broadcasts SetPicked to everyone. Only the owner of this crop knows which
// request won, so acknowledge just the winning sender. No prefab or coordinates on the wire.
[HarmonyPatch(typeof(Pickable), "RPC_Pick")]
internal static class HarvestOwner
{
	private static void Prefix(Pickable __instance, out ZDOID __state)
	{
		__state = ZDOID.None;
		if (!ModContext.config.AllowReplant || __instance.GetPicked() || __instance.m_respawnTimeMinutes > 0 ||
			__instance.m_hideWhenPicked) return;
		var view = __instance.GetComponent<ZNetView>();
		if (view && view.IsValid() && view.IsOwner()) __state = view.GetZDO().m_uid;
	}

	private static void Postfix(Pickable __instance, long sender, ZDOID __state)
	{
		if (__state == ZDOID.None || !__instance.GetPicked() || ZRoutedRpc.instance == null) return;
		var reply = NetworkProtocol.CreatePacket();
		reply.Write(__state);
		ZRoutedRpc.instance.InvokeRoutedRPC(sender, NetworkProtocol.HarvestConfirmed, reply);
	}
}

[HarmonyPatch(typeof(Pickable), "Interact")]
internal static class Harvest
{
	private sealed class Pending
	{
		internal long Owner;
		internal Player Actor;
		internal Vector3 Position;
		internal Quaternion Rotation;
		internal Piece Plant;
		internal float Expires;
	}

	private static readonly Dictionary<ZDOID, Pending> pending = new Dictionary<ZDOID, Pending>();
	private static readonly Queue<(ZDOID Id, float Expires)> deadlines = new Queue<(ZDOID, float)>();
	private static readonly Queue<Pending> confirmed = new();
	private static Player worker;
	private static int world;
	private static ZRoutedRpc registered;

	internal static void Register()
	{
		if (registered == ZRoutedRpc.instance) return;
		Clear();
		registered = ZRoutedRpc.instance;
		registered?.Register<ZPackage>(NetworkProtocol.HarvestConfirmed, Confirm);
	}

	internal static void Clear()
	{
		++world;
		worker = null;
		confirmed.Clear();
		pending.Clear();
		deadlines.Clear();
	}

	private static void Prefix(Pickable __instance, Humanoid character)
	{
		var config = ModContext.config;
		if (!config.ModActive || !config.ReplantOnHarvest || character != Player.m_localPlayer ||
			__instance.GetPicked() || __instance.GetEnabled == 0 || !character.IsOwner()) return;
		if (!ReplantDB.Registry.ContainsKey(Utils.GetPrefabName(__instance.gameObject)) ||
			!ReplantDB.Registry.TryGetValue(ModUtils.GetReplantPrefabKey(__instance), out var selected)) return;
		var view = __instance.GetComponent<ZNetView>();
		if (!view || !view.IsValid()) return;
		Register();
		while (deadlines.Count > 0 && deadlines.Peek().Expires < Time.unscaledTime)
		{
			var old = deadlines.Dequeue();
			if (pending.TryGetValue(old.Id, out var entry) && entry.Expires == old.Expires) pending.Remove(old.Id);
		}
		ZDO zdo = view.GetZDO();
		if (pending.ContainsKey(zdo.m_uid)) return;
		float expiry = Time.unscaledTime + 8f;
		pending[zdo.m_uid] = new Pending
		{
			Owner = zdo.GetOwner(), Actor = Player.m_localPlayer,
			Position = __instance.transform.position, Rotation = __instance.transform.rotation,
			Plant = selected.Piece, Expires = expiry
		};
		deadlines.Enqueue((zdo.m_uid, expiry));
	}

	private static void Confirm(long sender, ZPackage reply)
	{
		if (!NetworkProtocol.TryReadHeader(reply) || reply.Size() - reply.GetPos() != sizeof(long) + sizeof(uint)) return;
		ZDOID id = reply.ReadZDOID();
		if (!pending.TryGetValue(id, out var entry) || sender != entry.Owner) return;
		pending.Remove(id);
		var player = entry.Actor;
		if (!Valid(player, entry)) return;
		if (worker && worker != player) return;
		confirmed.Enqueue(entry);
		if (worker) return;
		worker = player;
		player.StartCoroutine(Replant(player, world));
	}

	private static bool Valid(Player player, Pending entry) =>
		player && player == entry.Actor && player == Player.m_localPlayer && player.IsOwner() && !player.IsDead() && !player.IsTeleporting() &&
		entry.Plant && entry.Expires >= Time.unscaledTime && ModContext.config.ModActive && ModContext.config.ReplantOnHarvest &&
		Vector3.Distance(player.transform.position, entry.Position) <= player.m_maxInteractDistance + ModContext.config.HarvestRadius + 2f &&
		PlacementController.Allowed(entry.Position);

	// A burst of owner confirmations shares one outstanding grant at a time.
	// Never spend a grant requested by the placement grid, even for the same seed.
	private static IEnumerator Replant(Player player, int session)
	{
		var batch = new List<Pending>(32);
		try
		{
			yield return null;
			while (session == world && confirmed.Count > 0)
			{
				var first = confirmed.Peek();
				if (!Valid(player, first)) { confirmed.Dequeue(); continue; }
				if (CraftFromContainers.PlantingBusy) { yield return null; continue; }
				var piece = first.Plant;
				batch.Clear();
				while (confirmed.Count > 0 && confirmed.Peek().Plant == piece && batch.Count < 32)
					batch.Add(confirmed.Dequeue());
				try
				{
					if (!PlacementController.Free(player, piece))
						yield return CraftFromContainers.AuthorizePlanting(player, piece, batch.Count);
					foreach (var crop in batch)
					{
						if (session != world) yield break;
						if (Valid(player, crop)) PlacementController.Place(player, piece, crop.Position, crop.Rotation);
					}
				}
				finally
				{
					if (session == world) CraftFromContainers.CancelPlanting(player, piece);
				}
				if (confirmed.Count > 0) yield return null;
			}
		}
		finally
		{
			if (session == world) worker = null;
		}
	}
}
