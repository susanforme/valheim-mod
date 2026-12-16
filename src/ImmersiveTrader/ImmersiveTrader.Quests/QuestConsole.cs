using System.Linq;
using ImmersiveTrader.Quests.StoneBeasts;
using ImmersiveTrader.Quests.Wyrm;

namespace ImmersiveTrader.Quests;

internal static class QuestConsole
{
	internal const string Help = "it quest … (it quest) | it spawn quest [1-10] | it spawn bilewyrm [air] | it spawn seadragon | it spawn stag|greyling [1-10] | it encounter";

	internal static bool Handle(string[] args, Terminal context)
	{
		if (args.Length == 0)
		{
			return false;
		}
		if (args[0] == "quest")
		{
			if (args.Length == 1 || args[1] == "list")
			{
				context.AddString("The list of the quests: it list quest");
				return true;
			}
			QuestCommand.Run(args.Skip(1).ToArray(), context);
			return true;
		}
		if (!WyrmCreatures.Command(args, context) && !StoneCommand.Run(args, context))
		{
			return QuestSpawn.Command(args, context);
		}
		return true;
	}
}
