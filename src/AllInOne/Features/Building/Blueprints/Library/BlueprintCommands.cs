using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Jotunn.Entities;
using Jotunn.Managers;

namespace PlanBuild.Blueprints;

internal class BlueprintCommands
{
	private class GetLocalListCommand : ConsoleCommand
	{
		public override string Name => "bp.local";

		public override string Help => Loc.T("BlueprintCommands.Get_the_list_of_your_local_blueprints");

		public override void Run(string[] args)
		{
			BlueprintSync.GetLocalBlueprints();
			Console.instance.Print(BlueprintManager.LocalBlueprints.ToString());
		}
	}

	private class DeleteBlueprintCommand : ConsoleCommand
	{
		public override string Name => "bp.remove";

		public override string Help => Loc.T("BlueprintCommands.blueprint_id_Delete_a_local_blueprint");

		public override void Run(string[] args)
		{
			if (args.Length != 1)
			{
				Console.instance.Print(Loc.T("BlueprintCommands.Usage") + Name + Loc.T("BlueprintCommands.blueprint_id_blueprint_id_ID_of_the"));
				return;
			}
			string text = args[0];
			if (BlueprintSync.RemoveLocalBlueprint(text))
			{
				Console.instance.Print(Loc.T("BlueprintCommands.Removed_blueprint") + text);
			}
		}
	}

	private class PushBlueprintCommand : ConsoleCommand
	{
		public override string Name => "bp.push";

		public override string Help => Loc.T("BlueprintCommands.blueprint_id_Upload_to_this_server");

		public override void Run(string[] args)
		{
			if (args.Length != 1)
			{
				Console.instance.Print(Loc.T("BlueprintCommands.Usage") + Name + Loc.T("BlueprintCommands.blueprint_id_blueprint_id_ID_of_the"));
				return;
			}
			string id = args[0];
			BlueprintSync.PushLocalBlueprint(id, delegate(bool success, string message)
			{
				Console.instance.Print((!success) ? (Loc.T("BlueprintCommands.Could_not_upload_blueprint") + message) : (Loc.T("BlueprintCommands.Blueprint") + id + Loc.T("BlueprintCommands.uploaded")));
			});
		}
	}

	private class GetServerListCommand : ConsoleCommand
	{
		public override string Name => "bp.server";

		public override string Help => Loc.T("BlueprintCommands.Get_the_list_of_the_current_connected");

		public override void Run(string[] args)
		{
			BlueprintSync.GetServerBlueprints(delegate(bool success, string message)
			{
				Console.instance.Print((!success) ? (Loc.T("BlueprintCommands.Could_not_get_server_list") + message) : BlueprintManager.ServerBlueprints.ToString());
			}, args.Length == 0);
		}
	}

	private class PullBlueprintCommand : ConsoleCommand
	{
		public override string Name => "bp.pull";

		public override string Help => Loc.T("BlueprintCommands.blueprint_id_Download_a_server_blueprint");

		public override void Run(string[] args)
		{
			if (args.Length != 1)
			{
				Console.instance.Print(Loc.T("BlueprintCommands.Usage") + Name + Loc.T("BlueprintCommands.blueprint_id_blueprint_id_ID_of_the_2"));
				return;
			}
			string id = args[0];
			BlueprintSync.GetServerBlueprints(delegate(bool success, string message)
			{
				if (!success)
				{
					Console.instance.Print(Loc.T("BlueprintCommands.Could_not_load_blueprint") + message);
				}
				else if (BlueprintSync.SaveServerBlueprint(id))
				{
					Console.instance.Print(Loc.T("BlueprintCommands.Loaded_blueprint") + id + Loc.T("BlueprintCommands.from_server"));
				}
			});
		}
	}

	private class ThumbnailBlueprintCommand : ConsoleCommand
	{
		public override string Name => "bp.thumbnail";

		public override string Help => Loc.T("BlueprintCommands.blueprint_id_rotation_Regenerate_a_local_or");

		public override void Run(string[] args)
		{
			if (args.Length < 1 || string.IsNullOrWhiteSpace(args[0]))
			{
				Console.instance.Print(Loc.T("BlueprintCommands.Usage") + Name + Loc.T("BlueprintCommands.blueprint_id_rotation_blueprint_id_ID_of"));
				return;
			}
			string text = args[0];
			if (!BlueprintManager.TryGetBlueprintByID(text, out var blueprint))
			{
				Console.instance.Print(Loc.T("BlueprintCommands.Blueprint") + text + Loc.T("BlueprintCommands.not_found"));
				return;
			}
			int additionalRotation = 0;
			if (args.Length > 1 && int.TryParse(args[1], out var result))
			{
				additionalRotation = result;
			}
			bool flag = BlueprintManager.TemporaryBlueprints.ContainsKey(text);
			bool flag2 = blueprint.CreateThumbnail(additionalRotation, !flag);
			BlueprintGUI.RefreshBlueprints(flag ? BlueprintLocation.Temporary : BlueprintLocation.Local);
			Console.instance.Print(flag2 ? (Loc.T("BlueprintCommands.Created_thumbnail_for") + text) : (Loc.T("BlueprintCommands.Could_not_create_thumbnail_for") + text));
		}

