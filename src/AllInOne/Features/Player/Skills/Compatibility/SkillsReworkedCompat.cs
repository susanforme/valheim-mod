using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx;
using BepInEx.Bootstrap;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.SkillFeatures;

internal static class SkillsReworkedCompat
{
	internal const string PluginGuid = "M2Valheim.SkillsReworked";

	private static readonly string[] ApiTypeNames = new string[2] { "SkillsReworked.Api.SkillsReworkedApi", "SkillsReworkedApi" };

	private static readonly string[] MappingTypeNames = new string[2] { "SkillsReworked.Systems.Attributes.AttributeMappingService", "AttributeMappingService" };

	private static readonly string[] AttributePointTypeNames = new string[2] { "SkillsReworked.Systems.Attributes.AttributePointService", "AttributePointService" };

	private static readonly string[] AttributeApplyTypeNames = new string[2] { "SkillsReworked.Systems.Attributes.AttributeApplyService", "AttributeApplyService" };

	private static readonly string[] AttributeRegistryTypeNames = new string[2] { "SkillsReworked.Bootstrap.AttributeRegistry", "AttributeRegistry" };

	private static readonly string[] LevelServiceTypeNames = new string[3] { "SkillsReworked.Systems.Progression.LevelSkillService", "LevelSkillService", "LevelProgressionService" };

	private static bool s_initialized;

	private static bool s_initializationAttempted;

	private static float s_nextInitializationRetryAt;

	private static bool s_presenceResolved;

	private static bool s_isActive;

	private static string s_cachedVersion = "not-loaded";

	private static Assembly s_srAssembly;

	private static readonly Dictionary<Skills.SkillType, bool> s_managedCache = new Dictionary<Skills.SkillType, bool>();

	private static readonly Dictionary<Skills.SkillType, bool> s_virtualCache = new Dictionary<Skills.SkillType, bool>();

	private static readonly Dictionary<Skills.SkillType, object> s_boxedSkillTypes = new Dictionary<Skills.SkillType, object>();

	private static readonly Dictionary<MethodInfo, ParameterInfo[]> s_parameterCache = new Dictionary<MethodInfo, ParameterInfo[]>();

	[ThreadStatic]
	private static object[] t_oneArg;

	[ThreadStatic]
	private static object[] t_twoArgs;

	private static bool s_levelSkillTypeCached;

	private static Skills.SkillType s_cachedLevelSkillType = Skills.SkillType.None;

	private static MethodInfo s_getCharacterLevel;

	private static MethodInfo s_getSkillLevel;

	private static MethodInfo s_getLevelSkillType;

	private static MethodInfo s_isManagedSkill;

	private static MethodInfo s_getAttributeFor;

	private static MethodInfo s_tryGetAttributeFor;

	private static MethodInfo s_getAttributeLevel;

	private static MethodInfo s_getCurrentLevelFraction;

	private static MethodInfo s_resetNameLookup;

	private static MethodInfo s_buildNameLookup;

	private static MethodInfo s_invalidateMappingCache;

	private static MethodInfo s_applyAttributes;

	private static MethodInfo s_isAttributeSkill;

	private static MethodInfo s_tryResolveSkillName;

	private static bool s_nameResolverPatched;

	private static bool s_loggedBindFailure;

	private static bool s_loggedSemanticFallback;

	internal static bool IsActive
	{
		get
		{
			EnsurePresenceResolved(force: false);
			return s_isActive;
		}
	}

	internal static string Version
	{
		get
		{
			EnsurePresenceResolved(force: false);
			return s_cachedVersion;
		}
	}

	internal static string BindingStatus => "assembly=" + (s_srAssembly != null) + ", apiLevel=" + (s_getCharacterLevel != null) + ", effectiveSkill=" + (s_getSkillLevel != null) + ", levelSkill=" + (s_getLevelSkillType != null) + ", managed=" + (s_isManagedSkill != null) + ", mapping=" + (s_getAttributeFor != null) + ", tryMapping=" + (s_tryGetAttributeFor != null) + ", attributeLevel=" + (s_getAttributeLevel != null) + ", progress=" + (s_getCurrentLevelFraction != null) + ", rebuild=" + (s_buildNameLookup != null) + ", apply=" + (s_applyAttributes != null) + ", attributes=" + (s_isAttributeSkill != null) + ", aliasResolver=" + s_nameResolverPatched;

