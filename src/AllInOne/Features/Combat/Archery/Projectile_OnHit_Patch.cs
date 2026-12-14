using HarmonyLib;
using UnityEngine;

namespace AllInOne.Combat;

[HarmonyPatch(typeof(Projectile), "OnHit")]
public static class Projectile_OnHit_Patch
{
	public static void Prefix(Projectile __instance, Collider collider, Vector3 hitPoint, bool water, Vector3 normal)
	{
		if (!__instance.TryGetComponent<RetrievableArrow>(out var component) || component.Hit || !component.CanCollect())
		{
			return;
		}
		GameObject gameObject = (collider ? Projectile.FindHitObject(collider) : null);
		IDestructible destructible = (gameObject ? gameObject.GetComponent<IDestructible>() : null);
		if (destructible != null && !__instance.IsValidTarget(destructible))
		{
			return;
		}
		component.Hit = true;
		if (component.dropAsItem)
		{
			component.Collected = true;
			DropAsItem(__instance, component, hitPoint, normal);
			return;
		}
		GameObject pickupColliderHost = GetPickupColliderHost(__instance);
		if ((bool)pickupColliderHost)
		{
			BoxCollider boxCollider = pickupColliderHost.AddComponent<BoxCollider>();
			if (!(boxCollider == null))
			{
				boxCollider.enabled = true;
				boxCollider.isTrigger = !ArcheryModule.ArrowRetrieveSolidCollider.Value;
				__instance.m_stayTTL = ArcheryModule.ArrowDisappearTime.Value;
			}
		}
	}

	private static void DropAsItem(Projectile projectile, RetrievableArrow retrievable, Vector3 hitPoint, Vector3 normal)
	{
		if ((bool)retrievable.itemPrefab)
		{
			Quaternion rotation = Quaternion.Euler(0f, projectile.transform.eulerAngles.y, 0f);
			GameObject go = Object.Instantiate(retrievable.itemPrefab, hitPoint + normal * 0.3f, rotation);
			ItemDrop.OnCreateNew(go);
		}
		Object.Destroy(retrievable);
		projectile.m_hideOnHit = projectile.gameObject;
		projectile.m_stayTTL = 0f;
	}

	private static GameObject GetPickupColliderHost(Projectile projectile)
	{
		Transform transform = projectile.transform;
		string name = projectile.name;
		string text = name;
		if (!(text == "bow_projectile_needle(Clone)"))
		{
			if (text == "bow_projectile_frost(Clone)" && transform.childCount > 3)
			{
				return transform.GetChild(3).gameObject;
			}
		}
		else if (transform.childCount > 0 && transform.GetChild(0).childCount > 0)
		{
			return transform.GetChild(0).GetChild(0).gameObject;
		}
		if (RetrieveArrows.IsVanillaArrowProjectile(projectile) && transform.childCount > 0)
		{
			return transform.GetChild(0).gameObject;
		}
		MeshFilter componentInChildren = projectile.GetComponentInChildren<MeshFilter>();
		if ((bool)componentInChildren)
		{
			return componentInChildren.gameObject;
		}
		return (transform.childCount > 0) ? transform.GetChild(0).gameObject : null;
	}
}
