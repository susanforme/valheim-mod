using System;
using System.Collections.Generic;
using UnityEngine;

namespace PlanBuild.Utils;

internal class RingProjector : MonoBehaviour
{
	private const float Speed = 0.1f;

	public GameObject prefab;

	public float radius = 5f;

	public int rotation;

	public float slope;

	public LayerMask mask = 0;

	private readonly List<GameObject> segments = new List<GameObject>();

	private int SegmentCount => Mathf.Max((int)radius * 4, 3);

	private void Update()
	{
		if (segments.Count != SegmentCount)
		{
			CreateSegments();
		}
		Vector3 rhs = Quaternion.Euler(0f, rotation, 0f) * Vector3.forward;
		float num = Mathf.Tan(slope * ((float)Math.PI / 180f));
		float num2 = (float)Math.PI * 2f / (float)segments.Count;
		float num3 = Time.time * 0.1f;
		for (int i = 0; i < segments.Count; i++)
		{
			float f = (float)i * num2 + num3;
			Vector3 vector = new Vector3(Mathf.Sin(f) * radius, 0f, Mathf.Cos(f) * radius);
			Vector3 vector2 = base.transform.position + vector;
			RaycastHit hitInfo;
			if (slope != 0f)
			{
				vector2.y += Vector3.Dot(vector, rhs) * num;
			}
			else if (Physics.Raycast(vector2 + Vector3.up * 500f, Vector3.down, out hitInfo, 1000f, mask.value))
			{
				vector2.y = hitInfo.point.y;
			}
			segments[i].transform.position = vector2;
		}
		for (int j = 0; j < segments.Count; j++)
		{
			Vector3 position = segments[(j == 0) ? (segments.Count - 1) : (j - 1)].transform.position;
			Vector3 position2 = segments[(j != segments.Count - 1) ? (j + 1) : 0].transform.position;
			segments[j].transform.rotation = Quaternion.LookRotation((position2 - position).normalized, Vector3.up);
		}
	}

	private void CreateSegments()
	{
		DestroySegments();
		for (int i = 0; i < SegmentCount; i++)
		{
			segments.Add(UnityEngine.Object.Instantiate(prefab, base.transform.position, Quaternion.identity, base.transform));
		}
	}

	private void DestroySegments()
	{
		foreach (GameObject segment in segments)
		{
			UnityEngine.Object.Destroy(segment);
		}
		segments.Clear();
	}

	private void OnDestroy()
	{
		DestroySegments();
	}
}
