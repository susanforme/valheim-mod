using UnityEngine;

namespace AllInOne.TerrainTools;

internal static class RoadTravel
{
	private enum Ground
	{
		None,
		Dirt,
		Paved
	}

	private const float SampleInterval = 0.25f;

	private static Ground current;

	private static float nextSample;

	internal static float Bonus
	{
		get
		{
			if (!LandscapeTools.Enabled || current == Ground.None)
			{
				return 0f;
			}
			return Mathf.Clamp01(((current == Ground.Paved) ? LandscapeSettings.pavedRoadBonus.Value : LandscapeSettings.dirtRoadBonus.Value) / 100f);
		}
	}

	internal static void Update()
	{
		if (!(Time.time < nextSample))
		{
			nextSample = Time.time + 0.25f;
			Player localPlayer = Player.m_localPlayer;
			if (localPlayer == null)
			{
				current = Ground.None;
			}
			else if (localPlayer.IsOnGround())
			{
				current = Sample(localPlayer);
			}
		}
	}

	private static Ground Sample(Player player)
	{
		Collider lastGroundCollider = player.GetLastGroundCollider();
		Heightmap heightmap = ((lastGroundCollider != null) ? lastGroundCollider.GetComponent<Heightmap>() : null);
		if (heightmap == null || heightmap.m_paintMask == null)
		{
			return Ground.None;
		}
		heightmap.WorldToVertexMask(player.transform.position, out var x, out var y);
		Color paintMask = heightmap.GetPaintMask(x, y);
		if (paintMask.b > 0.5f)
		{
			return Ground.Paved;
		}
		if (!(paintMask.r > 0.5f))
		{
			return Ground.None;
		}
		return Ground.Dirt;
	}
}
