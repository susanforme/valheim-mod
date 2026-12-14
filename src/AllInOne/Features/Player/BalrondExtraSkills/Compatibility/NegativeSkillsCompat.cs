using System;
using System.Collections.Generic;
using BepInEx;
using BepInEx.Bootstrap;

namespace BalrondExtraSkills.Compatibility;

internal static class NegativeSkillsCompat
{
	internal static bool IsActive
	{
		get
		{
			foreach (KeyValuePair<string, PluginInfo> pluginInfo in Chainloader.PluginInfos)
			{
				string text = pluginInfo.Key ?? string.Empty;
				string text2 = ((pluginInfo.Value != null && pluginInfo.Value.Metadata != null) ? (pluginInfo.Value.Metadata.Name ?? string.Empty) : string.Empty);
				string text3 = string.Empty;
				try
				{
					if (pluginInfo.Value != null && pluginInfo.Value.Instance != null)
					{
						text3 = pluginInfo.Value.Instance.GetType().Assembly.GetName().Name ?? string.Empty;
					}
				}
				catch
				{
				}
				if (text.IndexOf("NegativeSkills", StringComparison.OrdinalIgnoreCase) >= 0 || text2.IndexOf("NegativeSkills", StringComparison.OrdinalIgnoreCase) >= 0 || text3.IndexOf("NegativeSkills", StringComparison.OrdinalIgnoreCase) >= 0)
				{
					return true;
				}
			}
			return false;
		}
	}
}
