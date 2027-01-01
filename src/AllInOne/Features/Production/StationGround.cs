using System.Collections.Generic;
using System.Runtime.CompilerServices;
using HarmonyLib;
using UnityEngine;

namespace AllInOne;

// Shared by hammer ghosts and the current network owner. No prefab or save data is modified.
internal static class StationGround
{
	internal static bool Ready => Settings.Ready && !ServerSync.ConfigSync.ProcessingServerUpdate;
	internal static bool Enabled => AllInOnePlugin.ProductionGroundOnly?.Value == true && Ready;
	private static ConditionalWeakTable<Piece, StationFooting> stations = new();
	private static ConditionalWeakTable<Piece, StationFooting> chests = new();
	private static readonly StationFooting Ordinary = new();
	private static readonly List<MonoBehaviour> scripts = new();
	private static readonly Dictionary<System.Type, bool> converters = new();
	private static HashSet<string> extra;

	internal static void Reset()
	{
		StationGroundPlacement.Reset();
		stations = new();
		chests = new();
		converters.Clear();
		extra = null;
	}

	internal static StationFooting For(Piece piece)
	{
		if (!piece) return null;
		if (!stations.TryGetValue(piece, out var footing))
		{
			footing = IsStation(piece) ? new StationFooting(piece) : Ordinary;
			stations.Add(piece, footing);
		}
		return footing == Ordinary ? null : footing;
	}

	// Floor chests share destination checks only during a move. They keep
	// vanilla placement restrictions, weight and structural wear.
	internal static StationFooting ForMove(Piece piece)
	{
		var station = For(piece);
		if (station != null || !piece || piece.m_inCeilingOnly || piece.m_notOnFloor ||
			!piece.TryGetComponent<Container>(out _)) return station;
		return chests.GetValue(piece, static p => new StationFooting(p));
	}

	internal static void Moved(Piece piece)
	{
		StationGroundPlacement.Reset();
		stations.Remove(piece);
		chests.Remove(piece);
	}

	private static bool IsStation(Piece piece)
	{
		if (piece.m_repairPiece || piece.m_removePiece || piece.m_waterPiece || piece.m_inCeilingOnly ||
			piece.m_notOnFloor || piece.TryGetComponent<PlanBuild.Plans.PlanPiece>(out _)) return false;
		extra ??= FeaturePolicy.ReadSet(AllInOnePlugin.ProductionGroundPrefabs?.Value);
		// SetupPlacementGhost removes WispSpawner. Keep the same classification on both sides.
		var prefab = Utils.GetPrefabName(piece.gameObject);
		if (prefab is "piece_wisplure" or "piece_birdnest" or "fire_pit" or "bonfire" or "hearth") return true;
		const Piece.UsageTagFlags structure = Piece.UsageTagFlags.Floor | Piece.UsageTagFlags.Wall |
			Piece.UsageTagFlags.Roof | Piece.UsageTagFlags.Stairs | Piece.UsageTagFlags.Doors;
		if ((piece.m_usage & structure) != 0 || piece.TryGetComponent<Ship>(out _) || piece.TryGetComponent<Vagon>(out _))
			return false;
		if (extra.Contains(prefab)) return true;

		// Custom hammers can move devices out of Crafting. Look for functional components
		// on children as well as the root, independently of automation and display names.
		piece.GetComponentsInChildren(true, scripts);
		try
		{
			foreach (var script in scripts)
			{
				if (!script) continue;
				if (script is Smelter or CookingStation or CraftingStation or Fermenter or Beehive or
					SapCollector or Incinerator or Windmill or WispSpawner) return true;
				if (script is Fireplace && (piece.m_usage & Piece.UsageTagFlags.Lighting) == 0 &&
					piece.m_category != Piece.PieceCategory.Furniture) return true;
				var type = script.GetType();
				if (type.FullName is "ValheimWorks.Foundry" or "ValheimWorks.WorkshopStation" or "ValheimWorks.RepairBench"
					or "EpicLoot_UnityLib.EnchantingTable" or "BalrondShipyard.ShipyardStation") return true;
				// Independent processors often expose the same item-conversion contract
				// without deriving from Smelter. Inspect metadata once per script type.
				if (type.Assembly == typeof(Piece).Assembly) continue;
				if (!converters.TryGetValue(type, out bool converts))
				{
					const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Public |
						System.Reflection.BindingFlags.NonPublic;
					converts = type.GetNestedType("ItemConversion", flags) != null ||
						script is Interactable && type.GetField("m_conversion", flags | System.Reflection.BindingFlags.Instance) != null;
					converters.Add(type, converts);
				}
				if (converts) return true;
			}
		}
		finally { scripts.Clear(); }

		// A crafting station *requirement* alone is not a production marker.
		return !piece.m_isUpgrade && !piece.TryGetComponent<StationExtension>(out _) &&
			(piece.m_category == Piece.PieceCategory.Crafting || (piece.m_usage & Piece.UsageTagFlags.Crafting) != 0);
	}
}

