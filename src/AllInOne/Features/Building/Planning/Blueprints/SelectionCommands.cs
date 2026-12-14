using System.Collections.Generic;
using System.Linq;
using Jotunn.Entities;
using Jotunn.Managers;

namespace PlanBuild.Blueprints;

internal class SelectionCommands
{
	private class SelectionGUICommand : ConsoleCommand
	{
		public override string Name => "selection.gui";

		public override string Help => Loc.T("SelectionCommands.Show_the_selection_GUI");

		public override void Run(string[] args)
		{
			if (CheckSelection())
			{
				if (Console.IsVisible())
				{
					Console.instance.m_chatWindow.gameObject.SetActive(value: false);
				}
				SelectionGUI.Instance.Show();
			}
		}
	}

	private class ClearSelectionCommand : ConsoleCommand
	{
		public override string Name => "selection.clear";

		public override string Help => Loc.T("SelectionCommands.Clear_the_current_selection");

		public override void Run(string[] args)
		{
			if (CheckSelection())
			{
				Selection.Instance.Clear();
			}
		}
	}

	private class CopySelectionCommand : ConsoleCommand
	{
		public override string Name => "selection.copy";

		public override string Help => Loc.T("SelectionCommands.Copy_the_current_selection_as_a_temporary");

		public override void Run(string[] args)
		{
			if (CheckSelection())
			{
				SelectionTools.Copy(Selection.Instance, args.Contains("saveCurrentSnapPoints"), args.Contains("keepMarkers"));
				Selection.Instance.Clear();
			}
		}

		public override List<string> CommandOptionList()
		{
			return new List<string> { "saveCurrentSnapPoints", "keepMarkers" };
		}
	}

	private class CutSelectionCommand : ConsoleCommand
	{
		public override string Name => "selection.cut";

		public override string Help => Loc.T("SelectionCommands.Cut_out_the_current_selection_as_a");

		public override void Run(string[] args)
		{
			if (CheckSelection())
			{
				if (!PlanAuthority.Admin)
				{
					Console.instance.Print(Localization.instance.Localize("$msg_select_cut_disabled"));
					return;
				}
				SelectionTools.Cut(Selection.Instance, args.Contains("saveCurrentSnapPoints"), args.Contains("keepMarkers"));
			}
		}

		public override List<string> CommandOptionList()
		{
			return new List<string> { "saveCurrentSnapPoints", "keepMarkers" };
		}
	}

	private class SaveSelectionCommand : ConsoleCommand
	{
		public override string Name => "selection.save";

		public override string Help => Loc.T("SelectionCommands.Save_the_current_selection_as_a_blueprint");

		public override void Run(string[] args)
		{
			if (CheckSelection())
			{
				SelectionTools.SaveWithGUI(Selection.Instance, args.Contains("saveCurrentSnapPoints"), args.Contains("keepMarkers"));
			}
		}

		public override List<string> CommandOptionList()
		{
			return new List<string> { "saveCurrentSnapPoints", "keepMarkers" };
		}
	}

	private class DeleteSelectionCommand : ConsoleCommand
	{
		public override string Name => "selection.delete";

		public override string Help => Loc.T("SelectionCommands.Delete_all_prefabs_in_the_current_selection");

		public override void Run(string[] args)
		{
			if (CheckSelection())
			{
				if (!PlanAuthority.Admin)
				{
					Console.instance.Print(Localization.instance.Localize("$msg_select_delete_disabled"));
					return;
				}
				SelectionTools.Delete(Selection.Instance);
			}
		}
	}

	private const string SnapPointsParam = "saveCurrentSnapPoints";

	private const string MarkersParam = "keepMarkers";

	public static void Init()
	{
		if (!GUIManager.IsHeadless())
		{
			CommandManager.Instance.AddConsoleCommand(new SelectionGUICommand());
			CommandManager.Instance.AddConsoleCommand(new ClearSelectionCommand());
			CommandManager.Instance.AddConsoleCommand(new CopySelectionCommand());
			CommandManager.Instance.AddConsoleCommand(new CutSelectionCommand());
			CommandManager.Instance.AddConsoleCommand(new SaveSelectionCommand());
			CommandManager.Instance.AddConsoleCommand(new DeleteSelectionCommand());
		}
	}

	public static bool CheckSelection()
	{
		if (!Player.m_localPlayer || !Player.m_localPlayer.InPlaceMode())
		{
			Console.instance.Print(Localization.instance.Localize("$msg_blueprint_select_inactive"));
			return false;
		}
		if (!Selection.Instance.Any())
		{
			Console.instance.Print(Localization.instance.Localize("$msg_blueprint_select_empty"));
			return false;
		}
		return true;
	}
}
