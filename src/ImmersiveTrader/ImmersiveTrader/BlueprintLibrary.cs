using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using BepInEx;
using ImmersiveTrader.Components;
using UnityEngine;

namespace ImmersiveTrader;

internal static class BlueprintLibrary
{
	internal sealed record Piece(string Prefab, Quaternion Rotation, Vector3 Position, Vector3 Scale)
	{
		internal string SeatPrefab { get; init; } = "";
	}

	internal sealed record Blueprint(string Name, IReadOnlyList<Piece> Pieces, Vector3 Origin, Vector3 Size);

	internal sealed record Options(float? BaseY = null, float Crop = 0f, float? Cut = null, IReadOnlyList<Vector4>? Exclude = null, bool Foundation = false, IReadOnlyList<Bounds>? Remove = null, bool Settle = false, bool NoNature = false)
	{
		internal string Key
		{
			get
			{
				string[] array = new string[8]
				{
					BaseY.HasValue ? $"@base{BaseY.Value:0.##}" : string.Empty,
					(Crop > 0f) ? $"@crop{Crop:0.#}" : string.Empty,
					Cut.HasValue ? $"@cut{Cut.Value:0.##}" : string.Empty,
					null,
					null,
					null,
					null,
					null
				};
				IReadOnlyList<Vector4> exclude = Exclude;
				array[3] = ((exclude != null && exclude.Count > 0) ? ("@ex" + string.Join("_", Exclude.Select((Vector4 r) => $"{r.x:0}.{r.y:0}.{r.z:0}.{r.w:0}"))) : string.Empty);
				array[4] = (Foundation ? "@found" : string.Empty);
				IReadOnlyList<Bounds> remove = Remove;
				array[5] = ((remove != null && remove.Count > 0) ? ("@rm" + string.Join("_", Remove.Select((Bounds b) => $"{b.center.x:0.#}.{b.center.y:0.#}.{b.center.z:0.#}.{b.size.x:0.#}.{b.size.y:0.#}.{b.size.z:0.#}"))) : string.Empty);
				array[6] = (Settle ? "@settle" : string.Empty);
				array[7] = (NoNature ? "@nonature" : string.Empty);
				return string.Concat(array);
			}
		}
	}

	private static readonly string[] Extensions = new string[2] { ".vbuild", ".blueprint" };

	private static readonly Dictionary<string, string> StandIns = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
	{
		["stone_1x1_enforced_bal"] = "stone_wall_1x1",
		["hexwood_floor_4m_bal"] = "stone_floor_2x2",
		["hexwood_floor_half_4m_bal"] = "stone_floor_2x2",
		["rune_floor_bal"] = "stone_floor_2x2",
		["darkwoodwall1m_bal"] = "stone_wall_1x1"
	};

	private static readonly List<GameObject> Previews = new List<GameObject>();

	private static readonly Dictionary<string, Blueprint> Parsed = new Dictionary<string, Blueprint>(StringComparer.OrdinalIgnoreCase);

	private static readonly Dictionary<string, HashSet<(int, int)>> CellSets = new Dictionary<string, HashSet<(int, int)>>();

	private static readonly Dictionary<string, (GameObject Root, int Built, int Total, List<string> Missing)> Templates = new Dictionary<string, (GameObject, int, int, List<string>)>(StringComparer.OrdinalIgnoreCase);

	private static GameObject? _templateHolder;

	private const float FrameMs = 8f;

	internal static string Folder => Path.Combine(Paths.ConfigPath, "ImmersiveTrader", "blueprints");

	internal static bool SkippedByDefault(string prefab)
	{
		if (!prefab.Equals("piece_xmastree", StringComparison.OrdinalIgnoreCase) && prefab.IndexOf("door", StringComparison.OrdinalIgnoreCase) < 0 && prefab.IndexOf("gate", StringComparison.OrdinalIgnoreCase) < 0 && prefab.IndexOf("portal", StringComparison.OrdinalIgnoreCase) < 0)
		{
			return prefab.Equals("iron_grate", StringComparison.OrdinalIgnoreCase);
		}
		return true;
	}

	internal static IEnumerable<string> List()
	{
		Directory.CreateDirectory(Folder);
		return from x in (from f in Directory.GetFiles(Folder)
				where Extensions.Contains(Path.GetExtension(f), StringComparer.OrdinalIgnoreCase)
				select f).Select(Path.GetFileNameWithoutExtension).Distinct()
			orderby x
			select x;
	}

