using System;
using System.Collections.Generic;
using UnityEngine;

namespace HypnoCode.Dungeons;

public sealed class RuneWall : MonoBehaviour
{
	internal TorchPuzzle Puzzle;

	internal RoomState State;

	internal string DeadKey = "";

	internal bool Ring;

	internal bool Lamps = true;

	internal bool AlwaysLit;

	internal float Width = 8f;

	internal float Height = 2.2f;

	internal string Text = "ONLY THE WISE|SHALL PASS";

	private Material material;

	private readonly List<Light> lights = new List<Light>();

	private static readonly Color Carved = new Color(0.05f, 0.04f, 0.035f, 0.88f);

	internal Color Glow = new Color(1f, 0.16f, 0.07f, 1f);

	internal Color LampColor = new Color(1f, 0.15f, 0.06f);

	private static readonly Dictionary<string, float[]> Shapes = new Dictionary<string, float[]>
	{
		{
			"f",
			new float[12]
			{
				0.3f, 0f, 0.3f, 1f, 0.3f, 0.75f, 0.75f, 1f, 0.3f, 0.5f,
				0.75f, 0.75f
			}
		},
		{
			"u",
			new float[12]
			{
				0.3f, 0f, 0.3f, 1f, 0.3f, 1f, 0.75f, 0.7f, 0.75f, 0.7f,
				0.75f, 0f
			}
		},
		{
			"th",
			new float[12]
			{
				0.3f, 0f, 0.3f, 1f, 0.3f, 0.78f, 0.72f, 0.5f, 0.72f, 0.5f,
				0.3f, 0.22f
			}
		},
		{
			"a",
			new float[12]
			{
				0.3f, 0f, 0.3f, 1f, 0.3f, 1f, 0.75f, 0.75f, 0.3f, 0.75f,
				0.75f, 0.5f
			}
		},
		{
			"r",
			new float[16]
			{
				0.3f, 0f, 0.3f, 1f, 0.3f, 1f, 0.72f, 0.76f, 0.72f, 0.76f,
				0.3f, 0.52f, 0.3f, 0.52f, 0.72f, 0f
			}
		},
		{
			"k",
			new float[8] { 0.72f, 0.85f, 0.3f, 0.5f, 0.3f, 0.5f, 0.72f, 0.15f }
		},
		{
			"g",
			new float[8] { 0.2f, 0f, 0.8f, 1f, 0.8f, 0f, 0.2f, 1f }
		},
		{
			"w",
			new float[12]
			{
				0.3f, 0f, 0.3f, 1f, 0.3f, 1f, 0.72f, 0.76f, 0.72f, 0.76f,
				0.3f, 0.52f
			}
		},
		{
			"h",
			new float[12]
			{
				0.25f, 0f, 0.25f, 1f, 0.75f, 0f, 0.75f, 1f, 0.25f, 0.66f,
				0.75f, 0.34f
			}
		},
		{
			"n",
			new float[8] { 0.5f, 0f, 0.5f, 1f, 0.28f, 0.66f, 0.72f, 0.34f }
		},
		{
			"i",
			new float[4] { 0.5f, 0f, 0.5f, 1f }
		},
		{
			"j",
			new float[16]
			{
				0.45f, 0.8f, 0.22f, 0.58f, 0.22f, 0.58f, 0.45f, 0.36f, 0.55f, 0.64f,
				0.78f, 0.42f, 0.78f, 0.42f, 0.55f, 0.2f
			}
		},
		{
			"p",
			new float[20]
			{
				0.3f, 0f, 0.3f, 1f, 0.3f, 1f, 0.72f, 0.78f, 0.72f, 0.78f,
				0.72f, 1f, 0.3f, 0f, 0.72f, 0.22f, 0.72f, 0.22f, 0.72f, 0f
			}
		},
		{
			"z",
			new float[12]
			{
				0.5f, 0f, 0.5f, 1f, 0.5f, 0.58f, 0.18f, 1f, 0.5f, 0.58f,
				0.82f, 1f
			}
		},
		{
			"s",
			new float[12]
			{
				0.66f, 1f, 0.3f, 0.62f, 0.3f, 0.62f, 0.7f, 0.38f, 0.7f, 0.38f,
				0.34f, 0f
			}
		},
		{
			"t",
			new float[12]
			{
				0.5f, 0f, 0.5f, 1f, 0.5f, 1f, 0.2f, 0.7f, 0.5f, 1f,
				0.8f, 0.7f
			}
		},
		{
			"b",
			new float[20]
			{
				0.3f, 0f, 0.3f, 1f, 0.3f, 1f, 0.7f, 0.76f, 0.7f, 0.76f,
				0.3f, 0.5f, 0.3f, 0.5f, 0.7f, 0.24f, 0.7f, 0.24f, 0.3f, 0f
			}
		},
		{
			"e",
			new float[16]
			{
				0.25f, 0f, 0.25f, 1f, 0.75f, 0f, 0.75f, 1f, 0.25f, 1f,
				0.5f, 0.65f, 0.5f, 0.65f, 0.75f, 1f
			}
		},
		{
			"m",
			new float[16]
			{
				0.25f, 0f, 0.25f, 1f, 0.75f, 0f, 0.75f, 1f, 0.25f, 1f,
				0.75f, 0.58f, 0.75f, 1f, 0.25f, 0.58f
			}
		},
		{
			"l",
			new float[8] { 0.4f, 0f, 0.4f, 1f, 0.4f, 1f, 0.76f, 0.7f }
		},
		{
			"o",
			new float[16]
			{
				0.5f, 1f, 0.8f, 0.7f, 0.5f, 1f, 0.2f, 0.7f, 0.8f, 0.7f,
				0.2f, 0f, 0.2f, 0.7f, 0.8f, 0f
			}
		},
		{
			"d",
			new float[16]
			{
				0.2f, 0f, 0.2f, 1f, 0.8f, 0f, 0.8f, 1f, 0.2f, 1f,
				0.8f, 0f, 0.2f, 0f, 0.8f, 1f
			}
		}
	};

