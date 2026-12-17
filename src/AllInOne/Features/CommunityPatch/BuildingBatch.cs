using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace AllInOne.CommunityPatch.Client;

// Cells own display meshes only. Keeping the original renderers in the hierarchy
// lets the game's wear, highlighting, fragments and interaction code run unchanged.
[HarmonyPatch]
internal static class BuildingBatch
{
	private sealed class Cell
	{
		internal Vector3Int Key;
		internal readonly HashSet<WearNTear> Pieces = new();
		internal readonly List<Part> Hidden = new();
		internal readonly BatchIndex<WearNTear> Parts = new();
		internal readonly List<MeshFilter> Merged = new();
		internal bool Queued, Resume;
		internal float After;
		internal int Slot, Sample, Vertices;
	}

	private struct Part(WearNTear owner, MeshRenderer renderer, MeshFilter filter, Mesh source, Material material, Matrix4x4 matrix, Vector2 uv)
	{
		internal readonly WearNTear Owner = owner;
		internal readonly MeshRenderer Renderer = renderer;
		internal readonly MeshFilter Filter = filter;
		internal readonly Mesh Source = source;
		internal Mesh Readable;
		internal readonly Material Material = material;
		internal readonly Matrix4x4 Matrix = matrix;
		internal readonly Vector2 Offset = uv;
	}

	private static readonly Dictionary<Vector3Int, List<Cell>> Areas = new();
	private static readonly Dictionary<WearNTear, Cell> Members = new();
	private static readonly HashSet<WearNTear> Seasonal = new();
	private static readonly Dictionary<Renderer, Cell> Hidden = new();
	private static readonly List<Cell> Active = new();
	private static readonly Queue<Cell> Work = new();
	private static readonly Dictionary<(Material, int, ShadowCastingMode, bool, uint, LightProbeUsage, ReflectionProbeUsage), List<Part>> Groups = new();
	private static readonly Stack<List<Part>> Pool = new();
	private static readonly List<Vector2> UVs = new();
	private static BatchOffsets offsetsBuffer;
	private static readonly List<Material> Materials = new();
	private static readonly List<MonoBehaviour> Scripts = new();
	private static readonly int UV = Shader.PropertyToID("_UVOffset"), Ash = Shader.PropertyToID("_TakingAshlandsDamage"),
		Snow = Shader.PropertyToID("_SnowLevel"), Noise = Shader.PropertyToID("_ValueNoise"), Vertex = Shader.PropertyToID("_ValueNoiseVertex");
	private static int cursor, adopt;
	private static readonly CombineInstance[][] Inputs = new CombineInstance[65][];
	private static bool enabled, failed;

	private static Vector3Int Key(Vector3 p) => new(Mathf.FloorToInt(p.x / 16), Mathf.FloorToInt(p.y / 16), Mathf.FloorToInt(p.z / 16));

	private static void Queue(Cell cell, bool resume = false)
	{
		// Membership/material changes always request a fresh merge. A time
		// slice only leaves unmerged renderers pending for the next pass.
		cell.Resume = resume;
		cell.After = Time.unscaledTime + (resume ? 0f : 0.4f);
		if (cell.Queued) return;
		cell.Queued = true;
		Work.Enqueue(cell);
	}

	private static void Show(Cell cell)
	{
		foreach (var part in cell.Hidden)
		{
			Hidden.Remove(part.Renderer);
			if (part.Renderer) part.Renderer.forceRenderingOff = false;
		}
		cell.Hidden.Clear();
		cell.Parts.Clear();
		foreach (var filter in cell.Merged)
		{
			if (!filter) continue;
			filter.gameObject.SetActive(false);
			Object.Destroy(filter.sharedMesh);
			Object.Destroy(filter.gameObject);
		}
		cell.Merged.Clear();
		cell.Vertices = 0;
	}

	private static void Refresh(Cell cell)
	{
		Show(cell);
		Queue(cell);
	}

	internal static void Reset()
	{
		enabled = failed = false;
		foreach (var cell in Active) Show(cell);
		Areas.Clear();
		Active.Clear();
		Hidden.Clear();
		Work.Clear();
		Members.Clear();
		Seasonal.Clear();
		ClearGroups();
		BuildingMeshes.Reset();
		offsetsBuffer = null;
		cursor = adopt = 0;
	}

