using HarmonyLib;
using AllInOne.Terrain.Caves.Digging;
using UnityEngine;
using AllInOne.Terrain.Caves.Voxels;

namespace AllInOne.Terrain.Caves.Patches;

[HarmonyPatch(typeof(Attack), "SpawnOnHitTerrain")]
internal static class Attack_SpawnOnHitTerrain_Patch
{
	// TerrainOp.Awake runs inside Instantiate. Keep combat distinct from both
	// a permitted pickaxe swing and an ordinary placement outside an attack.
	internal readonly struct Hit(ItemDrop.ItemData weapon, Vector3? direction)
	{
		internal readonly ItemDrop.ItemData Weapon = weapon;
		internal readonly Vector3? Direction = direction;
	}

	internal static Hit? Current { get; private set; }
	internal static Vector3? LastHitPoint;

	[HarmonyPrefix]
	private static bool AllInOne_BeginTerrainHit(Vector3 hitPoint, GameObject prefab, Character character, float attackHitNoise,
		ItemDrop.ItemData? weapon, ItemDrop.ItemData ammo, bool randomRotation, out Hit? __state)
	{
		__state = Current;
		Current = default(Hit);
		if (!character || character != Player.m_localPlayer || !DigSettings.IsDigTool(weapon) ||
			weapon.m_shared.m_spawnOnHitTerrain != prefab) return true;
		if (!Settings.Ready) return false;
		if (!CaveSettings.DiggingEnabled) return true;
		if (!ReferenceEquals(Player.m_localPlayer.GetRightItem(), weapon)) return false;

		var eye = character.m_eye ? character.m_eye.position : character.transform.position + Vector3.up * 1.5f;
		var delta = hitPoint - eye;
		Vector3? direction = delta.sqrMagnitude > .01f ? delta.normalized : null;
		LastHitPoint = hitPoint;
		if (!VoxelWorld.PermitSwing(hitPoint, prefab, character, attackHitNoise, weapon, ammo, randomRotation, direction))
			return false;
		Current = new Hit(weapon, direction);
		return true;
	}

	[HarmonyFinalizer]
	private static void AllInOne_EndTerrainHit(Hit? __state) => Current = __state;

	internal static void ChargeExtraDurability(ItemDrop.ItemData weapon, DigProfile profile)
	{
		var shared = weapon.m_shared;
		if (!shared.m_useDurability) return;
		float cost = shared.m_useDurabilityDrain * (DigSettings.CostFor(profile) - 1f);
		if (cost > 0f) weapon.m_durability = Mathf.Max(0f, weapon.m_durability - cost);
	}
}