[HarmonyPatch(typeof(Player), "UpdatePlacementGhost")]
internal static class StationGroundPlacement
{
	private struct Preview
	{
		internal Piece Piece;
		internal StationFooting Footing;
		internal bool Plan, Station, Fire, Moving;
		internal bool NotOnWood, GroundOnly, GroundPiece, ClipGround, ClipEverything;
	}

	// One local hammer ghost. Resolve its original prefab and read Unity
	// object names once per selection, even for ordinary non-station pieces.
	private static Preview current;
	private static PoseCheck snapped, free;
	private static bool confirming, acceptedSnap;

	// Keep separate results for the proposed snap and the fallback under the
	// cursor. A rejected snap must not evict the stationary preview every frame.
	private struct PoseCheck
	{
		private Vector3 position, scale;
		private Quaternion rotation;
		private float refreshAt;
		private bool supported;

		internal bool Matches(Transform root, Vector3 target) => Time.unscaledTime < refreshAt &&
			position == target && rotation == root.rotation && scale == root.lossyScale;

		internal bool Check(Preview preview, Vector3 target, bool confirm)
		{
			var root = preview.Piece.transform;
			if (!confirm && Matches(root, target)) return supported;
			position = target;
			rotation = root.rotation;
			scale = root.lossyScale;
			refreshAt = Time.unscaledTime + .1f;
			return supported = preview.Footing.CanPlaceAt(preview.Piece, target);
		}
	}

	internal static void Reset()
	{
		current = default;
		snapped = free = default;
	}

	private static Preview Identify(Piece piece, bool moving)
	{
		// PlanPiece.Awake removes itself from the hammer ghost. Support is
		// checked on the actual plan at completion, never on the prefab.
		bool plan = PlanBuild.Plans.PlanDB.Instance.FindOriginalByPrefabName(piece.gameObject.name, out var original);
		var source = plan ? original : piece;
		var station = StationGround.For(source);
		return new Preview
		{
			Piece = piece, Plan = plan, Moving = moving, Station = station != null,
			Footing = station ?? (moving ? StationGround.ForMove(piece) : null),
			Fire = station != null && Utils.GetPrefabName(source.gameObject) is "fire_pit" or "bonfire" or "hearth"
		};
	}

	[HarmonyPrefix]
	private static void AllInOne_PrepareGround(GameObject ___m_placementGhost, bool flashGuardStone, out Preview __state)
	{
		__state = default;
		if (!___m_placementGhost || StationGround.Ready && !StationGround.Enabled ||
			!___m_placementGhost.TryGetComponent(out Piece piece)) return;
		bool moving = Furniture.MoveModule.Preview;
		if (current.Piece != piece || current.Moving != moving)
		{
			current = Identify(piece, moving);
			snapped = free = default;
		}
		if (current.Footing == null) return;
		confirming = flashGuardStone;
		acceptedSnap = false;
		__state = current;
		__state.NotOnWood = piece.m_notOnWood;
		__state.GroundOnly = piece.m_groundOnly;
		__state.GroundPiece = piece.m_groundPiece;
		__state.ClipGround = piece.m_clipGround;
		__state.ClipEverything = piece.m_clipEverything;
		if (!current.Station || !StationGround.Enabled) return;
		// Suppress only surface tests on the ghost. Never promote Invalid to
		// Valid: wards, biomes, required connections and other vetoes still apply.
		piece.m_notOnWood = piece.m_groundOnly = false;
		if (current.Fire || piece.m_groundPiece)
		{
			// Use the terrain pivot on dirt. On floors let vanilla seat the
			// lowest collider, regardless of the distance to the terrain below.
			piece.m_groundPiece = piece.m_clipEverything = false;
			piece.m_clipGround = true;
		}
	}