	private static string? FindFile(string name)
	{
		string text = Path.Combine(Folder, name);
		if (Extensions.Contains(Path.GetExtension(name), StringComparer.OrdinalIgnoreCase) && File.Exists(text))
		{
			return text;
		}
		string[] extensions = Extensions;
		foreach (string text2 in extensions)
		{
			string text3 = Path.Combine(Folder, name + text2);
			if (File.Exists(text3))
			{
				return text3;
			}
		}
		return null;
	}

	internal static Blueprint? Load(string name, out string error, Options? options = null)
	{
		error = string.Empty;
		if ((object)options == null)
		{
			options = new Options();
		}
		string text = name + options.Key;
		if (Parsed.TryGetValue(text, out Blueprint value))
		{
			return value;
		}
		string text2 = FindFile(name);
		bool flag;
		string[] lines;
		if (text2 != null)
		{
			flag = text2.EndsWith(".blueprint", StringComparison.OrdinalIgnoreCase);
			lines = File.ReadAllLines(text2);
		}
		else
		{
			using Stream stream = Packed.Open(typeof(BlueprintLibrary).Assembly, "ImmersiveTrader.Camps." + Path.GetFileNameWithoutExtension(name) + ".blueprint");
			if (stream == null)
			{
				error = "Blueprint not found: " + name;
				return null;
			}
			using StreamReader streamReader = new StreamReader(stream);
			lines = streamReader.ReadToEnd().Split('\n');
			flag = true;
		}
		List<Piece> list = (flag ? ParsePlanBuild(name, lines) : ParseVBuild(name, lines));
		if (list.Count == 0)
		{
			error = "Blueprint " + name + " has no readable pieces.";
			return null;
		}
		if (name.Equals("home-on-stilts-dock", StringComparison.OrdinalIgnoreCase))
		{
			list = list.Where((Piece p) => !p.Prefab.Equals("wood_floor", StringComparison.OrdinalIgnoreCase) || Mathf.Abs(p.Position.y) > 0.1f).ToList();
		}
		float num = options.BaseY ?? (flag ? 0f : list.Min((Piece p) => p.Position.y));
		IReadOnlyList<Vector4> exclude = options.Exclude;
		if (exclude != null && exclude.Count > 0)
		{
			list = list.Where((Piece p) => !options.Exclude.Any((Vector4 r) => p.Position.x >= Mathf.Min(r.x, r.z) && p.Position.x <= Mathf.Max(r.x, r.z) && p.Position.z >= Mathf.Min(r.y, r.w) && p.Position.z <= Mathf.Max(r.y, r.w))).ToList();
		}
		if (options.NoNature)
		{
			int num2 = Enumerable.Count(list, (Piece p) => IsNature(p.Prefab));
			if (num2 * 2 > list.Count)
			{
				Plugin.Log.LogDebug($"Blueprint {name}: {num2} of {list.Count} pieces are rocks or plants, the building is made of them: they stay.");
			}
			else
			{
				list = list.Where((Piece p) => !IsNature(p.Prefab)).ToList();
			}
		}
		IReadOnlyList<Bounds> remove = options.Remove;
		if (remove != null && remove.Count > 0)
		{
			list = list.Where((Piece p) => !options.Remove.Any((Bounds b) => b.Contains(p.Position))).ToList();
		}
		if (options.Cut.HasValue)
		{
			list = list.Where((Piece p) => p.Position.y >= options.Cut.Value).ToList();
		}
		if (options.Crop > 0f)
		{
			list = CropClusters(list, options.Crop);
		}
		if (options.Settle)
		{
			list = SettleBuildings(list, num);
		}
		if (options.Foundation)
		{
			list = WithFoundation(list, num);
		}
		if (list.Count == 0)
		{
			error = "Blueprint " + name + ": nothing left after crop/cut/exclude.";
			return null;
		}
		Vector3 vector = new Vector3(list.Min((Piece p) => p.Position.x), list.Min((Piece p) => p.Position.y), list.Min((Piece p) => p.Position.z));
		Vector3 vector2 = new Vector3(list.Max((Piece p) => p.Position.x), list.Max((Piece p) => p.Position.y), list.Max((Piece p) => p.Position.z));
		Vector3 origin = new Vector3((vector.x + vector2.x) * 0.5f, num, (vector.z + vector2.z) * 0.5f);
		Blueprint blueprint = new Blueprint(text, list, origin, vector2 - vector);
		Parsed[text] = blueprint;
		return blueprint;
	}

