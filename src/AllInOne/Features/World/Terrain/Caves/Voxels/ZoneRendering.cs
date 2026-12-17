using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;

namespace AllInOne.Terrain.Caves.Voxels;

internal partial class VoxelZone
{
	public void SetOverworldVisible(bool visible)
	{
		if (previousRoot) previousRoot.SetActive(visible);
		if (Root != null && !_swapPending)
		{
			Root.SetActive(visible);
		}
	}

	public void SetChunksVisible(bool visible)
	{
		if (previousChunks != null)
			foreach (var chunk in previousChunks)
				if (chunk.Renderer) chunk.Renderer.enabled = visible;
		foreach (MeshRenderer item in ChunkRenderers())
		{
			item.enabled = visible;
		}
	}

	private IEnumerable<MeshRenderer> ChunkRenderers()
	{
		foreach (Chunk value in _chunks.Values)
		{
			if (!(value.GameObject == null))
			{
				MeshRenderer component = value.Renderer;
				if (component != null)
				{
					yield return component;
				}
			}
		}
	}

	public MeshRenderer? DebugFirstChunkRenderer()
	{
		using (IEnumerator<MeshRenderer> enumerator = ChunkRenderers().GetEnumerator())
		{
			if (enumerator.MoveNext())
			{
				return enumerator.Current;
			}
		}
		return null;
	}

	public IEnumerable<Mesh> DebugChunkMeshes()
	{
		foreach (Chunk value in _chunks.Values)
		{
			if (!(value.GameObject == null))
			{
				MeshFilter component = value.Filter;
				if (component != null && component.sharedMesh != null)
				{
					yield return component.sharedMesh;
				}
			}
		}
	}

	private void FreezeLooseBodies()
	{
		float num = (float)(NY - 1) * 1f;
		Vector3 center = new Vector3(_zoneMinimumX + _zoneSize * 0.5f, Origin.y + num * 0.5f, _zoneMinimumZ + _zoneSize * 0.5f);
		Vector3 halfExtents = new Vector3(_zoneSize * 0.5f, num * 0.5f, _zoneSize * 0.5f);
		Collider[] array = Physics.OverlapBox(center, halfExtents, Quaternion.identity, -1, QueryTriggerInteraction.Ignore);
		for (int i = 0; i < array.Length; i++)
		{
			Rigidbody attachedRigidbody = array[i].attachedRigidbody;
			if (!(attachedRigidbody == null) && !attachedRigidbody.isKinematic && !_frozenBodies.Contains(attachedRigidbody) && !(attachedRigidbody.GetComponent<Character>() != null) && Heightmap.GetHeight(attachedRigidbody.position, out var height) && !(attachedRigidbody.position.y > height - 0.5f))
			{
				attachedRigidbody.isKinematic = true;
				_frozenBodies.Add(attachedRigidbody);
			}
		}
	}

	private void UnfreezeLooseBodies()
	{
		foreach (Rigidbody frozenBody in _frozenBodies)
		{
			if (!(frozenBody == null))
			{
				ZNetView componentInParent = frozenBody.GetComponentInParent<ZNetView>();
				if (!(componentInParent != null) || !componentInParent.IsValid() || componentInParent.IsOwner())
				{
					frozenBody.isKinematic = false;
					frozenBody.WakeUp();
				}
			}
		}
		_frozenBodies.Clear();
	}

	internal static float LodHideDistance()
	{
		if (ZNet.instance == null || ZoneSystem.instance == null)
		{
			return 128f;
		}
		float num = Mathf.Sqrt(ZoneSystem.instance.m_zoneSize * ZoneSystem.instance.m_zoneSize * 2f);
		return (float)Mathf.Max(1, ZNet.instance.GetSyncedSimulationDistance().NearSimulationDistance) * num;
	}

	public void CaptureRendererProperties()
	{
		MeshRenderer meshRenderer = ((SourceHeightmap != null) ? SourceHeightmap.m_meshRenderer : null);
		if (meshRenderer == null)
		{
			return;
		}
		if (_rendererProperties == null)
		{
			_rendererProperties = new MaterialPropertyBlock();
		}
		meshRenderer.GetPropertyBlock(_rendererProperties);
		if (_rendererProperties.GetFloat(LodHideDistanceId) <= 0f)
		{
			_rendererProperties.SetFloat(LodHideDistanceId, LodHideDistance());
		}
		foreach (Chunk value in _chunks.Values)
		{
			MeshRenderer meshRenderer2 = ((value.GameObject != null) ? value.Renderer : null);
			if (meshRenderer2 != null)
			{
				meshRenderer2.SetPropertyBlock(_rendererProperties);
			}
		}
	}

	public void Dispose(bool restoreHeightmap)
	{
		ReleasePrevious();
		UnfreezeLooseBodies();
		foreach (KeyValuePair<Vector3Int, Chunk> chunk in _chunks)
		{
			if (chunk.Value.Baking != null)
			{
				OrphanedBakes.Add(new OrphanedBake(chunk.Value.Bake, chunk.Value.Baking));
			}
			chunk.Value.Baking = null;
			DestroyChunk(chunk.Value);
		}
		_chunks.Clear();
		_baking.Clear();
		_dirty.Clear();
		if (Root != null)
		{
			UnityEngine.Object.Destroy(Root);
		}
		Root = null;
		if (restoreHeightmap && !(SourceHeightmap == null))
		{
			if (SourceHeightmap.m_renderGroupSubscriber != null)
			{
				SourceHeightmap.m_renderGroupSubscriber.enabled = true;
			}
			if (SourceHeightmap.m_meshRenderer != null)
			{
				SourceHeightmap.m_meshRenderer.enabled = true;
			}
			if (SourceHeightmap.m_collider != null)
			{
				SourceHeightmap.m_collider.enabled = true;
			}
		}
	}

	private static void DestroyChunk(Chunk chunk)
	{
		Mesh mesh = ((chunk.Collider != null) ? chunk.Collider.sharedMesh : null);
		if (chunk.GameObject != null)
		{
			MeshFilter component = chunk.Filter;
			if (component != null && component.sharedMesh != null && component.sharedMesh == mesh)
			{
				mesh = null;
			}
			if (component != null && component.sharedMesh != null && !IsOrphaned(component.sharedMesh))
			{
				UnityEngine.Object.Destroy(component.sharedMesh);
			}
			UnityEngine.Object.Destroy(chunk.GameObject);
		}
		if (mesh != null)
		{
			UnityEngine.Object.Destroy(mesh);
		}
		if (chunk.Collider != null)
		{
			UnityEngine.Object.Destroy(chunk.Collider);
		}
	}

	private static bool IsOrphaned(Mesh mesh)
	{
		foreach (OrphanedBake orphanedBake in OrphanedBakes)
		{
			if (orphanedBake.Mesh == mesh)
			{
				return true;
			}
		}
		return false;
	}
}
