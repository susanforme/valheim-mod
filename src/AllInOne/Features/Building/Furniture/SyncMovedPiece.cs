using System;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.Furniture;

// Static buildings do not normally follow changes to the ZDO pose. Reconcile
// already loaded views only when a move occurs, including on a headless server.
// Fresh instances use the saved position and rotation through ZNetScene.
[HarmonyPatch(typeof(ZDO), "Deserialize")]
internal static class SyncMovedPiece
{
	private static readonly int Key = SaveKeys.MovedFurniture.GetStableHashCode();
	private static readonly AccessTools.FieldRef<ZDO, Vector3> Angles = AccessTools.FieldRefAccess<ZDO, Vector3>("m_rotation");
	private static readonly AccessTools.FieldRef<WearNTear, Heightmap> Ground = AccessTools.FieldRefAccess<WearNTear, Heightmap>("m_connectedHeightMap");
	private static readonly AccessTools.FieldRef<WearNTear, Collider[]> Colliders = AccessTools.FieldRefAccess<WearNTear, Collider[]>("m_colliders");
	private static readonly Action<WearNTear> ClearSupport = AccessTools.MethodDelegate<Action<WearNTear>>(AccessTools.Method(typeof(WearNTear), "ClearCachedSupport"));
	private static readonly Func<Bed, bool> CurrentBed = AccessTools.MethodDelegate<Func<Bed, bool>>(AccessTools.Method(typeof(Bed), "IsCurrent"));
	private static readonly Func<Bed, Vector3> Spawn = AccessTools.MethodDelegate<Func<Bed, Vector3>>(AccessTools.Method(typeof(Bed), "GetSpawnPoint"));

	[HarmonyPrefix]
	private static void AllInOne_BeforeMove(ZDO __instance, out long __state) => __state = __instance.GetLong(Key);

	[HarmonyPostfix]
	private static void AllInOne_AfterMove(ZDO __instance, long __state)
	{
		long marker = __instance.GetLong(Key);
		if (marker == 0 || marker == __state) return;
		// Unity's identity pose was omitted by Serialize. Do not advance DataRevision
		// on recipients, or a subsequent inventory update could be lost.
		if (marker < 0) Angles(__instance) = Vector3.zero;
		Refresh(__instance);
	}

	internal static void Refresh(ZDO record)
	{
		if (!ZNetScene.instance) return;
		var go = ZNetScene.instance.FindInstance(record.m_uid);
		if (!go || !go.TryGetComponent(out Piece piece)) return;
		try
		{
			var bed = go.GetComponent<Bed>();
			bool spawn = bed && !Settings.Dedicated && Game.instance && Player.m_localPlayer && CurrentBed(bed);
			go.transform.SetPositionAndRotation(record.GetPosition(), record.GetRotation());
			StationGround.Moved(piece);
			ContainerScanner.Invalidate();
			if (spawn) Game.instance.GetPlayerProfile().SetCustomSpawnPoint(Spawn(bed));
			if (go.TryGetComponent(out WearNTear wear))
			{
				if (!Settings.Dedicated) CommunityPatch.Client.BuildingBatch.Moved(wear);
				wear.OnPlaced();
				ClearSupport(wear);
				Colliders(wear) = null;
				var map = Ground(wear);
				var next = Heightmap.FindHeightmap(go.transform.position);
				if (map != next)
				{
					var reset = AccessTools.MethodDelegate<Action>(AccessTools.Method(typeof(WearNTear), "ClearCachedSupport"), wear);
					if (map) CommunityPatch.SupportGroups.Remove(map, reset);
					Ground(wear) = next;
					if (next) CommunityPatch.SupportGroups.Add(next, reset);
				}
			}
			foreach (var area in go.GetComponentsInChildren<EffectArea>(true))
			{
				if (!area.isActiveAndEnabled || !area.TryGetComponent(out Collider c)) continue;
				// Update the same cached areas as the vanilla Awake/OnDestroy pair.
				MoveBounds(area, c.bounds, "noMonsterArea", "s_noMonsterAreas");
				MoveBounds(area, c.bounds, "noMonsterCloseToArea", "s_noMonsterCloseToAreas");
				MoveBounds(area, c.bounds, "burnCloseToArea", "s_BurningAreas");
			}
		}
		catch (Exception e) { AllInOnePlugin.Log.LogWarning("Refresh after move failed " + e.Message); }
	}

	private static void MoveBounds(EffectArea area, Bounds current, string member, string registry)
	{
		var field = AccessTools.Field(typeof(EffectArea), member);
		if (field?.GetValue(area) is not System.Collections.Generic.KeyValuePair<Bounds, EffectArea> old ||
			old.Value != area || AccessTools.Field(typeof(EffectArea), registry)?.GetValue(null) is not System.Collections.IList list) return;
		int index = list.IndexOf(old);
		if (index < 0) return;
		var bounds = old.Key;
		bounds.center = current.center;
		var entry = new System.Collections.Generic.KeyValuePair<Bounds, EffectArea>(bounds, area);
		list[index] = entry;
		field.SetValue(area, entry);
	}
}
