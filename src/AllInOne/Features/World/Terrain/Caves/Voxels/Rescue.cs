using UnityEngine;

namespace AllInOne.Terrain.Caves.Voxels;

internal static class Rescue
{
	public const float CharacterProbeUp = 1f;

	public const float CharacterHeadroom = 1.5f;

	public const float ItemProbeUp = 0.3f;

	public const float ItemHeadroom = 0.5f;

	public static bool IsNoClipping(Character? character)
	{
		if (character != null && character.IsPlayer() && character.IsDebugFlying() && character.m_collider != null)
		{
			return !character.m_collider.enabled;
		}
		return false;
	}

	public static void PlaceAt(Transform transform, Rigidbody? body, Vector3 target)
	{
		transform.position = target;
		if (!(body == null))
		{
			body.position = target;
			body.linearVelocity = Vector3.zero;
		}
	}

	public static void PlaceAt(Character character, Vector3 target)
	{
		PlaceAt(character.transform, character.m_body, target);
		character.m_maxAirAltitude = target.y;
	}

	public static bool TryUnbury(ZNetView? networkView, Transform transform, Rigidbody? body, float probeUp, float headroom)
	{
		if (networkView == null || !networkView.IsValid() || !networkView.IsOwner())
		{
			return false;
		}
		if (!VoxelWorld.TryRelocateOutOfSolid(transform.position, probeUp, headroom, out var target))
		{
			return false;
		}
		PlaceAt(transform, body, target);
		return true;
	}

	public static bool HandleTerrainCheck(Transform transform, Rigidbody? body, float probeUp, float headroom, bool floating = false)
	{
		Vector3 position = transform.position;
		var probe = new VoxelWorld.GroundProbe(position);
		if (!probe.Surface(out var height) || position.y >= height - 0.35f || (floating && position.y - height >= -1f))
		{
			return false;
		}
		if (probe.Pending)
		{
			return true;
		}
		if (!probe.Solid(probeUp, out var solid))
		{
			return false;
		}
		if (!solid)
		{
			return true;
		}
		if (!probe.Lift(probeUp, headroom, out var target))
		{
			return false;
		}
		PlaceAt(transform, body, target);
		return true;
	}

	public static void EjectBuried(Vector3 point, float range)
	{
		foreach (Character allCharacter in Character.GetAllCharacters())
		{
			if (!(allCharacter == null) && !(allCharacter.m_nview == null) && allCharacter.m_nview.IsValid() && allCharacter.m_nview.IsOwner() && !IsNoClipping(allCharacter))
			{
				Vector3 position = allCharacter.transform.position;
				if (!(Utils.DistanceXZ(position, point) > range) && VoxelWorld.TryRelocateOutOfSolid(position, 1f, 1.5f, out var target))
				{
					PlaceAt(allCharacter, target);
				}
			}
		}
	}
}