	private static void EnsurePresenceResolved(bool force)
	{
		if (s_presenceResolved && !force)
		{
			return;
		}
		s_presenceResolved = true;
		s_isActive = false;
		s_cachedVersion = "not-loaded";
		Assembly assembly = null;
		PluginInfo pluginInfo = null;
		try
		{
			if (Chainloader.PluginInfos.TryGetValue("M2Valheim.SkillsReworked", out var value) && value != null)
			{
				pluginInfo = value;
				assembly = ((value.Instance != null) ? value.Instance.GetType().Assembly : null);
			}
			if (pluginInfo == null)
			{
				foreach (KeyValuePair<string, PluginInfo> pluginInfo2 in Chainloader.PluginInfos)
				{
					string text = pluginInfo2.Key ?? string.Empty;
					PluginInfo value2 = pluginInfo2.Value;
					string text2 = ((value2 != null && value2.Metadata != null) ? (value2.Metadata.Name ?? string.Empty) : string.Empty);
					if (text.IndexOf("SkillsReworked", StringComparison.OrdinalIgnoreCase) < 0 && text2.IndexOf("SkillsReworked", StringComparison.OrdinalIgnoreCase) < 0)
					{
						continue;
					}
					pluginInfo = value2;
					assembly = ((value2 != null && value2.Instance != null) ? value2.Instance.GetType().Assembly : null);
					break;
				}
			}
			if (assembly == null)
			{
				Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
				foreach (Assembly assembly2 in assemblies)
				{
					if (!(assembly2 == null))
					{
						string text3 = string.Empty;
						try
						{
							text3 = assembly2.GetName().Name ?? string.Empty;
						}
						catch
						{
						}
						if (text3.IndexOf("SkillsReworked", StringComparison.OrdinalIgnoreCase) >= 0)
						{
							assembly = assembly2;
							break;
						}
					}
				}
			}
		}
		catch
		{
		}
		s_isActive = pluginInfo != null || assembly != null;
		if (assembly != null)
		{
			s_srAssembly = assembly;
		}
		if (!s_isActive)
		{
			return;
		}
		try
		{
			if (pluginInfo != null && pluginInfo.Metadata != null && pluginInfo.Metadata.Version != null)
			{
				s_cachedVersion = pluginInfo.Metadata.Version.ToString();
			}
			else if (assembly != null && assembly.GetName().Version != null)
			{
				s_cachedVersion = assembly.GetName().Version.ToString();
			}
			else
			{
				s_cachedVersion = "unknown";
			}
		}
		catch
		{
			s_cachedVersion = "unknown";
		}
	}

