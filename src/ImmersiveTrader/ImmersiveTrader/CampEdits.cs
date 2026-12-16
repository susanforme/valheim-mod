using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Newtonsoft.Json;
using UnityEngine;

namespace ImmersiveTrader;

internal static class CampEdits
{
	internal sealed class Snapshot
	{
		public int Version = 1;

		public int Slot;

		public string Source = "";

		public List<SavedPiece> Pieces = new List<SavedPiece>();
	}

	internal sealed class SavedPiece
	{
		public string Prefab = "";

		public string Seat = "";

		public float[] Position = Array.Empty<float>();

		public float[] Rotation = Array.Empty<float>();

		public float[] Scale = Array.Empty<float>();
	}

	internal const int MaxText = 8388608;

	private static readonly Regex SafeName = new Regex("^[a-zA-Z0-9_.-]{1,128}$");

	private static Dictionary<string, Snapshot>? _loaded;

	private static string Key(string id, int slot)
	{
		return id.ToLowerInvariant() + ":" + slot;
	}

	internal static void Reload()
	{
		_loaded = null;
	}

	internal static string Revision()
	{
		using SHA256 sHA = SHA256.Create();
		return Convert.ToBase64String(sHA.ComputeHash(Encoding.UTF8.GetBytes(CampBlueprintConfig.ServerLayout ?? File.ReadAllText(CampBlueprintConfig.FilePath))));
	}

