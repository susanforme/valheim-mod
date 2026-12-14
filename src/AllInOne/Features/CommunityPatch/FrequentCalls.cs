using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.CommunityPatch;

[HarmonyPatch(typeof(Aoe), "CauseTriggerDamage")]
internal static class DisabledTrigger
{
	private static bool Prefix(Aoe __instance) => __instance.m_useTriggers || !Rules.Trigger.Active();
}

[HarmonyPatch(typeof(Projectile), "FixedUpdate")]
internal static class ProjectileDirection
{
	private static Quaternion Rotation(Vector3 forward) =>
		forward == Vector3.zero && Rules.Projectile.Active() ? Quaternion.identity : Quaternion.LookRotation(forward);

	private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions) =>
		instructions.MethodReplacer(AccessTools.Method(typeof(Quaternion), nameof(Quaternion.LookRotation), new[] { typeof(Vector3) }),
			AccessTools.Method(typeof(ProjectileDirection), nameof(Rotation)));
}

[HarmonyPatch]
internal static class CollisionContacts
{
	// Only substitute in synchronous consumers which don't retain the array.
	[ThreadStatic] private static ContactPoint[][] buffers;

	private static ContactPoint[] Contacts(Collision collision)
	{
		int count = collision.contactCount;
		if (count == 0) return Array.Empty<ContactPoint>();
		if (count > 64) return collision.contacts;
		buffers ??= new ContactPoint[65][];
		var target = buffers[count] ??= new ContactPoint[count];
		return collision.GetContacts(target) == count ? target : collision.contacts;
	}

	private static IEnumerable<System.Reflection.MethodBase> TargetMethods()
	{
		yield return AccessTools.Method(typeof(Character), "OnCollisionStay");
		yield return AccessTools.Method(typeof(ImpactEffect), "OnCollisionEnter");
		yield return AccessTools.Method(typeof(FloatingTerrain), "OnCollisionStay");
	}

	private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions) =>
		instructions.MethodReplacer(AccessTools.PropertyGetter(typeof(Collision), nameof(Collision.contacts)),
			AccessTools.Method(typeof(CollisionContacts), nameof(Contacts)));
}

[HarmonyPatch(typeof(Smelter), "UpdateSmelter")]
internal static class SmelterCatchup
{
	// Never retain values beyond one run. Production automation and network updates
	// change DataRevision, including when an ore item is consumed in this loop.
	private static ZDO source;
	private static uint revision;
	private static float? fuel;
	private static string ore;
	private static void Finalizer() { source = null; fuel = null; ore = null; }
	private static void Prefix() => Finalizer();

	private static bool Check(Smelter station)
	{
		if (!station.m_nview || !station.m_nview.IsValid()) return false;
		var data = station.m_nview.GetZDO();
		if (ReferenceEquals(data, source) && data.DataRevision == revision) return true;
		source = data;
		revision = data.DataRevision;
		fuel = null;
		ore = null;
		return true;
	}

	private static float Fuel(Smelter station) => Check(station) ? fuel ??= station.GetFuel() : station.GetFuel();
	private static string Ore(Smelter station) => Check(station) ? ore ??= station.GetQueuedOre() : station.GetQueuedOre();

	private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions) =>
		instructions.MethodReplacer(AccessTools.Method(typeof(Smelter), "GetFuel"), AccessTools.Method(typeof(SmelterCatchup), nameof(Fuel)))
			.MethodReplacer(AccessTools.Method(typeof(Smelter), "GetQueuedOre"), AccessTools.Method(typeof(SmelterCatchup), nameof(Ore)));
}

[HarmonyPatch(typeof(ZNetScene), "RemoveObjects")]
internal static class SceneCleanup
{
	private static readonly List<ZDO> Stale = new();

	[HarmonyPriority(Priority.Last)]
	private static bool Prefix(ZNetScene __instance, List<ZDO> currentNearObjects, List<ZDO> currentDistantObjects, bool __runOriginal)
	{
		if (!__runOriginal || !WorldBudget.Sweep()) return false;
		if (!Rules.Orphans.Active()) return true;
		byte mark = (byte)Time.frameCount;
		foreach (var data in currentNearObjects) if (data != null) data.m_tempRemoveEarmark = mark;
		foreach (var data in currentDistantObjects) if (data != null) data.m_tempRemoveEarmark = mark;

		Stale.Clear();
		foreach (var pair in __instance.m_instances)
			if (!pair.Value || !ReferenceEquals(pair.Value.GetZDO(), pair.Key) || pair.Key.TempRemoveEarmark != mark)
				Stale.Add(pair.Key);

		int remaining = Rules.UnloadLimit.Value;
		if (remaining == 0) remaining = int.MaxValue;
		foreach (var data in Stale)
		{
			if (remaining-- == 0) break;
			if (!__instance.m_instances.TryGetValue(data, out var view)) continue;
			__instance.m_instances.Remove(data);
			if (!view) continue;
			var linked = view.GetZDO();
			if (linked != null && !ReferenceEquals(linked, data)) continue;
			if (linked != null) view.ResetZDO();
			UnityEngine.Object.Destroy(view.gameObject);
			if (linked != null && !data.Persistent && data.IsOwner()) ZDOMan.instance.DestroyZDO(data);
		}
		Stale.Clear();
		return false;
	}
}
