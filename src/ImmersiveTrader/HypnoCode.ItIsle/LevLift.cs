using System;
using System.Collections.Generic;
using HypnoCode.Dungeons;
using UnityEngine;

namespace HypnoCode.ItIsle;

internal sealed class LevLift : MonoBehaviour
{
	private class Chain
	{
		internal Vector3 Anchor;

		internal float Corner;

		internal readonly List<Transform> Links = new List<Transform>();
	}

	private const float Wait = 3f;

	private const float Travel = 6f;

	private const float LinkScale = 0.35f;

	private const float LinkStep = 1.05f;

	private const int MostLinks = 12;

	private static readonly Vector3 Spot = new Vector3(-18.5f, 0f, 26.2f);

	private LevCastle castle;

	private float bottom;

	private float top;

	private Rigidbody body;

	private Transform slab;

	private GameObject entry;

	private System.Random dice;

	private readonly List<Chain> chains = new List<Chain>();

	private int linkAxis;

	internal void Init(LevCastle owner, float from, float to, float anchor)
	{
		castle = owner;
		bottom = from;
		top = to;
		dice = new System.Random(owner.Seed * 31 + 5);
		int num = LayerMask.NameToLayer("piece");
		GameObject gameObject = new GameObject("floor");
		slab = gameObject.transform;
		slab.SetParent(base.transform, worldPositionStays: false);
		slab.localPosition = new Vector3(Spot.x, bottom, Spot.z);
		if (num >= 0)
		{
			gameObject.layer = num;
		}
		BoxCollider boxCollider = gameObject.AddComponent<BoxCollider>();
		boxCollider.size = new Vector3(4f, 0.4f, 2f);
		boxCollider.center = new Vector3(0f, -0.2f, 0f);
		body = gameObject.AddComponent<Rigidbody>();
		body.isKinematic = true;
		body.useGravity = false;
		body.interpolation = RigidbodyInterpolation.Interpolate;
		body.constraints = RigidbodyConstraints.FreezeRotation;
		float[] array = new float[2] { -1f, 1f };
		foreach (float x in array)
		{
			Part("wood_floor", slab, -1, new Vector3(x, 0f, 0f), 0f, topAt: true);
		}
		array = new float[2] { -0.8f, 0.8f };
		foreach (float z in array)
		{
			Part("wood_wall_log_4x0.5", slab, 0, new Vector3(0f, -0.3f, z), 4f, topAt: false);
		}
		Transform parent = Rail(new Vector3(0f, 0f, 0.92f), new Vector3(4f, 1.3f, 0.12f));
		Part("wood_wall_log_4x0.5", parent, 0, new Vector3(0f, 0.6f, 0f), 4f, topAt: false);
		Part("wood_wall_log_4x0.5", parent, 0, new Vector3(0f, 1.2f, 0f), 4f, topAt: false);
		array = new float[3] { -1.9f, 0f, 1.9f };
		foreach (float x2 in array)
		{
			Part("wood_pole_log", parent, 1, new Vector3(x2, 0.65f, 0f), 1.3f, topAt: false);
		}
		Transform transform = Rail(new Vector3(1.9f, 0f, 0f), new Vector3(0.12f, 1.3f, 2f));
		Transform transform2 = Rail(new Vector3(-1.9f, 0f, 0f), new Vector3(0.12f, 1.3f, 2f));
		Transform[] array2 = new Transform[2] { transform, transform2 };
		foreach (Transform parent2 in array2)
		{
			Part("wood_wall_log", parent2, 2, new Vector3(0f, 0.6f, 0f), 1.9f, topAt: false);
			Part("wood_wall_log", parent2, 2, new Vector3(0f, 1.2f, 0f), 1.9f, topAt: false);
			Part("wood_pole_log", parent2, 1, new Vector3(0f, 0.65f, -0.9f), 1.3f, topAt: false);
		}
		entry = transform2.gameObject;
		GameObject gameObject2 = Scenery.Decor("Morkhalla_ChainLink", base.transform, Vector3.zero, Quaternion.identity, Vector3.one);
		Vector3 vector = Vector3.zero;
		if (gameObject2 != null)
		{
			Bounds bounds = Bounds(gameObject2, base.transform);
			Vector3 size = bounds.size;
			vector = bounds.center;
			linkAxis = ((!(size.x >= size.y) || !(size.x >= size.z)) ? ((size.y >= size.z) ? 1 : 2) : 0);
			UnityEngine.Object.Destroy(gameObject2);
		}
		array = new float[2] { -1f, 1f };
		foreach (float num2 in array)
		{
			Chain chain = new Chain
			{
				Anchor = WallAnchor(num2, anchor),
				Corner = Spot.x + num2 * 1.9f
			};
			for (int j = 0; j < 12; j++)
			{
				Transform transform3 = new GameObject("chain").transform;
				transform3.SetParent(base.transform, worldPositionStays: false);
				if (Scenery.Decor("Morkhalla_ChainLink", transform3, -vector, Quaternion.identity, Vector3.one) == null)
				{
					UnityEngine.Object.Destroy(transform3.gameObject);
					break;
				}
				transform3.gameObject.SetActive(value: false);
				chain.Links.Add(transform3);
			}
			chains.Add(chain);
		}
	}

