using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx;
using BepInEx.Bootstrap;

namespace BalrondExtraSkills.Compatibility;

internal static class OdinHorseCompat
{
	internal const string PluginGuid = "Raelaziel.OdinHorse";

	private static Assembly s_assembly;

	private static MethodInfo[] s_mountPredicates = Array.Empty<MethodInfo>();

	private static bool s_bound;

	private static bool s_logged;

	private static bool s_presenceResolved;

	private static bool s_isActive;

	private static PluginInfo s_pluginInfo;

	private static Assembly s_pluginAssembly;

	internal static bool IsActive
	{
		get
		{
			PluginInfo info;
			Assembly assembly;
			return TryResolvePlugin(out info, out assembly);
		}
	}

	internal static string Version
	{
		get
		{
			if (TryResolvePlugin(out var info, out var assembly))
			{
				try
				{
					if (info != null && info.Metadata != null && info.Metadata.Version != null)
					{
						return info.Metadata.Version.ToString();
					}
					if (assembly != null && assembly.GetName().Version != null)
					{
						return assembly.GetName().Version.ToString();
					}
				}
				catch
				{
				}
				return "unknown";
			}
			return "not-loaded";
		}
	}

	internal static string BindingStatus
	{
		get
		{
			EnsureBound(log: false);
			return (!IsActive) ? "inactive" : ((s_mountPredicates.Length != 0) ? "mounted-capability" : "vanilla-fallback");
		}
	}

	internal static void Warmup()
	{
		s_presenceResolved = false;
		EnsureBound(log: true);
	}

	internal static bool IsMounted(Player player)
	{
		if (player == null)
		{
			return false;
		}
		try
		{
			if (player.IsRiding())
			{
				return true;
			}
		}
		catch
		{
		}
		if (!IsActive)
		{
			return false;
		}
		EnsureBound(log: false);
		MethodInfo[] array = s_mountPredicates;
		for (int i = 0; i < array.Length; i++)
		{
			if (TryInvokePredicate(array[i], player, out var value) && value)
			{
				return true;
			}
		}
		try
		{
			return player.IsAttached();
		}
		catch
		{
			return false;
		}
	}

	private static void EnsureBound(bool log)
	{
		if (!TryResolvePlugin(out var _, out var assembly))
		{
			s_assembly = null;
			s_mountPredicates = Array.Empty<MethodInfo>();
			s_bound = false;
			return;
		}
		if (s_bound && (object)s_assembly == assembly)
		{
			if (log)
			{
				LogStatusOnce();
			}
			return;
		}
		s_assembly = assembly;
		s_mountPredicates = DiscoverMountPredicates(assembly);
		s_bound = true;
		if (log)
		{
			LogStatusOnce();
		}
	}

	private static MethodInfo[] DiscoverMountPredicates(Assembly assembly)
	{
		if (assembly == null)
		{
			return Array.Empty<MethodInfo>();
		}
		List<MethodInfo> list = new List<MethodInfo>();
		try
		{
			Type type = assembly.GetType("OdinHorse.MountedAttacks", throwOnError: false);
			AddPredicates(type, list);
			if (list.Count == 0)
			{
				Type[] types;
				try
				{
					types = assembly.GetTypes();
				}
				catch (ReflectionTypeLoadException ex)
				{
					types = ex.Types;
				}
				if (types != null)
				{
					foreach (Type type2 in types)
					{
						if (!(type2 == null) && (type2.Name.IndexOf("Mounted", StringComparison.OrdinalIgnoreCase) >= 0 || type2.FullName == null || type2.FullName.IndexOf("Mounted", StringComparison.OrdinalIgnoreCase) >= 0))
						{
							AddPredicates(type2, list);
						}
					}
				}
			}
		}
		catch
		{
		}
		return list.ToArray();
	}

	private static void AddPredicates(Type type, List<MethodInfo> methods)
	{
		if (type == null || methods == null)
		{
			return;
		}
		MethodInfo[] methods2;
		try
		{
			methods2 = type.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		}
		catch
		{
			return;
		}
		foreach (MethodInfo methodInfo in methods2)
		{
			if (methodInfo == null || methodInfo.ReturnType != typeof(bool))
			{
				continue;
			}
			string text = methodInfo.Name ?? string.Empty;
			if (text.Equals("IsMounted", StringComparison.OrdinalIgnoreCase) || text.Equals("IsRidingHorse", StringComparison.OrdinalIgnoreCase))
			{
				ParameterInfo[] parameters;
				try
				{
					parameters = methodInfo.GetParameters();
				}
				catch
				{
					continue;
				}
				if (parameters.Length == 0)
				{
					AddUnique(methods, methodInfo);
				}
				else if (parameters.Length == 1 && !parameters[0].ParameterType.IsByRef && (parameters[0].ParameterType.IsAssignableFrom(typeof(Player)) || parameters[0].ParameterType.IsAssignableFrom(typeof(Character))))
				{
					AddUnique(methods, methodInfo);
				}
			}
		}
	}

