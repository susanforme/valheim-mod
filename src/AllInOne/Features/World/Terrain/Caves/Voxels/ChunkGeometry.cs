using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;

namespace AllInOne.Terrain.Caves.Voxels;

internal partial class VoxelZone
{
	private void BuildChunkMesh(Vector3Int chunkKey, bool bakeOffThread = false)
	{
		using var chunk = FrameTrace.Measure(Phase.CaveChunk);
		bool flag = _meshed.Add(chunkKey);
		Vector3Int sampleMin = new Vector3Int(Mathf.Max(chunkKey.x * 16, 1), chunkKey.y * 16, Mathf.Max(chunkKey.z * 16, 1));
		Vector3Int sampleMax = new Vector3Int(Mathf.Min((chunkKey.x + 1) * 16, NX - 1), Mathf.Min((chunkKey.y + 1) * 16, NY - 1), Mathf.Min((chunkKey.z + 1) * 16, NZ - 1));
		bool flag2 = _carvedChunks.Contains(chunkKey);
		if (!flag2)
		{
			float num = Origin.y + (float)(chunkKey.y * 16 - 2) * 1f;
			float num2 = Origin.y + (float)((chunkKey.y + 1) * 16 + 2) * 1f;
			int num3 = chunkKey.x * _chunksZ + chunkKey.z;
			if (num2 < _columnMinHeight[num3] || num > _columnMaxHeight[num3])
			{
				DropChunk(chunkKey);
				return;
			}
		}
		long surface = FrameTrace.Begin();
		bool flag3 = SurfaceNets.Build(this, sampleMin, sampleMax, !flag2, out List<Vector3> vertices, out List<Vector3> normals, out List<Color32> colors, out List<Vector2> uvs, out List<int> triangles);
		FrameTrace.Record(Phase.CaveSurface, surface);
		_chunks.TryGetValue(chunkKey, out Chunk value);
		if (!flag3)
		{
			DropChunk(chunkKey, value);
			return;
		}
		if (value == null)
		{
			GameObject gameObject = new GameObject($"chunk_{chunkKey.x}_{chunkKey.y}_{chunkKey.z}");
			gameObject.layer = _layer;
			gameObject.transform.SetParent(Root.transform, worldPositionStays: false);
			gameObject.AddComponent<MeshFilter>();
			MeshRenderer meshRenderer = gameObject.AddComponent<MeshRenderer>();
			meshRenderer.motionVectorGenerationMode = MotionVectorGenerationMode.Camera;
			if (_material != null)
			{
				meshRenderer.sharedMaterial = _material;
			}
			meshRenderer.shadowCastingMode = _shadowMode;
			meshRenderer.receiveShadows = _receiveShadows;
			meshRenderer.lightProbeUsage = _lightProbes;
			meshRenderer.reflectionProbeUsage = _reflectionProbes;
			if (_rendererProperties != null)
			{
				meshRenderer.SetPropertyBlock(_rendererProperties);
			}
			meshRenderer.enabled = VoxelWorld.DebugChunksVisible;
			MeshFilter meshFilter = SourceHeightmap.m_meshFilter;
			Mesh sharedMesh = ((meshFilter != null) ? meshFilter.sharedMesh : null);
			if (meshFilter != null)
			{
				meshFilter.sharedMesh = null;
			}
			value = new Chunk
			{
				GameObject = gameObject,
				Collider = SourceHeightmap.gameObject.AddComponent<MeshCollider>()
			};
			value.Collider.enabled = false;
			value.Collider.sharedMesh = null;
			if (meshFilter != null)
			{
				meshFilter.sharedMesh = sharedMesh;
			}
			value.Collider.cookingOptions = MeshColliderCookingOptions.CookForFasterSimulation | MeshColliderCookingOptions.EnableMeshCleaning | MeshColliderCookingOptions.WeldColocatedVertices | MeshColliderCookingOptions.UseFastMidphase;
			_chunks[chunkKey] = value;
		}
		Vector3 vector = Origin - SourceHeightmap.transform.position;
		for (int i = 0; i < vertices.Count; i++)
		{
			vertices[i] += vector;
		}
		UseVanillaNormals(vertices, normals, SurfaceNets.Pristine);
		if (chunkKey.x == 0 || chunkKey.z == 0 || chunkKey.x == _chunksX - 1 || chunkKey.z == _chunksZ - 1)
		{
			float num4 = _zoneSize * 0.5f;
			long clip = FrameTrace.Begin();
			List<bool> pristine = SurfaceNets.Pristine;
			MeshRectClipper.Clip(vertices, normals, uvs, colors, pristine, triangles, 0f - num4, num4, 0f - num4, num4);
			MatchVanillaBorder(vertices, normals, pristine, num4);
			FrameTrace.Record(Phase.CaveClip, clip);
			if (triangles.Count == 0)
			{
				DropChunk(chunkKey, value);
				return;
			}
		}
		PruneDegenerateTriangles(vertices, triangles);
		if (triangles.Count == 0)
		{
			DropChunk(chunkKey, value);
			return;
		}
		MeshFilter component = value.GameObject.GetComponent<MeshFilter>();
		AbandonBake(chunkKey, value);
		Mesh mesh = new Mesh
		{
			name = "hearthbelow_voxel_chunk"
		};
		mesh.SetVertices(vertices);
		mesh.SetNormals(normals);
		mesh.SetColors(colors);
		mesh.SetUVs(0, uvs);
		mesh.SetTriangles(triangles, 0);
		if (_needTangents)
		{
			SetTangents(mesh, vertices);
		}
		mesh.RecalculateBounds();
		component.sharedMesh = mesh;
		if (bakeOffThread)
		{
			int meshId = mesh.GetInstanceID();
			value.Baking = mesh;
			value.Bake = Task.Run(() =>
			{
				Physics.BakeMesh(meshId, convex: false, MeshColliderCookingOptions.CookForFasterSimulation | MeshColliderCookingOptions.EnableMeshCleaning | MeshColliderCookingOptions.WeldColocatedVertices | MeshColliderCookingOptions.UseFastMidphase);
			});
			_baking.Add(chunkKey);
			if (flag)
			{
				_meshed.Remove(chunkKey);
			}
		}
		else
		{
			Mesh sharedMesh2 = value.Collider.sharedMesh;
			value.Collider.sharedMesh = mesh;
			value.Collider.enabled = !_swapPending;
			if (sharedMesh2 != null)
			{
				UnityEngine.Object.Destroy(sharedMesh2);
			}
		}
	}

