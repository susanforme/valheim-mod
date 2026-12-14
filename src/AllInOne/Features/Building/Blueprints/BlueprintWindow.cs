using System.IO;
using PlanBuild;
using UnityEngine;
using Problem = AllInOne.BlueprintLibrary.Problem;

namespace AllInOne;

internal static partial class BlueprintTool
{
	private enum Edit { None, Rename, Delete }
	private static BlueprintLibrary library;
	private static Edit edit;
	private static string newName;
	private static Vector2 scroll;
	private static bool focusName;
	private const string NameField = "AllInOne.Blueprint.Name";

	private static void OpenLibrary()
	{
		library = new BlueprintLibrary();
		library.Refresh(preferredPath);
		ConfirmOpen = true;
		SelectionChanged();
	}

	private static void CloseLibrary()
	{
		ConfirmOpen = false;
		library = null;
		_offsetFor = null;
		_extraYaw = 0;
		edit = Edit.None;
		newName = null;
		focusName = false;
		BlueprintPreview.HideBox();
	}

	private static void SelectionChanged(bool reveal = true)
	{
		preferredPath = library.Selected?.FullName;
		_extraYaw = 0;
		_offsetFor = null;
		edit = Edit.None;
		if (reveal) scroll = new Vector2(0, Mathf.Max(0, library.Files.IndexOf(library.Selected) - 1) * 32);
	}

	private static bool Button(Rect area, string caption, bool allowed = true)
	{
		bool enabled = GUI.enabled;
		GUI.enabled = enabled && allowed;
		bool pressed = GUI.Button(area, caption, GameplayWindows.ButtonStyle);
		GUI.enabled = enabled;
		return pressed;
	}

	private static void DrawContents(int id)
	{
		float width = _rect.width - 48, bottom = _rect.height - 64;
		var label = GameplayWindows.LabelStyle;
		var desc = GameplayWindows.DescStyle;
		bool browse = edit == Edit.None && !PlanAuthority.Waiting;
		GUI.Label(new Rect(24, 56, width - 124, 34), Loc.T("blueprint.count", library.Files.Count), label);
		if (Button(new Rect(width - 92, 56, 116, 34), Loc.T("blueprint.files.refresh"), browse))
		{
			library.Refresh(preferredPath);
			SelectionChanged();
		}

		GUI.Label(new Rect(24, 100, width, 168), GUIContent.none, GameSkin.Inset);
		var viewport = new Rect(30, 104, width - 12, 160);
		if (library.Files.Count == 0)
			GUI.Label(new Rect(40, 104, width - 32, 160), Loc.T("blueprint.files.empty"), desc);
		else
		{
			scroll = GUI.BeginScrollView(viewport, scroll, new Rect(0, 0, width - 30, library.Files.Count * 32));
			var (first, last) = WindowLayout.Visible(scroll.y, viewport.height, 32, library.Files.Count);
			bool enabled = GUI.enabled;
			GUI.enabled = enabled && browse;
			for (int i = first; i < last; i++)
			{
				var file = library.Files[i];
				var row = new Rect(0, i * 32, width - 30, 32);
				if (GUI.Button(row, Path.GetFileNameWithoutExtension(file.Name),
					file == library.Selected ? GameSkin.Selected : GameSkin.Row))
				{
					library.Select(file);
					SelectionChanged(reveal: false);
				}
			}
			GUI.enabled = enabled;
			GUI.EndScrollView();
		}

		float y = 274;
		var selected = library.Selected;
		if (selected != null)
		{
			GUI.Label(new Rect(24, y, width, 28), selected.Name, GameSkin.Caption);
			DrawManagement(y + 32, width, browse);
		}
		var bp = library.Current;
		if (bp != null && edit == Edit.None)
		{
			GUI.Label(new Rect(24, y + 72, width, 26),
				Loc.T("blueprint.files.summary", bp.Count, library.Extents.x, library.Extents.y, library.Extents.z), label);
			GUI.Label(new Rect(24, y + 104, width - 242, 34), Loc.T("blueprint.files.angle", _extraYaw), label);
			if (Button(new Rect(width - 208, y + 104, 110, 34), Loc.T("blueprint.files.left"), browse))
				_extraYaw = (_extraYaw + 270) % 360;
			if (Button(new Rect(width - 86, y + 104, 110, 34), Loc.T("blueprint.files.right"), browse))
				_extraYaw = (_extraYaw + 90) % 360;
		}

		string status = Status();
		GUI.Label(new Rect(24, bottom - 80, width, 76), status, desc);
		bool place = browse && bp != null && Fits(library.Extents) && Blueprint.CanPaste(PlanAuthority.Admin, false);
		if (Button(new Rect(24, bottom, width - 146, 40), Loc.T("place_here"), place))
			StartPaste(Player.m_localPlayer, _extraYaw);
		if (Button(new Rect(width - 108, bottom, 132, 40), Loc.T("close_2"))) CloseLibrary();
	}

