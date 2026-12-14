using System.Linq;
using UnityEngine;

namespace PlanBuild.Utils;

internal class DebugUtils
{
	public static void InitLaserGrid(GameObject gameObject, Bounds bounds)
	{
		Transform transform = gameObject.transform;
		Material material = Resources.FindObjectsOfTypeAll<Material>().First((Material k) => k.name == "Default-Line");
		int num = 0;
		for (int num2 = -1; num2 <= 1; num2++)
		{
			for (int num3 = -1; num3 <= 1; num3++)
			{
				Color color = ((num2 == 0 && num3 == 0) ? Color.red : Color.gray);
				CreateLaser(transform, num++, bounds, new Vector3(-1f, num2, num3), new Vector3(1f, num2, num3), material, color);
				CreateLaser(transform, num++, bounds, new Vector3(num2, -1f, num3), new Vector3(num2, 1f, num3), material, color);
				CreateLaser(transform, num++, bounds, new Vector3(num2, num3, -1f), new Vector3(num2, num3, 1f), material, color);
			}
		}
	}

	private static void CreateLaser(Transform parent, int i, Bounds bounds, Vector3 first, Vector3 second, Material material, Color color)
	{
		GameObject gameObject = new GameObject("laser_" + i, typeof(LineRenderer));
		gameObject.transform.SetParent(parent);
		LineRenderer component = gameObject.GetComponent<LineRenderer>();
		component.useWorldSpace = false;
		component.material = material;
		component.startColor = color;
		component.endColor = color;
		component.startWidth = 0.005f;
		component.endWidth = 0.005f;
		Vector3 extents = bounds.extents;
		component.SetPositions(new Vector3[2]
		{
			bounds.center + Vector3.Scale(first, extents),
			bounds.center + Vector3.Scale(second, extents)
		});
	}
}
