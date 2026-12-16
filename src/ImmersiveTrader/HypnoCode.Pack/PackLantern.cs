using System;
using System.Collections.Generic;
using HypnoCode.Dungeons;
using UnityEngine;
using UnityEngine.Rendering;

namespace HypnoCode.Pack;

[DefaultExecutionOrder(60)]
internal sealed class PackLantern : MonoBehaviour
{
	private const float Jolt = 2f;

	private const float Damping = 4f;

	private const float Evening = 0.04f;

	private const float LargestChange = 15f;

	private static readonly Vector3 Top = new Vector3(-0.955f, 0.33f, 0f);

	private const float Length = 0.86f;

	private const float Cut = -0.7f;

	private static Mesh hung;

	private static Material[] skin;

	private Transform animal;

	private Transform point;

	private Transform body;

	private Vector3 offset;

	private Vector3 speed;

	private Vector3 moving;

	private Vector3 lastAt;

	private bool started;

	internal static void Release()
	{
		hung = null;
		skin = null;
	}

	internal static void Hang(Transform animal, Transform point)
	{
		GameObject prefab = ZNetScene.instance.GetPrefab("piece_dvergr_lantern");
		Transform transform = ((prefab != null) ? prefab.transform.Find("New/default") : null);
		if (transform == null)
		{
			Host.Log.LogWarning("[juki] the game's Dvergr lantern was not found");
			return;
		}
		MeshFilter component = transform.GetComponent<MeshFilter>();
		MeshRenderer component2 = transform.GetComponent<MeshRenderer>();
		if (component == null || component.sharedMesh == null || component2 == null)
		{
			Host.Log.LogWarning("[juki] the Dvergr lantern has no mesh");
			return;
		}
		if (hung == null)
		{
			hung = Copy(component.sharedMesh);
			skin = component2.sharedMaterials;
		}
		Transform transform2 = new GameObject("juki_lantern").transform;
		transform2.SetParent(point, worldPositionStays: false);
		Transform transform3 = new GameObject("lantern").transform;
		transform3.SetParent(transform2, worldPositionStays: false);
		transform3.localPosition = -Top;
		transform3.gameObject.layer = animal.gameObject.layer;
		transform3.gameObject.AddComponent<MeshFilter>().sharedMesh = hung;
		MeshRenderer meshRenderer = transform3.gameObject.AddComponent<MeshRenderer>();
		meshRenderer.sharedMaterials = skin;
		meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
		string[] array = new string[2] { "New/Point Light", "New/flare" };
		foreach (string text in array)
		{
			Transform transform4 = prefab.transform.Find(text);
			if (transform4 == null)
			{
				Host.Log.LogWarning("[juki] the Dvergr lantern has no " + text);
				continue;
			}
			GameObject gameObject = UnityEngine.Object.Instantiate(transform4.gameObject, transform3);
			gameObject.transform.localPosition = transform.InverseTransformPoint(transform4.position);
			gameObject.SetActive(value: true);
		}
		PackLantern packLantern = transform2.gameObject.AddComponent<PackLantern>();
		packLantern.animal = animal;
		packLantern.point = point;
		packLantern.body = transform2;
	}