	internal static Blueprint WithPieces(Blueprint blueprint, string suffix, IEnumerable<Piece> extra)
	{
		string text = blueprint.Name + suffix;
		if (Parsed.TryGetValue(text, out Blueprint value))
		{
			return value;
		}
		Blueprint blueprint2 = blueprint with
		{
			Name = text,
			Pieces = blueprint.Pieces.Concat(extra).ToList()
		};
		Parsed[text] = blueprint2;
		return blueprint2;
	}

	internal static List<(Vector3 Centre, float Radius)> BuildingSpots(Blueprint blueprint)
	{
		return BuildingBounds(blueprint).Select(((Vector3 Min, Vector3 Max) b) =>
		{
			Vector3 vector = Flat3(b.Min - blueprint.Origin);
			Vector3 vector2 = Flat3(b.Max - blueprint.Origin);
			return ((vector + vector2) * 0.5f, (vector2 - vector).magnitude * 0.5f + 1f);
		}).ToList();
	}

	private static Vector3 Flat3(Vector3 v)
	{
		return new Vector3(v.x, 0f, v.z);
	}

	internal static List<(Vector3 Min, Vector3 Max)> BuildingBounds(Blueprint blueprint)
	{
		Dictionary<(int, int), List<Vector3>> dictionary = new Dictionary<(int, int), List<Vector3>>();
		foreach (Piece piece in blueprint.Pieces)
		{
			if (!IsNature(piece.Prefab))
			{
				Vector3 position = piece.Position;
				(int, int) key = (Mathf.FloorToInt(position.x / 3f), Mathf.FloorToInt(position.z / 3f));
				if (!dictionary.TryGetValue(key, out var value))
				{
					value = (dictionary[key] = new List<Vector3>());
				}
				value.Add(new Vector3(position.x, 0f, position.z));
			}
		}
		List<(Vector3, Vector3)> list2 = new List<(Vector3, Vector3)>();
		HashSet<(int, int)> hashSet = new HashSet<(int, int)>();
		foreach (var key3 in dictionary.Keys)
		{
			if (!hashSet.Add(key3))
			{
				continue;
			}
			List<Vector3> list3 = new List<Vector3>();
			Queue<(int, int)> queue = new Queue<(int, int)>();
			queue.Enqueue(key3);
			while (queue.Count > 0)
			{
				(int, int) key2 = queue.Dequeue();
				list3.AddRange(dictionary[key2]);
				for (int i = -1; i <= 1; i++)
				{
					for (int j = -1; j <= 1; j++)
					{
						(int, int) tuple = (key2.Item1 + i, key2.Item2 + j);
						if (dictionary.ContainsKey(tuple) && hashSet.Add(tuple))
						{
							queue.Enqueue(tuple);
						}
					}
				}
			}
			if (list3.Count >= 8)
			{
				Vector3 item = new Vector3(list3.Min((Vector3 p) => p.x), 0f, list3.Min((Vector3 p) => p.z));
				Vector3 item2 = new Vector3(list3.Max((Vector3 p) => p.x), 0f, list3.Max((Vector3 p) => p.z));
				list2.Add((item, item2));
			}
		}
		return list2;
	}

