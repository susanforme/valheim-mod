using System;
using UnityEngine;

namespace AllInOne.Combat;

public static class NockedArrow
{
	private static GameObject _visual;

	private static ItemDrop.ItemData _ammo;

	public static void Update(Player player)
	{
		if (!ArcheryModule.NockedArrowEnabled.Value || player == null || player.m_visEquipment == null || player.m_visEquipment.m_leftHand == null || !player.IsDrawingBow())
		{
			Clear();
			return;
		}
		ItemDrop.ItemData currentWeapon = player.GetCurrentWeapon();
		if (currentWeapon == null || currentWeapon.m_shared.m_itemType != ItemDrop.ItemData.ItemType.Bow)
		{
			Clear();
			return;
		}
		ItemDrop.ItemData ammoItem = player.GetAmmoItem();
		if (ammoItem == null)
		{
			Clear();
		}
		else if (!(_visual != null) || _ammo != ammoItem)
		{
			Clear();
			Create(player, ammoItem);
		}
	}

	private static void Create(Player player, ItemDrop.ItemData ammo)
	{
		GameObject gameObject = BuildVisual(ammo);
		if (!(gameObject == null))
		{
			gameObject.name = "BA_NockedArrow";
			gameObject.transform.SetParent(player.m_visEquipment.m_rightHand, worldPositionStays: false);
			gameObject.transform.localPosition = ArcheryModule.NockedArrowPosition;
			gameObject.transform.localRotation = Quaternion.Euler(ArcheryModule.NockedArrowRotation);
			gameObject.transform.localScale = Vector3.one * 1f;
			_visual = gameObject;
			_ammo = ammo;
		}
	}

	public static void LateUpdate(Player player)
	{
		if (_visual == null || player == null || player.m_visEquipment == null || !player.IsDrawingBow())
		{
			return;
		}
		Transform rightHand = player.m_visEquipment.m_rightHand;
		Transform leftHand = player.m_visEquipment.m_leftHand;
		if (!(rightHand == null) && !(leftHand == null))
		{
			Vector3 forward = leftHand.position - rightHand.position;
			if (!(forward.sqrMagnitude < 0.0001f))
			{
				Quaternion quaternion = Quaternion.LookRotation(forward) * Quaternion.Euler(0f, 6f, 0f) * Quaternion.Euler(ArcheryModule.NockedArrowRotation);
				_visual.transform.position = rightHand.position + quaternion * ArcheryModule.NockedArrowPosition;
				_visual.transform.rotation = quaternion;
			}
		}
	}

	private static bool IsFlipped(ItemDrop.ItemData ammo)
	{
		string text = "ArrowCarapace,BoltCarapace";
		if (string.IsNullOrEmpty(text) || ammo == null || ammo.m_dropPrefab == null)
		{
			return false;
		}
		string name = ammo.m_dropPrefab.name;
		string[] array = text.Split(new char[1] { ',' });
		foreach (string text2 in array)
		{
			string text3 = text2.Trim();
			if (text3.Length > 0 && name.Equals(text3, StringComparison.OrdinalIgnoreCase))
			{
				return true;
			}
		}
		return false;
	}

	private static GameObject BuildVisual(ItemDrop.ItemData ammo)
	{
		GameObject gameObject = ammo.m_shared.m_attack.m_attackProjectile;
		if (gameObject == null)
		{
			gameObject = ammo.m_dropPrefab;
		}
		if (gameObject == null)
		{
			return null;
		}
		GameObject gameObject2 = new GameObject("BA_NockedArrow");
		GameObject gameObject3 = new GameObject("Container");
		gameObject3.transform.SetParent(gameObject2.transform, worldPositionStays: false);
		if (IsFlipped(ammo))
		{
			gameObject3.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
		}
		foreach (Transform item in gameObject.transform)
		{
			GameObject go = UnityEngine.Object.Instantiate(item.gameObject, gameObject3.transform, worldPositionStays: false);
			MakeVisualOnly(go);
		}
		gameObject3.transform.localPosition -= GetNockOffset(gameObject2);
		return gameObject2;
	}

	private static Vector3 GetNockOffset(GameObject root)
	{
		bool flag = false;
		Vector3 vector = Vector3.zero;
		Vector3 vector2 = Vector3.zero;
		Matrix4x4 worldToLocalMatrix = root.transform.worldToLocalMatrix;
		Renderer[] componentsInChildren = root.GetComponentsInChildren<Renderer>(includeInactive: true);
		foreach (Renderer renderer in componentsInChildren)
		{
			if (!(renderer is MeshRenderer) && !(renderer is SkinnedMeshRenderer))
			{
				continue;
			}
			Mesh sharedMesh = GetSharedMesh(renderer);
			if (sharedMesh == null)
			{
				continue;
			}
			Bounds bounds = sharedMesh.bounds;
			Matrix4x4 matrix4x = worldToLocalMatrix * renderer.transform.localToWorldMatrix;
			for (int j = 0; j < 8; j++)
			{
				Vector3 point = new Vector3(((j & 1) == 0) ? bounds.min.x : bounds.max.x, ((j & 2) == 0) ? bounds.min.y : bounds.max.y, ((j & 4) == 0) ? bounds.min.z : bounds.max.z);
				Vector3 vector3 = matrix4x.MultiplyPoint3x4(point);
				if (!flag)
				{
					vector = vector3;
					vector2 = vector3;
					flag = true;
				}
				else
				{
					vector = Vector3.Min(vector, vector3);
					vector2 = Vector3.Max(vector2, vector3);
				}
			}
		}
		if (!flag)
		{
			return Vector3.zero;
		}
		Vector3 vector4 = (vector + vector2) * 0.5f;
		return new Vector3(vector4.x, vector4.y, vector.z);
	}

	private static Mesh GetSharedMesh(Renderer renderer)
	{
		if (renderer is MeshRenderer)
		{
			return renderer.GetComponent<MeshFilter>()?.sharedMesh;
		}
		if (!(renderer is SkinnedMeshRenderer { sharedMesh: var sharedMesh }))
		{
			return null;
		}
		return sharedMesh;
	}

	private static void MakeVisualOnly(GameObject go)
	{
		go.SetActive(value: true);
		Component[] componentsInChildren = go.GetComponentsInChildren<Component>(includeInactive: true);
		foreach (Component component in componentsInChildren)
		{
			Component component2 = component;
			Component component3 = component2;
			if (component3 is Transform || component3 is MeshFilter || component3 is MeshRenderer || component3 is SkinnedMeshRenderer || component3 is ParticleSystemRenderer || component3 is Light)
			{
				continue;
			}
			if (!(component3 is ParticleSystem particleSystem))
			{
				if (!(component3 is Collider collider))
				{
					if (component3 is Rigidbody rigidbody)
					{
						rigidbody.detectCollisions = false;
						rigidbody.isKinematic = true;
						UnityEngine.Object.Destroy(rigidbody);
						continue;
					}
					if (component is Behaviour behaviour)
					{
						behaviour.enabled = false;
					}
					UnityEngine.Object.Destroy(component);
				}
				else
				{
					collider.enabled = false;
					UnityEngine.Object.Destroy(collider);
				}
			}
			else
			{
				particleSystem.Play(withChildren: true);
			}
		}
	}

	internal static void Clear()
	{
		if (_visual != null)
		{
			UnityEngine.Object.Destroy(_visual);
		}
		_visual = null;
		_ammo = null;
	}
}