	private void LateUpdate()
	{
		if (point == null || animal == null)
		{
			return;
		}
		float num = Mathf.Min(Time.deltaTime, 0.05f);
		if (num <= 0f)
		{
			return;
		}
		Vector3 position = point.position;
		if (!started || (position - lastAt).sqrMagnitude > 25f)
		{
			started = true;
			lastAt = position;
			offset = Vector3.down * 0.86f;
			speed = (moving = Vector3.zero);
		}
		Vector3 b = (position - lastAt) / num;
		lastAt = position;
		Vector3 vector = Vector3.Lerp(moving, b, 1f - Mathf.Exp((0f - num) / 0.04f));
		Vector3 vector2 = Vector3.ClampMagnitude(vector - moving, 15f);
		moving = vector;
		vector2.y *= 2f;
		speed -= vector2;
		speed = (speed + Physics.gravity * num) * Mathf.Exp(-4f * num);
		offset += speed * num;
		float magnitude = offset.magnitude;
		if (magnitude > 0.0001f)
		{
			Vector3 vector3 = offset / magnitude;
			offset = vector3 * 0.86f;
			float num2 = Vector3.Dot(speed, vector3);
			speed -= vector3 * num2;
		}
		if (offset.y > 0f)
		{
			offset.y = 0f;
			if (speed.y > 0f)
			{
				speed.y = 0f;
			}
			offset = offset.normalized * 0.86f;
		}
		body.rotation = Quaternion.FromToRotation(Vector3.down, offset.normalized) * Quaternion.Euler(0f, animal.eulerAngles.y, 0f);
	}

	private static Mesh Copy(Mesh source)
	{
		Mesh mesh = new Mesh
		{
			name = source.name + "_juki_lantern"
		};
		mesh.SetVertexBufferParams(source.vertexCount, source.GetVertexAttributes());
		float[] array = new float[source.vertexCount];
		for (int i = 0; i < source.vertexBufferCount; i++)
		{
			int vertexBufferStride = source.GetVertexBufferStride(i);
			byte[] array2 = new byte[vertexBufferStride * source.vertexCount];
			using (GraphicsBuffer graphicsBuffer = source.GetVertexBuffer(i))
			{
				graphicsBuffer.GetData(array2);
			}
			if (source.GetVertexAttributeStream(VertexAttribute.Position) == i)
			{
				if (source.GetVertexAttributeFormat(VertexAttribute.Position) != VertexAttributeFormat.Float32)
				{
					throw new InvalidOperationException("positions are not 32-bit floats");
				}
				int vertexAttributeOffset = source.GetVertexAttributeOffset(VertexAttribute.Position);
				for (int j = 0; j < source.vertexCount; j++)
				{
					array[j] = BitConverter.ToSingle(array2, j * vertexBufferStride + vertexAttributeOffset);
				}
			}
			mesh.SetVertexBufferData(array2, 0, 0, array2.Length, i);
		}
		int stride;
		byte[] array3;
		using (GraphicsBuffer graphicsBuffer2 = source.GetIndexBuffer())
		{
			stride = graphicsBuffer2.stride;
			array3 = new byte[stride * graphicsBuffer2.count];
			graphicsBuffer2.GetData(array3);
		}
		List<int[]> list = new List<int[]>();
		for (int k = 0; k < source.subMeshCount; k++)
		{
			SubMeshDescriptor subMesh = source.GetSubMesh(k);
			List<int> list2 = new List<int>();
			for (int l = subMesh.indexStart; l + 2 < subMesh.indexStart + subMesh.indexCount; l += 3)
			{
				int[] array4 = new int[3];
				bool flag = true;
				for (int m = 0; m < 3; m++)
				{
					array4[m] = (int)((stride == 2) ? BitConverter.ToUInt16(array3, (l + m) * 2) : BitConverter.ToUInt32(array3, (l + m) * 4)) + subMesh.baseVertex;
					flag &= array[array4[m]] < -0.7f;
				}
				if (flag)
				{
					list2.AddRange(array4);
				}
			}
			list.Add(list2.ToArray());
		}
		mesh.indexFormat = IndexFormat.UInt32;
		mesh.subMeshCount = source.subMeshCount;
		for (int n = 0; n < list.Count; n++)
		{
			mesh.SetTriangles(list[n], n, calculateBounds: false);
		}
		mesh.bounds = new Bounds(new Vector3(-0.96f, -0.28f, 0f), new Vector3(0.4f, 1.25f, 0.4f));
		Host.Log.LogInfo("[juki] the Dvergr lantern's mesh cut from the wall piece: " + list[0].Length / 3 + " triangles");
		return mesh;
	}
}