	private static bool EnsureInitialized()
	{
		if (!IsActive)
		{
			return false;
		}
		if (s_initialized && s_srAssembly != null)
		{
			return true;
		}
		if (s_initializationAttempted && Time.realtimeSinceStartup < s_nextInitializationRetryAt)
		{
			return false;
		}
		s_initializationAttempted = true;
		s_nextInitializationRetryAt = Time.realtimeSinceStartup + 60f;
		Assembly assembly = ResolvePluginAssembly();
		if (assembly == null)
		{
			LogBindFailureOnce("SkillsReworked plugin is present but its assembly is not available yet.");
			return false;
		}
		try
		{
			Type type = FindType(assembly, ApiTypeNames);
			Type type2 = FindType(assembly, MappingTypeNames);
			Type type3 = FindType(assembly, AttributePointTypeNames);
			Type type4 = FindType(assembly, AttributeApplyTypeNames);
			Type type5 = FindType(assembly, AttributeRegistryTypeNames);
			Type type6 = FindType(assembly, LevelServiceTypeNames);
			BindingFlags flags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
			s_getCharacterLevel = FindMethod(type, new string[3] { "GetLevel", "GetCharacterLevel", "GetPlayerLevel" }, flags, delegate(MethodInfo m)
			{
				ParameterInfo[] parameters = m.GetParameters();
				return parameters.Length == 1 && AcceptsPlayer(parameters[0].ParameterType) && IsNumeric(m.ReturnType);
			});
			if (s_getCharacterLevel == null)
			{
				s_getCharacterLevel = FindMethodInAssembly(assembly, new string[3] { "GetCharacterLevel", "GetPlayerLevel", "GetLevel" }, (Type t) => NameContains(t, "Level") || NameContains(t, "Api"), delegate(MethodInfo m)
				{
					ParameterInfo[] parameters = m.GetParameters();
					return parameters.Length == 1 && AcceptsPlayer(parameters[0].ParameterType) && IsNumeric(m.ReturnType);
				});
			}
			s_getSkillLevel = FindMethod(type, new string[2] { "GetSkillLevel", "GetEffectiveSkillLevel" }, flags, IsSkillLevelShape);
			if (s_getSkillLevel == null)
			{
				s_getSkillLevel = FindMethodInAssembly(assembly, new string[2] { "GetSkillLevel", "GetEffectiveSkillLevel" }, (Type t) => NameContains(t, "Api") || NameContains(t, "Attribute"), IsSkillLevelShape);
			}
			s_getLevelSkillType = FindMethod(type, new string[2] { "GetSkillType", "GetLevelSkillType" }, flags, (MethodInfo m) => m.GetParameters().Length == 0 && m.ReturnType == typeof(Skills.SkillType));
			if (s_getLevelSkillType == null)
			{
				s_getLevelSkillType = FindPropertyGetter(type, new string[2] { "LevelSkillType", "SkillType" }, typeof(Skills.SkillType), flags);
			}
			if (s_getLevelSkillType == null)
			{
				s_getLevelSkillType = FindMethodInAssembly(assembly, new string[2] { "GetLevelSkillType", "GetSkillType" }, (Type t) => NameContains(t, "Level") || NameContains(t, "Api"), (MethodInfo m) => m.GetParameters().Length == 0 && m.ReturnType == typeof(Skills.SkillType));
			}
			s_isManagedSkill = FindMethod(type2, new string[3] { "IsManagedSkill", "IsManaged", "ManagesSkill" }, flags, delegate(MethodInfo m)
			{
				ParameterInfo[] parameters = m.GetParameters();
				return m.ReturnType == typeof(bool) && parameters.Length == 1 && parameters[0].ParameterType == typeof(Skills.SkillType);
			});
			s_getAttributeFor = FindMethod(type2, new string[3] { "GetAttributeFor", "GetAttributeForSkill", "ResolveAttribute" }, flags, delegate(MethodInfo m)
			{
				ParameterInfo[] parameters = m.GetParameters();
				return parameters.Length == 1 && parameters[0].ParameterType == typeof(Skills.SkillType) && m.ReturnType != typeof(void);
			});
			s_tryGetAttributeFor = FindMethod(type2, new string[2] { "TryGetAttributeFor", "TryResolveAttribute" }, flags, delegate(MethodInfo m)
			{
				ParameterInfo[] parameters = m.GetParameters();
				return m.ReturnType == typeof(bool) && parameters.Length == 2 && parameters[0].ParameterType == typeof(Skills.SkillType) && parameters[1].ParameterType.IsByRef;
			});
			s_resetNameLookup = FindMethod(type2, new string[2] { "ResetNameLookup", "ClearNameLookup" }, flags, NoArgs);
			s_buildNameLookup = FindMethod(type2, new string[3] { "BuildNameLookup", "RebuildNameLookup", "BuildLookup" }, flags, delegate(MethodInfo m)
			{
				ParameterInfo[] parameters = m.GetParameters();
				return parameters.Length == 1 && AcceptsSkills(parameters[0].ParameterType);
			});
			s_invalidateMappingCache = FindMethod(type2, new string[3] { "InvalidateCache", "ClearCache", "ResetCache" }, flags, NoArgs);
			s_tryResolveSkillName = FindMethod(type2, new string[2] { "TryResolveSkillName", "ResolveSkillName" }, flags, IsSkillNameResolverShape);
			if (s_tryResolveSkillName == null)
			{
				s_tryResolveSkillName = FindMethodInAssembly(assembly, new string[2] { "TryResolveSkillName", "ResolveSkillName" }, (Type t) => NameContains(t, "Mapping") || NameContains(t, "SkillConfig"), IsSkillNameResolverShape);
			}
			s_getAttributeLevel = FindAttributeLevelMethod(type3, flags);
			if (s_getAttributeLevel == null)
			{
				s_getAttributeLevel = FindMethodInAssembly(assembly, new string[1] { "GetAttributeLevel" }, (Type t) => NameContains(t, "Attribute"), IsAttributeLevelShape);
			}
			s_getCurrentLevelFraction = FindMethod(type6, new string[3] { "GetCurrentLevelFraction", "GetLevelFraction", "GetLevelProgress" }, flags, delegate(MethodInfo m)
			{
				ParameterInfo[] parameters = m.GetParameters();
				return parameters.Length == 1 && AcceptsPlayer(parameters[0].ParameterType) && IsNumeric(m.ReturnType);
			});
			s_applyAttributes = FindMethod(type4, new string[3] { "Apply", "ApplyAttributes", "Refresh" }, flags, delegate(MethodInfo m)
			{
				ParameterInfo[] parameters = m.GetParameters();
				return parameters.Length == 1 && AcceptsPlayer(parameters[0].ParameterType);
			});
			s_isAttributeSkill = FindMethod(type5, new string[2] { "IsAttribute", "IsAttributeSkill" }, flags, delegate(MethodInfo m)
			{
				ParameterInfo[] parameters = m.GetParameters();
				return m.ReturnType == typeof(bool) && parameters.Length == 1 && parameters[0].ParameterType == typeof(Skills.SkillType);
			});
			s_srAssembly = assembly;
			s_initialized = true;
			s_nextInitializationRetryAt = 0f;
			if (SkillServices.Settings != null && SkillServices.Settings.LogCompatibility.Value && SkillServices.Log != null)
			{
				SkillServices.Log.LogInfo("[BES/SR] Capability bridge active for SkillsReworked " + Version + ": " + BindingStatus);
			}
			return true;
		}
		catch (Exception ex)
		{
			LogBindFailureOnce("SkillsReworked capability discovery failed: " + ex.GetBaseException().Message);
			s_initialized = false;
			return false;
		}
	}

