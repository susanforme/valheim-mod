using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PlanBuild.Utils;

internal class SquareProjector : MonoBehaviour
{
	public float cubesSpeed = 1f;

	public float radius = 2f;

	public float depthRadius = 2f;

	public int rotation;

	public float slope;

	public GameObject prefab;

	private GameObject cube;

	private float cubesThickness = 0.15f;

	private float cubesHeight = 0.1f;

	private float cubesLength = 1f;

	public LayerMask mask = 0;

	private float updatesPerSecond = 60f;

	private Quaternion translatedRotation;

	private bool isRunning;

	private Transform center;

	private Transform parentNorth;

	private Transform parentEast;

	private Transform parentSouth;

	private Transform parentWest;

	private List<Transform> cubesNorth = new List<Transform>();

	private List<Transform> cubesEast = new List<Transform>();

	private List<Transform> cubesSouth = new List<Transform>();

	private List<Transform> cubesWest = new List<Transform>();

	public void Start()
	{
		cube = new GameObject("cube");
		GameObject gameObject = UnityEngine.Object.Instantiate(prefab);
		gameObject.transform.SetParent(cube.transform);
		gameObject.transform.localScale = new Vector3(1f, 1f, 1f);
		gameObject.transform.localPosition = new Vector3(0f, 0f, -0.5f);
		cube.transform.localScale = new Vector3(cubesThickness, cubesHeight, cubesLength);
		cube.SetActive(value: false);
		RefreshStuff();
		StartProjecting();
	}

	private void OnEnable()
	{
		if (!isRunning && !(parentNorth == null))
		{
			isRunning = true;
			StartAnimations();
		}
	}

	private void OnDisable()
	{
		isRunning = false;
	}

	private void OnDestroy()
	{
		if ((bool)cube)
		{
			UnityEngine.Object.Destroy(cube);
		}
	}

	public void StartProjecting()
	{
		if (!isRunning)
		{
			isRunning = true;
			center = new GameObject("center").transform;
			center.SetParent(base.transform);
			center.position = base.transform.position;
			center.rotation = Quaternion.Euler(0f, rotation, 0f);
			parentNorth = CreateElements(rotation, cubesNorth, radius);
			parentEast = CreateElements(rotation + 90, cubesEast, depthRadius);
			parentSouth = CreateElements(rotation + 180, cubesSouth, radius);
			parentWest = CreateElements(rotation + 270, cubesWest, depthRadius);
			StartAnimations();
		}
	}

	private void StartAnimations()
	{
		StartCoroutine(AnimateElements(parentNorth, cubesNorth, alongWidth: true));
		StartCoroutine(AnimateElements(parentEast, cubesEast, alongWidth: false));
		StartCoroutine(AnimateElements(parentSouth, cubesSouth, alongWidth: true));
		StartCoroutine(AnimateElements(parentWest, cubesWest, alongWidth: false));
	}

	public void StopProjecting()
	{
		if (isRunning)
		{
			isRunning = false;
			StopAllCoroutines();
			UnityEngine.Object.Destroy(center.gameObject);
			cubesNorth.Clear();
			cubesEast.Clear();
			cubesSouth.Clear();
			cubesWest.Clear();
		}
	}

	private static int GetCubeCount(float halfLength)
	{
		return Mathf.FloorToInt(halfLength) + 1;
	}

	private void RefreshStuff()
	{
		translatedRotation = Quaternion.Euler(0f, rotation, 0f);
		if (isRunning)
		{
			if (GetCubeCount(radius) != cubesNorth.Count || GetCubeCount(depthRadius) != cubesEast.Count)
			{
				StopProjecting();
				StartProjecting();
			}
			if (translatedRotation != center.rotation)
			{
				center.rotation = translatedRotation;
			}
		}
	}

	private Transform CreateElements(int localRotation, List<Transform> cubes, float halfLength)
	{
		Transform transform = new GameObject(localRotation.ToString()).transform;
		transform.transform.position = center.position;
		transform.transform.RotateAround(center.position, Vector3.up, localRotation);
		transform.SetParent(center);
		for (int i = 0; i < GetCubeCount(halfLength); i++)
		{
			cubes.Add(UnityEngine.Object.Instantiate(cube, base.transform.position, Quaternion.identity, transform).transform);
		}
		Transform transform2 = new GameObject("Start").transform;
		Transform transform3 = new GameObject("End").transform;
		transform2.SetParent(transform);
		transform3.SetParent(transform);
		for (int j = 0; j < cubes.Count; j++)
		{
			cubes[j].forward = transform.right;
		}
		return transform;
	}

	private IEnumerator AnimateElements(Transform cubeParent, List<Transform> cubes, bool alongWidth)
	{
		Transform a = cubeParent.Find("Start");
		Transform b = cubeParent.Find("End");
		while (true)
		{
			RefreshStuff();
			float num = (alongWidth ? radius : depthRadius);
			float num2 = (alongWidth ? depthRadius : radius);
			float num3 = num * 2f;
			int num4 = GetCubeCount(num) - 1;
			float num5 = num3 / (float)num4;
			a.position = cubeParent.forward * (num2 - cubesThickness / 2f) - cubeParent.right * num + cubeParent.position;
			b.position = cubeParent.forward * (num2 - cubesThickness / 2f) + cubeParent.right * num + cubeParent.position;
			Vector3 vector = b.position - a.position;
			float num6 = Mathf.Tan(slope * ((float)Math.PI / 180f));
			Vector3 forward = vector.normalized + Vector3.up * (Vector3.Dot(vector.normalized, center.forward) * num6);
			Quaternion quaternion = Quaternion.LookRotation(forward);
			float magnitude = forward.magnitude;
			for (int i = 0; i < cubes.Count; i++)
			{
				Transform transform = cubes[i];
				transform.gameObject.SetActive(value: true);
				float num7 = (Time.time * cubesSpeed + num3 / (float)num4 * (float)i) % (num3 + num5);
				Vector3 vector2;
				Vector3 localScale;
				if (num7 < cubesLength)
				{
					vector2 = vector.normalized * num7 + a.position;
					localScale = new Vector3(transform.localScale.x, transform.localScale.y, cubesLength - (cubesLength - num7));
				}
				else if (num7 >= num3 && num7 <= num3 + cubesLength)
				{
					vector2 = vector.normalized * num3 + a.position;
					localScale = new Vector3(transform.localScale.x, transform.localScale.y, cubesLength - (num7 - num3));
				}
				else
				{
					if (num7 >= num3 && num7 >= num3 + cubesLength)
					{
						transform.gameObject.SetActive(value: false);
						continue;
					}
					vector2 = vector.normalized * num7 + a.position;
					localScale = new Vector3(transform.localScale.x, transform.localScale.y, cubesLength);
				}
				RaycastHit hitInfo;
				if (slope != 0f)
				{
					vector2.y += Vector3.Dot(vector2 - base.transform.position, center.forward) * num6;
				}
				else if (Physics.Raycast(vector2 + Vector3.up * 500f, Vector3.down, out hitInfo, 1000f, mask.value))
				{
					vector2.y = hitInfo.point.y;
				}
				localScale.z *= magnitude;
				transform.position = vector2;
				transform.rotation = quaternion;
				transform.localScale = localScale;
			}
			yield return new WaitForSecondsRealtime(1f / updatesPerSecond);
		}
	}
}
