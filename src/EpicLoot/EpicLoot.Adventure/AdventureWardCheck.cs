using UnityEngine;

namespace EpicLoot.Adventure;

internal static class AdventureWardCheck
{
	internal static WardProximity GetWardProximity(Vector3 location, float buffer, out PrivateArea ward)
	{
		ward = null;
		WardProximity wardProximity = WardProximity.Clear;
		foreach (PrivateArea allArea in PrivateArea.m_allAreas)
		{
			if (!(allArea == null) && allArea.IsEnabled())
			{
				if (allArea.IsInside(location, 0f))
				{
					ward = allArea;
					return WardProximity.InsideWard;
				}
				if (wardProximity == WardProximity.Clear && allArea.IsInside(location, buffer))
				{
					ward = allArea;
					wardProximity = WardProximity.NearWard;
				}
			}
		}
		return wardProximity;
	}

	internal static string DescribeWard(PrivateArea ward)
	{
		if (ward == null)
		{
			return "none";
		}
		Vector3 position = ward.transform.position;
		return $"({position.x:0.##}, {position.y:0.##}, {position.z:0.##}) radius={ward.m_radius:0.##}";
	}
}
