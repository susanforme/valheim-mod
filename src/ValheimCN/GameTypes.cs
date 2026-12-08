using System;
using System.Collections.Generic;
using System.Reflection;

namespace ValheimCN;

internal static class GameTypes
{
	private static readonly Dictionary<string, Type> _cache = new Dictionary<string, Type>(StringComparer.Ordinal);

	internal static Type Find(string shortName)
	{
		if (string.IsNullOrEmpty(shortName))
		{
			return null;
		}
		if (_cache.TryGetValue(shortName, out var value))
		{
			return value;
		}
		Type type = FindDirect(shortName);
		if (type == null && shortName.IndexOf('+') < 0)
		{
			type = FindNestedByShortName(shortName);
		}
		_cache[shortName] = type;
		return type;
	}

	private static Type FindDirect(string shortName)
	{
		Type type = null;
		try
		{
			Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
			foreach (Assembly assembly in assemblies)
			{
				string text = null;
				try
				{
					text = assembly.GetName().Name;
				}
				catch (Exception)
				{
					continue;
				}
				if (!IsGameAssembly(text))
				{
					continue;
				}
				Type type2 = null;
				try
				{
					type2 = assembly.GetType(shortName, throwOnError: false);
				}
				catch (Exception)
				{
				}
				if (type2 == null)
				{
					try
					{
						type2 = assembly.GetType("Valheim." + shortName, throwOnError: false);
					}
					catch (Exception)
					{
					}
				}
				if (!(type2 == null))
				{
					if (type != null && type != type2)
					{
						return null;
					}
					type = type2;
				}
			}
		}
		catch (Exception)
		{
		}
		return type;
	}

	private static Type FindNestedByShortName(string shortName)
	{
		Type type = null;
		try
		{
			Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
			foreach (Assembly assembly in assemblies)
			{
				string text = null;
				try
				{
					text = assembly.GetName().Name;
				}
				catch (Exception)
				{
					continue;
				}
				if (!IsGameAssembly(text))
				{
					continue;
				}
				Type[] types;
				try
				{
					types = assembly.GetTypes();
				}
				catch (Exception)
				{
					continue;
				}
				foreach (Type type2 in types)
				{
					if (!(type2 == null) && !(type2.Name != shortName) && type2.IsNested)
					{
						if (type != null && type != type2)
						{
							return null;
						}
						type = type2;
					}
				}
			}
		}
		catch (Exception)
		{
		}
		return type;
	}

	internal static Type FindQualified(string fullName)
	{
		if (string.IsNullOrEmpty(fullName))
		{
			return null;
		}
		try
		{
			Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
			for (int i = 0; i < assemblies.Length; i++)
			{
				Type type = null;
				try
				{
					type = assemblies[i].GetType(fullName, throwOnError: false);
				}
				catch (Exception)
				{
					continue;
				}
				if (type != null)
				{
					return type;
				}
			}
		}
		catch (Exception)
		{
		}
		return null;
	}

	private static bool IsGameAssembly(string name)
	{
		if (string.IsNullOrEmpty(name))
		{
			return false;
		}
		if (name.StartsWith("assembly_", StringComparison.OrdinalIgnoreCase))
		{
			return true;
		}
		return name.IndexOf("valheim", StringComparison.OrdinalIgnoreCase) >= 0;
	}
}
