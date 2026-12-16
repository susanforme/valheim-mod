using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace HypnoCode.Pack;

internal sealed class PackData
{
	internal sealed class Prop
	{
		internal string Asset;

		internal string Mesh;

		internal string Material;

		internal int Bone;

		internal Matrix4x4 Place;

		internal Matrix4x4 MeshSpace;
	}

	internal sealed class Geo
	{
		internal string Texture;

		internal Vector3[] Vertices;

		internal Vector2[] Uv;

		internal int[] Triangles;

		internal int[] BoneIndex;

		internal float[] Weight;
	}

	internal sealed class CartFit
	{
		internal float Scale;

		internal float Extend;

		internal float Threshold;

		internal Vector3 Anchor;

		internal Vector3 Connected;
	}

	internal sealed class Skin
	{
		internal Vector3 Point;

		internal int[] Bones;

		internal float[] Weights;
	}

	internal sealed class SwayFit
	{
		internal string Bone;

		internal Vector3 Pivot;

		internal Skin[] Anchors;

		internal Skin[] Under;
	}

	internal sealed class Bag
	{
		internal string Bone;

		internal Vector3 Tied;

		internal Vector3 Held;

		internal readonly List<Prop> Props = new List<Prop>();

		internal Strap Strap;
	}

	internal sealed class Solid
	{
		internal string Bone;

		internal Vector3 Centre;

		internal Vector3 Half;

		internal float Tilt;
	}

	internal sealed class Lamp
	{
		internal string Bone;

		internal Vector3 Point;
	}

	internal sealed class Rein
	{
		internal Skin Body;

		internal Vector3 Cart;
	}

	internal sealed class Strap
	{
		internal string Texture;

		internal Vector4 Uv;

		internal float Width;

		internal float Thick;
	}

	internal string Renderer;

	internal string[] Bones;

	internal readonly List<Prop> Props = new List<Prop>();

	internal readonly List<Geo> Parts = new List<Geo>();

	internal CartFit Cart;

	internal readonly List<SwayFit> Sway = new List<SwayFit>();

	internal readonly List<Solid> Boxes = new List<Solid>();

	internal readonly List<Lamp> Lamps = new List<Lamp>();

	internal readonly List<Rein> Reins = new List<Rein>();

	internal readonly List<Bag> Bags = new List<Bag>();

	internal Strap Trace;

	private static readonly Dictionary<string, PackData> cache = new Dictionary<string, PackData>();

	internal static PackData Load(string variant)
	{
		if (cache.TryGetValue(variant, out var value))
		{
			return value;
		}
		Assembly executingAssembly = Assembly.GetExecutingAssembly();
		string text = "ImmersiveTrader.Dungeons.assets.juki_" + variant + ".json.gz";
		using (Stream stream = executingAssembly.GetManifestResourceStream(text))
		{
			if (stream == null)
			{
				throw new InvalidOperationException("no embedded " + text);
			}
			using GZipStream stream2 = new GZipStream(stream, CompressionMode.Decompress);
			using StreamReader streamReader = new StreamReader(stream2);
			value = Parse(JObject.Parse(streamReader.ReadToEnd()));
		}
		cache[variant] = value;
		return value;
	}

	private static float[] Floats(JToken t)
	{
		return t.ToObject<float[]>();
	}

	private static Matrix4x4 Matrix(JToken t)
	{
		float[] array = Floats(t);
		Matrix4x4 result = default;
		for (int i = 0; i < 4; i++)
		{
			for (int j = 0; j < 4; j++)
			{
				result[i, j] = array[i * 4 + j];
			}
		}
		return result;
	}

	private static Vector3 Point(JToken t)
	{
		float[] array = Floats(t);
		return new Vector3(array[0], array[1], array[2]);
	}

	private static Prop ReadProp(JToken p)
	{
		return new Prop
		{
			Asset = (string?)p["asset"],
			Mesh = (string?)p["mesh"],
			Material = (string?)p["mat"],
			Bone = (int)p["bone"],
			Place = Matrix(p["A"]),
			MeshSpace = Matrix(p["E"])
		};
	}

