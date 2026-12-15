using System.Collections.Generic;
using UnityEngine;

namespace AllInOne.CommunityPatch.Client;

// Compare each channel to the data actually read from the mesh. Unity's
// approximate vector == can hide small normal or tangent corrections.
internal struct MeshEdits
{
	internal bool Positions, Normals, Tangents;

	internal void Write(List<Vector3> vertices, List<Vector3> normals, List<Vector4> tangents,
		int index, float y, Vector3 normal, Vector4 tangent)
	{
		var pos = vertices[index];
		if (pos.y != y)
		{
			pos.y = y;
			vertices[index] = pos;
			Positions = true;
		}
		if (!normals[index].Equals(normal))
		{
			normals[index] = normal;
			Normals = true;
		}
		if (!tangents[index].Equals(tangent))
		{
			tangents[index] = tangent;
			Tangents = true;
		}
	}

	internal static bool Same(Color32 a, Color32 b) =>
		a.r == b.r && a.g == b.g && a.b == b.b && a.a == b.a;

	internal static bool Matches(Color32[] previous, Color32[] next, int length)
	{
		if (previous == null || previous.Length != length) return false;
		for (int i = 0; i < length; ++i)
			if (!Same(previous[i], next[i])) return false;
		return true;
	}

	internal static bool Tint(List<Color32> colors, ref Color32[] original, int w,
		bool shine, bool coast, float shore, float forest, bool ash)
	{
		int last = colors.Count - 1;
		if (last != (w + 1) * (w + 1) - 1 || original != null && original.Length != colors.Count) return false;
		// Always blend from the raw colors, comparing the result to the visible
		// mesh. A setting change can therefore restore or adjust in one upload.
		// True Ashlands and Mistlands encode multiple channels at one corner.
		// Do not reinterpret those biomes or a custom mod's packed texture IDs.
		int swamps = 0, plains = 0, forests = 0, protect = 0;
		for (int i = 0; i < 4; i++)
		{
			int corner = (i & 1) * w + (i >> 1) * w * (w + 1);
			var c = original == null ? colors[corner] : original[corner];
			int bit = 1 << i;
			if (c.r + c.g + c.b + c.a > 255) protect |= bit;
			else if (c.r == 255) swamps |= bit;
			else if (c.a == 255) plains |= bit;
			else if (c.b == 255) forests |= bit;
		}
		if (original == null && (plains == 0 || (swamps | forests) == 0)) return false;
		bool dirty = false, tinted = false;
		for (int z = 0; z <= w; z++)
		for (int x = 0; x <= w; x++)
		{
			int index = z * (w + 1) + x;
			var raw = original == null ? colors[index] : original[index];
			var output = raw;
			int mask = (x == 0 ? 5 : x == w ? 10 : 15) & (z == 0 ? 3 : z == w ? 12 : 15);
			if ((mask & protect) == 0 && (mask & plains) != 0)
			{
				Color c = raw;
				if (shine && (mask & forests) != 0) Blend(ref c.b, ref c.a, forest);
				if (coast && (mask & swamps) != 0)
				{
					float strip = Blend(ref c.r, ref c.a, shore);
					if (ash) { c.r += strip; c.a += strip; }
					else c.b += strip;
				}
				output = c;
			}
			tinted |= !Same(output, raw);
			if (Same(output, colors[index])) continue;
			original ??= colors.ToArray();
			colors[index] = output;
			dirty = true;
		}
		if (!tinted) original = null;
		return dirty;
	}

	internal static float Blend(ref float left, ref float right, float sharpness)
	{
		float total = left + right;
		float delta = (left - right) * sharpness;
		left = Mathf.Clamp(delta, 0, total);
		right = Mathf.Clamp(-delta, 0, total);
		return total - left - right;
	}
}
