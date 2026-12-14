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
	}

	internal string Name;

	internal readonly List<Entry> Entries = new List<Entry>();

	internal float[] Terrain;

	internal int TerrainSize;

	private static AccessTools.FieldRef<List<Piece>> _allPiecesRef;

	internal int Count => Entries.Count;

	// Restoring a shape creates real pieces without paying materials, like
	// PlanBuild's direct mode. A permit for pieces does not include earthworks.
	internal static bool CanPaste(bool admin, bool terrain) =>
		AllInOnePlugin.BlueprintEnabled.Value && (!terrain || AllInOnePlugin.BlueprintCopyTerrain.Value) &&
		(admin || PlanBuild.Config.AllowBlueprintRune.Value && PlanBuild.Config.AllowDirectBuildConfig.Value &&
			(!terrain || PlanBuild.Config.AllowTerrainmodConfig.Value));

	internal string FilePath => Path.Combine(DataPaths.Blueprints, Name + DataPaths.BlueprintExtension);

	internal static void FindPieces(Vector3 anchor, float radius, float up, float down, List<Piece> list,
		out int containers, out float farthest)
	{
		list.Clear();
		containers = 0;
		farthest = 0;
		var player = Player.m_localPlayer;
		if (!player) return;
		long actor = player.GetPlayerID();
		var boxes = new List<Container>();
		int ghost = LayerMask.NameToLayer("ghost");
		if (_allPiecesRef == null)
		{
			_allPiecesRef = AccessTools.StaticFieldRefAccess<List<Piece>>(AccessTools.Field(typeof(Piece), "s_allPieces"));
		}
		if (_allPiecesRef == null)
		{
			return;
		}
		List<Piece> list2 = _allPiecesRef();
		if (list2 == null)
		{
			return;
		}
		for (int i = 0; i < list2.Count; i++)
		{
			Piece piece = list2[i];
			if (piece && piece.gameObject.layer != ghost)
			{
				Vector3 vector = piece.transform.position - anchor;
				if (WorldRange.Near(vector.x, 0f, vector.z, radius) && vector.y <= up && -vector.y <= down)
				{
					var view = piece.GetComponent<ZNetView>();
					if (!view || !view.IsValid() || !PrivateArea.CheckAccess(piece.transform.position, 0f, false)) continue;
					piece.GetComponentsInChildren(true, boxes);
					if (!CanCopy(boxes, actor)) continue;
					list.Add(piece);
					if (boxes.Count > 0) containers++;
					farthest = Math.Max(farthest, new Vector2(vector.x, vector.z).magnitude);
				}
			}
		}
	}

	private static bool CanCopy(List<Container> boxes, long actor)
	{
		foreach (var box in boxes)
			if (!ContainerAccess.AllowsLive(box, actor) || box.IsInUse() ||
				MultiUser.ChestRequests.Blocked(box.m_nview.GetZDO())) return false;
		return true;
	}

	internal static Blueprint Capture(string name, Vector3 anchor, float yaw, float radius, float up, float down, out int statefulCount, out float farthest)
	{
		var blueprint = new Blueprint { Name = name };
		var orientation = Quaternion.Euler(0f, -yaw, 0f);
		var pieces = new List<Piece>();
		FindPieces(anchor, radius, up, down, pieces, out statefulCount, out farthest);
		foreach (var piece in pieces)
		{
			blueprint.Entries.Add(new Entry
			{
				PrefabName = CleanName(piece.gameObject.name),
				Position = orientation * (piece.transform.position - anchor),
				Rotation = orientation * piece.transform.rotation
			});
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
				.Append('|') // Keep v1's final column empty. A blueprint never owns live inventory or identity.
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
				// The last column of legacy files was an arbitrary serialized ZDO. Import geometry only.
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
