// PlantEasily 2.3.1 (Advize) area harvest, with owner-confirmed replanting for AllInOne.
using System.Collections;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.Planting;

[HarmonyPatch(typeof(Player), "Interact")]
internal static class AreaHarvest
{
	[HarmonyPrefix]
	private static void AllInOne_AreaHarvest(Player __instance, GameObject go, bool hold, bool alt, bool __runOriginal)
	{
		// HarmonyX still runs this prefix when a hive rename consumed alternate use.
		if (!__runOriginal) return;
		var config = ModContext.config;
		if (!config.ModActive || !config.EnableBulkHarvest || !go || __instance != Player.m_localPlayer ||
			!__instance.IsOwner() || __instance.InAttack() || __instance.InDodge() ||
			(hold && Time.time - __instance.m_lastHoverInteractTime < 0.2f) ||
			(!alt && !ZInput.GetKey(config.KeyboardHarvestModifierKey, logWarning: false))) return;

		var source = go.GetComponentInParent<Interactable>();
		if (!(source is Pickable || source is Beehive)) return;
		foreach (var other in ModUtils.FindResourcesInRadius(go))
		{
			if (!(other is Component target) || !target || !PrivateArea.CheckAccess(target.transform.position, 0f, flash: false)) continue;
			if (other is Pickable crop && (crop.GetPicked() || crop.GetEnabled == 0)) continue;
			other.Interact(__instance, hold, alt);
		}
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