	[HarmonyPostfix, HarmonyPatch(typeof(WearNTear), "Awake")]
	private static void Add(WearNTear __instance)
	{
		var w = __instance;
		if (!enabled || !w || !w.m_staticPosition || !w.m_piece || !w.m_nview || w.m_nview.m_ghost ||
			!w.m_nview.IsValid() || w.m_renderers == null || Members.ContainsKey(w) ||
			w.m_piece.m_category is not (Piece.PieceCategory.BuildingWorkbench or Piece.PieceCategory.BuildingStonecutter)) return;
		var key = Key(w.transform.position);
		if (!Areas.TryGetValue(key, out var cells)) Areas.Add(key, cells = new List<Cell>(1));
		Cell cell = null;
		foreach (var candidate in cells)
			if (candidate.Pieces.Count < 32) { cell = candidate; break; }
		if (cell == null)
		{
			cell = new Cell { Key = key, Slot = Active.Count };
			Active.Add(cell);
			cells.Add(cell);
		}
		cell.Pieces.Add(w);
		Members.Add(w, cell);
		if (w.m_snowBuildup > 0.25f || w.m_ashMaterialValue > 0) Seasonal.Add(w);
		Queue(cell);
	}

	[HarmonyPrefix, HarmonyPatch(typeof(WearNTear), "OnDestroy")]
	private static void Remove(WearNTear __instance)
	{
		if (!enabled || !Members.TryGetValue(__instance, out var cell)) return;
		Members.Remove(__instance);
		Seasonal.Remove(__instance);
		cell.Pieces.Remove(__instance);
		Show(cell);
		if (cell.Pieces.Count != 0) { Queue(cell); return; }
		var cells = Areas[cell.Key];
		cells.Remove(cell);
		if (cells.Count == 0) Areas.Remove(cell.Key);
		var last = Active[Active.Count - 1];
		Active[cell.Slot] = last;
		last.Slot = cell.Slot;
		Active.RemoveAt(Active.Count - 1);
	}

	[HarmonyPrefix, HarmonyPatch(typeof(WearNTear), "Highlight")]
	private static void Highlight(WearNTear __instance) => Suspend(__instance);

	[HarmonyPrefix, HarmonyPatch(typeof(WearNTear), "RPC_CreateFragments")]
	internal static void Suspend(WearNTear __instance)
	{
		if (enabled && Members.TryGetValue(__instance, out var cell)) Refresh(cell);
	}

	internal static void Moved(WearNTear piece)
	{
		if (!enabled) return;
		Remove(piece);
		Add(piece);
	}

	[HarmonyPostfix, HarmonyPatch(typeof(WearNTear), "ResetHighlight")]
	private static void Resume(WearNTear __instance)
	{
		if (enabled && Members.TryGetValue(__instance, out var cell)) Queue(cell);
	}

	// Restore the normal renderer for active snow or ash effects. Reconsider
	// excluded pieces after a thaw or fire without polling every building.
	[HarmonyPostfix, HarmonyPatch(typeof(WearNTear), "UpdateSnowVisual")]
	private static void SnowChanged(WearNTear __instance) => Weather(__instance);

	[HarmonyPostfix, HarmonyPatch(typeof(WearNTear), "SetAshlandsMaterialValue")]
	private static void AllInOne_AshChanged(WearNTear __instance)
	{
		if (enabled && (__instance.m_ashMaterialValue > 0 || Seasonal.Count != 0 && Seasonal.Contains(__instance))) Weather(__instance);
	}

	private static void Weather(WearNTear piece)
	{
		if (!enabled) return;
		bool affected = piece.m_ashMaterialValue > 0 || piece.m_snowBuildup > 0.25f;
		if ((!affected && Seasonal.Count == 0) || !Members.TryGetValue(piece, out var cell)) return;
		if (affected)
		{
			if (Seasonal.Add(piece)) Refresh(cell);
		}
		else if (Seasonal.Remove(piece)) Queue(cell);
	}

	[HarmonyPostfix, HarmonyAfter("shudnal.Seasons"), HarmonyPatch(typeof(WearNTear), "SetHealthVisual")]
	private static void AllInOne_Health(WearNTear __instance)
	{
		// SetHealthVisual only toggles this piece's children. A piece may span
		// multiple materials or successive merge slices. Tick still checks
		// unrelated external changes independently of health updates.
		if (!enabled || !Members.TryGetValue(__instance, out var cell)) return;
		if (!BaseCompatibility.PieceOnly)
		{
			foreach (var hidden in cell.Hidden)
				if (!hidden.Renderer || !hidden.Renderer.gameObject.activeInHierarchy) { Refresh(cell); break; }
			return;
		}
		for (int at = cell.Parts.Last(__instance); at >= 0; at = cell.Parts.Previous(at))
		{
			var renderer = cell.Hidden[at].Renderer;
			if (!renderer || !renderer.gameObject.activeInHierarchy) { Refresh(cell); return; }
		}
	}

