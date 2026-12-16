using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;

namespace ImmersiveTrader.Components;

internal static class MokraGroundLook
{
	private sealed class Square
	{
		internal string Corners = "?";

		internal int Points;

		internal int Version = -1;

		internal float Over;

		internal float Paved;

		internal float Dirt;

		internal float Cultivated;

		internal float Lava;

		internal bool Told;
	}

	private struct Kept
	{
		internal Texture2D Copy;

		internal int Version;
	}

	private const float Spare = 1.5f;

	private const float Back = 8f;

	private const float Every = 0.25f;

	private const float Settled = 5f;

	private static readonly Color32 Swamp = new Color32(byte.MaxValue, 0, 0, 0);

	private static bool have;

	private static Vector3 middle;

	private static float reach;

	private static int things;

	private static int heaps;

	private static int version;

	private static float changed;

	private static float next;

	private static bool summed;

	private static bool toldBack;

	private static bool failed;

	private static int frame;

	private static int inRange;

	private static int near;

	private static int noMesh;

	private static int badCount;

	private static int lastCount;

	private static int noCorners;

	private static int noPaint;

	private static readonly List<Heightmap> Maps = new List<Heightmap>();

	private static readonly List<Heightmap> Gone = new List<Heightmap>();

	private static readonly List<Color32> Colours = new List<Color32>();

	private static readonly Dictionary<Heightmap, Kept> Masks = new Dictionary<Heightmap, Kept>();

	private static readonly Dictionary<Vector2Int, Square> Squares = new Dictionary<Vector2Int, Square>();

	private static MaterialPropertyBlock? block;

	private static readonly int MaskId = Shader.PropertyToID("_ClearedMaskTex");

	private static AccessTools.FieldRef<Heightmap, Mesh>? renderMesh;

	private static AccessTools.FieldRef<Heightmap, BiomeSector[]>? cornerBiomes;

	internal static void Watch(bool now = false)
	{
		if ((!now && (Time.frameCount == frame || Time.time < next)) || MultiplayerNetwork.IsDedicatedServer)
		{
			return;
		}
		frame = Time.frameCount;
		next = Time.time + 0.25f;
		try
		{
			Look();
		}
		catch (Exception ex)
		{
			if (!failed)
			{
				Plugin.Log.LogError("Mokra ground look: " + ex);
			}
			failed = true;
		}
	}

	private static void Look()
	{
		bool flag = MokraGround.Heaps(out var vector, out var num, out var num2, out var count);
		bool flag2 = flag && !have;
		if (flag != have || (flag && (Mathf.Abs(vector.x - middle.x) > 0.01f || Mathf.Abs(vector.z - middle.z) > 0.01f || Mathf.Abs(num - reach) > 0.01f)))
		{
			if (have)
			{
				Poke();
			}
			have = flag;
			middle = vector;
			reach = num;
			version++;
			changed = Time.time;
			summed = false;
			if (!flag)
			{
				Squares.Clear();
				toldBack = false;
				Release();
				return;
			}
		}
		if (!have)
		{
			return;
		}
		things = num2;
		heaps = count;
		Maps.Clear();
		Heightmap.FindHeightmap(middle, reach + 1.5f + 8f, Maps);
		inRange = Maps.Count;
		near = (noMesh = (badCount = (noCorners = (noPaint = 0))));
		if (flag2)
		{
			Plugin.Log.Check($"Mokra ground look: her camp's heaps of earth are there ({things} thing(s), {heaps} heap(s) so far), middle ({middle.x:0}, {middle.z:0}), {reach:0.0} m round it; " + $"{inRange} terrain square(s) in range now.");
		}
		for (int i = 0; i < Maps.Count; i++)
		{
			Heightmap map = Maps[i];
			if (Fits(map))
			{
				near++;
				Ensure(map);
				Colour(map, fresh: false);
			}
		}
		Maps.Clear();
		if (!summed && Time.time - changed > 5f)
		{
			Sum();
		}
	}

	private static bool Fits(Heightmap map)
	{
		if (map != null && !map.IsDistantLod)
		{
			return map.m_scale == 1f;
		}
		return false;
	}

