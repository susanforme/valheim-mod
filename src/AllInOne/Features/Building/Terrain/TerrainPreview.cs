using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace AllInOne.TerrainTools;

internal static class TerrainPreview
{
	private static readonly List<Sprite> Icons = new();
	private static readonly Vector3[] Corners =
	{
		new(-1,0,-1), new(0,0,-1), new(1,0,-1), new(1,0,0),
		new(1,0,1), new(0,0,1), new(-1,0,1), new(-1,0,0)
	};
	private static LineRenderer outline;
	private static Material material;

	internal static void Hide()
	{
		if (outline) outline.enabled = false;
	}

	internal static void Square(Vector3 centre, bool valid, float lift)
	{
		if (!outline)
		{
			var shader = Shader.Find("Sprites/Default");
			if (!shader) return;
			var go = new GameObject("AllInOne.TerrainGrid");
			outline = go.AddComponent<LineRenderer>();
			outline.positionCount = Corners.Length + 1;
			outline.useWorldSpace = true;
			outline.startWidth = outline.endWidth = .055f;
			if (!material) material = new Material(shader);
			outline.sharedMaterial = material;
		}
		outline.enabled = true;
		outline.startColor = outline.endColor = valid ? new Color(.53f, 1f, .66f) : new Color(1f, .31f, .22f);
		for (int i = 0; i <= Corners.Length; i++)
		{
			var p = centre + Corners[i % Corners.Length];
			if (Heightmap.GetHeight(p, out float y)) p.y = y;
			p.y += .06f + lift;
			outline.SetPosition(i, p);
		}
	}

	// Small operation glyphs avoid a dependency on the old plugin's asset bundle.
	internal static Sprite Icon(Tool tool)
	{
		var texture = new Texture2D(48, 48, TextureFormat.RGBA32, false);
		var ground = tool.Source switch
		{
			"cultivate_v2" => new Color(.67f, .36f, .21f),
			"replant_v2" => new Color(.35f, .62f, .26f),
			"paved_road_v2" => new Color(.43f, .52f, .6f),
			_ => new Color(.73f, .54f, .29f)
		};
		for (int i = 0; i < 48; i++)
		for (int j = 0; j < 48; j++)
		{
			float x = i - 23.5f, y = j - 23.5f;
			float d = tool.Square ? Math.Max(Math.Abs(x), Math.Abs(y)) : Mathf.Sqrt(x*x + y*y);
			var pixel = d > 21 ? Color.clear : d > 19 ? new Color(1, .86f, .56f) :
				ground * (y < -6 ? .8f : 1f);
			if (d <= 18)
			{
				float arrowY = tool.Id == "lower_v2" ? -y : y;
				bool mark = tool.Id switch
				{
					"remove_terrain_mods" => Math.Abs(Math.Abs(x) - Math.Abs(y)) < 3 && Math.Abs(x) <= 12,
					"lower_v2" or "raise_v2_precise" => Math.Abs(x) < 12 && Math.Abs(arrowY + Math.Abs(x) - 10) < 3 ||
						Math.Abs(x) < 2.6f && arrowY > -12 && arrowY < 9,
					"replant_v2_square" => Math.Abs(x) < 1.5f && y > -11 && y < 4 ||
						Math.Abs(y - Math.Abs(x) + 3) < 4 && Math.Abs(x) < 12,
					_ when tool.Id.Contains("_path") || tool.Source == "path_v2" =>
						Math.Abs(Math.Abs(x - y * .4f) - 6) < 2 && Math.Abs(y) <= 13,
					_ => Math.Abs(y) < 2 || Math.Abs(Math.Abs(y) - 8) < 1.5f && Math.Abs(x) < 11
				};
				if (mark) pixel = Color.white;
			}
			texture.SetPixel(i, j, pixel);
		}
		texture.Apply();
		var sprite = Sprite.Create(texture, new Rect(0, 0, 48, 48), new Vector2(.5f, .5f));
		Icons.Add(sprite);
		return sprite;
	}

	internal static void Shutdown()
	{
		foreach (var icon in Icons)
		{
			if (!icon) continue;
			Object.Destroy(icon.texture);
			Object.Destroy(icon);
		}
		Icons.Clear();
		if (material) Object.Destroy(material);
		if (outline) Object.Destroy(outline.gameObject);
	}
}