	private static readonly Dictionary<char, string> Letters = new Dictionary<char, string>
	{
		{ 'A', "a" },
		{ 'B', "b" },
		{ 'C', "k" },
		{ 'D', "d" },
		{ 'E', "e" },
		{ 'F', "f" },
		{ 'G', "g" },
		{ 'H', "h" },
		{ 'I', "i" },
		{ 'J', "j" },
		{ 'K', "k" },
		{ 'L', "l" },
		{ 'M', "m" },
		{ 'N', "n" },
		{ 'O', "o" },
		{ 'P', "p" },
		{ 'Q', "k" },
		{ 'R', "r" },
		{ 'S', "s" },
		{ 'T', "t" },
		{ 'U', "u" },
		{ 'V', "u" },
		{ 'W', "w" },
		{ 'X', "g" },
		{ 'Y', "j" },
		{ 'Z', "z" }
	};

	internal static RuneWall Make(Transform parent, Vector3 localPosition, Quaternion localRotation, TorchPuzzle puzzle, float width, float height, string text)
	{
		GameObject gameObject = new GameObject("RuneWall");
		gameObject.transform.SetParent(parent, worldPositionStays: false);
		gameObject.transform.localPosition = localPosition;
		gameObject.transform.localRotation = localRotation;
		RuneWall runeWall = gameObject.AddComponent<RuneWall>();
		runeWall.Puzzle = puzzle;
		runeWall.Width = width;
		runeWall.Height = height;
		if (!string.IsNullOrEmpty(text))
		{
			runeWall.Text = text;
		}
		return runeWall;
	}

	private static List<string> Runes(string line)
	{
		List<string> list = new List<string>();
		string[] array = line.Trim().ToUpperInvariant().Split(' ');
		for (int i = 0; i < array.Length; i++)
		{
			if (i > 0)
			{
				list.Add(".");
			}
			string text = array[i];
			for (int j = 0; j < text.Length; j++)
			{
				string value;
				if (text[j] == 'T' && j + 1 < text.Length && text[j + 1] == 'H')
				{
					list.Add("th");
					j++;
				}
				else if (Letters.TryGetValue(text[j], out value))
				{
					list.Add(value);
				}
			}
		}
		return list;
	}

