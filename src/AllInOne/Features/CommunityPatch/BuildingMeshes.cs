using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace AllInOne.CommunityPatch.Client;

// Valheim can discard the CPU copy of a static mesh. Read each source once,
// asynchronously, without changing the imported asset or stalling the render thread.
internal static class BuildingMeshes
{
	private const long Limit = 32 * 1024 * 1024;
	private static readonly Dictionary<Mesh, Mesh> Copies = new();
	private static readonly HashSet<Mesh> Reading = new();
	private static int generation;
	private static long reserved;

	internal static void Reset()
	{
		++generation;
		foreach (var mesh in Copies.Values) if (mesh) Object.Destroy(mesh);
		Copies.Clear();
		Reading.Clear();
		reserved = 0;
	}

	internal static Mesh Read(Mesh source, long deadline, ref bool submitted, ref bool retry)
	{
		if (source.isReadable) return source;
		if (Copies.TryGetValue(source, out var copy)) return copy;
		if (!SystemInfo.supportsAsyncGPUReadback || source.vertexBufferCount != 1 || source.subMeshCount != 1) return null;
		if (Reading.Count >= 2 || Reading.Contains(source)) { retry = true; return null; }
		var sub = source.GetSubMesh(0);
		long size = (long)source.vertexCount * source.GetVertexBufferStride(0) + sub.indexCount * 4L;
		if (sub.indexStart != 0 || size <= 0 || size > 2 * 1024 * 1024 || reserved + size > Limit) return null;

		// Leave in-flight callbacks alone. Bound new submissions within the
		// parent display slice without starting a second clock.
		if (FrameBudget.Adaptive && !DisplayWork.MayStart(deadline, !submitted)) { retry = true; return null; }
		submitted = true;
		Request(source, sub, size, ref retry);
		return null;
	}

	// Allocate callback state only for a newly submitted GPU readback.
	private static void Request(Mesh source, SubMeshDescriptor sub, long size, ref bool retry)
	{
		Reading.Add(source);
		reserved += size;
		var token = generation;
		GraphicsBuffer vertices = null, indices = null;
		Mesh target = null;
		int pending = 0;
		bool valid = true;
		void Complete()
		{
			if (pending != 0) return;
			vertices?.Dispose();
			indices?.Dispose();
			if (token == generation)
			{
				Reading.Remove(source);
				if (valid && source)
				{
					try
					{
						target.SetSubMesh(0, sub, MeshUpdateFlags.DontRecalculateBounds);
						target.bounds = source.bounds;
						Copies[source] = target;
						return;
					}
					catch (Exception) { /* Unsupported vertex layout. Leave originals visible. */ }
				}
				reserved -= size;
				Copies[source] = null;
			}
			if (target) Object.Destroy(target);
		}

		void Receive(AsyncGPUReadbackRequest request, bool vertex)
		{
			try
			{
				if (request.hasError || token != generation || !source) valid = false;
				if (!valid) return;
				if (vertex)
				{
					var bytes = request.GetData<byte>();
					int length = source.GetVertexBufferStride(0) * source.vertexCount;
					target.SetVertexBufferData(bytes, 0, 0, length);
				}
				else if (source.indexFormat == IndexFormat.UInt16)
					target.SetIndexBufferData(request.GetData<ushort>(), 0, 0, sub.indexCount);
				else target.SetIndexBufferData(request.GetData<uint>(), 0, 0, sub.indexCount);
			}
			catch (Exception) { valid = false; }
			finally { --pending; Complete(); }
		}

		// Hold one reference while submitting. A failed second request must not
		// dispose the buffers before the first callback has finished.
		++pending;
		try
		{
			vertices = source.GetVertexBuffer(0);
			indices = source.GetIndexBuffer();
			target = new Mesh();
			target.SetVertexBufferParams(source.vertexCount, source.GetVertexAttributes());
			if (target.GetVertexBufferStride(0) != source.GetVertexBufferStride(0)) throw new NotSupportedException();
			target.SetIndexBufferParams(sub.indexCount, source.indexFormat);
			target.subMeshCount = 1;
			AsyncGPUReadback.Request(vertices, r => Receive(r, true));
			++pending;
			AsyncGPUReadback.Request(indices, r => Receive(r, false));
			++pending;
			retry = true;
		}
		catch (Exception) { valid = false; }
		finally { --pending; Complete(); }
	}
}