	private static void DrawManagement(float y, float width, bool browse)
	{
		var left = new Rect(24, y, width / 2 - 6, 34);
		var right = new Rect(30 + width / 2, y, width / 2 - 6, 34);
		if (library.Legacy)
			GUI.Label(new Rect(24, y, width, 34), Loc.T("blueprint.files.legacy"), GameplayWindows.DescStyle);
		else if (edit == Edit.None)
		{
			if (Button(left, Loc.T("blueprint.files.rename"), browse))
			{
				edit = Edit.Rename;
				newName = Path.GetFileNameWithoutExtension(library.Selected.Name);
				focusName = true;
			}
			if (Button(right, Loc.T("blueprint.files.delete"), browse)) edit = Edit.Delete;
		}
		else
		{
			bool rename = edit == Edit.Rename;
			var field = new Rect(24, y, width, 34);
			if (rename)
			{
				GUI.SetNextControlName(NameField);
				newName = GUI.TextField(field, newName, 64);
				if (focusName && Event.current.type == EventType.Repaint)
				{
					GUI.FocusControl(NameField);
					focusName = false;
				}
			}
			else
			{
				field.height = 58;
				GUI.Label(field, Loc.T("blueprint.files.confirm", library.Selected.Name), GameplayWindows.DescStyle);
			}
			left.y = right.y = y + (rename ? 40 : 60);
			if (Button(left, rename ? Loc.T("blueprint.files.save") : Loc.T("blueprint.files.confirmDelete")) &&
				(rename ? library.Rename(newName) : library.Delete())) SelectionChanged();
			if (Button(right, Loc.T("cancel")))
			{
				library.Select(library.Selected);
				edit = Edit.None;
			}
		}
	}

	private static string Status()
	{
		switch (library.Error)
		{
			case Problem.Invalid: return Loc.T("blueprint.files.invalid");
			case Problem.Duplicate: return Loc.T("blueprint.files.duplicate");
			case Problem.Changed: return Loc.T("blueprint.files.changed");
			case Problem.FileError: return Loc.T("blueprint.files.error");
			case Problem.Unreadable: return Loc.T("blueprint.files.unreadable");
			case Problem.ReadOnly: return Loc.T("blueprint.files.legacy");
		}
		if (edit != Edit.None || library.Current == null) return "";
		if (PlanAuthority.Waiting) return Loc.T("blueprint.files.waiting");
		string notice = library.Error == Problem.Skipped ? Loc.T("blueprint.files.skipped") + "\n" : "";
		if (!Blueprint.CanPaste(PlanAuthority.Admin, false)) return notice + Loc.T("blueprint.files.denied");
		if (!Fits(library.Extents)) return notice + Loc.T("blueprint.files.range", AllInOnePlugin.BlueprintRadius.Value,
			AllInOnePlugin.BlueprintUp.Value, AllInOnePlugin.BlueprintDown.Value);
		if (library.Current.Count > 1000) notice += Loc.T("over_1000_pieces_placing_will_take") + "\n";
		if (library.Current.Terrain != null)
			return notice + (IncludeTerrain(library.Current) ? Loc.T("blueprint.files.terrain") : Loc.T("blueprint.files.noTerrain"));
		return notice + Loc.T("blueprint.files.layout");
	}
}
