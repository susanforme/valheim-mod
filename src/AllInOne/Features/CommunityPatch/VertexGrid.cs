using UnityEngine;

namespace AllInOne.CommunityPatch;

// A nearby tile's colors depend only on its four resolved corner colors and
// width. Resolve texture overrides on the caller before starting workers.
internal readonly struct VertexPalette(Color32 a, Color32 b, Color32 c, Color32 d)
{
	internal readonly Color32 A = a, B = b, C = c, D = d;

	internal static VertexPalette Capture(BiomeSector[] corners) => new(
		Heightmap.GetBiomeColor(corners[0]), Heightmap.GetBiomeColor(corners[1]),
		Heightmap.GetBiomeColor(corners[2]), Heightmap.GetBiomeColor(corners[3]));

	private static bool Same(Color32 x, Color32 y) => x.r == y.r && x.g == y.g && x.b == y.b && x.a == y.a;
	internal bool Matches(VertexPalette other) =>
		Same(A, other.A) && Same(B, other.B) && Same(C, other.C) && Same(D, other.D);
	internal bool Uniform => Same(A, B) && Same(A, C) && Same(A, D);
}

internal sealed class VertexGrid
{
	internal readonly int Width;
	internal readonly Color32[] Colors;
	internal readonly Vector2[] UVs;
	private readonly float[] blends;
	private readonly Color32[] bottom, top;
	private VertexPalette palette;
	private bool valid;

	internal VertexGrid(int width)
	{
		Width = width;
		int side = width + 1;
		Colors = new Color32[side * side];
		UVs = new Vector2[Colors.Length];
		blends = new float[side];
		bottom = new Color32[side];
		top = new Color32[side];
		for (int i = 0; i < side; i++)
		{
			float y = (float)((double)i / width);
			blends[i] = DUtils.SmoothStep(0f, 1f, y);
			for (int j = 0; j < side; j++)
				UVs[i * side + j] = new Vector2((float)((double)j / width), y);
		}
	}

	internal bool Ready(VertexPalette next) => valid && palette.Matches(next);

	internal void Nearby(VertexPalette next, int workers)
	{
		if (Ready(next)) return;
		valid = false;
		int side = Width + 1;
		if (next.Uniform)
		{
			for (int i = 0; i < Colors.Length; ++i) Colors[i] = next.A;
		}
		else
		{
			for (int x = 0; x < side; ++x)
			{
				bottom[x] = Color32.Lerp(next.A, next.B, blends[x]);
				top[x] = Color32.Lerp(next.C, next.D, blends[x]);
			}
			if (workers == 1) Rows(0, side);
			else ParallelRows(workers);
		}
		palette = next;
		valid = true;
	}

	// Keep the closure outside serial and same-palette calls.
	private void ParallelRows(int workers)
	{
		int side = Width + 1;
		CpuWork.Run(workers, stripe => Rows(stripe * side / workers, (stripe + 1) * side / workers));
	}

	private void Rows(int begin, int end)
	{
		int side = Width + 1;
		for (int y = begin; y < end; ++y)
		for (int x = 0; x < side; ++x)
		{
			// Match GetBiomeColor(float,float)'s Color return and list conversion.
			Color value = Color32.Lerp(bottom[x], top[x], blends[y]);
			Colors[y * side + x] = value;
		}
	}

	internal void Distant(WorldGenerator source, Vector3 origin, float scale, int workers)
	{
		valid = false;
		int side = Width + 1;
		CpuWork.Run(workers, stripe =>
		{
			int end = (stripe + 1) * side / workers;
			for (int y = stripe * side / workers; y < end; ++y)
			{
				float wy = (float)((double)origin.z + (double)y * scale);
				for (int x = 0; x < side; ++x)
				{
					float wx = (float)((double)origin.x + (double)x * scale);
					var sector = source.GetBiomeSector(wx, wy);
					Colors[y * side + x] = Heightmap.GetBiomeColor(sector);
				}
			}
		});
	}
}
