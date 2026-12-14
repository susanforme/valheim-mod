using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.CommunityPatch;

internal readonly struct Counter
{
	private readonly int current, legacy;
	internal Counter(string key, string oldKey)
	{
		current = key.GetStableHashCode();
		legacy = oldKey.GetStableHashCode();
	}

	// Never publish from replicas. A stored zero is meaningful and prevents resurrection.
	internal int Read(ZDO data) => data.GetInt(current);
	internal int Import(ZDO owned)
	{
		int value = owned.GetInt(current, int.MinValue);
		if (value != int.MinValue) return value;
		value = owned.GetInt(legacy);
		owned.Set(current, value);
		return value;
	}

	internal void Write(ZDO owned, int value)
	{
		if (owned.GetInt(current, int.MinValue) != value) owned.Set(current, value);
	}
}

[HarmonyPatch(typeof(ZDO), "Deserialize")]
internal static class PersistentChanges
{
	private static void Postfix(ZDO __instance)
	{
		if (!__instance.Persistent || !Rules.Dirty.Value || !ZNet.instance || !ZNet.instance.IsServer()) return;
		var manager = ZDOMan.instance;
		if (manager == null) return;
		if (Game.instance && Game.instance.PortalPrefabHash.Contains(__instance.GetPrefab())) manager.SetDirtyPortals();
		else manager.SetDirtySector(__instance);
	}
}

[HarmonyPatch(typeof(ZDOMan))]
internal static class WorldLoad
{
	private static readonly HashSet<int> Pieces = new();
	private static readonly int Legacy = SaveKeys.LegacyRotation.GetStableHashCode();
	private static readonly int Exact = SaveKeys.ExactRotation.GetStableHashCode();
	private static readonly Vector3 Missing = Vector3.positiveInfinity;
	private static bool loading;

	[HarmonyPrefix, HarmonyPatch("LoadChunks")]
	private static void Begin()
	{
		Pieces.Clear();
		loading = ZNetScene.instance && ZNet.instance && ZNet.instance.IsServer();
		if (!loading || !Rules.Rotation.Value) return;
		foreach (var entry in ZNetScene.instance.m_namedPrefabs)
			if (entry.Value && entry.Value.GetComponent<Piece>()) Pieces.Add(entry.Key);
	}

	[HarmonyFinalizer, HarmonyPatch("LoadChunks")]
	private static void End()
	{
		loading = false;
		Pieces.Clear();
	}

	[HarmonyPostfix, HarmonyPatch(typeof(ZDO), "Load")]
	private static void Restore(ZDO __instance, Version.World version)
	{
		if (!loading || version < Version.World.ChunkedSave || !Pieces.Contains(__instance.GetPrefab())) return;
		// A previous patch marked deliberately precise rotations. Never round those.
		if (!float.IsInfinity(__instance.GetVec3(Exact, Missing).x)) return;
		Vector3 old = __instance.GetVec3(Legacy, Missing);
		if (!float.IsInfinity(old.x))
		{
			__instance.Set(Exact, old);
			return;
		}
		Vector3 r = __instance.m_rotation;
		if (r.x != 0 || r.z != 0 || r.y < 0 || r.y >= 360 || (r.y * 2 + 1) % 45 != 0) return;
		r.y = (r.y + 0.5f) % 360;
		__instance.m_rotation = r;
	}

	[HarmonyTranspiler, HarmonyPatch("Load")]
	private static IEnumerable<CodeInstruction> LegacyLoad(IEnumerable<CodeInstruction> instructions) => ReplaceAdds(instructions);

	[HarmonyTranspiler, HarmonyPatch("LoadChunks")]
	private static IEnumerable<CodeInstruction> ChunkLoad(IEnumerable<CodeInstruction> instructions) => ReplaceAdds(instructions);

	private static IEnumerable<CodeInstruction> ReplaceAdds(IEnumerable<CodeInstruction> instructions)
	{
		var original = AccessTools.Method(typeof(Dictionary<ZDOID, ZDO>), "Add");
		var replacement = AccessTools.Method(typeof(WorldLoad), nameof(Insert));
		return instructions.MethodReplacer(original, replacement);
	}

	private static void Insert(Dictionary<ZDOID, ZDO> records, ZDOID key, ZDO data)
	{
		if (Rules.Duplicate.Value) records[key] = data;
		else records.Add(key, data);
	}
}

[HarmonyPatch(typeof(ZDOMan))]
internal static class DeletedObjects
{
	private static readonly Queue<(ZDOID Id, long Stamp, float Time)> Pending = new();
	private static float next;

	[HarmonyPostfix, HarmonyPatch("HandleDestroyedZDO")]
	private static void Remember(ZDOMan __instance, ZDOID uid)
	{
		if (Rules.Evict.Value && ZNet.instance && ZNet.instance.IsServer() &&
			__instance.m_deadZDOs.TryGetValue(uid, out var stamp))
			Pending.Enqueue((uid, stamp, Time.realtimeSinceStartup));
	}

	[HarmonyPostfix, HarmonyPatch("Update")]
	private static void Expire(ZDOMan __instance)
	{
		if (Pending.Count == 0) return;
		if (!Rules.Evict.Value || !ZNet.instance || !ZNet.instance.IsServer()) { Reset(); return; }
		float now = Time.realtimeSinceStartup;
		if (now < next) return;
		float cutoff = now - Rules.Retention.Value;
		for (int i = 0; i < 256 && Pending.Count > 0; ++i)
		{
			var record = Pending.Peek();
			if (record.Time > cutoff) { next = now + 1; return; }
			Pending.Dequeue();
			if (__instance.m_deadZDOs.TryGetValue(record.Id, out long latest) && latest == record.Stamp)
				__instance.m_deadZDOs.Remove(record.Id);
		}
	}

	[HarmonyPostfix, HarmonyPatch("ShutDown")]
	private static void Reset()
	{
		next = 0;
		Pending.Clear();
		Pending.TrimExcess();
	}
}
