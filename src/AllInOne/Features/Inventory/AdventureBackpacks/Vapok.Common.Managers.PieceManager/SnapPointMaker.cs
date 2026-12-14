using System.Collections.Generic;
using UnityEngine;

namespace Vapok.Common.Managers.PieceManager;

internal class SnapPointMaker
{
	public enum SnapPointType
	{
		Vertices,
		Center,
		Poles,
		Equator
	}

	private static readonly List<GameObject> ObjectsToApplySnaps = new List<GameObject>();

	private static readonly List<SnapPoint> SnapPoints = new List<SnapPoint>();

	public static void AddObjectForSnapPoints(GameObject obj)
	{
		ObjectsToApplySnaps.Add(obj);
	}

	public static void ApplySnapPoints(SnapPointType snapPointType)
	{
		foreach (GameObject objectsToApplySnap in ObjectsToApplySnaps)
		{
			GrabVerticesAssignSnaps(objectsToApplySnap, snapPointType);
		}
	}

	private static void GrabVerticesAssignSnaps(GameObject obj, SnapPointType snapPointType)
	{
		if (obj == null)
		{
			return;
		}
		Collider component = obj.GetComponent<Collider>();
		if (!(component == null))
		{
			if (component is BoxCollider col)
			{
				Vector3[] boxColliderSnapPoints = GetBoxColliderSnapPoints(obj, col, snapPointType);
				AttachSnapPoints(obj, boxColliderSnapPoints);
			}
			else if (component is SphereCollider col2)
			{
				Vector3[] sphereColliderSnapPoints = GetSphereColliderSnapPoints(obj, col2, snapPointType);
				AttachSnapPoints(obj, sphereColliderSnapPoints);
			}
			else
			{
				Debug.LogWarning("Unsupported collider type for " + obj.name + ": " + component.GetType());
			}
		}
	}

	private static Vector3[] GetBoxColliderSnapPoints(GameObject obj, BoxCollider col, SnapPointType snapPointType)
	{
		List<Vector3> list = new List<Vector3>();
		Transform transform = obj.transform;
		Vector3 vector = col.center - col.size * 0.5f;
		Vector3 vector2 = col.center + col.size * 0.5f;
		if (snapPointType == SnapPointType.Vertices || snapPointType == SnapPointType.Center)
		{
			list.Add(transform.TransformPoint(new Vector3(vector.x, vector.y, vector.z)));
			list.Add(transform.TransformPoint(new Vector3(vector.x, vector.y, vector2.z)));
			list.Add(transform.TransformPoint(new Vector3(vector.x, vector2.y, vector.z)));
			list.Add(transform.TransformPoint(new Vector3(vector.x, vector2.y, vector2.z)));
			list.Add(transform.TransformPoint(new Vector3(vector2.x, vector.y, vector.z)));
			list.Add(transform.TransformPoint(new Vector3(vector2.x, vector.y, vector2.z)));
			list.Add(transform.TransformPoint(new Vector3(vector2.x, vector2.y, vector.z)));
			list.Add(transform.TransformPoint(new Vector3(vector2.x, vector2.y, vector2.z)));
		}
		if (snapPointType == SnapPointType.Center)
		{
			list.Add(transform.TransformPoint(col.center));
		}
		return list.ToArray();
	}

	private static Vector3[] GetSphereColliderSnapPoints(GameObject obj, SphereCollider col, SnapPointType snapPointType)
	{
		List<Vector3> list = new List<Vector3>();
		Transform transform = obj.transform;
		if (snapPointType == SnapPointType.Poles || snapPointType == SnapPointType.Center)
		{
			list.Add(transform.TransformPoint(new Vector3(0f, col.radius, 0f)));
			list.Add(transform.TransformPoint(new Vector3(0f, 0f - col.radius, 0f)));
		}
		if (snapPointType == SnapPointType.Equator)
		{
			list.Add(transform.TransformPoint(new Vector3(0f - col.radius, 0f, 0f)));
			list.Add(transform.TransformPoint(new Vector3(col.radius, 0f, 0f)));
			list.Add(transform.TransformPoint(new Vector3(0f, 0f, 0f - col.radius)));
			list.Add(transform.TransformPoint(new Vector3(0f, 0f, col.radius)));
		}
		if (snapPointType == SnapPointType.Center)
		{
			list.Add(transform.TransformPoint(col.center));
		}
		return list.ToArray();
	}

	private static Vector3[] GetColliderVertexPosRotated(GameObject obj)
	{
		Vector3[] array = new Vector3[8];
		BoxCollider componentInChildren = obj.GetComponentInChildren<BoxCollider>();
		if (componentInChildren == null)
		{
			return array;
		}
		Transform transform = obj.transform;
		Vector3 vector = componentInChildren.center - componentInChildren.size * 0.5f;
		Vector3 vector2 = componentInChildren.center + componentInChildren.size * 0.5f;
		array[0] = transform.TransformPoint(new Vector3(vector.x, vector.y, vector.z));
		array[1] = transform.TransformPoint(new Vector3(vector.x, vector.y, vector2.z));
		array[2] = transform.TransformPoint(new Vector3(vector.x, vector2.y, vector.z));
		array[3] = transform.TransformPoint(new Vector3(vector.x, vector2.y, vector2.z));
		array[4] = transform.TransformPoint(new Vector3(vector2.x, vector.y, vector.z));
		array[5] = transform.TransformPoint(new Vector3(vector2.x, vector.y, vector2.z));
		array[6] = transform.TransformPoint(new Vector3(vector2.x, vector2.y, vector.z));
		array[7] = transform.TransformPoint(new Vector3(vector2.x, vector2.y, vector2.z));
		return array;
	}

	private static void AttachSnapPoints(GameObject objecttosnap, Vector3[] vector3S)
	{
		foreach (Vector3 position in vector3S)
		{
			AddSnapPoint(objecttosnap, position).GameObject.SetActive(value: false);
		}
	}

	public static SnapPoint AddSnapPoint(GameObject parent, Vector3 position)
	{
		foreach (SnapPoint snapPoint2 in SnapPoints)
		{
			if (!snapPoint2.IsInUse)
			{
				snapPoint2.GameObject.transform.SetParent(parent.transform, worldPositionStays: false);
				snapPoint2.GameObject.transform.position = position;
				snapPoint2.IsInUse = true;
				return snapPoint2;
			}
		}
		GameObject gameObject = new GameObject("_snappoint");
		gameObject.tag = "snappoint";
		gameObject.layer = 10;
		gameObject.transform.SetParent(parent.transform, worldPositionStays: false);
		gameObject.transform.position = position;
		SnapPoint snapPoint = new SnapPoint(gameObject);
		snapPoint.IsInUse = true;
		SnapPoints.Add(snapPoint);
		return snapPoint;
	}

	public static void ReleaseSnapPoint(SnapPoint snapPoint)
	{
		snapPoint.GameObject.transform.parent = null;
		snapPoint.IsInUse = false;
	}
}
