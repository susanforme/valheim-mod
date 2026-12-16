using System;
using System.Collections.Generic;
using System.Linq;
using HypnoCode;

namespace ImmersiveTrader;

internal static class StateBackup
{
	private const string Mod = "ImmersiveTrader";

	internal static List<string> Handle(string command, string backupName, bool confirm)
	{
		try
		{
			string text = StateFile.Folder("ImmersiveTrader");
			switch (command)
			{
			case "backup":
			{
				string arg = StateFile.Snapshot(text, "manual", out var count2);
				return new List<string> { $"ImmersiveTrader: {count2} state files copied to {text}\\backups\\{arg}. 'it backup list' shows all copies." };
			}
			case "list":
			{
				List<KeyValuePair<string, string>> list2 = StateFile.Backups(text);
				List<string> list3 = new List<string> { $"ImmersiveTrader: {list2.Count} copies in {text}\\backups (newest first):" };
				list3.AddRange(list2.Select((KeyValuePair<string, string> b) => "  " + b.Key + "  (" + b.Value + ")"));
				if (list2.Count == 0)
				{
					list3.Add("  (none yet: one is made every day the server runs, or now with 'it backup')");
				}
				return list3;
			}
			case "restore":
			{
				if (string.IsNullOrEmpty(backupName))
				{
					return new List<string> { "Usage: it restore <copy name>   (names: 'it backup list')" };
				}
				if (!StateFile.Backups(text).Any((KeyValuePair<string, string> b) => b.Key == backupName))
				{
					return new List<string> { "ImmersiveTrader: there is no copy '" + backupName + "'. 'it backup list' shows the names." };
				}
				if (!confirm)
				{
					return new List<string>
					{
						"ImmersiveTrader: 'it restore " + backupName + " confirm' would put back every player's reputation, purchase and dungeon cooldowns, boss progression, Trusted gifts, open orders and other trader progress (configuration stays unchanged) as they were in that copy.",
						"  The current state is copied first (pre-restore-...), so it can be undone with another restore.",
						"  Careful: contract scrolls and shipments taken after that copy are not known in it and are taken out of the players' backpacks.",
						"  Players who are online should reconnect afterwards to see their restored reputation."
					};
				}
				string text2 = StateFile.Snapshot(text, "pre-restore", out var _);
				int num = StateFile.RestoreFrom(text, backupName);
				if (num < 0)
				{
					return new List<string> { "ImmersiveTrader: the copy '" + backupName + "' could not be read." };
				}
				WorldStore.ReloadModules();
				Plugin.Log.LogWarning($"State restored from backup '{backupName}' ({num} files); the state before it was copied to '{text2}'.");
				List<string> list4 = new List<string>();
				list4.Add($"ImmersiveTrader: {num} state files restored from '{backupName}' and loaded again. The state before the restore is in '{text2}' (to undo: it restore {text2}).");
				list4.Add("  Players who are online should reconnect to see their restored reputation.");
				return list4;
			}
			case "world":
				return string.IsNullOrEmpty(backupName) ? new List<string> { "Usage: it check world <id>   (the ids and how much each holds: it check state)" } : new List<string> { MultiplayerPlayerState.UseWorldId(backupName) };
			case "state":
			{
				List<string> list = new List<string>();
				list.Add("ImmersiveTrader " + Plugin.ModVersion + " state on this " + ((ZNet.instance != null && ZNet.instance.IsDedicated()) ? "dedicated server" : "host") + ":");
				list.AddRange(StateFile.Describe("ImmersiveTrader"));
				list.AddRange(TraderReputation.DescribeState());
				list.AddRange(PassportService.Describe());
				return list;
			}
			default:
				return new List<string> { "Usage: it backup | it backup list | it restore <copy name> | it check state" };
			}
		}
		catch (Exception ex)
		{
			Plugin.Log.LogError($"State backup command failed: {ex}");
			return new List<string> { "ImmersiveTrader: the backup command failed (" + ex.Message + ")." };
		}
	}
}