	internal static string Encode(Snapshot snapshot)
	{
		Validate(snapshot);
		byte[] bytes = Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(snapshot));
		if (bytes.Length > 8388608)
		{
			throw new InvalidDataException("Camp snapshot is too large.");
		}
		using MemoryStream memoryStream = new MemoryStream();
		using (GZipStream gZipStream = new GZipStream(memoryStream, System.IO.Compression.CompressionLevel.Optimal, leaveOpen: true))
		{
			gZipStream.Write(bytes, 0, bytes.Length);
		}
		return Convert.ToBase64String(memoryStream.ToArray());
	}

	internal static Snapshot Decode(string value)
	{
		if (value.Length > 8388608)
		{
			throw new InvalidDataException("Camp snapshot is too large.");
		}
		using GZipStream gZipStream = new GZipStream(new MemoryStream(Convert.FromBase64String(value)), CompressionMode.Decompress);
		using MemoryStream memoryStream = new MemoryStream();
		byte[] array = new byte[8192];
		int num;
		while ((num = gZipStream.Read(array, 0, array.Length)) > 0)
		{
			if (memoryStream.Length + num > 8388608)
			{
				throw new InvalidDataException("Expanded camp snapshot is too large.");
			}
			memoryStream.Write(array, 0, num);
		}
		Snapshot? snapshot = JsonConvert.DeserializeObject<Snapshot>(Encoding.UTF8.GetString(memoryStream.ToArray()), new JsonSerializerSettings
		{
			MaxDepth = 12,
			TypeNameHandling = TypeNameHandling.None
		}) ?? throw new InvalidDataException("Empty snapshot.");
		Validate(snapshot);
		return snapshot;
	}

	internal static void Validate(Snapshot snapshot)
	{
		if (snapshot.Version != 1 || snapshot.Slot < 0 || snapshot.Slot >= 64 || snapshot.Source == null || !SafeName.IsMatch(snapshot.Source) || snapshot.Pieces == null || snapshot.Pieces.Count > 20000)
		{
			throw new InvalidDataException("Unsupported camp snapshot.");
		}
		foreach (SavedPiece piece in snapshot.Pieces)
		{
			if (piece == null || piece.Prefab == null || !SafeName.IsMatch(piece.Prefab) || piece.Seat == null || (piece.Seat.Length > 0 && !SafeName.IsMatch(piece.Seat)) || !Numbers(piece.Position, 3, 20000f) || !Numbers(piece.Rotation, 4, 1.01f) || piece.Rotation.Sum((float v) => v * v) < 0.9f || piece.Rotation.Sum((float v) => v * v) > 1.1f || !Numbers(piece.Scale, 3, 100f) || piece.Scale.Any((float v) => v <= 0f))
			{
				throw new InvalidDataException("Invalid camp piece transform or prefab.");
			}
		}
		static bool Numbers(float[] values, int count, float limit)
		{
			if (values != null && values.Length == count)
			{
				return values.All((float v) => !float.IsNaN(v) && !float.IsInfinity(v) && Mathf.Abs(v) <= limit);
			}
			return false;
		}
	}

	internal static BlueprintLibrary.Blueprint? For(string id, int slot, string source, BlueprintLibrary.Blueprint original)
	{
		if (_loaded == null)
		{
			_loaded = new Dictionary<string, Snapshot>();
			using (Stream stream = Packed.Open(typeof(CampEdits).Assembly, "ImmersiveTrader.CampEdits.Default.txt"))
			{
				if (stream != null)
				{
					using StreamReader streamReader = new StreamReader(stream);
					LoadLines(streamReader.ReadToEnd().Split('\n'));
				}
			}
			if (CampBlueprintConfig.ServerLayout != null)
			{
				LoadLines(CampBlueprintConfig.ServerLayout.Split('\n'));
			}
			else if (File.Exists(CampBlueprintConfig.FilePath))
			{
				LoadLines(File.ReadAllLines(CampBlueprintConfig.FilePath));
			}
		}
		if (!_loaded.TryGetValue(Key(id, slot), out Snapshot value))
		{
			return null;
		}
		if (!source.Equals(value.Source, StringComparison.OrdinalIgnoreCase))
		{
			Plugin.Log.LogWarning($"Camp edit {id}/{slot} targets {value.Source}, not {source}; original building used.");
			return null;
		}
		List<BlueprintLibrary.Piece> pieces = value.Pieces.Select((SavedPiece p) => new BlueprintLibrary.Piece(p.Prefab, Quaternion.Normalize(new Quaternion(p.Rotation[0], p.Rotation[1], p.Rotation[2], p.Rotation[3])), new Vector3(p.Position[0], p.Position[1], p.Position[2]), new Vector3(p.Scale[0], p.Scale[1], p.Scale[2]))
		{
			SeatPrefab = p.Seat
		}).ToList();
		return original with
		{
			Name = "edited_" + id + "_" + slot,
			Pieces = pieces
		};
	}

	private static void LoadLines(IEnumerable<string> lines)
	{
		foreach (string line in lines)
		{
			string[] array = (from x in line.Split(';')
				select x.Trim()).ToArray();
			if (array.Length != 4 || !array[0].Equals("edit", StringComparison.OrdinalIgnoreCase))
			{
				continue;
			}
			try
			{
				Snapshot snapshot = Decode(array[3]);
				if (!int.TryParse(array[2], out var result) || result != snapshot.Slot)
				{
					throw new InvalidDataException("Slot mismatch.");
				}
				_loaded[Key(array[1], result)] = snapshot;
			}
			catch (Exception ex)
			{
				Plugin.Log.LogWarning("Camp edit ignored: " + ex.Message);
			}
		}
	}

	internal static string Save(string id, string expectedRevision, IReadOnlyList<string> encoded)
	{
		if (!MultiplayerNetwork.IsServerAuthority) throw new InvalidOperationException(Tr.T("ImmersiveTrader network is not ready."));
		CampBlueprintConfig.Reload();
		List<CampBlueprintConfig.Building> list = CampBlueprintConfig.For(id).ToList();
		if (!SafeName.IsMatch(id) || list.Count == 0 || encoded.Count != list.Count || encoded.Count > 64)
		{
			throw new InvalidDataException("Camp building count changed; cancel and start editing again.");
		}
		if (Revision() != expectedRevision)
		{
			throw new InvalidOperationException("Camp config changed since editing began; cancel and start again.");
		}
		HashSet<int> hashSet = new HashSet<int>();
		List<string> list2 = new List<string>();
		foreach (string item in encoded)
		{
			Snapshot snapshot = Decode(item);
			if (snapshot.Slot >= list.Count || !hashSet.Add(snapshot.Slot) || !snapshot.Source.Equals(list[snapshot.Slot].Blueprint, StringComparison.OrdinalIgnoreCase))
			{
				throw new InvalidDataException("Camp blueprint changed; cancel and start again.");
			}
			list2.Add($"edit ; {id} ; {snapshot.Slot} ; {item}");
		}
		string[] contents = (from l in File.ReadAllLines(CampBlueprintConfig.FilePath)
			where !Mine(l)
			select l).Concat(list2).ToArray();
		string filePath = CampBlueprintConfig.FilePath;
		string text = filePath + "." + Guid.NewGuid().ToString("N") + ".tmp";
		string text2 = filePath + ".pre-edit-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff") + ".bak";
		try
		{
			File.WriteAllLines(text, contents, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
			File.Replace(text, filePath, text2);
		}
		finally
		{
			if (File.Exists(text))
			{
				File.Delete(text);
			}
		}
		Reload();
		return text2;
		bool Mine(string line)
		{
			string[] array = line.Split(';');
			if (array.Length >= 2 && array[0].Trim().Equals("edit", StringComparison.OrdinalIgnoreCase))
			{
				return array[1].Trim().Equals(id, StringComparison.OrdinalIgnoreCase);
			}
			return false;
		}
	}
}
