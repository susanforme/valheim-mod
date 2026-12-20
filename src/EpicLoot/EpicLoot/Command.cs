using System.Collections.Generic;
using System.Linq;

namespace EpicLoot;

public class Command : Terminal.ConsoleCommand
{
	public delegate List<string> CommandOptions(string[] strArray);

	private readonly CommandOptions options;

	public readonly bool hideFromHelp;

	public Command(string command, string description, Terminal.ConsoleEvent action, CommandOptions options = null, bool hideFromHelp = false, params string[] alternates)
		: base(command, description, action, isCheat: true, isNetwork: false, onlyServer: false, isSecret: false, allowInDevBuild: false, hideBehindDevCommands: false, null, options != null)
	{
		Command command2 = this;
		this.options = options;
		this.hideFromHelp = hideFromHelp;
		if (options != null)
		{
			base.m_tabOptionsFetcher = () => command2.GetTabOptions(new string[2]
			{
				command,
				string.Empty
			}, 1);
		}
		for (int num = 0; num < alternates.Length; num++)
		{
			new Command(alternates[num], description, action, options, true);
		}
		TerminalManager._commands[command] = this;
	}

	public List<string> GetTabOptions(string[] tokens, int argIndex)
	{
		if (options == null || argIndex < 1 || argIndex >= tokens.Length)
		{
			return new List<string>();
		}
		string[] strArray = ((argIndex == tokens.Length - 1) ? tokens : tokens.Take(argIndex + 1).ToArray());
		return options(strArray) ?? new List<string>();
	}
}