	private Texture2D DrawRing()
	{
		float num = 512f;
		float num2 = 7f;
		Color32[] array = new Color32[1048576];
		float[] array2 = new float[5] { 0.97f, 0.9f, 0.58f, 0.52f, 0.2f };
		foreach (float num3 in array2)
		{
			for (int j = 0; j < 180; j++)
			{
				float f = (float)j * MathF.PI / 90f;
				float f2 = (float)(j + 1) * MathF.PI / 90f;
				float num4 = num * num3;
				Line(array, 1024, 1024, num + Mathf.Sin(f) * num4, num + Mathf.Cos(f) * num4, num + Mathf.Sin(f2) * num4, num + Mathf.Cos(f2) * num4, num2);
			}
		}
		List<string> list = Runes(Text.Replace('|', ' '));
		list.RemoveAll((string x) => x == ".");
		float num5 = num * 0.26f;
		float num6 = num5 * 0.6f;
		float num7 = num * 0.74f;
		for (int num8 = 0; num8 < list.Count; num8++)
		{
			float f3 = (float)num8 * 2f * MathF.PI / (float)list.Count;
			Vector2 vector = new Vector2(Mathf.Sin(f3), Mathf.Cos(f3));
			Vector2 vector2 = new Vector2(Mathf.Cos(f3), 0f - Mathf.Sin(f3));
			float[] array3 = Shapes[list[num8]];
			for (int num9 = 0; num9 + 3 < array3.Length; num9 += 4)
			{
				Vector2 vector3 = new Vector2(num, num) + vector * num7 + vector2 * ((array3[num9] - 0.5f) * num6) + vector * ((array3[num9 + 1] - 0.5f) * num5);
				Vector2 vector4 = new Vector2(num, num) + vector * num7 + vector2 * ((array3[num9 + 2] - 0.5f) * num6) + vector * ((array3[num9 + 3] - 0.5f) * num5);
				Line(array, 1024, 1024, vector3.x, vector3.y, vector4.x, vector4.y, num2 * 0.9f);
			}
		}
		Texture2D texture2D = new Texture2D(1024, 1024, TextureFormat.RGBA32, mipChain: true);
		texture2D.name = "IT dung rune ring";
		texture2D.wrapMode = TextureWrapMode.Clamp;
		texture2D.SetPixels32(array);
		texture2D.Apply();
		return texture2D;
	}

	private Texture2D Draw(out float aspect)
	{
		List<List<string>> list = new List<List<string>>();
		string[] array = Text.Split('|');
		foreach (string line in array)
		{
			list.Add(Runes(line));
		}
		int num = 1;
		foreach (List<string> item in list)
		{
			num = Mathf.Max(num, item.Count);
		}
		int num2 = num * 72 + 40;
		int num3 = list.Count * 128 + 40;
		aspect = (float)num2 / (float)num3;
		Color32[] array2 = new Color32[num2 * num3];
		float num4 = 7f;
		for (int j = 0; j < list.Count; j++)
		{
			List<string> list2 = list[j];
			float num5 = 20f + (float)((num - list2.Count) * 72) * 0.5f;
			float num6 = 20 + (list.Count - 1 - j) * 128;
			for (int k = 0; k < list2.Count; k++)
			{
				float num7 = num5 + (float)(k * 72);
				float num8 = num6 + 10f;
				float num9 = 72f;
				float num10 = 108f;
				if (list2[k] == ".")
				{
					Dot(array2, num2, num3, num7 + num9 * 0.5f, num8 + num10 * 0.62f, num4 * 1.1f);
					Dot(array2, num2, num3, num7 + num9 * 0.5f, num8 + num10 * 0.38f, num4 * 1.1f);
					continue;
				}
				float[] array3 = Shapes[list2[k]];
				for (int l = 0; l + 3 < array3.Length; l += 4)
				{
					Line(array2, num2, num3, num7 + array3[l] * num9, num8 + array3[l + 1] * num10, num7 + array3[l + 2] * num9, num8 + array3[l + 3] * num10, num4);
				}
			}
		}
		Texture2D texture2D = new Texture2D(num2, num3, TextureFormat.RGBA32, mipChain: true);
		texture2D.name = "IT dung runes";
		texture2D.wrapMode = TextureWrapMode.Clamp;
		texture2D.SetPixels32(array2);
		texture2D.Apply();
		return texture2D;
	}

	internal static Texture2D Glyph(string key, int size)
	{
		Color32[] array = new Color32[size * size];
		float[] array2 = Shapes[key];
		float num = (float)size * 0.12f;
		float num2 = (float)size - 2f * num;
		float thick = (float)size * 0.075f;
		for (int i = 0; i + 3 < array2.Length; i += 4)
		{
			Line(array, size, size, num + array2[i] * num2, num + array2[i + 1] * num2, num + array2[i + 2] * num2, num + array2[i + 3] * num2, thick);
		}
		Texture2D texture2D = new Texture2D(size, size, TextureFormat.RGBA32, mipChain: true);
		texture2D.name = "IT dung rune " + key;
		texture2D.wrapMode = TextureWrapMode.Clamp;
		texture2D.SetPixels32(array);
		texture2D.Apply();
		return texture2D;
	}

