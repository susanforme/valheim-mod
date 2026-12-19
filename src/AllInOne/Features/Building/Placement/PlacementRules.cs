using UnityEngine;
using CameraConfig = BuildingPlacement.BuildCameraController;

namespace AllInOne;

internal static class PlacementRules
{
	internal static bool Enabled => StationGround.Enabled;

	internal static float Reach(float fallback) => Enabled && CameraConfig.Enabled?.Value == true
		? System.Math.Max(fallback, CameraConfig.distanceCanBuildFromAvatar.Value)
		: fallback;

	internal static bool CanChange(Vector3 point, long actor, float radius = 0f) =>
		WorldAccess.CanChange(point, actor, radius) && AreaAllowed(point, radius);

	// Keep the same perimeter samples for terrain previews, landscape tools
	// and server-authorized blueprint areas. Point placements need only the center.
	private static readonly Vector3[] Directions = Circle();

	private static Vector3[] Circle()
	{
		var result = new Vector3[16];
		for (int i = 0; i < result.Length; i++)
		{
			double angle = i * 2 * System.Math.PI / result.Length;
			result[i] = new Vector3((float)System.Math.Cos(angle), 0, (float)System.Math.Sin(angle));
		}
		return result;
	}

	internal static bool AreaAllowed(Vector3 point, float radius)
	{
		if (Location.IsInsideNoBuildLocation(point)) return false;
		if (radius == 0) return true;
		if (!(radius > 0) || float.IsInfinity(radius)) return false;
		foreach (var direction in Directions)
		{
			var edge = new Vector3(point.x + direction.x * radius, point.y, point.z + direction.z * radius);
			if (Location.IsInsideNoBuildLocation(edge)) return false;
		}
		return true;
	}
}
