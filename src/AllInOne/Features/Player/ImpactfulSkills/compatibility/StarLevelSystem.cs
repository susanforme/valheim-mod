using System;
using System.Reflection;
using HarmonyLib;

namespace ImpactfulSkills.compatibility;

internal static class StarLevelSystem
{
	internal const string PluginGUID = "MidnightsFX.StarLevelSystem";

	private const string ReceiverType = "StarLevelSystem.modules.APIReciever";

	private const string UpdateLevelMethod = "UpdateCreatureLevel";

	private static MethodInfo update_level;

	private static bool? supported;

	internal static bool Installed => Modcheck.IsStarLevelSystemEnabled;

	private static bool Supported
	{
		get
		{
			if (!supported.HasValue)
			{
				supported = Resolve();
			}
			return supported.Value;
		}
	}

	private static bool Resolve()
	{
		if (!Installed)
		{
			return false;
		}
		try
		{
			Type type = AccessTools.TypeByName("StarLevelSystem.modules.APIReciever");
			if (type != null)
			{
				update_level = AccessTools.Method(type, "UpdateCreatureLevel", new Type[2]
				{
					typeof(Character),
					typeof(int)
				});
			}
		}
		catch (Exception ex)
		{
			Logger.LogDebug("Star Level System lookup failed: " + ex.Message);
		}
		if (update_level == null)
		{
			Logger.LogWarning("Star Level System is installed but StarLevelSystem.modules.APIReciever.UpdateCreatureLevel was not found, so Animal Handling's bonus star is set on the creature directly and Star Level System may not pick it up until the creature reloads. This mod may need an update to match the installed Star Level System version.");
			return false;
		}
		return true;
	}

	internal static bool SetLevel(Character chara, int level)
	{
		if (!Supported)
		{
			return false;
		}
		try
		{
			return (bool)update_level.Invoke(null, new object[2] { chara, level });
		}
		catch (Exception ex)
		{
			Logger.LogWarning($"Star Level System could not set {chara.m_name} to level {level}: {ex.InnerException?.Message ?? ex.Message}");
			return false;
		}
	}
}