	private static Assembly ResolvePluginAssembly()
	{
		EnsurePresenceResolved(force: false);
		if (s_srAssembly != null)
		{
			return s_srAssembly;
		}
		try
		{
			if (Chainloader.PluginInfos.ContainsKey("M2Valheim.SkillsReworked"))
			{
				PluginInfo pluginInfo = Chainloader.PluginInfos["M2Valheim.SkillsReworked"];
				if (pluginInfo != null && pluginInfo.Instance != null)
				{
					return pluginInfo.Instance.GetType().Assembly;
				}
			}
		}
		catch
		{
		}
		foreach (KeyValuePair<string, PluginInfo> pluginInfo2 in Chainloader.PluginInfos)
		{
			try
			{
				string text = pluginInfo2.Key ?? string.Empty;
				string text2 = ((pluginInfo2.Value != null && pluginInfo2.Value.Metadata != null) ? (pluginInfo2.Value.Metadata.Name ?? string.Empty) : string.Empty);
				if ((text.IndexOf("SkillsReworked", StringComparison.OrdinalIgnoreCase) >= 0 || text2.IndexOf("SkillsReworked", StringComparison.OrdinalIgnoreCase) >= 0) && pluginInfo2.Value != null && pluginInfo2.Value.Instance != null)
				{
					return pluginInfo2.Value.Instance.GetType().Assembly;
				}
			}
			catch
			{
			}
		}
		Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
		foreach (Assembly assembly in assemblies)
		{
			try
			{
				string text3 = assembly.GetName().Name ?? string.Empty;
				if (text3.IndexOf("SkillsReworked", StringComparison.OrdinalIgnoreCase) >= 0)
				{
					return assembly;
				}
			}
			catch
			{
			}
		}
		return null;
	}

	private static Type FindType(Assembly assembly, string[] names)
	{
		if (assembly == null || names == null)
		{
			return null;
		}
		for (int i = 0; i < names.Length; i++)
		{
			Type type = assembly.GetType(names[i], throwOnError: false);
			if (type != null)
			{
				return type;
			}
		}
		Type[] loadableTypes = GetLoadableTypes(assembly);
		foreach (Type type2 in loadableTypes)
		{
			if (type2 == null)
			{
				continue;
			}
			for (int k = 0; k < names.Length; k++)
			{
				string b = SimpleName(names[k]);
				if (string.Equals(type2.Name, b, StringComparison.OrdinalIgnoreCase))
				{
					return type2;
				}
			}
		}
		return null;
	}

	private static string SimpleName(string value)
	{
		if (string.IsNullOrEmpty(value))
		{
			return string.Empty;
		}
		int num = value.LastIndexOf('.');
		return (num >= 0 && num + 1 < value.Length) ? value.Substring(num + 1) : value;
	}

	private static Type[] GetLoadableTypes(Assembly assembly)
	{
		if (assembly == null)
		{
			return new Type[0];
		}
		try
		{
			return assembly.GetTypes();
		}
		catch (ReflectionTypeLoadException ex)
		{
			List<Type> list = new List<Type>();
			Type[] types = ex.Types;
			if (types != null)
			{
				for (int i = 0; i < types.Length; i++)
				{
					if (types[i] != null)
					{
						list.Add(types[i]);
					}
				}
			}
			return list.ToArray();
		}
		catch
		{
			return new Type[0];
		}
	}

	private static MethodInfo FindMethod(Type type, string[] names, BindingFlags flags, Func<MethodInfo, bool> shape)
	{
		if (type == null || names == null)
		{
			return null;
		}
		MethodInfo[] methods;
		try
		{
			methods = type.GetMethods(flags);
		}
		catch
		{
			return null;
		}
		for (int i = 0; i < names.Length; i++)
		{
			foreach (MethodInfo methodInfo in methods)
			{
				if (!(methodInfo == null) && string.Equals(methodInfo.Name, names[i], StringComparison.OrdinalIgnoreCase) && (shape == null || shape(methodInfo)))
				{
					return methodInfo;
				}
			}
		}
		return null;
	}

	private static MethodInfo FindMethodInAssembly(Assembly assembly, string[] names, Func<Type, bool> typeFilter, Func<MethodInfo, bool> shape)
	{
		Type[] loadableTypes = GetLoadableTypes(assembly);
		BindingFlags flags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
		foreach (Type type in loadableTypes)
		{
			if (!(type == null) && (typeFilter == null || typeFilter(type)))
			{
				MethodInfo methodInfo = FindMethod(type, names, flags, shape);
				if (methodInfo != null)
				{
					return methodInfo;
				}
			}
		}
		return null;
	}

	private static MethodInfo FindPropertyGetter(Type type, string[] names, Type returnType, BindingFlags flags)
	{
		if (type == null)
		{
			return null;
		}
		for (int i = 0; i < names.Length; i++)
		{
			try
			{
				PropertyInfo property = type.GetProperty(names[i], flags);
				if (property != null && property.PropertyType == returnType)
				{
					return property.GetGetMethod(nonPublic: true);
				}
			}
			catch
			{
			}
		}
		return null;
	}

	private static bool NoArgs(MethodInfo method)
	{
		return method != null && method.GetParameters().Length == 0;
	}

	private static bool NameContains(Type type, string fragment)
	{
		return type != null && type.Name.IndexOf(fragment, StringComparison.OrdinalIgnoreCase) >= 0;
	}

	private static bool AcceptsPlayer(Type type)
	{
		return type == typeof(Player) || type == typeof(Humanoid) || type == typeof(Character) || type == typeof(object);
	}

	private static bool AcceptsSkills(Type type)
	{
		return type == typeof(Skills) || type == typeof(object);
	}

