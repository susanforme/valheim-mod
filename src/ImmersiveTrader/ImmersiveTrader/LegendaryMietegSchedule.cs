using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Linq;
using HypnoCode;
using UnityEngine;

namespace ImmersiveTrader;

internal static class LegendaryMietegSchedule
{
	internal sealed class State
	{
		public string Site = string.Empty;

		public Vector3 Position;

		public long StartDay;

		public long EndDay;
	}

	internal const string SitePrefix = "ImmersiveTrader_MietegSite_";

	internal const float InteractionRadius = 25f;

	private static State? _server;

	private static State? _client;

	private static bool _loaded;

	private static float _nextTick;

	private static float _nextRequest;

	private static readonly System.Random Rng = new System.Random();

	private static Minimap.PinData? _pin;

	private static ZNet? _session;

	private static string _pinSite = string.Empty;

	private static string FilePath => StateFile.PathOf("ImmersiveTrader", "ImmersiveTrader-mieteg.txt");

	internal static State? Current
	{
		get
		{
			if (!MultiplayerNetwork.IsServerAuthority)
			{
				return _client;
			}
			return _server;
		}
	}

	internal static long CurrentDay()
	{
		if (ZNet.instance == null)
		{
			return 0L;
		}
		double num = ((EnvMan.instance != null && EnvMan.instance.m_dayLengthSec > 0) ? ((double)EnvMan.instance.m_dayLengthSec) : 1800.0);
		return (long)Math.Floor(ZNet.instance.GetTimeSeconds() / num);
	}

	internal static bool TryGetActive([NotNullWhen(true)] out State? state)
	{
		state = Current;
		if (state == null)
		{
			return false;
		}
		long num = CurrentDay();
		if (num >= state.StartDay)
		{
			return num < state.EndDay;
		}
		return false;
	}

	internal static bool IsActiveNear(Vector3 point, float radius)
	{
		if (!TryGetActive(out State state))
		{
			return false;
		}
		Vector3 vector = point - state.Position;
		vector.y = 0f;
		return vector.sqrMagnitude <= radius * radius;
	}

	internal static void Tick()
	{
		if (!(ZNet.instance == null) && !(Time.time < _nextTick))
		{
			_nextTick = Time.time + 5f;
			if (_session != ZNet.instance)
			{
				Reset();
				_session = ZNet.instance;
			}
			if (MultiplayerNetwork.IsServerAuthority)
			{
				ServerTick();
			}
			else
			{
				ClientTick();
			}
			UpdateDiscoveryPin();
		}
	}

	private static void ServerTick()
	{
		if (ZoneSystem.instance == null || EnvMan.instance == null)
		{
			return;
		}
		LoadServer();
		if (GeneratedSites().Any())
		{
			long num = CurrentDay();
			if (_server == null || num < _server.StartDay || num >= _server.EndDay || !SiteExists(_server.Site))
			{
				Relocate(num, _server?.Site);
			}
		}
	}

	internal static bool Relocate(long startDay, string? exclude)
	{
		List<KeyValuePair<string, Vector3>> list = GeneratedSites().ToList();
		if (list.Count == 0)
		{
			if (_server != null)
			{
				Plugin.Log.LogWarning("Legendary Mieteg: no generated Mieteg sites in this world.");
			}
			_server = null;
			return false;
		}
		List<KeyValuePair<string, Vector3>> list2 = list.Where((KeyValuePair<string, Vector3> x) => x.Key != exclude).ToList();
		if (list2.Count == 0)
		{
			list2 = list;
		}
		KeyValuePair<string, Vector3> keyValuePair = list2[Rng.Next(list2.Count)];
		int num = Math.Max(1, Plugin.MietegActiveWorldDays.Value);
		_server = new State
		{
			Site = keyValuePair.Key,
			Position = keyValuePair.Value,
			StartDay = startDay,
			EndDay = startDay + num
		};
		PersistServer();
		Plugin.Log.LogInfo($"Legendary Mieteg moved to {_server.Site} at {_server.Position.x:0},{_server.Position.z:0} " + $"for days {_server.StartDay}-{_server.EndDay - 1} ({list.Count} sites, chance per site {100f / (float)Math.Max(1, list2.Count):0.#}%).");
		MultiplayerNetwork.BroadcastMietegState(_server);
		return true;
	}

