using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using HypnoCode;

namespace ImmersiveTrader;

internal static class MultiplayerPlayerState
{
	private static string? _canonicalFor;

	private static string? _canonical;

	private static HashSet<string>? _lineage;

	private static string? _lineageFor;

	internal static long PlayerId(Player player)
	{
		return player.GetPlayerID();
	}

	internal static string WorldId()
	{
		string text = RawWorldId();
		ZNet instance = ZNet.instance;
		if (instance == null || !instance.IsServer())
		{
			return text;
		}
		if (!WorldStore.Ready())
		{
			return text;
		}
		if (_canonicalFor == text && _canonical != null)
		{
			return _canonical;
		}
		string text2 = text;
		try
		{
			string path = StateFile.PathOf("ImmersiveTrader", "ImmersiveTrader-world.txt");
			string worldName = instance.GetWorldName();
			string text3 = null;
			string[] array = StateFile.ReadLines(path);
			foreach (string text4 in array)
			{
				int num = text4.IndexOf('\t');
				if (num > 0 && text4.Substring(0, num) == worldName)
				{
					text3 = text4.Substring(num + 1);
				}
			}
			Dictionary<string, int> dictionary = ((text3 == null || text3 != text) ? WorldCountsInState() : new Dictionary<string, int>());
			text2 = WorldIdChoice.Choose(text, text3, dictionary, out string how);
			if (text3 == null && !dictionary.ContainsKey(text))
			{
				TraderReputation.MarkNewWorld(text, worldName);
			}
			if (text3 == null || text2 != text3)
			{
				StateFile.Append(path, worldName + "\t" + text2);
			}
			if (how == "corrected")
			{
				dictionary.TryGetValue(text, out var value);
				Plugin.Log.LogWarning($"World '{worldName}': the remembered id {text3} holds no reputation entry, the current uid {text} holds {value}. The remembered id was wrong: the state is read under {text} again.");
			}
			if (text2 != text)
			{
				WorldCheck.StateNote("World '" + worldName + "' has a new uid (" + text + "); the players' state is kept under the old one (" + text2 + "), as it is meant to be: a copied or re-created world keeps its reputation.");
			}
			else
			{
				WorldCheck.StateNote("World '" + worldName + "': uid " + text + "; the players' state is kept under it (" + how + ").");
			}
		}
		catch (Exception ex)
		{
			Plugin.Log.LogWarning("World identity not remembered: " + ex.Message);
			text2 = text;
		}
		_canonicalFor = text;
		_canonical = text2;
		return text2;
	}

	private static Dictionary<string, int> WorldCountsInState()
	{
		return TraderReputation.WorldCounts();
	}

	internal static IReadOnlyCollection<string> LineageIds()
	{
		string text = WorldId();
		ZNet instance = ZNet.instance;
		if (instance == null || !instance.IsServer())
		{
			return new string[1] { text };
		}
		bool flag = WorldStore.Ready();
		if (flag && _lineage != null && _lineageFor == text)
		{
			return _lineage;
		}
		HashSet<string> hashSet = new HashSet<string> { text };
		try
		{
			hashSet.Add(RawWorldId());
			string path = StateFile.PathOf("ImmersiveTrader", "ImmersiveTrader-world.txt");
			string worldName = instance.GetWorldName();
			string[] array = StateFile.ReadLines(path);
			foreach (string text2 in array)
			{
				int num = text2.IndexOf('\t');
				if (num > 0 && text2.Substring(0, num) == worldName && num + 1 < text2.Length)
				{
					hashSet.Add(text2.Substring(num + 1));
				}
			}
		}
		catch (Exception ex)
		{
			Plugin.Log.LogWarning("World ids not listed: " + ex.Message);
		}
		if (flag)
		{
			_lineage = hashSet;
			_lineageFor = text;
		}
		return hashSet;
	}

	internal static string? PeekWorldId()
	{
		return _canonical;
	}

	internal static void ForgetWorldIds()
	{
		_canonicalFor = null;
		_canonical = null;
		_lineage = null;
		_lineageFor = null;
	}

	internal static Dictionary<string, int> WorldIdsInState()
	{
		return WorldCountsInState();
	}

	internal static string UseWorldId(string id)
	{
		ZNet instance = ZNet.instance;
		if (instance == null || !instance.IsServer())
		{
			return "Only the server keeps the players' state.";
		}
		id = id.Trim();
		string text = RawWorldId();
		Dictionary<string, int> dictionary = WorldCountsInState();
		dictionary.TryGetValue(id, out var value);
		if (id != text && value == 0)
		{
			return "No entries are kept under the id " + id + ": it is not one of the ids of the state file (" + string.Join(", ", dictionary.Select((KeyValuePair<string, int> p) => p.Key + "=" + p.Value)) + ") and not this world's uid (" + text + ").";
		}
		string worldName = instance.GetWorldName();
		StateFile.Append(StateFile.PathOf("ImmersiveTrader", "ImmersiveTrader-world.txt"), worldName + "\t" + id);
		_canonicalFor = null;
		_canonical = null;
		Plugin.Log.LogWarning($"World '{worldName}': an administrator set the id of the players' state to {id} ({value} reputation entries).");
		return $"The players' state of world '{worldName}' is read under the id {id} from now on ({value} reputation entries). Players see it after their next login.";
	}

	internal static string DescribeWorldId()
	{
		try
		{
			string text = RawWorldId();
			string text2 = WorldId();
			return (text == text2) ? ("uid " + text) : ("uid " + text + ", state kept under the earlier uid " + text2);
		}
		catch (Exception ex)
		{
			return "unknown (" + ex.Message + ")";
		}
	}

	internal static string RawWorldIdOrThrow()
	{
		return RawWorldId();
	}

	private static string RawWorldId()
	{
		ZNet zNet = ZNet.instance ?? throw new InvalidOperationException("World is not loaded.");
		string[] array = new string[2] { "GetWorldUID", "GetWorldName" };
		foreach (string text in array)
		{
			MethodInfo method = zNet.GetType().GetMethod(text, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			if (method == null || method.GetParameters().Length != 0)
			{
				continue;
			}
			try
			{
				string text2 = method.Invoke(zNet, null)?.ToString();
				if (!string.IsNullOrEmpty(text2))
				{
					return text2;
				}
			}
			catch (Exception ex)
			{
				Plugin.Log.LogWarning("World identity method " + text + " failed: " + ex.Message);
			}
		}
		throw new InvalidOperationException("Cannot identify current world.");
	}

	internal static string Key(Player player, params string[] parts)
	{
		return Key(PlayerId(player), parts);
	}

	internal static string Key(long playerId, params string[] parts)
	{
		return KeyIn(WorldId(), playerId, parts);
	}

	internal static string KeyIn(string worldId, long playerId, params string[] parts)
	{
		string s = worldId + "|" + playerId + "|" + string.Join("|", parts);
		return Convert.ToBase64String(Encoding.UTF8.GetBytes(s));
	}
}