	private static bool IsNumeric(Type type)
	{
		return type == typeof(float) || type == typeof(double) || type == typeof(int) || type == typeof(uint) || type == typeof(long) || type == typeof(ulong) || type == typeof(short) || type == typeof(ushort) || type == typeof(byte) || type == typeof(sbyte);
	}

	private static bool IsSkillLevelShape(MethodInfo method)
	{
		if (method == null || !IsNumeric(method.ReturnType))
		{
			return false;
		}
		ParameterInfo[] parameters = method.GetParameters();
		if (parameters.Length < 1 || parameters.Length > 2)
		{
			return false;
		}
		bool result = false;
		for (int i = 0; i < parameters.Length; i++)
		{
			Type parameterType = parameters[i].ParameterType;
			if (parameterType == typeof(Skills.SkillType))
			{
				result = true;
			}
			else if (!AcceptsPlayer(parameterType) && !AcceptsSkills(parameterType))
			{
				return false;
			}
		}
		return result;
	}

	private static bool IsSkillNameResolverShape(MethodInfo method)
	{
		if (method == null)
		{
			return false;
		}
		ParameterInfo[] parameters = method.GetParameters();
		if (parameters.Length != 1 || parameters[0].ParameterType != typeof(string))
		{
			return false;
		}
		Type underlyingType = Nullable.GetUnderlyingType(method.ReturnType);
		return underlyingType == typeof(Skills.SkillType);
	}

	private static ParameterInfo[] GetParametersCached(MethodInfo method)
	{
		if (method == null)
		{
			return new ParameterInfo[0];
		}
		if (!s_parameterCache.TryGetValue(method, out var value))
		{
			value = method.GetParameters();
			s_parameterCache[method] = value;
		}
		return value;
	}

	private static object BoxSkillType(Skills.SkillType type)
	{
		if (!s_boxedSkillTypes.TryGetValue(type, out var value))
		{
			value = type;
			s_boxedSkillTypes[type] = value;
		}
		return value;
	}

	private static object InvokeOne(MethodInfo method, object arg0)
	{
		if (method == null)
		{
			return null;
		}
		object[] array = t_oneArg ?? (t_oneArg = new object[1]);
		array[0] = arg0;
		try
		{
			return method.Invoke(null, array);
		}
		finally
		{
			array[0] = null;
		}
	}

	private static object InvokeTwo(MethodInfo method, object arg0, object arg1)
	{
		if (method == null)
		{
			return null;
		}
		object[] array = t_twoArgs ?? (t_twoArgs = new object[2]);
		array[0] = arg0;
		array[1] = arg1;
		try
		{
			return method.Invoke(null, array);
		}
		finally
		{
			array[0] = null;
			array[1] = null;
		}
	}

	private static bool TryInvokeSkillLevel(MethodInfo method, Player player, Skills skills, Skills.SkillType type, out float level)
	{
		level = 0f;
		if (method == null)
		{
			return false;
		}
		ParameterInfo[] parametersCached = GetParametersCached(method);
		object obj2;
		if (parametersCached.Length == 1)
		{
			Type parameterType = parametersCached[0].ParameterType;
			object obj = ((parameterType == typeof(Skills.SkillType)) ? BoxSkillType(type) : (AcceptsPlayer(parameterType) ? ((MonoBehaviour)player) : ((MonoBehaviour)(AcceptsSkills(parameterType) ? skills : null))));
			if (obj == null)
			{
				return false;
			}
			obj2 = InvokeOne(method, obj);
		}
		else
		{
			if (parametersCached.Length != 2)
			{
				return false;
			}
			object obj3 = ((parametersCached[0].ParameterType == typeof(Skills.SkillType)) ? BoxSkillType(type) : (AcceptsPlayer(parametersCached[0].ParameterType) ? ((MonoBehaviour)player) : ((MonoBehaviour)(AcceptsSkills(parametersCached[0].ParameterType) ? skills : null))));
			object obj4 = ((parametersCached[1].ParameterType == typeof(Skills.SkillType)) ? BoxSkillType(type) : (AcceptsPlayer(parametersCached[1].ParameterType) ? ((MonoBehaviour)player) : ((MonoBehaviour)(AcceptsSkills(parametersCached[1].ParameterType) ? skills : null))));
			if (obj3 == null || obj4 == null)
			{
				return false;
			}
			obj2 = InvokeTwo(method, obj3, obj4);
		}
		if (obj2 == null)
		{
			return false;
		}
		level = Convert.ToSingle(obj2);
		return !float.IsNaN(level) && !float.IsInfinity(level);
	}

	private static bool TryQueryMappedAttribute(Skills.SkillType type, out bool mapped, out object attribute)
	{
		mapped = false;
		attribute = null;
		MethodInfo methodInfo = s_tryGetAttributeFor;
		if (methodInfo == null)
		{
			return false;
		}
		try
		{
			ParameterInfo[] parametersCached = GetParametersCached(methodInfo);
			if (parametersCached.Length != 2 || !parametersCached[1].ParameterType.IsByRef)
			{
				return false;
			}
			Type elementType = parametersCached[1].ParameterType.GetElementType();
			object obj = ((elementType != null && elementType.IsValueType) ? Activator.CreateInstance(elementType) : null);
			object[] array = new object[2]
			{
				BoxSkillType(type),
				obj
			};
			object obj2 = methodInfo.Invoke(null, array);
			if (!(obj2 is bool))
			{
				return false;
			}
			mapped = (bool)obj2;
			if (mapped)
			{
				attribute = array[1];
			}
			return true;
		}
		catch (Exception ex)
		{
			LogBindFailureOnce("TryGetAttributeFor query failed: " + ex.GetBaseException().Message);
			return false;
		}
	}