	private static void AddUnique(List<MethodInfo> methods, MethodInfo method)
	{
		for (int i = 0; i < methods.Count; i++)
		{
			if (methods[i] == method)
			{
				return;
			}
		}
		methods.Add(method);
	}

	private static bool TryInvokePredicate(MethodInfo method, Player player, out bool value)
	{
		value = false;
		if (method == null || player == null)
		{
			return false;
		}
		try
		{
			ParameterInfo[] parameters = method.GetParameters();
			object obj;
			if (parameters.Length == 0)
			{
				if (player != Player.m_localPlayer)
				{
					return false;
				}
				obj = method.Invoke(null, null);
			}
			else
			{
				if (parameters.Length != 1 || !parameters[0].ParameterType.IsInstanceOfType(player))
				{
					return false;
				}
				obj = method.Invoke(null, new object[1] { player });
			}
			if (obj is bool flag)
			{
				value = flag;
				return true;
			}
		}
		catch
		{
		}
		return false;
	}

	private static bool TryResolvePlugin(out PluginInfo info, out Assembly assembly)
	{
		if (s_presenceResolved)
		{
			info = s_pluginInfo;
			assembly = s_pluginAssembly;
			return s_isActive;
		}
		s_presenceResolved = true;
		s_isActive = false;
		s_pluginInfo = null;
		s_pluginAssembly = null;
		try
		{
			if (Chainloader.PluginInfos.TryGetValue("Raelaziel.OdinHorse", out var value) && value != null)
			{
				Assembly assembly2 = ((value.Instance != null) ? value.Instance.GetType().Assembly : null);
				if (assembly2 != null)
				{
					s_pluginInfo = value;
					s_pluginAssembly = assembly2;
					s_isActive = true;
				}
			}
			if (!s_isActive)
			{
				foreach (KeyValuePair<string, PluginInfo> pluginInfo in Chainloader.PluginInfos)
				{
					PluginInfo value2 = pluginInfo.Value;
					string text = pluginInfo.Key ?? string.Empty;
					string text2 = ((value2 != null && value2.Metadata != null) ? (value2.Metadata.Name ?? string.Empty) : string.Empty);
					Assembly assembly3 = ((value2 != null && value2.Instance != null) ? value2.Instance.GetType().Assembly : null);
					string text3 = ((assembly3 != null) ? (assembly3.GetName().Name ?? string.Empty) : string.Empty);
					if (text.Equals("Raelaziel.OdinHorse", StringComparison.OrdinalIgnoreCase) || text2.IndexOf("OdinHorse", StringComparison.OrdinalIgnoreCase) >= 0 || text3.Equals("OdinHorse", StringComparison.OrdinalIgnoreCase))
					{
						s_pluginInfo = value2;
						s_pluginAssembly = assembly3;
						s_isActive = assembly3 != null;
						if (s_isActive)
						{
							break;
						}
					}
				}
			}
			if (!s_isActive)
			{
				Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
				foreach (Assembly assembly4 in assemblies)
				{
					if (assembly4 == null)
					{
						continue;
					}
					string text4 = string.Empty;
					try
					{
						text4 = assembly4.GetName().Name ?? string.Empty;
					}
					catch
					{
					}
					if (text4.Equals("OdinHorse", StringComparison.OrdinalIgnoreCase))
					{
						Type type = null;
						try
						{
							type = assembly4.GetType("OdinHorse.MountedAttacks", throwOnError: false);
						}
						catch
						{
						}
						if (!(type == null))
						{
							s_pluginAssembly = assembly4;
							s_isActive = true;
							break;
						}
					}
				}
			}
		}
		catch
		{
		}
		info = s_pluginInfo;
		assembly = s_pluginAssembly;
		return s_isActive;
	}

	private static void LogStatusOnce()
	{
		if (!s_logged && BesRuntime.Log != null)
		{
			s_logged = true;
			if (!IsActive)
			{
				BesRuntime.Log.LogInfo("[BES/OdinHorse] OdinHorse not present; vanilla riding state is used.");
				return;
			}
			BesRuntime.Log.LogInfo("[BES/OdinHorse] Capability bridge active for OdinHorse " + Version + ": " + BindingStatus + ", predicates=" + s_mountPredicates.Length + ". No external version/hash/MVID gate is used.");
		}
	}
}