	[HarmonyPostfix, HarmonyPatch(typeof(MaterialMan.PropertyContainer), "UpdateBlock")]
	private static void MaterialsChanged(MaterialMan.PropertyContainer __instance)
	{
		if (!enabled) return;
		foreach (var renderer in __instance.m_assignedRenderers)
			if (renderer && Hidden.TryGetValue(renderer, out var cell)) Refresh(cell);
	}

	private static bool Eligible(WearNTear piece)
	{
		if (!piece || !piece.isActiveAndEnabled || !piece.m_nview || !piece.m_nview.IsValid() ||
			piece.m_ashMaterialValue > 0 || piece.m_snowBuildup > 0.25f || piece.GetComponentInParent<Rigidbody>()) return false;
		piece.GetComponentsInChildren(true, Scripts);
		foreach (var script in Scripts)
			if (script && script is not (Piece or WearNTear or ZNetView or RandomMaterialValues or
				RandomPieceRotation or DropOnDestroyed or EffectArea or HoverText or MaterialManNotifier) &&
				script.GetType().FullName != "SimpleMeshCombine") return false;
		return true;
	}

	private static bool Offset(WearNTear piece, out Vector2 offset)
	{
		offset = Vector2.zero;
		if (!MaterialMan.instance || !MaterialMan.instance.m_blocks.TryGetValue(piece.gameObject.GetInstanceID(), out var block)) return true;
		foreach (var pair in block.m_shaderProperties)
		{
			if (pair.Key == UV && pair.Value is MaterialMan.ShaderProperty<Vector4> vector) offset = vector.Get();
			else if ((pair.Key != Snow && pair.Key != Ash) || pair.Value is not MaterialMan.ShaderProperty<float> number ||
				number.Get() != 0) return false;
		}
		return true;
	}

	private static void Collect(WearNTear piece)
	{
		if (!Eligible(piece) || !Offset(piece, out var uv)) return;
		foreach (var renderer in piece.m_renderers)
		{
			if (renderer is not MeshRenderer r || !r || !r.enabled || !r.gameObject.activeInHierarchy ||
				r.forceRenderingOff || r.additionalVertexStreams || r.isPartOfStaticBatch || r.lightmapIndex >= 0 ||
				r == piece.m_snow || r == piece.m_snowWorn || r == piece.m_snowBroken ||
				(piece.m_wet && r.transform.IsChildOf(piece.m_wet.transform)) || r.GetComponentInParent<LODGroup>() ||
				r.GetComponentInParent<Animator>() || !r.TryGetComponent<MeshFilter>(out var filter)) continue;
			var matrix = r.localToWorldMatrix;
			if (matrix.determinant <= 0) continue;
			var source = filter.sharedMesh;
			if (!source || source.vertexCount <= 0 || source.vertexCount > 16000 || source.subMeshCount != 1 ||
				source.GetTopology(0) != MeshTopology.Triangles) continue;
			r.GetSharedMaterials(Materials);
			if (Materials.Count != 1) continue;
			var material = Materials[0];
			if (!material || !material.shader || material.shader.name != "Custom/Piece" || material.renderQueue >= 2500 ||
				material.HasProperty(Noise) && material.GetFloat(Noise) > 0 &&
				(!material.HasProperty(Vertex) || material.GetFloat(Vertex) < 0.5f)) continue;
			if (r.HasPropertyBlock() && (!MaterialMan.instance ||
				!MaterialMan.instance.m_blocks.TryGetValue(piece.gameObject.GetInstanceID(), out var props) ||
				!props.m_assignedRenderers.Contains(r))) continue;
			var key = (material, r.gameObject.layer, r.shadowCastingMode, r.receiveShadows, r.renderingLayerMask, r.lightProbeUsage, r.reflectionProbeUsage);
			if (!Groups.TryGetValue(key, out var parts))
				Groups.Add(key, parts = Pool.Count > 0 ? Pool.Pop() : new List<Part>());
			parts.Add(new Part(piece, r, filter, source, material, matrix, uv));
		}
	}