	internal static List<(Vector3 A, Vector3 B)> VillagePaths(Blueprint blueprint, Vector3 squareFile)
	{
		List<Vector3> nodes = (from b in BuildingBounds(blueprint)
			select (b.Min + b.Max) * 0.5f).Prepend(new Vector3(squareFile.x, 0f, squareFile.z)).ToList();
		HashSet<(int, int)> edges = new HashSet<(int, int)>();
		List<int> list = new List<int> { 0 };
		List<int> list2 = Enumerable.Range(1, nodes.Count - 1).ToList();
		while (list2.Count > 0)
		{
			float num = float.MaxValue;
			int a = 0;
			int num2 = 0;
			foreach (int item in list)
			{
				foreach (int item2 in list2)
				{
					float sqrMagnitude = (nodes[item] - nodes[item2]).sqrMagnitude;
					if (sqrMagnitude < num)
					{
						num = sqrMagnitude;
						a = item;
						num2 = item2;
					}
				}
			}
			Link(a, num2);
			list.Add(num2);
			list2.Remove(num2);
		}
		int i;
		for (i = 1; i < nodes.Count; i++)
		{
			foreach (int item3 in (from j in Enumerable.Range(1, nodes.Count - 1)
				where j != i
				orderby (nodes[i] - nodes[j]).sqrMagnitude
				select j).Take(2))
			{
				if ((nodes[i] - nodes[item3]).magnitude < 45f)
				{
					Link(i, item3);
				}
			}
		}
		return edges.Select(((int, int) e) => (nodes[e.Item1], nodes[e.Item2])).ToList();
		void Link(int num3, int b)
		{
			if (num3 != b)
			{
				edges.Add((num3 < b) ? (num3, b) : (b, num3));
			}
		}
	}

	internal static bool OnBuilding(Blueprint blueprint, float fileX, float fileZ)
	{
		return GroundCellSet(blueprint).Contains((Mathf.FloorToInt((fileX - blueprint.Origin.x) / 3f), Mathf.FloorToInt((fileZ - blueprint.Origin.z) / 3f)));
	}

	private static HashSet<(int, int)> GroundCellSet(Blueprint blueprint)
	{
		if (CellSets.TryGetValue(blueprint.Name, out HashSet<(int, int)> value))
		{
			return value;
		}
		value = new HashSet<(int, int)>(from c in GroundCells(blueprint)
			select (Mathf.FloorToInt(c.x / 3f), Mathf.FloorToInt(c.z / 3f)));
		CellSets[blueprint.Name] = value;
		return value;
	}

	internal static List<Vector3> GroundCells(Blueprint blueprint, float cell = 3f)
	{
		HashSet<(int, int)> hashSet = new HashSet<(int, int)>();
		foreach (Piece piece in blueprint.Pieces)
		{
			if (!IsNature(piece.Prefab) && !SkippedByDefault(piece.Prefab))
			{
				Vector3 vector = piece.Position - blueprint.Origin;
				if (!(vector.y > 3f))
				{
					hashSet.Add((Mathf.FloorToInt(vector.x / cell), Mathf.FloorToInt(vector.z / cell)));
				}
			}
		}
		return hashSet.Select(((int, int) c) => new Vector3(((float)c.Item1 + 0.5f) * cell, 0f, ((float)c.Item2 + 0.5f) * cell)).ToList();
	}

	private static bool IsNature(string prefab)
	{
		return new string[15]
		{
			"Pickable", "Bush", "Beech", "Oak", "FirTree", "Pine", "Birch", "shrub", "Rock", "vines",
			"Tree", "Fern", "Reed", "Thistle", "Dandelion"
		}.Any((string w) => prefab.StartsWith(w, StringComparison.OrdinalIgnoreCase));
	}

	private static List<Piece> SettleBuildings(List<Piece> pieces, float ground)
	{
		List<Piece> list = new List<Piece>();
		Dictionary<(int, int), List<Piece>> dictionary = new Dictionary<(int, int), List<Piece>>();
		foreach (Piece piece in pieces)
		{
			if (IsNature(piece.Prefab))
			{
				list.Add(piece with
				{
					Position = new Vector3(piece.Position.x, ground, piece.Position.z)
				});
				continue;
			}
			(int, int) key = (Mathf.FloorToInt(piece.Position.x / 3f), Mathf.FloorToInt(piece.Position.z / 3f));
			if (!dictionary.TryGetValue(key, out var value))
			{
				value = (dictionary[key] = new List<Piece>());
			}
			value.Add(piece);
		}
		HashSet<(int, int)> hashSet = new HashSet<(int, int)>();
		foreach (var key3 in dictionary.Keys)
		{
			if (!hashSet.Add(key3))
			{
				continue;
			}
			List<Piece> list3 = new List<Piece>();
			Queue<(int, int)> queue = new Queue<(int, int)>();
			queue.Enqueue(key3);
			while (queue.Count > 0)
			{
				(int, int) key2 = queue.Dequeue();
				list3.AddRange(dictionary[key2]);
				for (int i = -1; i <= 1; i++)
				{
					for (int j = -1; j <= 1; j++)
					{
						(int, int) tuple = (key2.Item1 + i, key2.Item2 + j);
						if (dictionary.ContainsKey(tuple) && hashSet.Add(tuple))
						{
							queue.Enqueue(tuple);
						}
					}
				}
			}
			List<float> list4 = (from p in list3
				select p.Position.y into y
				orderby y
				select y).ToList();
			float num = list4[Mathf.Min(list4.Count - 1, list4.Count / 20)];
			float num2 = Mathf.Max(0f, num - ground);
			foreach (Piece item in list3)
			{
				list.Add((num2 > 0.01f) ? (item with
				{
					Position = item.Position + Vector3.down * num2
				}) : item);
			}
		}
		return list;
	}

