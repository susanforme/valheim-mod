// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using HarmonyLib;
using UnityEngine;

namespace AllInOne;

internal class Blueprint
{
	private const string FileHeader = "AllInOne.Blueprint 1";

	internal class Entry
	{
		internal string PrefabName;

		internal Vector3 Position;

		internal Quaternion Rotation;

		internal byte[] ZdoData;
	}

	internal string Name;

	internal readonly List<Entry> Entries = new List<Entry>();

	internal float[] Terrain;

	internal int TerrainSize;

	private static AccessTools.FieldRef<List<Piece>> _allPiecesRef;

	internal int Count => Entries.Count;

	internal string FilePath => Path.Combine(DataPaths.Blueprints, Name + DataPaths.BlueprintExtension);

	internal static List<Piece> FindPieces(Vector3 anchor, float radius, float up, float down)
	{
		List<Piece> list = new List<Piece>();
		if (_allPiecesRef == null)
		{
			_allPiecesRef = AccessTools.StaticFieldRefAccess<List<Piece>>(AccessTools.Field(typeof(Piece), "s_allPieces"));
		}
		if (_allPiecesRef == null)
		{
			return list;
		}
		List<Piece> list2 = _allPiecesRef();
		if (list2 == null)
		{
			return list;
		}
		for (int i = 0; i < list2.Count; i++)
		{
			Piece piece = list2[i];
			if (!(piece == null) && piece.gameObject.layer != LayerMask.NameToLayer("ghost"))
			{
				Vector3 vector = piece.transform.position - anchor;
				if (!(new Vector2(vector.x, vector.z).magnitude > radius) && !(vector.y > up) && !(vector.y < 0f - down))
				{
					list.Add(piece);
				}
			}
		}
		return list;
	}

	internal static Blueprint Capture(string name, Vector3 anchor, float yaw, float radius, float up, float down, out int statefulCount, out float farthest)
	{
		statefulCount = 0;
		farthest = 0f;
		Blueprint blueprint = new Blueprint();
		blueprint.Name = name;
		Quaternion quaternion = Quaternion.Euler(0f, 0f - yaw, 0f);
		List<Piece> list = FindPieces(anchor, radius, up, down);
		for (int i = 0; i < list.Count; i++)
		{
			Piece piece = list[i];
			ZNetView component = piece.GetComponent<ZNetView>();
			if (component == null || !component.IsValid())
			{
				continue;
			}
			ZDO zDO = component.GetZDO();
			if (zDO != null)
			{
				Entry entry = new Entry();
				entry.PrefabName = CleanName(piece.gameObject.name);
				entry.Position = quaternion * (piece.transform.position - anchor);
				entry.Rotation = quaternion * piece.transform.rotation;
				ZPackage zPackage = new ZPackage();
				zDO.Serialize(zPackage);
				entry.ZdoData = zPackage.GetArray();
				blueprint.Entries.Add(entry);
				Vector3 vector = piece.transform.position - anchor;
				float magnitude = new Vector2(vector.x, vector.z).magnitude;
				if (magnitude > farthest)
				{
					farthest = magnitude;
				}
				if (piece.GetComponent<Container>() != null)
				{
					statefulCount++;
				}
			}
		}
		return blueprint;
	}

	private static string CleanName(string name)
	{
		int num = name.IndexOf("(Clone)", StringComparison.Ordinal);
		if (num < 0)
		{
			return name;
		}
		return name.Substring(0, num);
	}

	internal void Save()
	{
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.AppendLine(FileHeader);
		CultureInfo invariantCulture = CultureInfo.InvariantCulture;
		if (Terrain != null && TerrainSize > 0)
		{
			stringBuilder.Append("#terrain|").Append(TerrainSize);
			for (int i = 0; i < Terrain.Length; i++)
			{
				stringBuilder.Append('|').Append(Terrain[i].ToString("F3", invariantCulture));
			}
			stringBuilder.AppendLine();
		}
		CultureInfo invariantCulture2 = CultureInfo.InvariantCulture;
		for (int j = 0; j < Entries.Count; j++)
		{
			Entry entry = Entries[j];
			stringBuilder.Append(entry.PrefabName).Append('|').Append(entry.Position.x.ToString("R", invariantCulture2))
				.Append('|')
				.Append(entry.Position.y.ToString("R", invariantCulture2))
				.Append('|')
				.Append(entry.Position.z.ToString("R", invariantCulture2))
				.Append('|')
				.Append(entry.Rotation.x.ToString("R", invariantCulture2))
				.Append('|')
				.Append(entry.Rotation.y.ToString("R", invariantCulture2))
				.Append('|')
				.Append(entry.Rotation.z.ToString("R", invariantCulture2))
				.Append('|')
				.Append(entry.Rotation.w.ToString("R", invariantCulture2))
				.Append('|')
				.Append(Convert.ToBase64String(entry.ZdoData))
				.AppendLine();
		}
		Directory.CreateDirectory(DataPaths.Blueprints);
		File.WriteAllText(FilePath, stringBuilder.ToString(), Encoding.UTF8);
	}

	internal static Blueprint Load(string path)
	{
		string[] array = File.ReadAllLines(path, Encoding.UTF8);
		if (array.Length == 0 || array[0] != FileHeader && !WorldSave.IsLegacyBlueprint(path, array[0]))
		{
			return null;
		}
		Blueprint blueprint = new Blueprint();
		blueprint.Name = Path.GetFileNameWithoutExtension(path);
		CultureInfo invariantCulture = CultureInfo.InvariantCulture;
		for (int i = 1; i < array.Length; i++)
		{
			if (string.IsNullOrEmpty(array[i]))
			{
				continue;
			}
			string[] array2 = array[i].Split(new char[1] { '|' });
			if (array2[0] == "#terrain")
			{
				blueprint.TerrainSize = int.Parse(array2[1], invariantCulture);
				blueprint.Terrain = new float[array2.Length - 2];
				for (int j = 0; j < blueprint.Terrain.Length; j++)
				{
					blueprint.Terrain[j] = float.Parse(array2[j + 2], invariantCulture);
				}
			}
			else if (array2.Length >= 9)
			{
				Entry entry = new Entry();
				entry.PrefabName = array2[0];
				entry.Position = new Vector3(float.Parse(array2[1], invariantCulture), float.Parse(array2[2], invariantCulture), float.Parse(array2[3], invariantCulture));
				entry.Rotation = new Quaternion(float.Parse(array2[4], invariantCulture), float.Parse(array2[5], invariantCulture), float.Parse(array2[6], invariantCulture), float.Parse(array2[7], invariantCulture));
				entry.ZdoData = Convert.FromBase64String(array2[8]);
				blueprint.Entries.Add(entry);
			}
		}
		return blueprint;
	}

	internal static List<string> ListFiles()
	{
		Directory.CreateDirectory(DataPaths.Blueprints);
		var files = new List<string>(Directory.GetFiles(DataPaths.Blueprints, "*" + DataPaths.BlueprintExtension));
		if (files.Count == 0 && Directory.Exists(DataPaths.LegacyBlueprints))
			files.AddRange(Directory.GetFiles(DataPaths.LegacyBlueprints, "*.vtbp"));
		return files;
	}
}