		public override List<string> CommandOptionList()
		{
			return BlueprintManager.LocalBlueprints.Keys.Concat(BlueprintManager.TemporaryBlueprints.Keys).ToList();
		}
	}

	private class MirrorBlueprintCommand : ConsoleCommand
	{
		public override string Name => "bp.mirror";

		public override string Help => Loc.T("BlueprintCommands.blueprint_id_Mirror_a_local_or_clipboard");

		public override void Run(string[] args)
		{
			if (args.Length != 1 || string.IsNullOrWhiteSpace(args[0]))
			{
				Console.instance.Print(Loc.T("BlueprintCommands.Usage") + Name + Loc.T("BlueprintCommands.blueprint_id_blueprint_id_ID_of_the_3"));
				return;
			}
			string text = args[0];
			if (!BlueprintManager.TryGetBlueprintByID(text, out var blueprint))
			{
				Console.instance.Print(Loc.T("BlueprintCommands.Blueprint") + text + Loc.T("BlueprintCommands.not_found"));
				return;
			}
			Blueprint blueprint2 = BlueprintManager.CreateMirroredCopy(blueprint);
			Console.instance.Print((blueprint2 != null) ? (Loc.T("BlueprintCommands.Created_mirrored_copy") + blueprint2.ID + " (" + blueprint2.Name + ")") : (Loc.T("BlueprintCommands.Could_not_create_a_mirrored_copy_of") + text));
		}

		public override List<string> CommandOptionList()
		{
			return BlueprintManager.LocalBlueprints.Keys.Concat(BlueprintManager.TemporaryBlueprints.Keys).ToList();
		}
	}

	private class ThumbnailAllCommand : ConsoleCommand
	{
		public override string Name => "bp.regenthumbnails";

		public override string Help => Loc.T("BlueprintCommands.Create_a_new_thumbnail_for_all_local");

		public override void Run(string[] args)
		{
			PlanningModule.Instance.StartCoroutine(RegenAll());
			static IEnumerator RegenAll()
			{
				foreach (Blueprint bp in BlueprintManager.LocalBlueprints.Values.ToList())
				{
					yield return null;
					bp.CreateThumbnail();
				}
				BlueprintGUI.RefreshBlueprints(BlueprintLocation.Local);
				Console.instance.Print(Loc.T("BlueprintCommands.Thumbnails_regenerated"));
			}
		}
	}

	private class UndoBlueprintCommand : ConsoleCommand
	{
		public override string Name => "bp.undo";

		public override string Help => Loc.T("BlueprintCommands.Undo_your_last_rune_action_build_delete");

		public override void Run(string[] args)
		{
			if (PlanAuthority.Rune) UndoManager.Instance.Undo(Config.BlueprintUndoQueueNameConfig.Value);
		}
	}

	private class RedoBlueprintCommand : ConsoleCommand
	{
		public override string Name => "bp.redo";

		public override string Help => Loc.T("BlueprintCommands.Redo_your_last_undone_rune_action_build");

		public override void Run(string[] args)
		{
			if (PlanAuthority.Rune) UndoManager.Instance.Redo(Config.BlueprintUndoQueueNameConfig.Value);
		}
	}

	private class ClearClipboardCommand : ConsoleCommand
	{
		public override string Name => "bp.clearclipboard";

		public override string Help => Loc.T("BlueprintCommands.Clear_the_clipboard_category_of_all_saved");

		public override void Run(string[] args)
		{
			bool flag = BlueprintManager.ClearClipboard();
			Console.instance.Print(flag ? Loc.T("BlueprintCommands.Clipboard_cleared") : Loc.T("BlueprintCommands.Clipboard_is_empty"));
		}
	}

	public static void Init()
	{
		if (!GUIManager.IsHeadless())
		{
			CommandManager.Instance.AddConsoleCommand(new GetLocalListCommand());
			CommandManager.Instance.AddConsoleCommand(new DeleteBlueprintCommand());
			CommandManager.Instance.AddConsoleCommand(new PushBlueprintCommand());
			CommandManager.Instance.AddConsoleCommand(new GetServerListCommand());
			CommandManager.Instance.AddConsoleCommand(new PullBlueprintCommand());
			CommandManager.Instance.AddConsoleCommand(new ThumbnailBlueprintCommand());
			CommandManager.Instance.AddConsoleCommand(new ThumbnailAllCommand());
			CommandManager.Instance.AddConsoleCommand(new MirrorBlueprintCommand());
			CommandManager.Instance.AddConsoleCommand(new UndoBlueprintCommand());
			CommandManager.Instance.AddConsoleCommand(new RedoBlueprintCommand());
			CommandManager.Instance.AddConsoleCommand(new ClearClipboardCommand());
		}
	}
}
