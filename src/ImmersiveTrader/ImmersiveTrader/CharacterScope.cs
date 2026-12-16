using System;
using System.Collections.Generic;
using System.Linq;
using HypnoCode;

namespace ImmersiveTrader;

internal static class CharacterScope
{
	private const string MarkerKey = "IT_scope";

	private const string TallyPrefix = "IT_tally_";

	private static ZNet? _toldFor;

	private static string _toldTag = string.Empty;

	private static bool _toldKeeps = true;

	private static Player? _ensuredFor;

	private static string _ensuredTag = string.Empty;

	internal static bool OldWays
	{
		get
		{
			string tag;
			bool keeps;
			return State(out tag, out keeps) == WorldScopeRules.Knowledge.Old;
		}
	}

	internal static bool TakesOld
	{
		get
		{
			WorldScopeRules.Knowledge knowledge = State(out string _, out bool keeps);
			if (knowledge != WorldScopeRules.Knowledge.Old)
			{
				return (knowledge == WorldScopeRules.Knowledge.Known) & keeps;
			}
			return true;
		}
	}

	internal static void Told(string tag, string kind)
	{
		_toldFor = ZNet.instance;
		_toldTag = (WorldTag.IsTag(tag) ? tag : string.Empty);
		_toldKeeps = kind != "new";
		if (_toldTag.Length > 0)
		{
			WorldTag.SetClient(_toldTag);
		}
	}

	internal static WorldScopeRules.Knowledge State(out string tag, out bool keeps)
	{
		tag = string.Empty;
		keeps = true;
		ZNet instance = ZNet.instance;
		if (instance == null)
		{
			return WorldScopeRules.Knowledge.Unknown;
		}
		if (instance.IsServer())
		{
			string text = WorldScope.Own();
			if (text == null)
			{
				return WorldScopeRules.Knowledge.Unknown;
			}
			tag = text;
			keeps = WorldScope.Keeps();
			return WorldScopeRules.Knowledge.Known;
		}
		if (_toldFor != instance)
		{
			return WorldScopeRules.Knowledge.Unknown;
		}
		if (_toldTag.Length == 0)
		{
			return WorldScopeRules.Knowledge.Old;
		}
		tag = _toldTag;
		keeps = _toldKeeps;
		return WorldScopeRules.Knowledge.Known;
	}

	internal static string ReportedFor()
	{
		if (State(out string tag, out bool _) != WorldScopeRules.Knowledge.Known)
		{
			return string.Empty;
		}
		return tag;
	}

	internal static void Ensure(Player player)
	{
		if (player == null || player != Player.m_localPlayer || State(out string tag, out bool keeps) != WorldScopeRules.Knowledge.Known || ((object)_ensuredFor == player && _ensuredTag == tag))
		{
			return;
		}
		try
		{
			string key = WorldScopeRules.Scoped("IT_scope", tag);
			if (!player.m_customData.ContainsKey(key))
			{
				int num = 0;
				if (keeps)
				{
					foreach (KeyValuePair<string, string> item in player.m_customData.Where((KeyValuePair<string, string> p) => p.Key.StartsWith("IT_tally_", StringComparison.Ordinal) && WorldScopeRules.IsOld(p.Key)).ToList())
					{
						player.m_customData[WorldScopeRules.Scoped(item.Key, tag)] = item.Value;
						num++;
					}
					foreach (string item2 in ProgressionGate.HeldBeforeWorlds(player))
					{
						string name = WorldScopeRules.Scoped(item2, tag);
						if (!player.HaveUniqueKey(name))
						{
							player.AddUniqueKey(name);
							num++;
						}
					}
				}
				player.m_customData[key] = (keeps ? "kept" : "new");
				Plugin.Log.LogInfo(keeps ? $"World {tag}: it was there before, the character starts with what it held ({num} record(s) copied) and counts apart from now on." : ("World " + tag + ": a new world, the character starts from nothing here (finished contracts and shipments, boss keys, access to traders)."));
			}
			_ensuredFor = player;
			_ensuredTag = tag;
		}
		catch (Exception ex)
		{
			LogLimit.Warn(Plugin.Log, "characterscope", "The character's records of this world were not set up: " + ex.Message);
		}
	}

	private static string? KeyNow(Player player, string key)
	{
		Ensure(player);
		string tag;
		bool keeps;
		return WorldScopeRules.KeyToUse(State(out tag, out keeps), key, tag);
	}

	internal static bool TryData(Player player, string key, out string value)
	{
		value = string.Empty;
		if (player == null)
		{
			return false;
		}
		string text = KeyNow(player, key);
		if (text != null)
		{
			return player.m_customData.TryGetValue(text, out value);
		}
		return false;
	}

	internal static void SetData(Player player, string key, string value)
	{
		if (!(player == null))
		{
			player.m_customData[KeyNow(player, key) ?? key] = value;
		}
	}

	internal static bool HasUnique(Player player, string key)
	{
		if (player == null)
		{
			return false;
		}
		string text = KeyNow(player, key);
		if (text != null)
		{
			return player.HaveUniqueKey(text);
		}
		return false;
	}

	internal static void AddUnique(Player player, string key)
	{
		if (!(player == null))
		{
			string name = KeyNow(player, key) ?? key;
			if (!player.HaveUniqueKey(name))
			{
				player.AddUniqueKey(name);
			}
		}
	}

	internal static void RemoveUnique(Player player, string key)
	{
		if (!(player == null))
		{
			player.RemoveUniqueKey(KeyNow(player, key) ?? key);
		}
	}
}
