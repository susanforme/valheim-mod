using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace HypnoCode.Pack;

[DefaultExecutionOrder(70)]
internal sealed class PackReins : MonoBehaviour
{
	private sealed class Trace
	{
		internal PackAnchor Body;

		internal Vector3 Cart;

		internal Transform Strap;

		internal Transform Loop;
	}

	private static readonly Dictionary<string, Mesh> boxes = new Dictionary<string, Mesh>();

	private readonly List<Trace> traces = new List<Trace>();

	private long id;

	private PackCart cart;

	private PackBeast beast;

	private Material leather;

	private PackData.Strap strap;

	internal static void Release()
	{
		boxes.Clear();
	}

	internal void Init(PackData data, Transform[] bones, Matrix4x4[] rest, Material material)
	{
		leather = material;
		strap = data.Trace;
		beast = GetComponent<PackBeast>();
		foreach (PackData.Rein rein in data.Reins)
		{
			traces.Add(new Trace
			{
				Body = new PackAnchor(rein.Body, bones, rest),
				Cart = rein.Cart
			});
		}
	}

	private void LateUpdate()
	{
		if (beast == null || strap == null || leather == null)
		{
			return;
		}
		if (cart == null || cart.Id != beast.Id)
		{
			cart = null;
			id = beast.Id;
			foreach (PackCart item in PackCart.All)
			{
				if (item != null && item.Id == id && id != 0L)
				{
					cart = item;
					break;
				}
			}
		}
		foreach (Trace trace in traces)
		{
			if (cart == null)
			{
				if (trace.Strap != null)
				{
					trace.Strap.gameObject.SetActive(value: false);
				}
				continue;
			}
			if (trace.Strap == null)
			{
				trace.Strap = Box("juki_trace", transform, strap, leather, gameObject.layer);
			}
			if (trace.Loop == null)
			{
				trace.Loop = Box("juki_loop", cart.transform, strap, leather, gameObject.layer);
				trace.Loop.localPosition = trace.Cart;
				float num = 1f / Mathf.Max(0.01f, cart.transform.localScale.x);
				trace.Loop.localScale = new Vector3(0.068f, 0.068f, 0.032f) * num;
			}
			Vector3 vector = trace.Body.World();
			Vector3 vector2 = cart.transform.TransformPoint(trace.Cart);
			Vector3 vector3 = vector2 - vector;
			trace.Strap.gameObject.SetActive(vector3.sqrMagnitude > 0.0001f);
			if (!(vector3.sqrMagnitude <= 0.0001f))
			{
				trace.Strap.position = (vector + vector2) * 0.5f;
				trace.Strap.rotation = Quaternion.LookRotation(vector3.normalized, Vector3.up);
				Vector3 lossyScale = transform.lossyScale;
				trace.Strap.localScale = new Vector3(strap.Thick / lossyScale.x, strap.Width / lossyScale.y, vector3.magnitude / lossyScale.z);
			}
		}
	}

	private void OnDestroy()
	{
		foreach (Trace trace in traces)
		{
			if (trace.Strap != null)
			{
				Object.Destroy(trace.Strap.gameObject);
			}
			if (trace.Loop != null)
			{
				Object.Destroy(trace.Loop.gameObject);
			}
		}
	}

	internal static Transform Box(string name, Transform parent, PackData.Strap strap, Material leather, int layer)
	{
		GameObject gameObject = new GameObject(name);
		gameObject.transform.SetParent(parent, worldPositionStays: false);
		gameObject.layer = layer;
		gameObject.AddComponent<MeshFilter>().sharedMesh = Leather(strap);
		MeshRenderer meshRenderer = gameObject.AddComponent<MeshRenderer>();
		meshRenderer.sharedMaterial = leather;
		meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
		return gameObject.transform;
	}

	private static Mesh Leather(PackData.Strap strap)
	{
		string key = strap.Texture + strap.Uv.ToString("F3");
		if (boxes.TryGetValue(key, out var value) && value != null)
		{
			return value;
		}
		List<Vector3> list = new List<Vector3>();
		List<Vector2> list2 = new List<Vector2>();
		List<Vector3> list3 = new List<Vector3>();
		List<int> list4 = new List<int>();
		Vector2[] array = new Vector2[4]
		{
			new Vector2(-0.5f, -0.5f),
			new Vector2(0.5f, -0.5f),
			new Vector2(0.5f, 0.5f),
			new Vector2(-0.5f, 0.5f)
		};
		Vector3[] array2 = new Vector3[6]
		{
			Vector3.right,
			Vector3.left,
			Vector3.up,
			Vector3.down,
			Vector3.forward,
			Vector3.back
		};
		for (int i = 0; i < array2.Length; i++)
		{
			Vector3 vector = array2[i];
			Vector3 vector2 = ((Mathf.Abs(vector.y) > 0.5f) ? Vector3.right : Vector3.up);
			Vector3 vector3 = Vector3.Cross(vector, vector2);
			int count = list.Count;
			Vector2[] array3 = array;
			for (int j = 0; j < array3.Length; j++)
			{
				Vector2 vector4 = array3[j];
				list.Add(vector * 0.5f + vector2 * vector4.x + vector3 * vector4.y);
				list3.Add(vector);
				list2.Add(new Vector2(Mathf.Lerp(strap.Uv.x, strap.Uv.z, vector4.x + 0.5f), Mathf.Lerp(strap.Uv.y, strap.Uv.w, vector4.y + 0.5f)));
			}
			list4.AddRange(new int[12]
			{
				count,
				count + 1,
				count + 2,
				count,
				count + 2,
				count + 3,
				count,
				count + 2,
				count + 1,
				count,
				count + 3,
				count + 2
			});
		}
		value = new Mesh
		{
			name = "juki_leather_" + strap.Texture
		};
		value.SetVertices(list);
		value.SetNormals(list3);
		value.SetUVs(0, list2);
		value.SetTriangles(list4, 0);
		boxes[key] = value;
		return value;
	}
}