	private static List<Piece> CropClusters(List<Piece> pieces, float radius)
	{
		float cx = (pieces.Min((Piece p) => p.Position.x) + pieces.Max((Piece p) => p.Position.x)) * 0.5f;
		float cz = (pieces.Min((Piece p) => p.Position.z) + pieces.Max((Piece p) => p.Position.z)) * 0.5f;
		Dictionary<(int, int), List<Piece>> dictionary = new Dictionary<(int, int), List<Piece>>();
		foreach (Piece piece in pieces)
		{
			(int, int) key = (Mathf.FloorToInt(piece.Position.x / 4f), Mathf.FloorToInt(piece.Position.z / 4f));
			if (!dictionary.TryGetValue(key, out var value))
			{
				value = (dictionary[key] = new List<Piece>());
			}
			value.Add(piece);
		}
		List<Piece> list2 = new List<Piece>();
		HashSet<(int, int)> hashSet = new HashSet<(int, int)>();
		foreach (var key3 in dictionary.Keys)
		{
			if (!hashSet.Add(key3))
			{
				continue;
			}
			List<Piece> list3 = new List<Piece>();
			Queue<(int, int)> queue = new Queue<(int, int)>();
			queue.Enqueue(key3);
			while (queue.Count > 0)
			{
				(int, int) key2 = queue.Dequeue();
				list3.AddRange(dictionary[key2]);
				for (int num = -1; num <= 1; num++)
				{
					for (int num2 = -1; num2 <= 1; num2++)
					{
						(int, int) tuple = (key2.Item1 + num, key2.Item2 + num2);
						if (dictionary.ContainsKey(tuple) && hashSet.Add(tuple))
						{
							queue.Enqueue(tuple);
						}
					}
				}
			}
			float num3 = list3.Average((Piece p) => p.Position.x);
			bool flag = new Vector2(y: list3.Average((Piece p) => p.Position.z) - cz, x: num3 - cx).magnitude <= radius;
			bool flag2 = list3.Max((Piece p) => new Vector2(p.Position.x - cx, p.Position.z - cz).magnitude) <= radius * 1.4f;
			if (flag & flag2)
			{
				list2.AddRange(list3);
			}
		}
		return list2;
	}

	private static List<Piece> WithFoundation(List<Piece> pieces, float ground)
	{
		List<Piece> list = new List<Piece>(pieces);
		foreach (Piece piece in pieces)
		{
			if ((piece.Prefab.IndexOf("stone_wall", StringComparison.OrdinalIgnoreCase) >= 0 || piece.Prefab.IndexOf("stone_pillar", StringComparison.OrdinalIgnoreCase) >= 0) && !(piece.Position.y < ground - 0.3f) && !(piece.Position.y > ground + 1.2f))
			{
				float num = ((piece.Prefab.IndexOf("x2", StringComparison.OrdinalIgnoreCase) >= 0 || piece.Prefab.IndexOf("pillar", StringComparison.OrdinalIgnoreCase) >= 0) ? 2f : 1f);
				for (float num2 = piece.Position.y - num; num2 > ground - 4.5f; num2 -= num)
				{
					list.Add(piece with
					{
						Position = new Vector3(piece.Position.x, num2, piece.Position.z)
					});
				}
			}
		}
		return list;
	}

	internal static void ClearParsed()
	{
		Parsed.Clear();
		CellSets.Clear();
	}