	internal static IEnumerable<KeyValuePair<string, Vector3>> GeneratedSites()
	{
		if (ZoneSystem.instance == null)
		{
			yield break;
		}
		foreach (ZoneSystem.LocationInstance value in ZoneSystem.instance.m_locationInstances.Values)
		{
			string text = value.m_location?.m_prefabName ?? string.Empty;
			if (text.StartsWith("ImmersiveTrader_MietegSite_", StringComparison.Ordinal))
			{
				yield return new KeyValuePair<string, Vector3>(text, value.m_position);
			}
		}
	}

	private static bool SiteExists(string site)
	{
		return GeneratedSites().Any((KeyValuePair<string, Vector3> x) => x.Key == site);
	}

	private static void LoadServer()
	{
		if (_loaded)
		{
			return;
		}
		string[] array = StateFile.ReadLines(FilePath);
		_loaded = true;
		if (array.Length == 0) return;
		List<string> list = WorldScope.ReadIds().ToList();
		int num = int.MaxValue;
		for (int i = 0; i < array.Length; i++)
		{
			string[] array2 = array[i].Split('\t');
			int num2 = ((array2.Length == 6) ? list.IndexOf(array2[0]) : (-1));
			if (num2 >= 0 && num2 <= num && float.TryParse(array2[2], NumberStyles.Float, CultureInfo.InvariantCulture, out var result) && float.TryParse(array2[3], NumberStyles.Float, CultureInfo.InvariantCulture, out var result2) && long.TryParse(array2[4], NumberStyles.Integer, CultureInfo.InvariantCulture, out var result3) && long.TryParse(array2[5], NumberStyles.Integer, CultureInfo.InvariantCulture, out var result4))
			{
				num = num2;
				_server = new State
				{
					Site = array2[1],
					Position = new Vector3(result, 0f, result2),
					StartDay = result3,
					EndDay = result4
				};
			}
		}
	}

	private static void PersistServer()
	{
		if (_server != null)
		{
			StateFile.Append(FilePath, string.Join("\t", WorldScope.Id(), _server.Site,
				_server.Position.x.ToString("R", CultureInfo.InvariantCulture),
				_server.Position.z.ToString("R", CultureInfo.InvariantCulture),
				_server.StartDay.ToString(CultureInfo.InvariantCulture),
				_server.EndDay.ToString(CultureInfo.InvariantCulture)));
		}
	}

	internal static State? ServerState()
	{
		LoadServer();
		return _server;
	}

	internal static void Reset()
	{
		_server = null;
		_client = null;
		_loaded = false;
		_nextRequest = 0f;
		RemovePin();
	}

	private static void ClientTick()
	{
		if ((_client == null || CurrentDay() >= _client.EndDay) && !(Time.time < _nextRequest) && !(Player.m_localPlayer == null))
		{
			_nextRequest = Time.time + 30f;
			MultiplayerNetwork.RequestMietegState();
		}
	}

	internal static void ApplyClientState(State? state)
	{
		_client = state;
		_nextRequest = Time.time + 30f;
		if (state != null)
		{
			Plugin.Log.LogDebug($"Legendary Mieteg state: {state.Site} days {state.StartDay}-{state.EndDay - 1}.");
		}
	}

	private static void UpdateDiscoveryPin()
	{
		if (Minimap.instance == null || Player.m_localPlayer == null)
		{
			return;
		}
		if (!TryGetActive(out State state))
		{
			RemovePin();
		}
		else if (_pin == null || !(_pinSite == state.Site))
		{
			RemovePin();
			Vector3 vector = Player.m_localPlayer.transform.position - state.Position;
			vector.y = 0f;
			if (!(vector.magnitude > Plugin.MietegRevealDistance.Value))
			{
				_pin = Minimap.instance.AddPin(state.Position, Minimap.PinType.Icon3, Tr.T("Legendary Mieteg"), save: false, isChecked: false, 0L);
				_pinSite = state.Site;
				Player.m_localPlayer.Message(MessageHud.MessageType.Center, Tr.T("You sense Legendary Mieteg nearby..."));
			}
		}
	}

	private static void RemovePin()
	{
		if (_pin != null && Minimap.instance != null)
		{
			Minimap.instance.RemovePin(_pin);
		}
		_pin = null;
		_pinSite = string.Empty;
	}

	internal static void Write(ZPackage package, State? state)
	{
		package.Write(state != null);
		if (state != null)
		{
			package.Write(state.Site);
			package.Write(state.Position);
			package.Write(state.StartDay);
			package.Write(state.EndDay);
		}
	}

	internal static State? Read(ZPackage package)
	{
		if (!package.ReadBool())
		{
			return null;
		}
		return new State
		{
			Site = package.ReadString(),
			Position = package.ReadVector3(),
			StartDay = package.ReadLong(),
			EndDay = package.ReadLong()
		};
	}
}
