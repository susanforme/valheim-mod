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

	// The values sent for approval are measured from the placement anchor.
	internal Vector3 Extents()
	{
		float radius = 0, up = 0, down = 0;
		foreach (var entry in Entries)
		{
			var p = entry.Position;
			radius = Math.Max(radius, new Vector2(p.x, p.z).magnitude);
			up = Math.Max(up, p.y);
			down = Math.Max(down, -p.y);
		}
		return new Vector3(radius, up, down);
	}

	internal static bool Fits(Vector3 extents, float radius, float up, float down) =>
		extents.x >= 0 && extents.x <= radius + .0001f &&
		extents.y >= 0 && extents.y <= up && extents.z >= 0 && extents.z <= down;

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

	internal string Save()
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
		var directory = Directory.CreateDirectory(DataPaths.Blueprints);
		if ((directory.Attributes & FileAttributes.ReparsePoint) != 0) throw new IOException();
		string path = Path.Combine(DataPaths.Blueprints, Name + DataPaths.BlueprintExtension);
		using (var file = new FileStream(path, FileMode.CreateNew, FileAccess.Write))
		using (var writer = new StreamWriter(file, Encoding.UTF8))
			writer.Write(stringBuilder.ToString());
		return path;
	}

	private static float Number(string value)
	{
		if (!float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out float n) ||
			!WorldRange.Finite(n)) throw new InvalidDataException();
		return n;
	}

	internal static Blueprint Load(string path)
	{
		using var reader = new StreamReader(path, Encoding.UTF8);
		string header = reader.ReadLine();
		if (header != FileHeader && !WorldSave.IsLegacyBlueprint(path, header)) throw new InvalidDataException();
		var blueprint = new Blueprint { Name = Path.GetFileNameWithoutExtension(path) };
		while (reader.ReadLine() is string line)
		{
			if (line.Length == 0) continue;
			var fields = line.Split('|');
			if (fields[0] == "#terrain")
			{
				if (blueprint.Terrain != null || fields.Length < 3 ||
					!int.TryParse(fields[1], NumberStyles.None, CultureInfo.InvariantCulture, out int size) ||
					size % 2 != 1 || (long)size * size != fields.Length - 2) throw new InvalidDataException();
				blueprint.TerrainSize = size;
				blueprint.Terrain = new float[fields.Length - 2];
				for (int i = 0; i < blueprint.Terrain.Length; i++) blueprint.Terrain[i] = Number(fields[i + 2]);
				continue;
			}
			// Never restore the serialized object state in the last column of older files.
			if (fields.Length != 9 || string.IsNullOrWhiteSpace(fields[0])) throw new InvalidDataException();
			var q = new Quaternion(Number(fields[4]), Number(fields[5]), Number(fields[6]), Number(fields[7]));
			if (Math.Abs(q.x*q.x + q.y*q.y + q.z*q.z + q.w*q.w - 1f) > .01f) throw new InvalidDataException();
			blueprint.Entries.Add(new Entry
			{
				PrefabName = fields[0],
				Position = new Vector3(Number(fields[1]), Number(fields[2]), Number(fields[3])),
				Rotation = q
			});
		}
		if (blueprint.Count == 0) throw new InvalidDataException();
		return blueprint;
	}
}