	private void UseVanillaNormals(List<Vector3> vertices, List<Vector3> normals, List<bool> pristine)
	{
		int width = SourceHeightmap.m_width;
		if (_vanillaNormals.Count != (width + 1) * (width + 1))
		{
			return;
		}
		float half = _zoneSize * 0.5f;
		for (int i = 0; i < vertices.Count; i++)
		{
			if (pristine[i])
			{
				Vector3 vector = vertices[i];
				Vector3 vector2 = VanillaNormalAt(vector.x, vector.z, half, width);
				if (vector2.sqrMagnitude > 1E-08f)
				{
					normals[i] = vector2.normalized;
				}
			}
		}
	}

	private Vector3 VanillaNormalAt(float localX, float localZ, float half, int width)
	{
		GridWeights((localX + half) / _zoneSize, (localZ + half) / _zoneSize, width, out var minimumX, out var minimumZ, out var xFraction, out var zFraction);
		int num = minimumZ * (width + 1) + minimumX;
		int num2 = num + width + 1;
		return Vector3.Lerp(Vector3.Lerp(_vanillaNormals[num], _vanillaNormals[num + 1], xFraction), Vector3.Lerp(_vanillaNormals[num2], _vanillaNormals[num2 + 1], xFraction), zFraction);
	}

	private void MatchVanillaBorder(List<Vector3> vertices, List<Vector3> normals, List<bool> pristine, float half)
	{
		bool flag = !HasNeighborNX;
		bool flag2 = !HasNeighborPX;
		bool flag3 = !HasNeighborNZ;
		bool flag4 = !HasNeighborPZ;
		if (!flag && !flag2 && !flag3 && !flag4)
		{
			return;
		}
		Vector3 position = SourceHeightmap.transform.position;
		int width = SourceHeightmap.m_width;
		bool flag5 = _vanillaNormals.Count == (width + 1) * (width + 1);
		for (int i = 0; i < vertices.Count; i++)
		{
			Vector3 value = vertices[i];
			if (!pristine[i])
			{
				if (((flag2 && value.x >= half) || (flag4 && value.z >= half)) && TryVanillaSurfaceHeight(position.x + value.x, position.z + value.z, out var height))
				{
					value.y = height - position.y;
					vertices[i] = value;
				}
				continue;
			}
			float num = float.MaxValue;
			if (flag)
			{
				num = Mathf.Min(num, value.x + half);
			}
			if (flag2)
			{
				num = Mathf.Min(num, half - value.x);
			}
			if (flag3)
			{
				num = Mathf.Min(num, value.z + half);
			}
			if (flag4)
			{
				num = Mathf.Min(num, half - value.z);
			}
			if (num >= 2f)
			{
				continue;
			}
			if (num <= 0f && TryVanillaSurfaceHeight(position.x + value.x, position.z + value.z, out var height2))
			{
				value.y = height2 - position.y;
				vertices[i] = value;
			}
			if (flag5)
			{
				Vector3 b = VanillaNormalAt(value.x, value.z, half, width);
				Vector3 vector = Vector3.Lerp(normals[i], b, 1f - Mathf.Max(num, 0f) / 2f);
				if (vector.sqrMagnitude > 1E-08f)
				{
					normals[i] = vector.normalized;
				}
			}
		}
	}

