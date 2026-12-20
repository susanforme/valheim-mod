using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using LittleUI = AllInOne.Display.DisplayModule;

namespace AllInOne.Logistics;

// Personal exclusions can narrow an automated operation. They grant no access
// and never change the box's shared ignore flag or another player's searches.
internal static class StoragePreferences
{
	private const int MaxSent = 512;
	private static readonly HashSet<ZDOID> Skipped = new();
	private static Player loaded;
	private static long world;

	internal static void Reset()
	{
		Skipped.Clear();
		loaded = null;
	}

	private static bool Load()
	{
		var player = Player.m_localPlayer;
		if (!player || !ZNet.instance) return false;
		long current = ZNet.instance.GetWorldUID();
		if (loaded == player && world == current) return true;
		Reset();
		loaded = player;
		world = current;
		if (player.m_customData.TryGetValue(SaveKeys.StorageSkipped + world, out string data) ||
			player.m_customData.TryGetValue(SaveKeys.LegacyStorageSkipped, out data))
			foreach (string entry in data.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
			{
				var parts = entry.Split(':');
				if (parts.Length == 2 && long.TryParse(parts[0], out long user) && uint.TryParse(parts[1], out uint id))
					Skipped.Add(new ZDOID(user, id));
			}
		return true;
	}

	internal static bool IsSkipped(StockBox box) => box && Load() && Skipped.Contains(box.Id);

	internal static bool IsSkipped(Container box) => box && box.m_nview && box.m_nview.IsValid() &&
		Load() && Skipped.Contains(box.m_nview.GetZDO().m_uid);

	internal static void Toggle(StockBox box)
	{
		if (!LogisticsModule.Enabled || !Load() || !LogisticsModule.Access(box, loaded)) return;
		var id = box.Id;
		if (!Skipped.Add(id)) Skipped.Remove(id);
		loaded.m_customData[SaveKeys.StorageSkipped + world] =
			string.Join(";", Skipped.Select(key => $"{key.UserID}:{key.ID}"));
	}

	internal static bool Write(ZPackage packet, Container cargo)
	{
		if (!Load()) return false;
		var center = cargo ? cargo.transform.position : loaded.transform.position;
		float radius = cargo ? LogisticsModule.CargoRange : BaseDetection.At(center).Reach;
		// Include temporarily unloaded records too. A server can still see a
		// valid box on the other side of a sector boundary.
		var ids = Skipped.Where(id => !cargo || ZDOMan.instance.GetZDO(id) is not ZDO zdo ||
			Utils.DistanceXZ(center, zdo.GetPosition()) <= radius + 8f).Take(MaxSent + 1).ToArray();
		if (ids.Length > MaxSent) return false;
		packet.Write(ids.Length);
		foreach (var id in ids) packet.Write(id);
		return true;
	}

	internal static bool Read(ZPackage packet, HashSet<ZDOID> skipped)
	{
		int count = packet.ReadInt();
		if (count < 0 || count > MaxSent) return false;
		for (int i = 0; i < count; ++i)
			if (!skipped.Add(packet.ReadZDOID())) return false;
		return true;
	}
}

internal static partial class LogisticsModule
{
	internal static string Label(ZDO record)
	{
		string name = record.GetString(ZDOVars.s_text);
		return string.IsNullOrWhiteSpace(name) ? record.GetString(SaveKeys.LegacyStorageLabel) : name;
	}

	private static bool AllowsName(ZDO record) => Enabled && LittleUI.chestCustomName.Value &&
		record.GetPrefab() != "piece_plan_totem".GetStableHashCode();

	internal static bool CanRename(StockBox box) => LittleUI.Enabled && Enabled && Access(box, Player.m_localPlayer) &&
		!CargoSource(box.Prefab) && Idle(box) && LittleUI.chestCustomName.Value && box.Prefab.name != "piece_plan_totem";

	internal static bool ValidRename(ZDO record, string before, string after) =>
		AllowsName(record) && Label(record) == before && after != null && after != before && after.Length <= 32 &&
		!after.Any(char.IsControl) && after.IndexOf('<') < 0 && after.IndexOf('>') < 0;

	internal static bool RequestRename(StockBox box, string before, string after) =>
		CanRename(box) && box.Label == before && after != before && after?.Length <= 32 && !after.Any(char.IsControl) && after.IndexOf('<') < 0 && after.IndexOf('>') < 0 &&
		LogisticsAuthority.Request(LogisticsAuthority.Operation.Rename, box, null, default, 0, before: before, after: after);
}