	private Vector3 WallAnchor(float side, float landing)
	{
		Vector3 vector = ((side < 0f) ? new Vector3(-22.37f, landing + 0.15f, 25f) : new Vector3(-14.82f, landing + 0.15f, 23.49f));
		Vector3 vector2 = new Vector3((side < 0f) ? (-20.9f) : (-16.07f), landing + 1.15f, Spot.z);
		Vector3[] array = new Vector3[2] { vector2, vector };
		for (int i = 0; i < array.Length; i++)
		{
			Vector3 vector3 = array[i];
			RaycastHit[] array2 = Physics.RaycastAll(transform.TransformPoint(new Vector3(vector3.x, vector3.y, Spot.z + 4f)), -transform.forward, 10f, LayerMask.GetMask("piece", "Default", "static_solid", "Default_small"), QueryTriggerInteraction.Ignore);
			Array.Sort(array2, (RaycastHit a, RaycastHit b) => a.distance.CompareTo(b.distance));
			RaycastHit[] array3 = array2;
			for (int num = 0; num < array3.Length; num++)
			{
				RaycastHit raycastHit = array3[num];
				ZNetView componentInParent = raycastHit.collider.GetComponentInParent<ZNetView>();
				if (!(componentInParent == null))
				{
					string prefabName = Utils.GetPrefabName(componentInParent.gameObject);
					if (prefabName == "stone_arch" || prefabName == "stone_wall_4x2")
					{
						return transform.InverseTransformPoint(raycastHit.point) + Vector3.back * 0.18f;
					}
				}
			}
		}
		return vector;
	}

	private Transform Rail(Vector3 at, Vector3 size)
	{
		GameObject gameObject = new GameObject("rail");
		gameObject.transform.SetParent(slab, worldPositionStays: false);
		gameObject.transform.localPosition = at;
		int num = LayerMask.NameToLayer("piece");
		if (num >= 0)
		{
			gameObject.layer = num;
		}
		BoxCollider boxCollider = gameObject.AddComponent<BoxCollider>();
		boxCollider.size = size;
		boxCollider.center = new Vector3(0f, size.y / 2f, 0f);
		return gameObject.transform;
	}

