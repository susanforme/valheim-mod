using UnityEngine;

namespace ImmersiveTrader;

internal static class RelicPhysics
{
	internal static void Setup(GameObject prefab, Bounds bounds)
	{
		prefab.isStatic = false;
		int layer = prefab.layer;
		Collider[] componentsInChildren = prefab.GetComponentsInChildren<Collider>(includeInactive: true);
		foreach (Collider collider in componentsInChildren)
		{
			if (!collider.isTrigger)
			{
				layer = collider.gameObject.layer;
			}
			Object.DestroyImmediate(collider);
		}
		prefab.layer = layer;
		BoxCollider boxCollider = prefab.AddComponent<BoxCollider>();
		boxCollider.isTrigger = false;
		boxCollider.enabled = true;
		boxCollider.center = bounds.center;
		boxCollider.size = Vector3.Max(bounds.size, Vector3.one * 0.04f);
		Rigidbody rigidbody = prefab.GetComponent<Rigidbody>() ?? prefab.AddComponent<Rigidbody>();
		rigidbody.isKinematic = false;
		rigidbody.useGravity = true;
		rigidbody.detectCollisions = true;
		rigidbody.constraints = RigidbodyConstraints.None;
		rigidbody.mass = 1f;
		rigidbody.interpolation = RigidbodyInterpolation.Interpolate;
		rigidbody.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
		rigidbody.maxDepenetrationVelocity = 1f;
		rigidbody.WakeUp();
	}
}