	private static List<Piece> ParseVBuild(string name, string[] lines)
	{
		List<Piece> list = new List<Piece>();
		int num = 0;
		int num2 = 0;
		foreach (string obj in lines)
		{
			num++;
			string text = obj.TrimEnd('\r');
			if (text.Trim().Length == 0 || text.TrimStart().StartsWith("#"))
			{
				continue;
			}
			string[] array = text.Split(' ');
			if (array.Length < 8 || array[0].Length == 0 || !TryF(array[1], out var value) || !TryF(array[2], out var value2) || !TryF(array[3], out var value3) || !TryF(array[4], out var value4) || !TryF(array[5], out var value5) || !TryF(array[6], out var value6) || !TryF(array[7], out var value7))
			{
				if (num2++ < 5)
				{
					Plugin.Log.LogWarning($"Blueprint {name} line {num}: expected 'prefab qx qy qz qw px py pz'.");
				}
			}
			else
			{
				list.Add(new Piece(array[0], Rotation(value, value2, value3, value4), new Vector3(value5, value6, value7), Vector3.one));
			}
		}
		return list;
	}

	private static List<Piece> ParsePlanBuild(string name, string[] lines)
	{
		List<Piece> list = new List<Piece>();
		string text = string.Empty;
		int num = 0;
		int num2 = 0;
		foreach (string obj in lines)
		{
			num++;
			string text2 = obj.Trim();
			if (text2.Length == 0)
			{
				continue;
			}
			if (text2.StartsWith("#"))
			{
				if (text2.IndexOf(':') < 0)
				{
					text = text2.Substring(1).Trim().ToLowerInvariant();
				}
			}
			else
			{
				if (text != "pieces")
				{
					continue;
				}
				string[] array = text2.Split(';');
				if (array.Length < 9 || array[0].Length == 0 || !TryP(array[2], out var value) || !TryP(array[3], out var value2) || !TryP(array[4], out var value3) || !TryP(array[5], out var value4) || !TryP(array[6], out var value5) || !TryP(array[7], out var value6) || !TryP(array[8], out var value7))
				{
					if (num2++ < 5)
					{
						Plugin.Log.LogWarning($"Blueprint {name} line {num}: expected 'prefab;category;px;py;pz;qx;qy;qz;qw;...'.");
					}
					continue;
				}
				Vector3 scale = Vector3.one;
				if (array.Length >= 13 && TryP(array[^3], out var value8) && TryP(array[^2], out var value9) && TryP(array[^1], out var value10) && value8 > 0f && value9 > 0f && value10 > 0f)
				{
					scale = new Vector3(value8, value9, value10);
				}
				list.Add(new Piece(array[0], Rotation(value4, value5, value6, value7), new Vector3(value, value2, value3), scale));
			}
		}
		return list;
	}

	private static Quaternion Rotation(float x, float y, float z, float w)
	{
		Quaternion q = new Quaternion(x, y, z, w);
		if (q.x != 0f || q.y != 0f || q.z != 0f || q.w != 0f)
		{
			return Quaternion.Normalize(q);
		}
		return Quaternion.identity;
	}

	private static bool TryP(string s, out float value)
	{
		return float.TryParse(s.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out value);
	}

	internal static void ClearTemplates()
	{
		foreach (var value in Templates.Values)
		{
			if (value.Root != null)
			{
				UnityEngine.Object.Destroy(value.Root);
			}
		}
		Templates.Clear();
	}

	internal static GameObject? Instantiate(string name, Transform parent, out string report, IReadOnlyCollection<string>? skip = null)
	{
		Blueprint blueprint = Load(name, out string error);
		if (blueprint == null)
		{
			report = error;
			return null;
		}
		return Instantiate(blueprint, parent, out report, skip);
	}

	internal static GameObject? Instantiate(Blueprint blueprint, Transform parent, out string report, IReadOnlyCollection<string>? skip = null)
	{
		report = string.Empty;
		if (ZNetScene.instance == null)
		{
			report = "Game prefabs are not loaded yet.";
			return null;
		}
		string key = TemplateKey(blueprint, skip);
		if (!Templates.TryGetValue(key, out (GameObject, int, int, List<string>) value) || value.Item1 == null)
		{
			GameObject gameObject = NewTemplate(blueprint);
			List<string> missing = new List<string>();
			int built = BuildPieces(blueprint, gameObject.transform, LeaveOut(skip), missing).Count();
			value = Keep(key, blueprint, gameObject, built, missing);
		}
		GameObject gameObject2 = UnityEngine.Object.Instantiate(value.Item1, parent, worldPositionStays: false);
		gameObject2.name = "ImmersiveTrader_Blueprint_" + blueprint.Name;
		gameObject2.transform.localPosition = Vector3.zero;
		gameObject2.transform.localRotation = Quaternion.identity;
		report = Report(value);
		return gameObject2;
	}