	private void Part(string prefab, Transform parent, int along, Vector3 at, float length, bool topAt)
	{
		GameObject prefab2 = ZNetScene.instance.GetPrefab(prefab);
		if (prefab2 == null)
		{
			Host.Log.LogWarning("lev castle: the lift has no " + prefab + ".");
			return;
		}
		WearNTear component = prefab2.GetComponent<WearNTear>();
		GameObject variant = null;
		if (component != null)
		{
			variant = ((dice.Next(2) == 0) ? (component.m_worn ?? component.m_broken) : (component.m_broken ?? component.m_worn));
		}
		GameObject gameObject = new GameObject(prefab);
		gameObject.transform.SetParent(parent, worldPositionStays: false);
		HashSet<Renderer> hashSet = new HashSet<Renderer>();
		LODGroup[] componentsInChildren = prefab2.GetComponentsInChildren<LODGroup>(includeInactive: true);
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			LOD[] lODs = componentsInChildren[i].GetLODs();
			for (int j = 1; j < lODs.Length; j++)
			{
				hashSet.UnionWith(lODs[j].renderers);
			}
			if (lODs.Length != 0)
			{
				hashSet.ExceptWith(lODs[0].renderers);
			}
		}
		CopyTimber(prefab2.transform, gameObject.transform, component, variant, hashSet);
		Vector3 size = Bounds(gameObject, parent).size;
		if (along >= 0)
		{
			int num = ((!(size.x >= size.y) || !(size.x >= size.z)) ? ((size.y >= size.z) ? 1 : 2) : 0);
			if (length > 0f && size[num] > 0.01f)
			{
				Vector3 localScale = gameObject.transform.localScale;
				localScale[num] *= length / size[num];
				gameObject.transform.localScale = localScale;
			}
			Vector3[] array = new Vector3[3]
			{
				Vector3.right,
				Vector3.up,
				Vector3.forward
			};
			if (num != along)
			{
				gameObject.transform.localRotation = Quaternion.FromToRotation(array[num], array[along]);
			}
		}
		Bounds bounds = Bounds(gameObject, parent);
		Vector3 vector = (topAt ? (at - Vector3.up * bounds.extents.y) : at);
		gameObject.transform.localPosition += vector - bounds.center;
	}

	private static void CopyTimber(Transform source, Transform copy, WearNTear wear, GameObject variant, HashSet<Renderer> lowerDetail)
	{
		MeshFilter component = source.GetComponent<MeshFilter>();
		MeshRenderer component2 = source.GetComponent<MeshRenderer>();
		if (component != null && component.sharedMesh != null && component2 != null && component2.enabled && !lowerDetail.Contains(component2))
		{
			copy.gameObject.AddComponent<MeshFilter>().sharedMesh = component.sharedMesh;
			MeshRenderer meshRenderer = copy.gameObject.AddComponent<MeshRenderer>();
			meshRenderer.sharedMaterials = component2.sharedMaterials;
			meshRenderer.shadowCastingMode = component2.shadowCastingMode;
			meshRenderer.receiveShadows = component2.receiveShadows;
		}
		foreach (Transform item in source)
		{
			GameObject gameObject = item.gameObject;
			if (!((variant != null && (gameObject == wear.m_new || gameObject == wear.m_worn || gameObject == wear.m_broken)) ? (gameObject != variant) : (!gameObject.activeSelf)))
			{
				Transform transform2 = new GameObject(item.name).transform;
				transform2.SetParent(copy, worldPositionStays: false);
				transform2.localPosition = item.localPosition;
				transform2.localRotation = item.localRotation;
				transform2.localScale = item.localScale;
				CopyTimber(item, transform2, wear, variant, lowerDetail);
			}
		}
	}

	internal static Bounds Bounds(GameObject model, Transform space)
	{
		Bounds result = default;
		bool flag = true;
		MeshFilter[] componentsInChildren = model.GetComponentsInChildren<MeshFilter>(includeInactive: false);
		foreach (MeshFilter meshFilter in componentsInChildren)
		{
			if (meshFilter.sharedMesh == null)
			{
				continue;
			}
			Matrix4x4 matrix4x = space.worldToLocalMatrix * meshFilter.transform.localToWorldMatrix;
			Bounds bounds = meshFilter.sharedMesh.bounds;
			for (int j = 0; j < 8; j++)
			{
				Vector3 point = bounds.center + Vector3.Scale(bounds.extents, new Vector3(((j & 1) == 0) ? (-1f) : 1f, ((j & 2) == 0) ? (-1f) : 1f, ((j & 4) == 0) ? (-1f) : 1f));
				Vector3 vector = matrix4x.MultiplyPoint3x4(point);
				if (flag)
				{
					result = new Bounds(vector, Vector3.zero);
					flag = false;
				}
				else
				{
					result.Encapsulate(vector);
				}
			}
		}
		return result;
	}

	private float Way()
	{
		long num = ((castle != null) ? castle.PulledAt(3) : 0);
		if (num == 0L)
		{
			return 0f;
		}
		float num2 = LevCastle.Elapsed(num) % 18f;
		if (num2 < 3f)
		{
			return 0f;
		}
		num2 -= 3f;
		if (num2 < 6f)
		{
			return Mathf.SmoothStep(0f, 1f, num2 / 6f);
		}
		num2 -= 6f;
		if (num2 < 3f)
		{
			return 1f;
		}
		return 1f - Mathf.SmoothStep(0f, 1f, (num2 - 3f) / 6f);
	}

	private void FixedUpdate()
	{
		if (!(body == null))
		{
			float num = Way();
			float y = Mathf.Lerp(bottom, top, num);
			body.MovePosition(transform.TransformPoint(new Vector3(Spot.x, y, Spot.z)));
			if (entry != null)
			{
				entry.SetActive(num > 0.01f);
			}
		}
	}

	private void LateUpdate()
	{
		if (slab == null)
		{
			return;
		}
		float y = base.transform.InverseTransformPoint(slab.position).y;
		Vector3[] array = new Vector3[3]
		{
			Vector3.right,
			Vector3.up,
			Vector3.forward
		};
		foreach (Chain chain in chains)
		{
			Vector3 vector = new Vector3(chain.Corner, y, Spot.z - 0.92f) - chain.Anchor;
			float magnitude = vector.magnitude;
			int num = Mathf.Clamp(Mathf.RoundToInt(magnitude / 1.05f), 1, chain.Links.Count);
			float num2 = ((num > 0) ? (magnitude / (float)num) : 0f);
			Vector3 vector2 = vector / Mathf.Max(0.01f, magnitude);
			for (int i = 0; i < chain.Links.Count; i++)
			{
				Transform transform = chain.Links[i];
				bool flag = i < num;
				if (transform.gameObject.activeSelf != flag)
				{
					transform.gameObject.SetActive(flag);
				}
				if (flag)
				{
					Vector3 localScale = Vector3.one * 0.35f;
					localScale[linkAxis] = 0.35f * num2 / 1.05f;
					transform.localPosition = chain.Anchor + vector2 * (num2 * ((float)i + 0.5f));
					transform.localRotation = Quaternion.FromToRotation(array[linkAxis], vector2);
					transform.localScale = localScale;
				}
			}
		}
	}
}
