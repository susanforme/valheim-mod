using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx;
using BepInEx.Bootstrap;

namespace BalrondExtraSkills.Compatibility;

internal static class MonsterMayhemTamingCompat
{
	internal const int RequiredApiVersion = 1;

	internal const string BridgeTypeName = "BalrondMonsterMayhem.Integrations.ExtraSkillsTamingBridge";

	private const long RetryTicks = 20000000L;

	private static Type s_bridgeType;

	private static long s_nextRetryUtcTicks;

	private static bool s_ownsRuntime;

	private static string s_status = "not-resolved";

	internal static bool OwnsTamingRuntime
	{
		get
		{
			EnsureResolved();
			RefreshBridgeState();
			return s_ownsRuntime;
		}
	}

	internal static string Status
	{
		get
		{
			EnsureResolved();
			RefreshBridgeState();
			return s_status;
		}
	}

	internal static void Warmup()
	{
		s_bridgeType = null;
		s_nextRetryUtcTicks = 0L;
		s_ownsRuntime = false;
		s_status = "not-resolved";
		EnsureResolved(force: true);
	}

	private static void EnsureResolved(bool force = false)
	{
		if (s_bridgeType != null)
		{
			return;
		}
		long ticks = DateTime.UtcNow.Ticks;
		if (!force && ticks < s_nextRetryUtcTicks)
		{
			return;
		}
		s_nextRetryUtcTicks = ticks + 20000000;
		bool flag = false;
		foreach (KeyValuePair<string, PluginInfo> pluginInfo in Chainloader.PluginInfos)
		{
			PluginInfo value = pluginInfo.Value;
			string text = pluginInfo.Key ?? string.Empty;
			string text2 = ((value != null && value.Metadata != null) ? (value.Metadata.Name ?? string.Empty) : string.Empty);
			if (text.IndexOf("MonsterMayhem", StringComparison.OrdinalIgnoreCase) < 0 && text2.IndexOf("MonsterMayhem", StringComparison.OrdinalIgnoreCase) < 0)
			{
				continue;
			}
			flag = true;
			Assembly assembly = null;
			try
			{
				assembly = ((value != null && value.Instance != null) ? value.Instance.GetType().Assembly : null);
			}
			catch
			{
			}
			if (assembly == null)
			{
				continue;
			}
			Type type = null;
			try
			{
				type = assembly.GetType("BalrondMonsterMayhem.Integrations.ExtraSkillsTamingBridge", throwOnError: false);
			}
			catch
			{
			}
			if (type == null)
			{
				continue;
			}
			int num = ReadStaticInt(type, "IntegrationApiVersion");
			if (num < 1)
			{
				s_status = "MM-bridge-api-" + num + "-unsupported";
				s_ownsRuntime = false;
			}
			else
			{
				s_bridgeType = type;
				RefreshBridgeState();
			}
			return;
		}
		s_ownsRuntime = false;
		s_status = (flag ? "MM-present-no-bridge" : "MM-not-present");
	}

	private static void RefreshBridgeState()
	{
		Type type = s_bridgeType;
		if (type == null)
		{
			s_ownsRuntime = false;
			return;
		}
		int num = ReadStaticInt(type, "IntegrationApiVersion");
		if (num < 1)
		{
			s_bridgeType = null;
			s_ownsRuntime = false;
			s_status = "MM-bridge-api-" + num + "-unsupported";
			s_nextRetryUtcTicks = DateTime.UtcNow.Ticks + 20000000;
		}
		else
		{
			s_status = ((s_ownsRuntime = ReadStaticBool(type, "OwnsTamingRuntime")) ? "MM-runtime-owner" : "MM-bridge-present-BES-owner");
		}
	}

	private static int ReadStaticInt(Type type, string name)
	{
		try
		{
			PropertyInfo property = type.GetProperty(name, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			if (property != null)
			{
				return Convert.ToInt32(property.GetValue(null, null));
			}
			FieldInfo field = type.GetField(name, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			if (field != null)
			{
				return Convert.ToInt32(field.GetValue(null));
			}
		}
		catch
		{
		}
		return 0;
	}

	private static bool ReadStaticBool(Type type, string name)
	{
		try
		{
			PropertyInfo property = type.GetProperty(name, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			if (property != null)
			{
				return Convert.ToBoolean(property.GetValue(null, null));
			}
			FieldInfo field = type.GetField(name, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			if (field != null)
			{
				return Convert.ToBoolean(field.GetValue(null));
			}
		}
		catch
		{
		}
		return false;
	}
}
