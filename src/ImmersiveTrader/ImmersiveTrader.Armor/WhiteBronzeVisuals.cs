using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace ImmersiveTrader.Armor;

internal static class WhiteBronzeVisuals
{
	internal static void Apply(GameObject prefab, JObject item)
	{
		if (item["visualAdjustment"] is JObject jObject)
		{
			if ((string?)item["id"] != "TDG_WhiteBronzeHelmet")
			{
				throw new InvalidDataException("The rigid helmet adjustment must not affect other armor slots");
			}
			float num = (float)jObject["scale"];
			if (num <= 0f || num > 1f)
			{
				throw new InvalidDataException("Invalid helmet reduction");
			}
			JArray jArray = (JArray)jObject["offset"];
			Adjust(offset: new Vector3((float)jArray[0], (float)jArray[1], (float)jArray[2]), socket: prefab.transform.Find("attach"), scale: num, removed: (JArray)jObject["removeVertices"], expectedVertices: (int)jObject["sourceVertexCount"], expectedRemovedTriangles: (int)jObject["removedTriangles"]);
			Adjust(prefab.transform.Find("log"), num, Vector3.zero, (JArray)jObject["groundRemoveVertices"], (int)jObject["groundVertexCount"], (int)jObject["removedTriangles"]);
			Plugin.Log.LogInfo("White Bronze helmet: reduced by " + Mathf.RoundToInt((1f - num) * 100f) + "% around the eye line; four detached fragments removed.");
		}
	}

	private static void Adjust(Transform socket, float scale, Vector3 offset, JArray removed, int expectedVertices, int expectedRemovedTriangles)
	{
		MeshFilter meshFilter = ((socket == null) ? null : socket.GetComponent<MeshFilter>());
		if (meshFilter == null || meshFilter.sharedMesh == null)
		{
			throw new InvalidDataException("Missing rigid helmet mesh");
		}
		Mesh source = meshFilter.sharedMesh;
		if (source.vertexCount != expectedVertices || source.subMeshCount != 1)
		{
			throw new InvalidDataException("Helmet source layout changed; revalidate the fitting and debris selection");
		}
		HashSet<int> hashSet = new HashSet<int>(removed.Values<int>());
		if (hashSet.Any((int i) => i < 0 || i >= source.vertexCount))
		{
			throw new InvalidDataException("Invalid detached-fragment index");
		}
		int[] triangles = source.triangles;
		List<int> list = new List<int>();
		for (int num = 0; num < triangles.Length; num += 3)
		{
			if (!hashSet.Contains(triangles[num]) && !hashSet.Contains(triangles[num + 1]) && !hashSet.Contains(triangles[num + 2]))
			{
				list.Add(triangles[num]);
				list.Add(triangles[num + 1]);
				list.Add(triangles[num + 2]);
			}
		}
		if ((triangles.Length - list.Count) / 3 != expectedRemovedTriangles)
		{
			throw new InvalidDataException("Detached-fragment triangle count changed");
		}
		int[] array = (from i in list.Distinct()
			orderby i
			select i).ToArray();
		int[] remap = new int[source.vertexCount];
		for (int num2 = 0; num2 < array.Length; num2++)
		{
			remap[array[num2]] = num2;
		}
		Vector3[] positions = source.vertices;
		Vector3[] normals = source.normals;
		Vector2[] uv = source.uv;
		if (normals.Length != source.vertexCount || uv.Length != source.vertexCount)
		{
			throw new InvalidDataException("Helmet source normals or UVs are missing");
		}
		Mesh mesh = new Mesh
		{
			name = source.name + "_fitted"
		};
		mesh.vertices = array.Select((int i) => positions[i] * scale + offset).ToArray();
		mesh.normals = array.Select((int i) => normals[i]).ToArray();
		mesh.uv = array.Select((int i) => uv[i]).ToArray();
		Vector4[] tangents = source.tangents;
		if (tangents.Length == source.vertexCount)
		{
			mesh.tangents = array.Select((int i) => tangents[i]).ToArray();
		}
		mesh.triangles = list.Select((int i) => remap[i]).ToArray();
		mesh.RecalculateBounds();
		meshFilter.sharedMesh = mesh;
	}
}
