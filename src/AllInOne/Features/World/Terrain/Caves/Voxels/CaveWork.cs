using System;
using System.Collections.Generic;
using AllInOne.CommunityPatch;
using UnityEngine;

namespace AllInOne.Terrain.Caves.Voxels;

// Only the caller touches settings, scene objects and mesh buffers. The inputs
// remain read-only until CpuWork.Run joins every stripe, including on failure.
internal static class CaveWork
{
	private static bool densityFailed, clippingFailed;
	internal static bool ReplayFailed;
	private static readonly List<int>[] stripes = new List<int>[CpuWork.Limit];

	internal static void Reset()
	{
		ReplayFailed = densityFailed = clippingFailed = false;
		Array.Clear(stripes, 0, stripes.Length);
	}

	internal static bool Fill(float[] heights, float[] density, float bottom, int layers)
	{
		if (!densityFailed && density.Length >= 131072 && layers >= 8 &&
			Rules.TerrainJobs.Active() && CpuWork.TryEnter())
		{
			try
			{
				ParallelFill(heights, density, bottom, layers);
				return true;
			}
			catch (Exception)
			{
				densityFailed = true;
				CpuWork.ReportFailure("VoxelZone.EnsureDensity");
			}
			finally { CpuWork.Leave(); }
		}
		// Also overwrites any partially written data after a failed worker.
		FillLayers(heights, density, bottom, 0, layers);
		return false;
	}

	private static void ParallelFill(float[] heights, float[] density, float bottom, int layers)
	{
		int jobs = CpuWork.Limit;
		CpuWork.Run(jobs, i => FillLayers(heights, density, bottom, i * layers / jobs, (i + 1) * layers / jobs));
	}

	private static void FillLayers(float[] heights, float[] density, float bottom, int start, int end)
	{
		int at = start * heights.Length;
		for (int y = start; y < end; ++y)
		{
			float level = bottom + y;
			for (int column = 0; column < heights.Length; ++column)
			{
				float d = heights[column] - level;
				density[at++] = d < -8f ? -8f : d > 8f ? 8f : d;
			}
		}
	}

	internal static Vector2Int ZoneKey(float x, float z, float width) =>
		new((int)Math.Floor(x / width + .5f), (int)Math.Floor(z / width + .5f));

	// The old filter kept triangles in source order. Each worker compacts a
	// contiguous slice privately, then the caller concatenates in stripe order.
	internal readonly struct Clip(List<int> indices, List<Vector3> vertices, HashSet<Vector2Int> zones,
		Matrix4x4 transform, Vector3 eye, float radiusSquared, float width)
	{
		internal bool Filter(List<int> output)
		{
			output.Clear();
			int count = indices.Count / 3;
			if (!clippingFailed && count >= 8192 && count <= 131072 &&
				Rules.VertexColors.Active() && CpuWork.TryEnter())
			{
				try
				{
					CpuWork.Run(stripes.Length, RunStripe);
					foreach (var part in stripes) output.AddRange(part);
					return true;
				}
				catch (Exception)
				{
					output.Clear();
					clippingFailed = true;
					CpuWork.ReportFailure("DistantLod.Refresh");
				}
				finally { CpuWork.Leave(); }
			}
			Range(0, count, output);
			return false;
		}

		private void RunStripe(int i)
		{
			int count = indices.Count / 3;
			int first = i * count / stripes.Length, end = (i + 1) * count / stripes.Length;
			var result = stripes[i] ??= new List<int>((end - first) * 3);
			result.Clear();
			Range(first, end, result);
		}

		private void Range(int first, int end, List<int> output)
		{
			for (int i = first * 3; i < end * 3; i += 3)
			{
				int a = indices[i], b = indices[i + 1], c = indices[i + 2];
				var center = (vertices[a] + vertices[b] + vertices[c]) / 3f;
				var world = transform.MultiplyPoint3x4(center);
				float dx = world.x - eye.x, dz = world.z - eye.z;
				if (dx * dx + dz * dz < radiusSquared && zones.Contains(ZoneKey(world.x, world.z, width))) continue;
				output.Add(a);
				output.Add(b);
				output.Add(c);
			}
		}
	}
}
