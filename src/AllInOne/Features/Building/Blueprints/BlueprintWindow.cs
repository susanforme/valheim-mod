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
	private static GUIStyle textStyle;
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
		if (reveal) scroll = new Vector2(0, Mathf.Max(0, library.Files.IndexOf(library.Selected) - 1) * 27);
	}

	private static void DrawLibrary()
	{
		float fit = Mathf.Min(1f, Mathf.Min(UiScale.Width / _rect.width, UiScale.Height / _rect.height));
		if (fit <= 0) return;
		_rect.x = Mathf.Clamp(_rect.x, 0, UiScale.Width / fit - _rect.width);
		_rect.y = Mathf.Clamp(_rect.y, 0, UiScale.Height / fit - _rect.height);
		var matrix = GUI.matrix;
		try
		{
			if (fit < 1) GUI.matrix = matrix * Matrix4x4.Scale(new Vector3(fit, fit, 1));
			_rect = GUI.Window(22102, _rect, DrawContents, Loc.T("blueprint.files.title"), GameplayWindows.WindowStyle);
			if (_rect.Contains(Event.current.mousePosition)) Input.ResetInputAxes();
		}
		finally { GUI.matrix = matrix; }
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
		float width = _rect.width - 28, bottom = _rect.height - 42;
		var label = GameplayWindows.LabelStyle;
		var desc = GameplayWindows.DescStyle;
		bool browse = edit == Edit.None && !PlanAuthority.Waiting;
		GUI.Label(new Rect(14, 25, width - 110, 24), Loc.T("blueprint.count", library.Files.Count), label);
		if (Button(new Rect(width - 86, 23, 100, 24), Loc.T("blueprint.files.refresh"), browse))
		{
			library.Refresh(preferredPath);
			SelectionChanged();
		}

		float height = bottom - 238;
		var viewport = new Rect(14, 54, width, height);
		if (library.Files.Count == 0)
			GUI.Label(viewport, Loc.T("blueprint.files.empty"), desc);
		else
		{
			scroll = GUI.BeginScrollView(viewport, scroll, new Rect(0, 0, width - 20, library.Files.Count * 27));
			int first = Mathf.Max(0, Mathf.FloorToInt(scroll.y / 27));
			for (int i = first; i < library.Files.Count && i * 27 < scroll.y + height; i++)
			{
				var file = library.Files[i];
				var row = new Rect(0, i * 27, width - 20, 25);
				var background = GUI.backgroundColor;
				if (file == library.Selected) GUI.backgroundColor = new Color(1f, .69f, .26f);
				string name = Path.GetFileNameWithoutExtension(file.Name);
				bool clicked = Button(row, name, browse);
				GUI.backgroundColor = background;
				if (clicked)
				{
					library.Select(file);
					SelectionChanged(reveal: false);
				}
			}
			GUI.EndScrollView();
		}

		float y = bottom - 178;
		var selected = library.Selected;
		if (selected != null)
		{
			GUI.Label(new Rect(14, y, width, 24), selected.Name, label);
			DrawManagement(y + 26, width, browse);
		}
		var bp = library.Current;
		if (bp != null && edit == Edit.None)
		{
			GUI.Label(new Rect(14, y + 60, width, 22),
				Loc.T("blueprint.files.summary", bp.Count, library.Extents.x, library.Extents.y, library.Extents.z), label);
			GUI.Label(new Rect(14, y + 86, width - 190, 25), Loc.T("blueprint.files.angle", _extraYaw), label);
			if (Button(new Rect(width - 166, y + 86, 86, 25), Loc.T("blueprint.files.left"), browse))
				_extraYaw = (_extraYaw + 270) % 360;
			if (Button(new Rect(width - 72, y + 86, 86, 25), Loc.T("blueprint.files.right"), browse))
				_extraYaw = (_extraYaw + 90) % 360;
		}

		string status = Status();
		GUI.Label(new Rect(14, bottom - 62, width, 60), status, desc);
		bool place = browse && bp != null && Fits(library.Extents) && Blueprint.CanPaste(PlanAuthority.Admin, false);
		if (Button(new Rect(14, bottom, width - 118, 28), Loc.T("place_here"), place))
			StartPaste(Player.m_localPlayer, _extraYaw);
		if (Button(new Rect(width - 96, bottom, 110, 28), Loc.T("close_2"))) CloseLibrary();
		GUI.DragWindow(new Rect(0, 0, _rect.width, 22));
	}

	private static void DrawManagement(float y, float width, bool browse)
	{
		var left = new Rect(14, y, width / 2 - 4, 26);
		var right = new Rect(18 + width / 2, y, width / 2 - 4, 26);
		if (library.Legacy)
			GUI.Label(new Rect(14, y, width, 26), Loc.T("blueprint.files.legacy"), GameplayWindows.DescStyle);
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
			var field = new Rect(14, y, width, 30);
			if (rename)
			{
				GUI.SetNextControlName(NameField);
				if (textStyle == null || textStyle.font != GameplayWindows.LabelStyle.font)
					textStyle = new GUIStyle(GUI.skin.textField) { font = GameplayWindows.LabelStyle.font, fontSize = 14 };
				newName = GUI.TextField(field, newName, 64, textStyle);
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