	[HarmonyPostfix, HarmonyPriority(Priority.Last)]
	private static void AllInOne_CheckGround(Preview __state, bool flashGuardStone, ref Player.PlacementStatus ___m_placementStatus)
	{
		if (!__state.Piece || ___m_placementStatus != Player.PlacementStatus.Valid) return;
		if (StationGround.Enabled && (__state.Plan || CheckPreview(__state, flashGuardStone))) return;
		___m_placementStatus = Player.PlacementStatus.Invalid;
		__state.Piece.SetInvalidPlacementHeightlight(true);
	}

	internal static bool PlacingStation(GameObject ghost) => current.Station && !current.Plan &&
		current.Piece && current.Piece.gameObject == ghost && StationGround.Enabled;

	internal static bool AcceptSnap(Vector3 target) => acceptedSnap = snapped.Check(current, target, confirming);

	private static bool CheckPreview(Preview preview, bool confirm)
	{
		// On confirmation the snap has just been checked without the cache.
		// Recheck if a subsequent manual/grid adjustment changed the pose.
		var root = preview.Piece.transform;
		return acceptedSnap && snapped.Matches(root, root.position) || free.Check(preview, root.position, confirm);
	}

	[HarmonyFinalizer]
	private static void AllInOne_RestoreGround(Preview __state)
	{
		if (!__state.Piece) return;
		__state.Piece.m_notOnWood = __state.NotOnWood;
		__state.Piece.m_groundOnly = __state.GroundOnly;
		__state.Piece.m_groundPiece = __state.GroundPiece;
		__state.Piece.m_clipGround = __state.ClipGround;
		__state.Piece.m_clipEverything = __state.ClipEverything;
	}
}

// A nearby snap point can pull a level base off the deck, into the floor or
// against a wall. Discard that automatic suggestion before the game checks
// players, wards and clipping, so all checks use the actual final pose.
[HarmonyPatch(typeof(Player), "FindClosestSnapPoints")]
internal static class StationAutoSnap
{
	[HarmonyPostfix]
	private static void AllInOne_CheckSnap(GameObject ___m_placementGhost, int ___m_manualSnapPoint,
		Transform ghost, Transform a, Transform b, ref bool __result)
	{
		if (!__result || ___m_manualSnapPoint >= 0 || !StationGroundPlacement.PlacingStation(___m_placementGhost) || !a || !b) return;
		__result = StationGroundPlacement.AcceptSnap(b.position - (a.position - ghost.position));
	}
}

[HarmonyPatch(typeof(WearNTear))]
internal static class StationGroundWear
{
	private static StationFooting Owned(WearNTear wear)
	{
		if (!wear.m_piece || !wear.m_piece.IsPlacedByPlayer() || !wear.m_nview ||
			!wear.m_nview.IsValid() || !wear.m_nview.IsOwner()) return null;
		return StationGround.For(wear.m_piece);
	}

	// Some modded pieces opt out of structural checks. Run the same owner-only
	// wear path for them while enabled, retaining normal damage, drops and removal.
	[HarmonyPrefix, HarmonyPatch("UpdateWear")]
	private static void AllInOne_BeginStationWear(WearNTear __instance, out bool __state)
	{
		__state = false;
		if (__instance.m_noSupportWear || !StationGround.Enabled || Owned(__instance) is not { } footing) return;
		if (__instance.m_createTime >= 0 && !footing.HadGround)
		{
			footing.StillStanding(__instance.m_piece, __instance.m_nview.GetZDO().OwnerRevision);
			if (!footing.HadGround) return;
		}
		__state = __instance.m_noSupportWear = true;
	}

	[HarmonyFinalizer, HarmonyPatch("UpdateWear")]
	private static void AllInOne_EndStationWear(WearNTear __instance, bool __state)
	{
		if (__state && __instance) __instance.m_noSupportWear = false;
	}

	// Override only this station's collapse decision. Do not give neighbouring
	// walls or floors extra support. Global/blueprint exemptions still run afterwards.
	[HarmonyPrefix, HarmonyPatch("HaveSupport")]
	private static bool AllInOne_StationSupport(WearNTear __instance, ref bool __result)
	{
		if (StationGround.Ready && !StationGround.Enabled || Owned(__instance) is not { } footing) return true;
		if (!StationGround.Ready) { __result = true; return false; }
		bool standing = footing.StillStanding(__instance.m_piece, __instance.m_nview.GetZDO().OwnerRevision);
		// Leave previously wall-mounted saves to vanilla until we see a real
		// ground contact. Newly placed stations never receive this exemption.
		if (!standing && !footing.HadGround && __instance.m_createTime >= 0) return true;
		__result = standing;
		return false;
	}
}