	private static void ClearGroups()
	{
		foreach (var parts in Groups.Values) { parts.Clear(); Pool.Push(parts); }
		Groups.Clear();
		Scripts.Clear();
		Materials.Clear();
	}

	private static bool Unchanged(Part part)
	{
		var renderer = part.Renderer;
		return renderer && renderer.enabled && renderer.gameObject.activeInHierarchy && renderer.forceRenderingOff &&
			part.Filter && part.Filter.sharedMesh == part.Source && renderer.sharedMaterial == part.Material &&
			renderer.localToWorldMatrix == part.Matrix;
	}

	private static bool CanResume(Cell cell)
	{
		if (!cell.Resume) return false;
		foreach (var part in cell.Hidden)
			if (!Unchanged(part)) return false;
		return true;
	}

	private static void Build(Cell cell, long deadline)
	{
		// Collect skips forceRenderingOff parts, including earlier slices of
		// this cell. Keep only published meshes, never stale renderer snapshots.
		if (!CanResume(cell)) Show(cell);
		cell.Resume = false;
		if (cell.Pieces.Count < 3) return;
		bool retry = false, submitted = false;
		try
		{
			foreach (var piece in cell.Pieces) Collect(piece);
			// Reading a GPU-only source is worthwhile only when its material
			// and renderer settings have enough compatible parts to merge.
			foreach (var parts in Groups.Values)
			{
				if (parts.Count < 3) continue;
				int kept = 0;
				for (int i = 0; i < parts.Count; ++i)
				{
					var part = parts[i];
					part.Readable = BuildingMeshes.Read(part.Source, deadline, ref submitted, ref retry);
					if (part.Readable) parts[kept++] = part;
				}
				if (kept < parts.Count) parts.RemoveRange(kept, parts.Count - kept);
			}
			if (retry) { Queue(cell); return; }
			int before = cell.Merged.Count;
			foreach (var parts in Groups.Values)
			{
				if (parts.Count < 3) continue;
				int vertices = 0;
				foreach (var part in parts) vertices += part.Readable.vertexCount;
				if (vertices > 60000 - cell.Vertices) continue;
				// Group publication is atomic. Stop only between successful
				// merges so an incompatible first group cannot starve the rest.
				if (FrameBudget.Adaptive && !DisplayWork.MayStart(deadline, cell.Merged.Count == before))
				{
					Queue(cell, resume: true);
					break;
				}
				Combine(cell, parts, vertices);
			}
		}
		finally { ClearGroups(); }
	}

	private static void Combine(Cell cell, List<Part> parts, int count)
	{
		var origin = (Vector3)cell.Key * 16f;
		var shift = Matrix4x4.Translate(-origin);
		var input = parts.Count < Inputs.Length
			? Inputs[parts.Count] ??= new CombineInstance[parts.Count]
			: new CombineInstance[parts.Count];
		try { Combine(cell, parts, count, shift, input, origin); }
		finally { Array.Clear(input, 0, input.Length); }
	}