	private void DropChunk(Vector3Int chunkKey)
	{
		if (_chunks.TryGetValue(chunkKey, out Chunk value))
		{
			DropChunk(chunkKey, value);
		}
	}

	private void DropChunk(Vector3Int chunkKey, Chunk? chunk)
	{
		if (chunk != null)
		{
			AbandonBake(chunkKey, chunk);
			DestroyChunk(chunk);
			_chunks.Remove(chunkKey);
		}
	}

	private static void PruneDegenerateTriangles(List<Vector3> vertices, List<int> triangles)
	{
		int num = 0;
		for (int i = 0; i + 2 < triangles.Count; i += 3)
		{
			Vector3 vector = vertices[triangles[i]];
			Vector3 vector2 = vertices[triangles[i + 1]];
			Vector3 vector3 = vertices[triangles[i + 2]];
			if (WorldRange.Finite(vector.x, vector.y, vector.z) &&
				WorldRange.Finite(vector2.x, vector2.y, vector2.z) &&
				WorldRange.Finite(vector3.x, vector3.y, vector3.z) &&
				!(Vector3.Cross(vector2 - vector, vector3 - vector).sqrMagnitude < 1E-12f))
			{
				triangles[num++] = triangles[i];
				triangles[num++] = triangles[i + 1];
				triangles[num++] = triangles[i + 2];
			}
		}
		if (num < triangles.Count)
		{
			triangles.RemoveRange(num, triangles.Count - num);
		}
	}

	private void SetTangents(Mesh mesh, List<Vector3> vertices)
	{
		Vector4[] vanillaTangents = _vanillaTangents;
		if (vanillaTangents != null)
		{
			int width = SourceHeightmap.m_width;
			int num = width + 1;
			float num2 = _zoneSize * 0.5f;
			TangentScratch.Clear();
			for (int i = 0; i < vertices.Count; i++)
			{
				GridWeights((vertices[i].x + num2) / _zoneSize, (vertices[i].z + num2) / _zoneSize, width, out var minimumX, out var minimumZ, out var xFraction, out var zFraction);
				Vector4 a = vanillaTangents[minimumZ * num + minimumX];
				Vector4 b = vanillaTangents[minimumZ * num + minimumX + 1];
				Vector4 a2 = vanillaTangents[(minimumZ + 1) * num + minimumX];
				Vector4 b2 = vanillaTangents[(minimumZ + 1) * num + minimumX + 1];
				Vector4 vector = Vector4.Lerp(Vector4.Lerp(a, b, xFraction), Vector4.Lerp(a2, b2, xFraction), zFraction);
				Vector3 vector2 = new Vector3(vector.x, vector.y, vector.z);
				vector2 = ((vector2.sqrMagnitude > 1E-08f) ? vector2.normalized : Vector3.right);
				TangentScratch.Add(new Vector4(vector2.x, vector2.y, vector2.z, (a.w >= 0f) ? 1f : (-1f)));
			}
			mesh.SetTangents(TangentScratch);
		}
	}

	private static void GridWeights(float normalizedX, float normalizedZ, int width, out int minimumX, out int minimumZ, out float xFraction, out float zFraction)
	{
		float num = Mathf.Clamp(normalizedX * (float)width, 0f, width);
		float num2 = Mathf.Clamp(normalizedZ * (float)width, 0f, width);
		minimumX = Mathf.Min((int)num, width - 1);
		minimumZ = Mathf.Min((int)num2, width - 1);
		xFraction = num - (float)minimumX;
		zFraction = num2 - (float)minimumZ;
	}
}