	private static bool Here(Heightmap map)
	{
		if (have && Fits(map))
		{
			return map.IsPointInside(middle, reach + 1.5f + 8f);
		}
		return false;
	}

	private static float Share(float wx, float wz)
	{
		float num = wx - middle.x;
		float num2 = wz - middle.z;
		return GroundLookRules.Share(Mathf.Sqrt(num * num + num2 * num2), reach, 1.5f, 8f);
	}

	private static void Poke()
	{
		if (WorldGenerator.instance == null || HeightmapBuilder.instance == null)
		{
			return;
		}
		Maps.Clear();
		Heightmap.FindHeightmap(middle, reach + 1.5f + 8f, Maps);
		foreach (Heightmap map in Maps)
		{
			if (Fits(map))
			{
				map.Poke(2);
			}
		}
		Maps.Clear();
	}

	private static Square SquareOf(Heightmap map)
	{
		Vector3 position = map.transform.position;
		Vector2Int key = new Vector2Int(Mathf.RoundToInt(position.x), Mathf.RoundToInt(position.z));
		if (!Squares.TryGetValue(key, out Square value))
		{
			value = (Squares[key] = new Square());
		}
		return value;
	}

	private static string Name(BiomeSector? sector)
	{
		if (sector == null)
		{
			return "?";
		}
		string text = sector.Biome.ToString();
		if (sector.AltBiomes != null)
		{
			foreach (AltBiome altBiome in sector.AltBiomes)
			{
				if (altBiome != null && altBiome.m_terrainTextureOverride != Heightmap.Biome.None)
				{
					text = text + " drawn as " + altBiome.m_terrainTextureOverride;
					break;
				}
			}
		}
		return text;
	}

	internal static void Colour(Heightmap map, bool fresh)
	{
		if (!Here(map))
		{
			return;
		}
		if (renderMesh == null)
		{
			renderMesh = AccessTools.FieldRefAccess<Heightmap, Mesh>("m_renderMesh");
		}
		if (cornerBiomes == null)
		{
			cornerBiomes = AccessTools.FieldRefAccess<Heightmap, BiomeSector[]>("m_cornerBiomes");
		}
		Mesh mesh = renderMesh(map);
		if (mesh == null || mesh.vertexCount == 0)
		{
			noMesh++;
			return;
		}
		int num = map.m_width + 1;
		Colours.Clear();
		mesh.GetColors(Colours);
		if (Colours.Count != num * num)
		{
			badCount++;
			lastCount = Colours.Count;
			return;
		}
		BiomeSector[] array = cornerBiomes(map);
		if (array == null || array.Length < 4 || array[0] == null || array[1] == null || array[2] == null || array[3] == null)
		{
			noCorners++;
			return;
		}
		Color32 biomeColor = Heightmap.GetBiomeColor(array[0]);
		Color32 biomeColor2 = Heightmap.GetBiomeColor(array[1]);
		Color32 biomeColor3 = Heightmap.GetBiomeColor(array[2]);
		Color32 biomeColor4 = Heightmap.GetBiomeColor(array[3]);
		Vector3 position = map.transform.position;
		float num2 = position.x - (float)map.m_width * 0.5f;
		float num3 = position.z - (float)map.m_width * 0.5f;
		bool flag = !summed;
		int num4 = 0;
		int num5 = 0;
		float num6 = 0f;
		for (int i = 0; i < num; i++)
		{
			float num7 = -1f;
			for (int j = 0; j < num; j++)
			{
				float num8 = Share(num2 + (float)j, num3 + (float)i);
				if (num8 <= 0f)
				{
					continue;
				}
				num4++;
				Color32 value = Swamp;
				if (num8 < 1f)
				{
					if (num7 < 0f)
					{
						num7 = DUtils.SmoothStep(0f, 1f, (float)((double)i / (double)map.m_width));
					}
					float t = DUtils.SmoothStep(0f, 1f, (float)((double)j / (double)map.m_width));
					value = Color32.Lerp(Color32.Lerp(Color32.Lerp(biomeColor, biomeColor2, t), Color32.Lerp(biomeColor3, biomeColor4, t), num7), Swamp, num8);
				}
				int index = i * num + j;
				Color32 color = Colours[index];
				if (color.r != value.r || color.g != value.g || color.b != value.b || color.a != value.a)
				{
					if (flag && num8 >= 1f)
					{
						num6 = Mathf.Max(num6, GroundLookRules.Over((float)(int)color.r / 255f, (float)(int)color.g / 255f, (float)(int)color.b / 255f, (float)(int)color.a / 255f, map.GetPaintMask(j, i).a));
					}
					Colours[index] = value;
					num5++;
				}
			}
		}
		if (num4 != 0)
		{
			if (num5 > 0)
			{
				mesh.SetColors(Colours);
			}
			Square square = SquareOf(map);
			square.Points = num4;
			square.Over = Mathf.Max(square.Over, num6);
			if (num5 > 0 && !fresh && square.Told && square.Version == version && !toldBack)
			{
				toldBack = true;
				Plugin.Log.Check($"Mokra ground look: something else drew the terrain of her camp in other colours again ({num5} point(s) of the square at {position.x:0}, {position.z:0}); the Swamp's colour is put back, now and each time.");
			}
			square.Version = version;
			if (!square.Told)
			{
				square.Told = true;
				square.Corners = string.Join(", ", array.Select(Name));
				Plugin.Log.Check($"Mokra ground look: terrain square at ({position.x:0}, {position.z:0}), corner biomes [{square.Corners}]: {num4} point(s) of her camp's ground on it so far, {num5} of them had another colour " + $"and have the Swamp's now; the game drew the ground up to {num6:0.00} m over the solid ground there. Paint in the game's mask there: paved up to {square.Paved:0.00}, " + $"dirt {square.Dirt:0.00}, cultivated {square.Cultivated:0.00}, lava {square.Lava:0.00}; paved and lava are not drawn at her camp.");
			}
		}
	}