	private static MethodInfo FindAttributeLevelMethod(Type type, BindingFlags flags)
	{
		return FindMethod(type, new string[1] { "GetAttributeLevel" }, flags, IsAttributeLevelShape);
	}

	private static bool IsAttributeLevelShape(MethodInfo method)
	{
		if (method == null || !IsNumeric(method.ReturnType))
		{
			return false;
		}
		ParameterInfo[] parameters = method.GetParameters();
		if (parameters.Length != 2)
		{
			return false;
		}
		bool flag = AcceptsSkills(parameters[0].ParameterType) || AcceptsPlayer(parameters[0].ParameterType);
		bool flag2 = AcceptsSkills(parameters[1].ParameterType) || AcceptsPlayer(parameters[1].ParameterType);
		return (flag && parameters[1].ParameterType.IsEnum) || (flag2 && parameters[0].ParameterType.IsEnum);
	}

	internal static bool IsManaged(Skills.SkillType type)
	{
		if (!IsActive || type == Skills.SkillType.None || type == Skills.SkillType.All)
		{
			return false;
		}
		EnsureInitialized();
		if (s_managedCache.TryGetValue(type, out var value))
		{
			return value;
		}
		bool flag = false;
		bool flag2 = false;
		if (s_isManagedSkill != null)
		{
			try
			{
				object obj = InvokeOne(s_isManagedSkill, BoxSkillType(type));
				if (obj is bool)
				{
					flag = (bool)obj;
					flag2 = true;
				}
			}
			catch (Exception ex)
			{
				LogBindFailureOnce("Managed-skill query failed: " + ex.GetBaseException().Message);
			}
		}
		if (!flag2 && s_tryGetAttributeFor != null && TryQueryMappedAttribute(type, out var mapped, out var _))
		{
			flag = mapped;
			flag2 = true;
		}
		if (!flag2 && s_getAttributeFor != null)
		{
			try
			{
				object obj2 = InvokeOne(s_getAttributeFor, BoxSkillType(type));
				flag = obj2 != null;
				flag2 = true;
			}
			catch
			{
			}
		}
		if (!flag2)
		{
			if (!s_loggedSemanticFallback && SkillServices.Log != null)
			{
				s_loggedSemanticFallback = true;
				SkillServices.Log.LogWarning("[BES/SR] Mapping capability was not discoverable; using conservative legacy ownership fallback for regular skills. No exact version gate is applied.");
			}
			flag = !IsVirtualSkill(type);
		}
		s_managedCache[type] = flag;
		return flag;
	}

	internal static bool IsVirtualSkill(Skills.SkillType type)
	{
		if (!IsActive || type == Skills.SkillType.None || type == Skills.SkillType.All)
		{
			return false;
		}
		EnsureInitialized();
		if (s_virtualCache.TryGetValue(type, out var value))
		{
			return value;
		}
		bool flag = false;
		if (TryGetLevelSkillType(out var type2) && type == type2)
		{
			flag = true;
		}
		else if (s_isAttributeSkill != null)
		{
			try
			{
				object obj = InvokeOne(s_isAttributeSkill, BoxSkillType(type));
				flag = obj is bool && (bool)obj;
			}
			catch
			{
			}
		}
		s_virtualCache[type] = flag;
		return flag;
	}

	internal static bool OwnsProgression(Skills.SkillType type)
	{
		if (!IsActive)
		{
			return false;
		}
		return IsVirtualSkill(type) || IsManaged(type);
	}

	internal static bool TryGetEffectiveSkillLevel(Skills.SkillType type, out float level)
	{
		return TryGetEffectiveSkillLevel(Player.m_localPlayer, type, out level);
	}

	internal static bool TryGetEffectiveSkillLevel(Player player, Skills.SkillType type, out float level)
	{
		level = 0f;
		if (!IsActive || player == null || type == Skills.SkillType.None)
		{
			return false;
		}
		Skills skills = player.GetSkills();
		if (skills == null)
		{
			return false;
		}
		EnsureInitialized();
		if (s_getSkillLevel != null)
		{
			try
			{
				if (TryInvokeSkillLevel(s_getSkillLevel, player, skills, type, out var level2))
				{
					level = level2;
					return true;
				}
			}
			catch (Exception ex)
			{
				LogBindFailureOnce("Effective skill-level API lookup failed: " + ex.GetBaseException().Message);
			}
		}
		if ((s_tryGetAttributeFor != null || s_getAttributeFor != null) && s_getAttributeLevel != null)
		{
			try
			{
				object attribute = null;
				bool mapped;
				if (s_tryGetAttributeFor != null)
				{
					if (!TryQueryMappedAttribute(type, out mapped, out attribute))
					{
						mapped = false;
					}
				}
				else
				{
					mapped = (attribute = InvokeOne(s_getAttributeFor, BoxSkillType(type))) != null;
				}
				if (mapped && attribute != null && TryInvokeAttributeLevel(s_getAttributeLevel, player, skills, attribute, out var level3))
				{
					level = level3;
					return true;
				}
			}
			catch (Exception ex2)
			{
				LogBindFailureOnce("Effective skill-level lookup failed: " + ex2.GetBaseException().Message);
			}
		}
		try
		{
			level = skills.GetSkillLevel(type);
			return !float.IsNaN(level) && !float.IsInfinity(level);
		}
		catch
		{
			return false;
		}
	}

