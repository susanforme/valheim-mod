using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using HypnoCode;
using UnityEngine;
using UnityEngine.Rendering;

namespace ImmersiveTrader.Chains;

internal static class ChainFit
{
	internal struct Frame
	{
		internal Vector3 Left;

		internal Vector3 Up;

		internal Vector3 Forward;

		internal float Metre;
	}

	internal struct Part
	{
		internal Renderer Renderer;

		internal bool Body;

		internal bool Covering;
	}

	private const float Unread = 0.04f;

	private const float HalfWidth = 0.13f;

	private const float Farthest = 0.45f;

	private const float Nearest = 0.1f;

	private static readonly string[] Worn = new string[4] { "m_chestItemInstances", "m_legItemInstances", "m_utilityItemInstances", "m_trinketItemInstances" };

	private static readonly Dictionary<int, Vector3[]?> Shapes = new Dictionary<int, Vector3[]>();

	internal static List<Part> Parts(VisEquipment visual)
	{
		List<Part> list = new List<Part>();
		if (visual.m_bodyModel != null)
		{
			list.Add(new Part
			{
				Renderer = visual.m_bodyModel,
				Body = true
			});
		}
		for (int i = 0; i < Worn.Length; i++)
		{
			if (!(AccessTools.Field(typeof(VisEquipment), Worn[i])?.GetValue(visual) is List<GameObject> list2))
			{
				continue;
			}
			foreach (GameObject item in list2)
			{
				if (item == null)
				{
					continue;
				}
				Renderer[] componentsInChildren = item.GetComponentsInChildren<Renderer>(includeInactive: false);
				foreach (Renderer renderer in componentsInChildren)
				{
					if (renderer.enabled && (renderer is SkinnedMeshRenderer || renderer is MeshRenderer))
					{
						list.Add(new Part
						{
							Renderer = renderer,
							Covering = (i < 2)
						});
					}
				}
			}
		}
		return list;
	}

	private static Mesh? MeshOf(Renderer renderer)
	{
		if (!(renderer is SkinnedMeshRenderer skinnedMeshRenderer))
		{
			return renderer.GetComponent<MeshFilter>()?.sharedMesh;
		}
		return skinnedMeshRenderer.sharedMesh;
	}

	internal static string Signature(List<Part> parts)
	{
		return string.Join(",", parts.Select((Part p) =>
		{
			Mesh mesh = MeshOf(p.Renderer);
			return p.Renderer.GetInstanceID() + ":" + ((mesh != null) ? mesh.GetInstanceID() : 0);
		}));
	}

	internal static void Measure(List<Part> parts, Transform hips, Frame frame, Matrix4x4 bodyPose, float top, float reach, out float belt, out float side)
	{
		belt = (side = 0f);
		float num = 0f;
		float num2 = 0f;
		List<string> list = new List<string>();
		int num3 = 0;
		foreach (Part part in parts)
		{
			Mesh mesh = MeshOf(part.Renderer);
			if (mesh == null)
			{
				continue;
			}
			Vector3[] array = Points(mesh);
			if (array == null)
			{
				if (part.Covering || part.Body)
				{
					list.Add(mesh.name);
				}
				continue;
			}
			num3++;
			SkinnedMeshRenderer skinnedMeshRenderer = part.Renderer as SkinnedMeshRenderer;
			Matrix4x4 matrix4x = bodyPose;
			if (skinnedMeshRenderer != null)
			{
				int num4 = Array.FindIndex(skinnedMeshRenderer.bones, (Transform b) => b != null && b.name == hips.name);
				try
				{
					Matrix4x4[] bindposes = mesh.bindposes;
					if (num4 >= 0 && num4 < bindposes.Length)
					{
						matrix4x = bindposes[num4];
					}
				}
				catch (Exception ex)
				{
					LogLimit.Warn(Plugin.Log, "chain.pose", "Keychain fit: a piece's rest pose cannot be read, the body's is used: " + ex.Message);
				}
			}
			else
			{
				matrix4x = hips.worldToLocalMatrix * part.Renderer.transform.localToWorldMatrix;
			}
			float num5 = 0f;
			float num6 = 0f;
			Vector3[] array2 = array;
			foreach (Vector3 point in array2)
			{
				Vector3 lhs = matrix4x.MultiplyPoint3x4(point);
				float num8 = Vector3.Dot(lhs, frame.Left) * frame.Metre;
				if (!(num8 <= 0f) && !(num8 >= 0.45f) && !(Mathf.Abs(Vector3.Dot(lhs, frame.Forward) * frame.Metre) > 0.13f))
				{
					float num9 = Vector3.Dot(lhs, frame.Up) * frame.Metre;
					if (num9 <= top + 0.04f && num9 >= top - 0.04f)
					{
						num5 = Mathf.Max(num5, num8);
					}
					if (num9 <= top && num9 >= top - reach)
					{
						num6 = Mathf.Max(num6, num8);
					}
				}
			}
			belt = Mathf.Max(belt, num5);
			side = Mathf.Max(side, num6);
			if (part.Body)
			{
				num = num5;
				num2 = num6;
			}
		}
		if (list.Count > 0)
		{
			belt = Mathf.Max(belt, num + 0.04f);
			side = Mathf.Max(side, num2 + 0.04f);
		}
		if (belt > 0f)
		{
			belt = Mathf.Max(0.1f, belt);
		}
		if (side > 0f)
		{
			side = Mathf.Max(0.1f, side);
		}
		Plugin.Log.LogInfo(string.Format("Keychain fit: belt {0:0.0} cm, side {1:0.0} cm (body {2:0.0} / {3:0.0}; shapes read {4}, not read: {5})", belt * 100f, side * 100f, num * 100f, num2 * 100f, num3, (list.Count == 0) ? "none" : string.Join(", ", list)));
	}

	private static Vector3[]? Points(Mesh mesh)
	{
		int instanceID = mesh.GetInstanceID();
		if (Shapes.TryGetValue(instanceID, out Vector3[] value))
		{
			return value;
		}
		Vector3[] array = null;
		try
		{
			array = (mesh.isReadable ? mesh.vertices : FromCard(mesh));
		}
		catch (Exception ex)
		{
			Plugin.Log.LogWarning("Keychain fit: the shape of " + mesh.name + " cannot be read: " + ex.Message);
		}
		Shapes[instanceID] = array;
		return array;
	}

	private static Vector3[]? FromCard(Mesh mesh)
	{
		if (mesh.vertexCount == 0 || !mesh.HasVertexAttribute(VertexAttribute.Position) || mesh.GetVertexAttributeFormat(VertexAttribute.Position) != VertexAttributeFormat.Float32)
		{
			return null;
		}
		int vertexAttributeStream = mesh.GetVertexAttributeStream(VertexAttribute.Position);
		int num = mesh.GetVertexBufferStride(vertexAttributeStream) / 4;
		int num2 = mesh.GetVertexAttributeOffset(VertexAttribute.Position) / 4;
		using GraphicsBuffer graphicsBuffer = mesh.GetVertexBuffer(vertexAttributeStream);
		if (graphicsBuffer == null || num < 3)
		{
			return null;
		}
		float[] array = new float[mesh.vertexCount * num];
		graphicsBuffer.GetData(array);
		Vector3[] array2 = new Vector3[mesh.vertexCount];
		bool flag = false;
		for (int i = 0; i < array2.Length; i++)
		{
			int num3 = i * num + num2;
			array2[i] = new Vector3(array[num3], array[num3 + 1], array[num3 + 2]);
			if (array2[i] != Vector3.zero)
			{
				flag = true;
			}
		}
		return flag ? array2 : null;
	}
}