	private static void Combine(Cell cell, List<Part> parts, int count, Matrix4x4 shift, CombineInstance[] input, Vector3 origin)
	{
		bool offsets = false;
		uint indices = 0;
		for (int i = 0; i < parts.Count; i++)
		{
			var part = parts[i];
			input[i] = new CombineInstance { mesh = part.Readable, transform = shift * part.Matrix };
			offsets |= part.Offset != Vector2.zero;
			indices += part.Readable.GetIndexCount(0);
		}
		var mesh = new Mesh();
		GameObject go = null;
		bool published = false;
		try
		{
			mesh.CombineMeshes(input, true, true);
			if (mesh.vertexCount != count || mesh.subMeshCount != 1 || indices == 0 || mesh.GetIndexCount(0) != indices) return;
			var first = parts[0].Renderer;
			var material = parts[0].Material;
			if (offsets)
			{
				if (!material.HasProperty("_MainTex")) return;
				mesh.GetUVs(0, UVs);
				if (UVs.Count != count) return;
				var scale = material.mainTextureScale;
				if (scale.x == 0 || scale.y == 0) return;
				var buffer = offsetsBuffer ??= new BatchOffsets();
				buffer.Clear();
				foreach (var part in parts)
				{
					var delta = new Vector2(part.Offset.x / scale.x, part.Offset.y / scale.y);
					buffer.Add(part.Readable.vertexCount, delta);
				}
				var timer = PerformanceMetrics.Start();
				var coordinates = buffer.Apply(UVs, out bool parallel);
				if (timer.Active) PerformanceMetrics.Record(WorkKind.BatchUV, timer.ElapsedTicks, count, parallel);
				if (BaseCompatibility.UploadArray) mesh.SetUVs(0, coordinates, 0, count);
				else
				{
					// Preserve any hook on the original list overload.
					for (int i = 0; i < count; i++) UVs[i] = coordinates[i];
					mesh.SetUVs(0, UVs);
				}
			}
			mesh.RecalculateBounds();
			mesh.UploadMeshData(true);
			go = new GameObject("AllInOne.PieceBatch") { layer = first.gameObject.layer };
			go.transform.position = origin;
			var filter = go.AddComponent<MeshFilter>();
			filter.sharedMesh = mesh;
			var target = go.AddComponent<MeshRenderer>();
			target.sharedMaterial = material;
			target.shadowCastingMode = first.shadowCastingMode;
			target.receiveShadows = first.receiveShadows;
			target.renderingLayerMask = first.renderingLayerMask;
			target.lightProbeUsage = first.lightProbeUsage;
			target.reflectionProbeUsage = first.reflectionProbeUsage;
			cell.Merged.Add(filter);
			cell.Vertices += count;
			published = true;
			foreach (var part in parts)
			{
				cell.Parts.Add(part.Owner);
				cell.Hidden.Add(part);
				Hidden.Add(part.Renderer, cell);
				part.Renderer.forceRenderingOff = true;
			}
		}
		finally
		{
			if (!published)
			{
				if (go) Object.Destroy(go);
				Object.Destroy(mesh);
			}
		}
	}

	internal static void Tick(long deadline, bool guarantee)
	{
		if (failed) return;
		using var sample = PerformanceMetrics.Measure(WorkKind.Buildings);
		if (PerformanceMetrics.Enabled) PerformanceMetrics.Count(WorkKind.Buildings, 0, pending: Work.Count + adopt);
		try
		{
			if (!Rules.Batch.Value || !ZNetScene.instance)
			{
				if (enabled) Reset();
				return;
			}
			if (!enabled)
			{
				enabled = true;
				adopt = WearNTear.GetAllInstances().Count;
			}
			// During a teleport the scene can discard the old ZDO before its
			// WearNTear is destroyed. Keep validating visibility, but wait until
			// arrival before combining anything from a changing scene.
			bool loading = (adopt > 0 || Work.Count > 0) && !ScenePacing.Limited;
			// On a live toggle, spread adoption of an already loaded base across frames.
			if (!loading && adopt > 0 && DisplayWork.MayStart(deadline, guarantee))
			{
				guarantee = false;
				var all = WearNTear.GetAllInstances();
				adopt = Math.Min(adopt, all.Count);
				for (int i = 0; i < 96 && adopt > 0; ++i)
				{
					Add(all[--adopt]);
					if ((i & 7) == 7 && !FrameBudget.Available(deadline)) break;
				}
			}
			// Bounded sampling also catches external material/transform changes.
			for (int i = 0; i < Math.Min(Active.Count, 12); i++)
			{
				if (cursor >= Active.Count) cursor = 0;
				var cell = Active[cursor++];
				if (cell.Hidden.Count == 0) continue;
				if (cell.Sample >= cell.Hidden.Count) cell.Sample = 0;
				if (!Unchanged(cell.Hidden[cell.Sample++])) Refresh(cell);
			}
			if (loading || Work.Count == 0 || !DisplayWork.MayStart(deadline, guarantee)) return;
			int n = Math.Min(Work.Count, 24);
			for (int i = 0; i < n; i++)
			{
				var cell = Work.Dequeue();
				if (cell.Pieces.Count == 0) continue;
				if (cell.After > Time.unscaledTime) { Work.Enqueue(cell); continue; }
				cell.Queued = false;
				if (PerformanceMetrics.Enabled) PerformanceMetrics.Count(WorkKind.Buildings, cell.Pieces.Count, pending: Work.Count);
				Build(cell, deadline);
				break;
			}
		}
		catch (Exception e)
		{
			Reset();
			failed = true;
			AllInOnePlugin.Log.LogWarning(string.Format("Building batching stopped for this session. Restored original renderers. Reason: {0}", e.Message));
		}
	}
}
