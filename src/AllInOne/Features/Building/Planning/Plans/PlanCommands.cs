using System.Collections.Generic;
using HarmonyLib;
using Jotunn.Entities;
using Jotunn.Managers;
using UnityEngine;

namespace PlanBuild.Plans;

internal class PlanCommands
{
	private class PrintBlacklistCommand : ConsoleCommand
	{
		public override string Name => "plan.blacklist.print";

		public override string Help => Loc.T("PlanCommands.Print_the_server_plan_blacklist");

		public override void Run(string[] args)
		{
			if ((bool)ZNet.instance)
			{
				if (!PlanAuthority.Admin)
				{
					Console.instance.Print(Loc.T("PlanCommands.Administrator_privileges_required"));
				}
				else
				{
					Console.instance.Print(PlanBlacklist.GetNames().Join() ?? "");
				}
			}
		}
	}

	private class AddBlacklistCommand : ConsoleCommand
	{
		public override string Name => "plan.blacklist.add";

		public override string Help => Loc.T("PlanCommands.prefab_name_Add_to_the_server_plan");

		public override void Run(string[] args)
		{
			if (!ZNet.instance)
			{
				return;
			}
			if (!PlanAuthority.Admin)
			{
				Console.instance.Print(Loc.T("PlanCommands.Administrator_privileges_required"));
				return;
			}
			if (args.Length != 1 || string.IsNullOrWhiteSpace(args[0]))
			{
				Console.instance.Print(Loc.T("PlanCommands.Usage") + Name + " [prefab_name]");
				return;
			}
			string text = args[0].Trim();
			GameObject prefab = PrefabManager.Instance.GetPrefab(text);
			if (!prefab)
			{
				Console.instance.Print(Loc.T("PlanCommands.Prefab") + text + Loc.T("PlanCommands.does_not_exist"));
			}
			else if (!prefab.GetComponent<Piece>())
			{
				Console.instance.Print(Loc.T("PlanCommands.Prefab") + text + Loc.T("PlanCommands.has_no_piece_component"));
			}
			else
			{
				PlanBlacklist.Add(text);
			}
		}

		public override List<string> CommandOptionList()
		{
			return ZNetScene.instance.GetPrefabNames();
		}
	}

	private class RemoveBlacklistCommand : ConsoleCommand
	{
		public override string Name => "plan.blacklist.remove";

		public override string Help => Loc.T("PlanCommands.prefab_name_Remove_from_the_server_plan");

		public override void Run(string[] args)
		{
			if ((bool)ZNet.instance)
			{
				if (!PlanAuthority.Admin)
				{
					Console.instance.Print(Loc.T("PlanCommands.Administrator_privileges_required"));
					return;
				}
				if (args.Length != 1 || string.IsNullOrWhiteSpace(args[0]))
				{
					Console.instance.Print(Loc.T("PlanCommands.Usage") + Name + " [prefab_name]");
					return;
				}
				string prefabName = args[0].Trim();
				PlanBlacklist.Remove(prefabName);
			}
		}

		public override List<string> CommandOptionList()
		{
			return PlanBlacklist.GetNames();
		}
	}

	public static void Init()
	{
		CommandManager.Instance.AddConsoleCommand(new PrintBlacklistCommand());
		CommandManager.Instance.AddConsoleCommand(new AddBlacklistCommand());
		CommandManager.Instance.AddConsoleCommand(new RemoveBlacklistCommand());
	}
}