	private static Strap ReadStrap(JToken t)
	{
		float[] array = Floats(t["uv"]);
		return new Strap
		{
			Texture = (string?)t["tex"],
			Uv = new Vector4(array[0], array[1], array[2], array[3]),
			Width = (float)t["width"],
			Thick = (float)t["thick"]
		};
	}

	private static Skin ReadSkin(JToken t)
	{
		return new Skin
		{
			Point = Point(t["p"]),
			Bones = t["bi"].ToObject<int[]>(),
			Weights = Floats(t["bw"])
		};
	}

	private static PackData Parse(JObject o)
	{
		PackData packData = new PackData
		{
			Renderer = (string?)o["renderer"],
			Bones = o["bones"].ToObject<string[]>()
		};
		foreach (JToken item in (IEnumerable<JToken>)o["props"])
		{
			packData.Props.Add(ReadProp(item));
		}
		foreach (JToken item2 in (IEnumerable<JToken>)o["geo"])
		{
			float[] array = Floats(item2["v"]);
			float[] array2 = Floats(item2["uv"]);
			Geo geo = new Geo
			{
				Texture = (string?)item2["tex"],
				Triangles = item2["t"].ToObject<int[]>(),
				BoneIndex = item2["bi"].ToObject<int[]>(),
				Weight = Floats(item2["bw"])
			};
			geo.Vertices = new Vector3[array.Length / 3];
			for (int i = 0; i < geo.Vertices.Length; i++)
			{
				geo.Vertices[i] = new Vector3(array[3 * i], array[3 * i + 1], array[3 * i + 2]);
			}
			geo.Uv = new Vector2[array2.Length / 2];
			for (int j = 0; j < geo.Uv.Length; j++)
			{
				geo.Uv[j] = new Vector2(array2[2 * j], array2[2 * j + 1]);
			}
			packData.Parts.Add(geo);
		}
		foreach (JToken item3 in (IEnumerable<JToken>)o["sway"])
		{
			SwayFit swayFit = new SwayFit
			{
				Bone = (string?)item3["bone"],
				Pivot = Point(item3["pivot"]),
				Anchors = new Skin[5]
			};
			for (int k = 0; k < 5; k++)
			{
				swayFit.Anchors[k] = ReadSkin(item3["anchors"][k]);
			}
			JArray jArray = (JArray)item3["under"];
			swayFit.Under = new Skin[jArray.Count];
			for (int l = 0; l < jArray.Count; l++)
			{
				swayFit.Under[l] = ReadSkin(jArray[l]);
			}
			packData.Sway.Add(swayFit);
		}
		foreach (JToken item4 in (IEnumerable<JToken>)o["boxes"])
		{
			packData.Boxes.Add(new Solid
			{
				Bone = (string?)item4["bone"],
				Centre = Point(item4["c"]),
				Half = Point(item4["h"]),
				Tilt = (float)item4["tilt"]
			});
		}
		foreach (JToken item5 in (IEnumerable<JToken>)o["lamps"])
		{
			packData.Lamps.Add(new Lamp
			{
				Bone = (string?)item5["bone"],
				Point = Point(item5["p"])
			});
		}
		foreach (JToken item6 in (IEnumerable<JToken>)o["reins"])
		{
			packData.Reins.Add(new Rein
			{
				Body = ReadSkin(item6["body"]),
				Cart = Point(item6["cart"])
			});
		}
		if (o["trace"] is JObject t)
		{
			packData.Trace = ReadStrap(t);
		}
		foreach (JToken item7 in (IEnumerable<JToken>)o["bags"])
		{
			Bag bag = new Bag
			{
				Bone = (string?)item7["bone"],
				Tied = Point(item7["tied"]),
				Held = Point(item7["held"]),
				Strap = ReadStrap(item7["strap"])
			};
			foreach (JToken item8 in (IEnumerable<JToken>)item7["props"])
			{
				bag.Props.Add(ReadProp(item8));
			}
			packData.Bags.Add(bag);
		}
		if (o["cart"] is JObject jObject)
		{
			packData.Cart = new CartFit
			{
				Scale = (float)jObject["scale"],
				Extend = (float)jObject["ext"],
				Threshold = (float)jObject["threshold"],
				Anchor = Point(jObject["anchor"]),
				Connected = Point(jObject["connected"])
			};
		}
		return packData;
	}
}
