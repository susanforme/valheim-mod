using System;
using System.Collections.Generic;
using System.Linq;
using AllInOne.BuildMenu.Hammers;
using AllInOne.RecipePins;

namespace AllInOne.BuildMenu;

internal enum Filter { Usage, Buildable, Frequent, Pinned }

// Keep the game's tag implementation and any patches from other mods. Additional
// categories are view data, never new enum values or permanent changes to a prefab.
internal sealed class PieceList(Filter mode, ByUsagePieceList usage) : IPieceList
{
	private readonly List<(int id, string label)> tags = new();
	private readonly Dictionary<int, HashSet<Piece>> custom = new();
	private readonly Dictionary<string, int> ids = new(StringComparer.CurrentCultureIgnoreCase);
	private readonly HashSet<Piece> buildable = new();
	private readonly List<Piece> buffer = new();

	public string DisplayName => mode switch
	{
		Filter.Buildable => Loc.T("PieceList.Can_Build"),
		Filter.Frequent => Loc.T("PieceList.Most_Used"),
		Filter.Pinned => Loc.T("PieceList.Pinned"),
		_ => usage.DisplayName
	};
	internal string EmptyHint => mode switch
	{
		Filter.Buildable => Loc.T("PieceList.No_pieces_meet_the_resource_and_station"),
		Filter.Frequent => Loc.T("PieceList.Nothing_here_yet_Pieces_you_place_the"),
		Filter.Pinned when !PinModule.Enabled => Loc.T("PieceList.Recipe_pinning_is_disabled"),
		Filter.Pinned => Loc.T("PieceList.Nothing_pinned_Hover_over_a_piece_in"),
		_ => ""
	};
	public bool ShowTags => mode is Filter.Usage or Filter.Buildable;
	public bool CanCustomizeTags => false;
	public int TagCount => tags.Count;
	public int TagSeparatorIndex => -1;
	public string GetTagDisplayName(int index) => tags[index].label;
	public int GetTagIdByIndex(int index) => tags[index].id;

	public void UpdateAvailableTags(PieceTable table)
	{
		tags.Clear();
		custom.Clear();
		buildable.Clear();
		if (!ShowTags) return;
		var player = Player.m_localPlayer;
		if (mode == Filter.Buildable && player && Settings.Ready)
		{
			foreach (var piece in table.m_availablePieces)
				if (piece && !MenuModule.Special(piece) && player.HaveRequirements(piece, Player.RequirementMode.CanBuild))
					buildable.Add(piece);
		}

		usage.UpdateAvailableTags(table);
		var assigned = new HashSet<Piece>();
		var native = new Dictionary<string, int>(StringComparer.CurrentCultureIgnoreCase);
		for (int i = 0; i < usage.TagCount; i++)
		{
			int id = usage.GetTagIdByIndex(i);
			string label = usage.GetTagDisplayName(i);
			// Jötunn 2.30.3 already adds its own categories. Reuse their labels and
			// fold renamed pieces into their destination instead of adding a second tab.
			if (MenuModule.CustomTags && id >= usage.m_usageTags.Length)
			{
				buffer.Clear();
				usage.GetAvailablePiecesWithTag(id, table, buffer);
				foreach (var piece in buffer)
				{
					if (!piece || MenuModule.Special(piece) || (mode == Filter.Buildable && !buildable.Contains(piece))) continue;
					assigned.Add(piece);
					AddCategory(HammerTables.Renamed(piece) ? HammerTables.Category(table, piece) : label, piece, native);
				}
				continue;
			}
			if (mode == Filter.Buildable)
			{
				buffer.Clear();
				usage.GetAvailablePiecesWithTag(id, table, buffer);
				if (!buffer.Any(buildable.Contains)) continue;
			}
			tags.Add((id, label));
			native[Localization.instance.Localize(label)] = id;
		}
		buffer.Clear();
		if (!MenuModule.CustomTags) return;
		foreach (var piece in table.m_availablePieces)
		{
			if (!piece || MenuModule.Special(piece) || assigned.Contains(piece) || (mode == Filter.Buildable && !buildable.Contains(piece))) continue;
			if (!HammerTables.HasLabel(piece) && (piece.m_category < Piece.PieceCategory.Max || piece.m_category == Piece.PieceCategory.All)) continue;
			AddCategory(HammerTables.Category(table, piece), piece, native);
		}
	}

	private void AddCategory(string token, Piece piece, Dictionary<string, int> native)
	{
		string label = token switch
		{
			"Planting" => Loc.T("token.jotunn_cat_planting"),
			"Landscaping" => Loc.T("token.jotunn_cat_landscaping"),
			"Paint" => Loc.T("token.jotunn_cat_paint"),
			"Terrain" => Loc.T("token.jotunn_cat_terrain"),
			_ => Localization.instance.Localize(token)
		};
		if (string.IsNullOrWhiteSpace(label)) return;
		bool original = native.TryGetValue(label, out int id);
		if (!original && !ids.TryGetValue(label, out id)) ids.Add(label, id = 100000 + ids.Count);
		if (!custom.TryGetValue(id, out var group))
		{
			custom.Add(id, group = new());
			if (!original) tags.Add((id, label));
		}
		group.Add(piece);
	}

	public void GetAvailablePiecesWithTag(int tagId, PieceTable table, IList<Piece> resultOut)
	{
		if (mode == Filter.Frequent)
		{
			foreach (var piece in table.m_availablePieces.Where(p => p && !MenuModule.Special(p) && MenuModule.Count(p) > 0)
				.OrderByDescending(MenuModule.Count).ThenBy(MenuModule.Name).Take(60)) resultOut.Add(piece);
			return;
		}
		buffer.Clear();
		if (mode == Filter.Pinned)
		{
			if (Settings.Ready && PinModule.Enabled)
				foreach (var piece in table.m_availablePieces)
					if (piece && PinModule.IsPinned(piece)) buffer.Add(piece);
		}
		else if (custom.TryGetValue(tagId, out var group))
		{
			if (tagId < usage.m_usageTags.Length)
			{
				usage.GetAvailablePiecesWithTag(tagId, table, buffer);
				foreach (var piece in group)
					if (!buffer.Contains(piece)) buffer.Add(piece);
			}
			else foreach (var piece in table.m_availablePieces)
				if (piece && (MenuModule.Special(piece) || group.Contains(piece))) buffer.Add(piece);
		}
		else usage.GetAvailablePiecesWithTag(tagId, table, buffer);
		if (mode == Filter.Buildable) buffer.RemoveAll(p => !MenuModule.Special(p) && !buildable.Contains(p));
		foreach (var piece in MenuModule.Sort(buffer)) resultOut.Add(piece);
		buffer.Clear();
	}
}