	internal static IEnumerator InstantiateInParts(Blueprint blueprint, Transform parent, IReadOnlyCollection<string>? skip, Action<GameObject?> making, Action<GameObject?, string> done)
	{
		if (ZNetScene.instance == null)
		{
			done(null, "Game prefabs are not loaded yet.");
			yield break;
		}
		Stopwatch watch = Stopwatch.StartNew();
		string key = TemplateKey(blueprint, skip);
		int built;
		if (!Templates.TryGetValue(key, out var template) || template.Root == null)
		{
			GameObject root = NewTemplate(blueprint);
			making(root);
			List<string> missing = new List<string>();
			built = 0;
			foreach (GameObject item in BuildPieces(blueprint, root.transform, LeaveOut(skip), missing))
			{
				_ = item;
				built++;
				if (!(watch.Elapsed.TotalMilliseconds < 8.0))
				{
					yield return null;
					watch.Restart();
				}
			}
			making(null);
			template = Keep(key, blueprint, root, built, missing);
		}
		GameObject clone = NewRoot(blueprint, parent);
		Transform source = template.Root.transform;
		built = 0;
		while (source != null && built < source.childCount)
		{
			GameObject gameObject = source.GetChild(built).gameObject;
			UnityEngine.Object.Instantiate(gameObject, clone.transform, worldPositionStays: false).name = gameObject.name;
			if (!(watch.Elapsed.TotalMilliseconds < 8.0))
			{
				yield return null;
				watch.Restart();
			}
			built++;
		}
		done(clone, Report(template));
	}

	private static string TemplateKey(Blueprint blueprint, IReadOnlyCollection<string>? skip)
	{
		if (skip != null && skip.Count != 0)
		{
			return blueprint.Name + "|" + string.Join(",", skip.OrderBy((string x) => x, StringComparer.OrdinalIgnoreCase));
		}
		return blueprint.Name;
	}

	private static Func<string, bool> LeaveOut(IReadOnlyCollection<string>? skip)
	{
		if (skip != null && skip.Count != 0)
		{
			return (string prefab) => SkippedByDefault(prefab) || skip.Contains(prefab, StringComparer.OrdinalIgnoreCase);
		}
		return SkippedByDefault;
	}

	private static GameObject NewRoot(Blueprint blueprint, Transform parent)
	{
		GameObject gameObject = new GameObject("ImmersiveTrader_Blueprint_" + blueprint.Name);
		gameObject.transform.SetParent(parent, worldPositionStays: false);
		return gameObject;
	}

	private static GameObject NewTemplate(Blueprint blueprint)
	{
		if (_templateHolder == null)
		{
			_templateHolder = new GameObject("ImmersiveTrader_BlueprintTemplates");
			_templateHolder.SetActive(value: false);
			UnityEngine.Object.DontDestroyOnLoad(_templateHolder);
		}
		return NewRoot(blueprint, _templateHolder.transform);
	}

	private static (GameObject Root, int Built, int Total, List<string> Missing) Keep(string key, Blueprint blueprint, GameObject root, int built, List<string> missing)
	{
		if (Templates.TryGetValue(key, out (GameObject, int, int, List<string>) value) && value.Item1 != null)
		{
			UnityEngine.Object.Destroy(root);
			return value;
		}
		(GameObject, int, int, List<string>) tuple = (root, built, blueprint.Pieces.Count, missing);
		Templates[key] = tuple;
		if (missing.Count > 0)
		{
			Plugin.Log.LogWarning("Blueprint " + blueprint.Name + ": missing prefabs skipped: " + string.Join(", ", missing));
		}
		return tuple;
	}

	private static string Report((GameObject Root, int Built, int Total, List<string> Missing) template)
	{
		return $"{template.Built}/{template.Total} pieces" + ((template.Missing.Count > 0) ? ("; missing: " + string.Join(", ", template.Missing)) : string.Empty);
	}