	private static void Ensure(Heightmap map)
	{
		if (Masks.TryGetValue(map, out var value) && value.Copy != null && value.Version == version)
		{
			MeshRenderer component = map.GetComponent<MeshRenderer>();
			if (component != null)
			{
				if (block == null)
				{
					block = new MaterialPropertyBlock();
				}
				component.GetPropertyBlock(block);
				if (block.GetTexture(MaskId) == value.Copy)
				{
					return;
				}
			}
		}
		Mask(map);
	}

	internal static void Mask(Heightmap map)
	{
		if (!have && Masks.Count == 0) return;
		if (Masks.Count > 0)
		{
			Gone.Clear();
			foreach (KeyValuePair<Heightmap, Kept> mask in Masks)
			{
				if (mask.Key == null)
				{
					Gone.Add(mask.Key);
				}
			}
			foreach (Heightmap item in Gone)
			{
				if (Masks[item].Copy != null)
				{
					UnityEngine.Object.Destroy(Masks[item].Copy);
				}
				Masks.Remove(item);
			}
			Gone.Clear();
		}
		if (map == null)
		{
			return;
		}
		bool here = Here(map);
		if (!Masks.TryGetValue(map, out var value) && !here) return;
		MeshRenderer component = map.GetComponent<MeshRenderer>();
		Texture2D paintMask = map.GetPaintMask();
		Color[] array = null;
		float num = 0f;
		float num2 = 0f;
		float num3 = 0f;
		float num4 = 0f;
		if (here)
		{
			if (component == null || paintMask == null || paintMask.width < 2 || paintMask.height < 2)
			{
				noPaint++;
				return;
			}
			int width = paintMask.width;
			int height = paintMask.height;
			Vector3 position = map.transform.position;
			float num5 = position.x - (float)map.m_width * 0.5f;
			float num6 = position.z - (float)map.m_width * 0.5f;
			float num7 = (float)map.m_width / (float)(width - 1);
			float num8 = (float)map.m_width / (float)(height - 1);
			for (int i = 0; i < height; i++)
			{
				for (int j = 0; j < width; j++)
				{
					float num9 = Share(num5 + (float)j * num7, num6 + (float)i * num8);
					if (!(num9 <= 0f))
					{
						if (array == null)
						{
							array = paintMask.GetPixels();
						}
						Color color = array[i * width + j];
						if (num9 >= 1f)
						{
							num2 = Mathf.Max(num2, color.r);
							num3 = Mathf.Max(num3, color.g);
							num = Mathf.Max(num, color.b);
							num4 = Mathf.Max(num4, color.a);
						}
						color.b *= 1f - num9;
						color.a *= 1f - num9;
						array[i * width + j] = color;
					}
				}
			}
		}
		if (array == null)
		{
			if (!(value.Copy == null))
			{
				if (component != null && paintMask != null)
				{
					Draw(component, paintMask);
				}
				UnityEngine.Object.Destroy(value.Copy);
				Masks.Remove(map);
			}
			return;
		}
		Texture2D texture2D = value.Copy;
		if (texture2D == null || texture2D.width != paintMask.width || texture2D.height != paintMask.height)
		{
			if (texture2D != null)
			{
				UnityEngine.Object.Destroy(texture2D);
			}
			texture2D = new Texture2D(paintMask.width, paintMask.height, paintMask.format, paintMask.mipmapCount > 1)
			{
				name = "_Heightmap mask as drawn at Mokra's",
				wrapMode = paintMask.wrapMode,
				filterMode = paintMask.filterMode
			};
		}
		texture2D.SetPixels(array);
		texture2D.Apply();
		Masks[map] = new Kept
		{
			Copy = texture2D,
			Version = version
		};
		Draw(component, texture2D);
		Square square = SquareOf(map);
		square.Paved = num;
		square.Dirt = num2;
		square.Cultivated = num3;
		square.Lava = num4;
	}

