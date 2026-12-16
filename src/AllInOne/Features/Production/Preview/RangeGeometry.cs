using System;
using System.Collections.Generic;

namespace AllInOne;

// Intersect a production search sphere with the height of the proposed chest.
// Keep this separate from the small visual lift used to avoid depth fighting.
internal readonly struct RangeCircle
{
	internal const float Turn = (float)(2 * Math.PI);
	internal readonly float X, Z, Radius;

	internal RangeCircle(float x, float z, float radius, float dy)
	{
		X = x;
		Z = z;
		Radius = radius > 0 && Math.Abs(dy) < radius ? (float)Math.Sqrt(radius * radius - dy * dy) : 0;
	}

	// Append the angular interval hidden inside another disc. Split intervals that
	// cross angle zero. Equal discs keep only the first copy, including on stacked floors.
	internal bool CoveredBy(RangeCircle other, bool earlier, List<(float From, float To)> spans)
	{
		float dx = other.X - X, dz = other.Z - Z;
		float distance = (float)Math.Sqrt(dx * dx + dz * dz);
		if (distance == 0 && Radius == other.Radius) return earlier;
		if (distance + Radius <= other.Radius) return true;
		if (distance >= Radius + other.Radius || distance + other.Radius <= Radius) return false;
		double cosine = (distance * distance + Radius * Radius - other.Radius * other.Radius) / (2d * distance * Radius);
		float half = (float)Math.Acos(Math.Min(1, Math.Max(-1, cosine)));
		float centre = (float)Math.Atan2(dz, dx);
		float start = centre - half;
		if (start < 0) start += Turn;
		float end = start + 2 * half;
		if (end > Turn) spans.Add((0, end - Turn));
		spans.Add((start, Math.Min(end, Turn)));
		return false;
	}

	internal static void Visible(List<(float From, float To)> hidden, List<(float From, float To)> arcs)
	{
		arcs.Clear();
		hidden.Sort();
		float start = 0;
		foreach (var span in hidden)
		{
			if (span.From > start) arcs.Add((start, span.From));
			start = Math.Max(start, span.To);
		}
		if (start < Turn) arcs.Add((start, Turn));
	}
}
