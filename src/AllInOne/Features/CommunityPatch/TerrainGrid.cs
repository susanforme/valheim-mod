using System;
using UnityEngine;
using Biome = Heightmap.Biome;

namespace AllInOne.CommunityPatch;

// Only the numeric sampler runs on workers. Each row owns a disjoint range.
// Use the game's interpolation functions and keep the horizontal/vertical order.
internal sealed class TerrainGrid
{
	internal readonly float[] Heights;
	internal readonly Color[] Masks;
	private readonly float[] x, z, weight;
	private readonly Biome a, b, c, d;
	private readonly bool distant, uniform;
	private readonly int side;

	internal TerrainGrid(int width, float scale, Vector3 origin, bool distant, Biome a, Biome b, Biome c, Biome d,
		ref float[] scratch)
	{
		side = width + 1;
		if (scratch == null || scratch.Length != side * side) scratch = new float[side * side];
		Heights = scratch;
		Masks = new Color[side * side];
		this.distant = distant;
		this.a = a;
		this.b = b;
		this.c = c;
		this.d = d;
		uniform = a == b && a == c && a == d;
		x = new float[side];
		z = new float[side];
		weight = new float[side];
		for (int i = 0; i < side; i++)
		{
			double step = (double)i * scale;
			x[i] = (float)(origin.x + step);
			z[i] = (float)(origin.z + step);
			weight[i] = DUtils.SmoothStep(0f, 1f, (float)((double)i / width));
		}
	}

	private readonly struct Sample
	{
		internal readonly float Height;
		internal readonly Color Mask;

		internal Sample(WorldGenerator gen, Biome biome, float x, float z) =>
			Height = gen.GetBiomeHeight(biome, x, z, out Mask);

		internal Sample(Sample left, Sample right, float t)
		{
			Height = DUtils.Lerp(left.Height, right.Height, t);
			Mask = Color.Lerp(left.Mask, right.Mask, t);
		}
	}

	private Sample Point(WorldGenerator gen, int col, int row)
	{
		float wx = x[col], wz = z[row];
		if (distant) return new Sample(gen, gen.GetBiome(wx, wz), wx, wz);
		var sw = new Sample(gen, a, wx, wz);
		if (uniform) return sw;

		// Reuse equal corners, including the diagonal pair. Still do all three
		// interpolations so rounding matches the unoptimized mixed-biome case.
		var se = b == a ? sw : new Sample(gen, b, wx, wz);
		var nw = c == a ? sw : c == b ? se : new Sample(gen, c, wx, wz);
		var ne = d == a ? sw : d == b ? se : d == c ? nw : new Sample(gen, d, wx, wz);
		return new Sample(new Sample(sw, se, weight[col]), new Sample(nw, ne, weight[col]), weight[row]);
	}

	internal void Fill(WorldGenerator gen, int worker, int count)
	{
		int end = side * (worker + 1) / count;
		for (int row = side * worker / count; row < end; row++)
		for (int col = 0; col < side; col++)
		{
			var sample = Point(gen, col, row);
			int index = row * side + col;
			Heights[index] = sample.Height;
			Masks[index] = sample.Mask;
		}
	}
}
