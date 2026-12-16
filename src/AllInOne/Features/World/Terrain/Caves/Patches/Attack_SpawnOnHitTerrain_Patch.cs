using HarmonyLib;
using AllInOne.Terrain.Caves.Digging;
using UnityEngine;
using AllInOne.Terrain.Caves.Voxels;

namespace AllInOne.Terrain.Caves.Patches;

[HarmonyPatch(typeof(Attack), "SpawnOnHitTerrain")]
internal static class Attack_SpawnOnHitTerrain_Patch
{
	internal static bool InTerrainAttack;

	internal static bool LocalPlayerSwing;

	internal static Vector3? DigDirection;

	internal static float ToolDepthCap = float.PositiveInfinity;

	internal static float ToolRadiusCap = float.PositiveInfinity;

	internal static Vector3? LastHitPoint;

	private static ItemDrop.ItemData? _weapon;

	private static bool Prefix(Vector3 hitPoint, GameObject prefab, Character character, float attackHitNoise,
		ItemDrop.ItemData? weapon, ItemDrop.ItemData ammo, bool randomRotation)
	{
		LocalPlayerSwing = character != null && Player.m_localPlayer == character;
		Vector3 vector;
		if (character != null)
		{
			vector = ((character.m_eye != null) ? character.m_eye.position : (character.transform.position + Vector3.up * 1.5f));
		}
		else
		{
			vector = hitPoint + Vector3.up;
		}
		Vector3 vector2 = hitPoint - vector;
		DigDirection = ((vector2.sqrMagnitude > 0.01f) ? new Vector3?(vector2.normalized) : ((Vector3?)null));
		ToolDepthCap = ToolLimits.Depth(weapon);
		ToolRadiusCap = ToolLimits.Radius(weapon);
		_weapon = weapon;
		if (LocalPlayerSwing)
		{
			LastHitPoint = hitPoint;
		}
		InTerrainAttack = weapon != null;
		if (!LocalPlayerSwing || !DigSettings.IsDigTool(weapon)) return true;
		if (!Settings.Ready) return false;
		return !CaveSettings.DiggingEnabled || VoxelWorld.PermitSwing(hitPoint, prefab, character, attackHitNoise, weapon, ammo, randomRotation, DigDirection);
	}

	private static void Finalizer()
	{
		InTerrainAttack = false;
		LocalPlayerSwing = false;
		DigDirection = null;
		ToolDepthCap = float.PositiveInfinity;
		ToolRadiusCap = float.PositiveInfinity;
		_weapon = null;
	}

	internal static void ChargeExtraDurability(DigProfile profile)
	{
		if (!LocalPlayerSwing)
		{
			return;
		}
		ItemDrop.ItemData.SharedData sharedData = _weapon?.m_shared;
		if (sharedData != null && sharedData.m_useDurability)
		{
			float num = _weapon.m_shared.m_useDurabilityDrain * (DigSettings.CostFor(profile) - 1f);
			if (num > 0f)
			{
				_weapon.m_durability = Mathf.Max(0f, _weapon.m_durability - num);
			}
		}
	}
}
