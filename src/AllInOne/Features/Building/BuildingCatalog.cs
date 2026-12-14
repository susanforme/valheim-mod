using System;
using System.Collections.Generic;
using System.Linq;
using BuildingPieces.PieceManagement;
using BuildingPieces.PrefabManagement;
using UnityEngine;

namespace AllInOne;

// Applies table edits before refreshing any derived view. Never retain a Unity
// object between batches (including when a consumer raises another change).
internal static class BuildingCatalog
{
	private static bool tablesChanged, iconsChanged, refreshing;
	private static PieceTable[] snapshot;

	// Merged hammers temporarily own pieces from their source tables. Unmerge
	// before changing the rules so disabled pieces cannot be restored later.
	internal static void ReplacePieces(IEnumerable<PieceTable> tables, IEnumerable<PrefabConfig> enabled)
	{
		BuildMenu.Hammers.HammerTables.Reset();
		var groups = enabled.ToLookup(PieceTableManager.TableName, StringComparer.Ordinal);
		foreach (var table in tables)
			if (table) PieceTableManager.UpdatePieceTable(table, groups[table.name]);
		TablesChanged();
	}

	internal static void TablesChanged() => tablesChanged = true;
	internal static void IconsChanged() => iconsChanged = true;

	internal static PieceTable[] Tables() => refreshing
		? snapshot ??= Resources.FindObjectsOfTypeAll<PieceTable>()
		: Resources.FindObjectsOfTypeAll<PieceTable>();

	internal static void Flush(bool dedicated, bool snapsChanged, Action plans, Action snaps, Action menu)
	{
		if (refreshing) return;
		bool rebuild = tablesChanged || iconsChanged;
		bool snap = !dedicated && (tablesChanged || snapsChanged);
		if (!rebuild && !snap) return;
		tablesChanged = iconsChanged = false;
		refreshing = true;
		try
		{
			if (rebuild) plans();
			if (snap) snaps();
			if (rebuild && !dedicated) menu();
		}
		finally
		{
			snapshot = null;
			refreshing = false;
		}
	}

	internal static void Reset()
	{
		snapshot = null;
		tablesChanged = iconsChanged = false;
	}
}
