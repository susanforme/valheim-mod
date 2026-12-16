using ImmersiveTrader.Components;
using Jotunn.Managers;
using UnityEngine;

namespace ImmersiveTrader;

internal static class WorldItemPhysics
{
	private static int _referenceLayer = -2;

	internal static int ReferenceItemLayer()
	{
		if (_referenceLayer != -2)
		{
			return _referenceLayer;
		}
		int num = LayerMask.NameToLayer("item");
		GameObject prefab = PrefabManager.Instance.GetPrefab("Wood");
		if (prefab != null)
		{
			num = prefab.layer;
			Collider[] componentsInChildren = prefab.GetComponentsInChildren<Collider>(includeInactive: true);
			foreach (Collider collider in componentsInChildren)
			{
				if (!collider.isTrigger)
				{
					num = collider.gameObject.layer;
					break;
				}
			}
			Plugin.Log.LogDebug("World item physics: reference item Wood is on layer " + LayerMask.LayerToName(prefab.layer) + " (collider layer " + LayerMask.LayerToName(num) + ").");
		}
		return _referenceLayer = num;
	}

	internal static void NormalizeClone(GameObject clone)
	{
		BoxCollider component = clone.GetComponent<BoxCollider>();
		int num = 0;
		Collider[] componentsInChildren = clone.GetComponentsInChildren<Collider>(includeInactive: true);
		foreach (Collider collider in componentsInChildren)
		{
			if (!(collider == component))
			{
				Object.DestroyImmediate(collider);
				num++;
			}
		}
		int num2 = ReferenceItemLayer();
		if (num2 >= 0)
		{
			clone.layer = num2;
		}
		Plugin.Log.LogDebug(string.Format("World item physics {0} (clone of a scroll): {1} extra collider(s) removed, box {2}, layer {3}.", clone.name, num, (component != null) ? component.size.ToString("0.00") : "missing", LayerMask.LayerToName(clone.layer)));
	}

	internal static void Setup(GameObject prefab, Vector3 visualSize, float visualBottom, string visualName, float visualBottomLocal)
	{
		Rigidbody rigidbody = prefab.GetComponent<Rigidbody>() ?? prefab.AddComponent<Rigidbody>();
		rigidbody.mass = 0.1f;
		rigidbody.interpolation = RigidbodyInterpolation.Interpolate;
		rigidbody.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
		rigidbody.maxDepenetrationVelocity = 2f;
		int layer = prefab.layer;
		int layer2 = prefab.layer;
		Collider[] componentsInChildren = prefab.GetComponentsInChildren<Collider>(includeInactive: true);
		foreach (Collider collider in componentsInChildren)
		{
			if (!collider.isTrigger)
			{
				layer2 = collider.gameObject.layer;
			}
			Object.DestroyImmediate(collider);
		}
		int num = ReferenceItemLayer();
		if (num >= 0)
		{
			layer2 = num;
		}
		prefab.layer = layer2;
		Plugin.Log.LogDebug("World item physics " + prefab.name + ": collider layer " + LayerMask.LayerToName(layer) + " -> " + LayerMask.LayerToName(layer2) + ".");
		float num2 = Mathf.Max(0.2f, visualSize.y);
		BoxCollider boxCollider = prefab.AddComponent<BoxCollider>();
		boxCollider.size = new Vector3(Mathf.Max(0.15f, visualSize.x * 0.85f), num2, Mathf.Max(0.15f, visualSize.z * 0.85f));
		boxCollider.center = new Vector3(0f, visualBottom + num2 * 0.5f, 0f);
		VisualGroundSnap visualGroundSnap = prefab.GetComponent<VisualGroundSnap>() ?? prefab.AddComponent<VisualGroundSnap>();
		visualGroundSnap.VisualName = visualName;
		visualGroundSnap.VisualBottomLocal = visualBottomLocal;
	}
}
