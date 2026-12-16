using System;
using HypnoCode;

namespace ImmersiveTrader;

internal static class WorldTag
{
	internal const string Prefix = "w-";

	private static string? _server;

	private static ZNet? _serverFor;

	private static string _client = string.Empty;

	private static ZNet? _clientFor;

	internal static string Current
	{
		get
		{
			ZNet instance = ZNet.instance;
			if (instance == null)
			{
				return string.Empty;
			}
			if (instance.IsServer())
			{
				return Server() ?? string.Empty;
			}
			if (!(_clientFor == instance))
			{
				return string.Empty;
			}
			return _client;
		}
	}

	internal static bool IsTag(string? id)
	{
		if (!string.IsNullOrEmpty(id))
		{
			return id.StartsWith("w-", StringComparison.Ordinal);
		}
		return false;
	}

	internal static string? Server()
	{
		ZNet instance = ZNet.instance;
		if (instance == null || !instance.IsServer() || !WorldStore.Ready())
		{
			return null;
		}
		if (_server != null && _serverFor == instance)
		{
			return _server;
		}
		try
		{
			_server = Prefix + MultiplayerPlayerState.RawWorldIdOrThrow();
			_serverFor = instance;
			return _server;
		}
		catch (Exception ex)
		{
			LogLimit.Warn(Plugin.Log, "worldtag", "World tag not read: " + ex.Message);
			return null;
		}
	}

	internal static void Forget()
	{
		_server = null;
		_serverFor = null;
	}

	internal static void SetClient(string tag)
	{
		if (IsTag(tag))
		{
			_client = tag;
			_clientFor = ZNet.instance;
		}
	}
}