	private static void Plot(Color32[] p, int w, int h, int x, int y, float a)
	{
		if (x >= 0 && y >= 0 && x < w && y < h && !(a <= 0f))
		{
			int num = y * w + x;
			byte b = (byte)Mathf.Clamp(Mathf.RoundToInt(a * 255f), 0, 255);
			if (b > p[num].a)
			{
				p[num] = new Color32(byte.MaxValue, byte.MaxValue, byte.MaxValue, b);
			}
		}
	}

	private static void Line(Color32[] p, int w, int h, float ax, float ay, float bx, float by, float thick)
	{
		int num = Mathf.FloorToInt(Mathf.Min(ax, bx) - thick - 2f);
		int num2 = Mathf.CeilToInt(Mathf.Max(ax, bx) + thick + 2f);
		int num3 = Mathf.FloorToInt(Mathf.Min(ay, by) - thick - 2f);
		int num4 = Mathf.CeilToInt(Mathf.Max(ay, by) + thick + 2f);
		Vector2 vector = new Vector2(ax, ay);
		Vector2 vector2 = new Vector2(bx - ax, by - ay);
		float num5 = Mathf.Max(vector2.sqrMagnitude, 0.0001f);
		for (int i = num3; i <= num4; i++)
		{
			for (int j = num; j <= num2; j++)
			{
				Vector2 vector3 = new Vector2(j, i);
				float num6 = Mathf.Clamp01(Vector2.Dot(vector3 - vector, vector2) / num5);
				float num7 = Vector2.Distance(vector3, vector + vector2 * num6);
				Plot(p, w, h, j, i, Mathf.Clamp01((thick - num7) / 2f + 0.5f));
			}
		}
	}

	private static void Dot(Color32[] p, int w, int h, float cx, float cy, float r)
	{
		for (int i = Mathf.FloorToInt(cy - r - 2f); (float)i <= cy + r + 2f; i++)
		{
			for (int j = Mathf.FloorToInt(cx - r - 2f); (float)j <= cx + r + 2f; j++)
			{
				Plot(p, w, h, j, i, Mathf.Clamp01((r - Vector2.Distance(new Vector2(j, i), new Vector2(cx, cy))) / 2f + 0.5f));
			}
		}
	}

	private void Start()
	{
		Shader shader = Shader.Find("Sprites/Default");
		if (shader == null)
		{
			Host.Log.LogWarning("IT dung runes: no Sprites/Default shader.");
			return;
		}
		float aspect = 1f;
		Texture2D mainTexture = (Ring ? DrawRing() : Draw(out aspect));
		float num = Width;
		float num2 = Width / aspect;
		if (num2 > Height)
		{
			num2 = Height;
			num = Height * aspect;
		}
		GameObject gameObject = GameObject.CreatePrimitive(PrimitiveType.Quad);
		UnityEngine.Object.Destroy(gameObject.GetComponent<Collider>());
		gameObject.name = "Runes";
		gameObject.transform.SetParent(transform, worldPositionStays: false);
		gameObject.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
		gameObject.transform.localScale = new Vector3(num, num2, 1f);
		material = new Material(shader)
		{
			mainTexture = mainTexture,
			color = Carved,
			name = "IT dung runes"
		};
		gameObject.GetComponent<Renderer>().sharedMaterial = material;
		float[] array = ((!Lamps) ? new float[0] : new float[3] { -0.33f, 0f, 0.33f });
		foreach (float num3 in array)
		{
			Light light = new GameObject("RuneLight").AddComponent<Light>();
			light.transform.SetParent(transform, worldPositionStays: false);
			light.transform.localPosition = new Vector3(num3 * num, 0f, 1f);
			light.type = LightType.Point;
			light.color = LampColor;
			light.range = 6f;
			light.intensity = 0f;
			light.shadows = LightShadows.None;
			lights.Add(light);
		}
	}

	private void Update()
	{
		if (material == null)
		{
			return;
		}
		bool flag = AlwaysLit || ((DeadKey.Length <= 0) ? (Puzzle != null && Puzzle.Solved) : (State != null && State.Valid && State.GetInt(State.K(DeadKey, "dead")) == 1));
		float num = 0.8f + 0.2f * Mathf.Sin(Time.time * 3f);
		material.color = (flag ? new Color(Glow.r * num + 0.2f, Glow.g * num, Glow.b * num, 1f) : Carved);
		foreach (Light light in lights)
		{
			if (light != null)
			{
				light.intensity = (flag ? (1.8f * num) : 0f);
			}
		}
	}

	private void OnDestroy()
	{
		if (material != null)
		{
			UnityEngine.Object.Destroy(material.mainTexture);
			UnityEngine.Object.Destroy(material);
		}
	}
}
