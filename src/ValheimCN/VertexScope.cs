using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using BepInEx;
using BepInEx.Bootstrap;

namespace ValheimCN;

internal static class VertexScope
{
	private static readonly HashSet<string> _guids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

	private static readonly Dictionary<string, string> _asmToGuid = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

	private static int _pluginCount = -1;

	internal static int Count
	{
		get
		{
			EnsureFresh();
			return _guids.Count;
		}
	}

	internal static void EnsureFresh()
	{
		int count;
		try
		{
			count = Chainloader.PluginInfos.Count;
		}
		catch (Exception)
		{
			return;
		}
		if (count != _pluginCount)
		{
			_pluginCount = count;
			Rebuild();
		}
	}

	private static void Rebuild()
	{
		_guids.Clear();
		_asmToGuid.Clear();
		try
		{
			foreach (KeyValuePair<string, PluginInfo> pluginInfo in Chainloader.PluginInfos)
			{
				string key = pluginInfo.Key;
				if (!string.IsNullOrEmpty(key))
				{
					_guids.Add(key);
				}
				PluginInfo value = pluginInfo.Value;
				string text = null;
				try
				{
					text = value?.Instance?.GetType()?.Assembly?.GetName()?.Name;
				}
				catch (Exception)
				{
				}
				if (string.IsNullOrEmpty(text) && !string.IsNullOrEmpty(value?.Location))
				{
					text = Path.GetFileNameWithoutExtension(value.Location);
				}
				if (!string.IsNullOrEmpty(text) && !_asmToGuid.ContainsKey(text))
				{
					_asmToGuid[text] = key;
				}
			}
		}
		catch (Exception)
		{
		}
	}

	internal static string GuidOfAssembly(Assembly asm)
	{
		if (asm == null)
		{
			return null;
		}
		string name;
		try
		{
			name = asm.GetName().Name;
		}
		catch (Exception)
		{
			return null;
		}
		return GuidOfAssemblyName(name);
	}

	internal static string GuidOfAssemblyName(string assemblyName)
	{
		if (string.IsNullOrEmpty(assemblyName))
		{
			return null;
		}
		EnsureFresh();
		if (!_asmToGuid.TryGetValue(assemblyName, out var value))
		{
			return null;
		}
		return value;
	}
}