	private static bool TryInvokeAttributeLevel(MethodInfo method, Player player, Skills skills, object attribute, out float level)
	{
		level = 0f;
		if (method == null || attribute == null)
		{
			return false;
		}
		ParameterInfo[] parametersCached = GetParametersCached(method);
		if (parametersCached.Length != 2)
		{
			return false;
		}
		object obj = (AcceptsSkills(parametersCached[0].ParameterType) ? skills : (AcceptsPlayer(parametersCached[0].ParameterType) ? player : ((parametersCached[0].ParameterType.IsInstanceOfType(attribute) || parametersCached[0].ParameterType.IsEnum) ? attribute : null)));
		object obj2 = (AcceptsSkills(parametersCached[1].ParameterType) ? skills : (AcceptsPlayer(parametersCached[1].ParameterType) ? player : ((parametersCached[1].ParameterType.IsInstanceOfType(attribute) || parametersCached[1].ParameterType.IsEnum) ? attribute : null)));
		if (obj == null || obj2 == null)
		{
			return false;
		}
		object obj3 = InvokeTwo(method, obj, obj2);
		if (obj3 == null)
		{
			return false;
		}
		level = Convert.ToSingle(obj3);
		return !float.IsNaN(level) && !float.IsInfinity(level);
	}

	internal static bool TryGetCharacterProgress(out float level, out float progress)
	{
		return TryGetCharacterProgress(Player.m_localPlayer, out level, out progress);
	}

	internal static bool TryGetCharacterProgress(Player player, out float level, out float progress)
	{
		level = 0f;
		progress = 0f;
		if (!IsActive || player == null)
		{
			return false;
		}
		EnsureInitialized();
		try
		{
			bool flag = false;
			if (s_getCharacterLevel != null)
			{
				object obj = InvokeOne(s_getCharacterLevel, player);
				if (obj != null)
				{
					level = Convert.ToSingle(obj);
					flag = !float.IsNaN(level) && !float.IsInfinity(level);
				}
			}
			Skills skills = player.GetSkills();
			Skills.Skill skill = null;
			if (TryGetLevelSkillType(out var type) && skills != null)
			{
				skill = skills.GetSkill(type);
			}
			if (!flag && skill != null)
			{
				level = skill.m_level;
				flag = !float.IsNaN(level) && !float.IsInfinity(level);
			}
			if (s_getCurrentLevelFraction != null)
			{
				object obj2 = InvokeOne(s_getCurrentLevelFraction, player);
				if (obj2 != null)
				{
					float num = Convert.ToSingle(obj2);
					if (!float.IsNaN(num) && !float.IsInfinity(num))
					{
						progress = Mathf.Clamp01(num);
					}
				}
			}
			else if (skill != null)
			{
				try
				{
					progress = Mathf.Clamp01(skill.GetLevelPercentage());
				}
				catch
				{
					progress = 0f;
				}
			}
			return flag;
		}
		catch (Exception ex)
		{
			LogBindFailureOnce("Character-level lookup failed: " + ex.GetBaseException().Message);
			return false;
		}
	}

	internal static bool TryGetLevelSkillType(out Skills.SkillType type)
	{
		type = Skills.SkillType.None;
		if (!IsActive)
		{
			return false;
		}
		EnsureInitialized();
		if (s_getLevelSkillType == null)
		{
			return false;
		}
		if (s_levelSkillTypeCached)
		{
			type = s_cachedLevelSkillType;
			return type != Skills.SkillType.None && type != Skills.SkillType.All;
		}
		try
		{
			object obj = s_getLevelSkillType.Invoke(null, null);
			if (obj == null)
			{
				return false;
			}
			type = (Skills.SkillType)obj;
			s_cachedLevelSkillType = type;
			s_levelSkillTypeCached = true;
			return type != Skills.SkillType.None && type != Skills.SkillType.All;
		}
		catch
		{
			return false;
		}
	}