	private static IEnumerable<GameObject> BuildPieces(Blueprint blueprint, Transform root, Func<string, bool> skip, List<string> missing)
	{
		int ruinedPieces = 0;
		foreach (Piece piece in blueprint.Pieces)
		{
			if (skip(piece.Prefab))
			{
				continue;
			}
			bool flag = blueprint.Name.StartsWith("home-on-stilts-dock", StringComparison.OrdinalIgnoreCase);
			if (flag && piece.Prefab.StartsWith("rug_", StringComparison.OrdinalIgnoreCase))
			{
				continue;
			}
			int damageStage = 0;
			if (blueprint.Name.StartsWith("home-on-stilts-dock", StringComparison.OrdinalIgnoreCase) && !piece.Prefab.StartsWith("wood_pole_log", StringComparison.OrdinalIgnoreCase))
			{
				damageStage = (ruinedPieces++ & 1) + 1;
			}
			string prefabName;
			if (flag)
			{
				string prefab = piece.Prefab;
				string text;
				if (prefab == "piece_groundtorch")
				{
					text = "piece_groundtorch_green";
				}
				else
				{
					text = ((!(prefab == "piece_throne01")) ? piece.Prefab : "piece_moose_throne");
				}
				prefabName = text;
			}
			else
			{
				prefabName = piece.Prefab;
			}
			GameObject gameObject = TraderNoticeBoard.SpawnVisual(prefabName, root, damageStage);
			if (gameObject == null && StandIns.TryGetValue(piece.Prefab, out string value))
			{
				gameObject = TraderNoticeBoard.SpawnVisual(value, root);
			}
			if (gameObject == null)
			{
				if (!missing.Contains(piece.Prefab))
				{
					missing.Add(piece.Prefab);
				}
				continue;
			}
			gameObject.transform.localPosition = piece.Position - blueprint.Origin;
			gameObject.transform.localRotation = piece.Rotation;
			if (flag && piece.Prefab == "piece_throne01")
			{
				TraderSeatMarker[] componentsInChildren = gameObject.GetComponentsInChildren<TraderSeatMarker>(includeInactive: true);
				for (int i = 0; i < componentsInChildren.Length; i++)
				{
					componentsInChildren[i].Prefab = piece.Prefab;
				}
			}
			if (piece.SeatPrefab.Length > 0)
			{
				TraderSeatMarker[] componentsInChildren = gameObject.GetComponentsInChildren<TraderSeatMarker>(includeInactive: true);
				for (int i = 0; i < componentsInChildren.Length; i++)
				{
					componentsInChildren[i].Prefab = piece.SeatPrefab;
				}
			}
			if (piece.Scale != Vector3.one)
			{
				gameObject.transform.localScale = Vector3.Scale(gameObject.transform.localScale, piece.Scale);
			}
			yield return gameObject;
		}
	}

	internal static string Preview(string name, Player player, float distance)
	{
		Blueprint blueprint = Load(name, out string error);
		if (blueprint == null)
		{
			return error;
		}
		float y = player.transform.eulerAngles.y;
		Vector3 vector = Quaternion.Euler(0f, y, 0f) * Vector3.forward;
		Vector3 vector2 = player.transform.position + vector * (distance + blueprint.Size.z * 0.5f);
		if (ZoneSystem.instance != null)
		{
			vector2.y = ZoneSystem.instance.GetGroundHeight(vector2);
		}
		GameObject gameObject = new GameObject("ImmersiveTrader_BlueprintPreview_" + blueprint.Name);
		gameObject.transform.SetPositionAndRotation(vector2, Quaternion.Euler(0f, y, 0f));
		Instantiate(name, gameObject.transform, out string report);
		Previews.Add(gameObject);
		string text = "Blueprint " + blueprint.Name + ": " + report + ", " + $"{blueprint.Size.x:0.#} x {blueprint.Size.z:0.#} m, {blueprint.Size.y:0.#} m high.";
		Plugin.Log.LogInfo(text);
		return text;
	}

	internal static int ClearPreviews()
	{
		int num = 0;
		foreach (GameObject preview in Previews)
		{
			if (preview != null)
			{
				UnityEngine.Object.Destroy(preview);
				num++;
			}
		}
		Previews.Clear();
		return num;
	}

	private static bool TryF(string s, out float value)
	{
		if (s.Length == 0)
		{
			value = 0f;
			return true;
		}
		return float.TryParse(s.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out value);
	}
}
