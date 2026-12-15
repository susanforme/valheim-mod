using System.Collections.Generic;
using JetBrains.Annotations;
using UnityEngine;

namespace ValheimCommon.PieceManager;

[PublicAPI]
public class SnapPointMaker
{
	private static List<GameObject> _objectsToApplySnaps;
	static SnapPointMaker()
	{
		_objectsToApplySnaps = new List<GameObject>();
	}

	public static void AddObjectForSnapPoints(GameObject obj)
	{
		_objectsToApplySnaps.Add(obj);
	}

	public static void ApplySnapPoints()
	{
		foreach (GameObject objectsToApplySnap in _objectsToApplySnaps)
		{
			GrabVerticesAssignSnaps(objectsToApplySnap);
		}
	}

	private static void GrabVerticesAssignSnaps(GameObject obj)
	{
		Vector3[] colliderVertexPosRotated = GetColliderVertexPosRotated(obj);
		AttachSnapPoints(obj, colliderVertexPosRotated);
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
			Object.Instantiate(new GameObject
			{
				name = "_snappoint",
				tag = "snappoint",
				layer = 10
			}, position, Quaternion.identity, objecttosnap.transform).SetActive(value: false);
		}
	}
}