	internal static bool RefreshSkillMapping(Player player)
	{
		if (!IsActive || player == null)
		{
			return false;
		}
		EnsureInitialized();
		s_managedCache.Clear();
		s_virtualCache.Clear();
		SkillRuntime.InvalidateAllLevelCache();
		TotalLevelService.Invalidate();
		ResourceCapacityBonus.Invalidate();
		TryInstallNameResolverPatch();
		Skills skills = player.GetSkills();
		if (skills == null)
		{
			return false;
		}
		bool result = false;
		try
		{
			if (s_resetNameLookup != null)
			{
				s_resetNameLookup.Invoke(null, null);
				result = true;
			}
			if (s_invalidateMappingCache != null)
			{
				s_invalidateMappingCache.Invoke(null, null);
				result = true;
			}
			if (s_buildNameLookup != null)
			{
				InvokeOne(s_buildNameLookup, skills);
				result = true;
			}
			if (s_applyAttributes != null)
			{
				InvokeOne(s_applyAttributes, player);
				result = true;
			}
			return result;
		}
		catch (Exception ex)
		{
			LogBindFailureOnce("Skill mapping refresh failed: " + ex.GetBaseException().Message);
			return false;
		}
	}

	internal static string GetAttributeName(Skills.SkillType type)
	{
		if (!IsActive)
		{
			return "n/a";
		}
		EnsureInitialized();
		if (s_tryGetAttributeFor == null && s_getAttributeFor == null)
		{
			return "n/a";
		}
		try
		{
			object attribute = null;
			if (s_tryGetAttributeFor != null)
			{
				if (!TryQueryMappedAttribute(type, out var mapped, out attribute))
				{
					return "n/a";
				}
				if (!mapped)
				{
					return "unassigned";
				}
			}
			else
			{
				attribute = InvokeOne(s_getAttributeFor, BoxSkillType(type));
			}
			return (attribute != null) ? attribute.ToString() : "n/a";
		}
		catch
		{
			return "n/a";
		}
	}

	internal static void Warmup()
	{
		s_initializationAttempted = false;
		s_nextInitializationRetryAt = 0f;
		s_managedCache.Clear();
		s_virtualCache.Clear();
		s_levelSkillTypeCached = false;
		s_cachedLevelSkillType = Skills.SkillType.None;
		SkillRuntime.InvalidateAllLevelCache();
		TotalLevelService.Invalidate();
		ResourceCapacityBonus.Invalidate();
		EnsurePresenceResolved(force: true);
		if (s_isActive && EnsureInitialized())
		{
			TryInstallNameResolverPatch();
		}
	}

	private static void TryInstallNameResolverPatch()
	{
		if (s_nameResolverPatched || s_tryResolveSkillName == null || SkillServices.HarmonyInstance == null)
		{
			return;
		}
		try
		{
			MethodInfo methodInfo = AccessTools.Method(typeof(SkillsReworkedCompat), "SkillsReworkedNameResolverPrefix");
			if (!(methodInfo == null))
			{
				SkillServices.HarmonyInstance.Patch(s_tryResolveSkillName, new HarmonyMethod(methodInfo));
				s_nameResolverPatched = true;
				if (SkillServices.Settings != null && SkillServices.Settings.LogCompatibility.Value && SkillServices.Log != null)
				{
					SkillServices.Log.LogInfo("[BES/SR] Installed BES config-name aliases on SkillsReworked skill resolver.");
				}
			}
		}
		catch (Exception ex)
		{
			LogBindFailureOnce("Could not install BES aliases on SkillsReworked resolver: " + ex.GetBaseException().Message);
		}
	}

	private static bool SkillsReworkedNameResolverPrefix(string __0, ref Skills.SkillType? __result)
	{
		if (!TryResolveBesConfigAlias(__0, out var type))
		{
			return true;
		}
		__result = type;
		return false;
	}

	private static bool TryResolveBesConfigAlias(string value, out Skills.SkillType type)
	{
		type = Skills.SkillType.None;
		if (string.IsNullOrEmpty(value))
		{
			return false;
		}
		string text = NormalizeAlias(value);
		if (string.IsNullOrEmpty(text))
		{
			return false;
		}
		foreach (KeyValuePair<Skills.SkillType, BaseSkill> item in SkillRegistry.Registered)
		{
			BaseSkill value2 = item.Value;
			if (value2 != null && SkillRegistry.IsSkillEnabled(item.Key))
			{
				string text2 = NormalizeAlias(value2.SkillNameEnglish);
				string text3 = NormalizeAlias(value2.InternalKey);
				string text4 = ((int)item.Key).ToString();
				bool flag = item.Key == (Skills.SkillType)15003;
				if (text == "bes" + text2 || text == "bes" + text3 || text == "besskill" + text4 || (!flag && (text == text2 || text == text3)))
				{
					type = item.Key;
					return true;
				}
			}
		}
		return false;
	}

	private static string NormalizeAlias(string value)
	{
		if (string.IsNullOrEmpty(value))
		{
			return string.Empty;
		}
		char[] array = new char[value.Length];
		int num = 0;
		foreach (char c in value)
		{
			if (char.IsLetterOrDigit(c))
			{
				array[num++] = char.ToLowerInvariant(c);
			}
		}
		return (num == 0) ? string.Empty : new string(array, 0, num);
	}

	private static void LogBindFailureOnce(string message)
	{
		if (!s_loggedBindFailure)
		{
			s_loggedBindFailure = true;
			if (SkillServices.Log != null)
			{
				SkillServices.Log.LogWarning("[BES/SR] " + message);
			}
		}
	}
}