	private static void Draw(MeshRenderer look, Texture2D mask)
	{
		if (block == null)
		{
			block = new MaterialPropertyBlock();
		}
		look.GetPropertyBlock(block);
		block.SetTexture(MaskId, mask);
		look.SetPropertyBlock(block);
	}

	private static void Release()
	{
		foreach (KeyValuePair<Heightmap, Kept> mask in Masks)
		{
			if (mask.Key != null)
			{
				MeshRenderer component = mask.Key.GetComponent<MeshRenderer>();
				Texture2D paintMask = mask.Key.GetPaintMask();
				if (component != null && paintMask != null)
				{
					Draw(component, paintMask);
				}
			}
			if (mask.Value.Copy != null)
			{
				UnityEngine.Object.Destroy(mask.Value.Copy);
			}
		}
		Masks.Clear();
	}

	private static void Sum()
	{
		summed = true;
		string text = $"her camp's earth is {things} thing(s) with {heaps} heap(s), middle ({middle.x:0}, {middle.z:0}), {reach:0.0} m round it";
		int num = 0;
		float num2 = 0f;
		float num3 = 0f;
		foreach (Square value in Squares.Values)
		{
			if (value.Told)
			{
				num++;
				num2 = Mathf.Max(num2, value.Over);
				num3 = Mathf.Max(num3, value.Paved);
			}
		}
		if (num == 0)
		{
			Plugin.Log.LogWarning($"Mokra ground look: NOT DRAWN. {text}; terrain squares in range {inRange}, of the near terrain {near}: no drawn terrain yet on {noMesh}, " + $"another number of colours on {badCount} (last {lastCount}), no corner biomes on {noCorners}, no mask or nothing that draws it on {noPaint}.");
		}
		else
		{
			Plugin.Log.Check($"Mokra ground look: {text}; it lies on {num} terrain square(s) with the corner biomes " + string.Join(" ", from s in Squares.Values
				where s.Told
				select "[" + s.Corners + "]") + $". The game drew the ground up to {num2:0.00} m over the solid ground there; it is drawn in the Swamp's colour alone now: 0 m. Paving in the game's mask there: up to {num3:0.00}; not drawn.");
		}
	}
}
