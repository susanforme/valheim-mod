using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.Networking;

[HarmonyPatch]
internal static class WorldUpdates
{
	private const int VanillaLimit = 10240;
	private const int PlayerWeight = 120;
	private static readonly Dictionary<int, int> Weights = new();
	private static SendSchedule schedule;

	internal static void Reset()
	{
		schedule = default;
		weightScene = null;
		bias = false;
		Weights.Clear();
	}

	[HarmonyPrefix, HarmonyPriority(Priority.Last), HarmonyPatch(typeof(ZDOMan), "SendZDOToPeers2")]
	private static bool Send(ZDOMan __instance, float dt, bool __runOriginal)
	{
		if (!__runOriginal || !NetworkSettings.OwnScheduler || !NetworkSettings.Enhanced || !NetworkSettings.Adaptive.Value)
		{
			schedule = default;
			return true;
		}

		var peers = __instance.m_peers;
		int n = peers.Count;
		int count = schedule.Take(n, dt, NetworkSettings.Finite(NetworkSettings.Interval.Value, 0.05f),
			NetworkSettings.PeerCap.Value, out int first);
		__instance.m_sendTimer = 0;
		__instance.m_nextSendPeer = -1;
		for (int i = 0; i < count && peers.Count == n; i++)
		{
			var target = peers[(first + i) % n];
			var peer = target?.m_peer;
			if (peer != null && peer.IsReady() && peer.m_socket?.IsConnected() == true)
				__instance.SendZDOs(target, false);
		}
		return false;
	}

	private static int Limit() => NetworkSettings.Enhanced && NetworkSettings.Larger.Value
		? NetworkSettings.Batch.Value : VanillaLimit;

	// Keep both vanilla backpressure checks in sync. Never patch half a pair.
	[HarmonyTranspiler, HarmonyPatch(typeof(ZDOMan), "SendZDOs")]
	private static IEnumerable<CodeInstruction> BatchLimit(IEnumerable<CodeInstruction> instructions)
	{
		var code = new List<CodeInstruction>(instructions);
		var limits = code.FindAll(i => i.LoadsConstant(VanillaLimit));
		if (limits.Count == 2)
			foreach (var i in limits)
			{
				i.opcode = OpCodes.Call;
				i.operand = AccessTools.Method(typeof(WorldUpdates), nameof(Limit));
			}
		else AllInOnePlugin.Log.LogWarning(string.Format("Game method {0} has changed. Skipping the corresponding network optimization.", "SendZDOs"));
		return code;
	}

	[HarmonyPostfix, HarmonyPatch(typeof(ZNetScene), "Awake")]
	private static void NewPrefabs(ZNetScene __instance)
	{
		weightScene = __instance;
		prefabCount = __instance ? __instance.m_prefabs?.Count ?? 0 : 0;
		Weights.Clear();
	}

	private static void CheckPrefabs()
	{
		var scene = ZNetScene.instance;
		if (!ReferenceEquals(weightScene, scene) || scene && prefabCount != scene.m_prefabs?.Count) NewPrefabs(scene);
	}

	private static int Weight(ZDO data)
	{
		int key = data.GetPrefab();
		if (Weights.TryGetValue(key, out int weight)) return weight;
		var scene = ZNetScene.instance;
		if (!scene) return 0;
		var prefab = scene.GetPrefab(key);
		if (!prefab) return 0;
		return Weights[key] = prefab.TryGetComponent<Player>(out _) ? PlayerWeight
			: prefab.TryGetComponent<Ship>(out _) ? 80 : prefab.TryGetComponent<Character>(out _) ? 40 : 0;
	}

	internal static bool Valid(Vector3 p) => !float.IsNaN(p.sqrMagnitude) && !float.IsInfinity(p.sqrMagnitude);

	internal static bool TryPlayer(ZNetPeer peer, out Vector3 position)
	{
		position = default;
		if (peer.m_characterID.IsNone()) return false;
		CheckPrefabs();
		var data = ZDOMan.instance?.GetZDO(peer.m_characterID);
		if (data == null || data.GetOwner() != peer.m_uid || Weight(data) != PlayerWeight || DevcommandsCompat.HidePeer(data)) return false;
		position = data.GetPosition();
		return Valid(position);
	}

	// CreateSyncList calls this only in its server branch. Never change m_refPos:
	// ownership, simulation range and other mods still see the reported position.
	private static Vector3 Interest(ZNetPeer peer) =>
		NetworkSettings.Enhanced && NetworkSettings.Live.Value && TryPlayer(peer, out var pos) ? pos : peer.GetRefPos();

	[HarmonyTranspiler, HarmonyPatch(typeof(ZDOMan), "CreateSyncList")]
	private static IEnumerable<CodeInstruction> SyncCenter(IEnumerable<CodeInstruction> instructions) =>
		instructions.MethodReplacer(AccessTools.Method(typeof(ZNetPeer), "GetRefPos"),
			AccessTools.Method(typeof(WorldUpdates), nameof(Interest)));

	private static bool bias;
	private static ZNetScene weightScene;
	private static int prefabCount;

	[HarmonyPrefix, HarmonyPatch(typeof(ZDOMan), "ServerSortSendZDOS")]
	private static void BeginSort(List<ZDO> __0, out (bool Previous, PerformanceMetrics.Scope Sample) __state)
	{
		__state = (bias, PerformanceMetrics.Measure(WorkKind.Network));
		if (PerformanceMetrics.Enabled) PerformanceMetrics.Count(WorkKind.Network, __0?.Count ?? 0);
		bias = NetworkSettings.Enhanced && NetworkSettings.Actors.Value;
		if (bias) CheckPrefabs();
	}

	[HarmonyFinalizer, HarmonyPatch(typeof(ZDOMan), "ServerSortSendZDOS")]
	private static void EndSort((bool Previous, PerformanceMetrics.Scope Sample) __state)
	{
		bias = __state.Previous;
		__state.Sample.Dispose();
	}

	// Called only in the server sort. Keep the game's age correction and its one
	// sort by ownership and type. Avoid Unity lookups on the per-object hot path.
	private static void SetDistance(ZDO data, float distance)
	{
		if (bias)
			distance -= Weight(data);
		data.m_tempSortValue = distance;
	}

	[HarmonyTranspiler, HarmonyPatch(typeof(ZDOMan), "ServerSortSendZDOS")]
	private static IEnumerable<CodeInstruction> PriorityBias(IEnumerable<CodeInstruction> instructions)
	{
		var code = new List<CodeInstruction>(instructions);
		var distance = AccessTools.Method(typeof(Vector3), nameof(Vector3.Distance));
		var field = AccessTools.Field(typeof(ZDO), "m_tempSortValue");
		for (int i = 1; i < code.Count; i++)
		{
			if (!code[i - 1].Calls(distance) || code[i].opcode != OpCodes.Stfld || !Equals(code[i].operand, field)) continue;
			code[i].opcode = OpCodes.Call;
			code[i].operand = AccessTools.Method(typeof(WorldUpdates), nameof(SetDistance));
			return code;
		}
		AllInOnePlugin.Log.LogWarning(string.Format("Game method {0} has changed. Skipping the corresponding network optimization.", "ServerSortSendZDOS"));
		return code;
	}
}
