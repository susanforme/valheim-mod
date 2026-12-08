using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace ValheimCN;

internal static class FaceHookInstaller
{
	private static Harmony _harmony;

	private static readonly HashSet<string> Done = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

	private static readonly Dictionary<string, int> _resolveTries = new Dictionary<string, int>(StringComparer.Ordinal);

	private static float _next;

	private const float Gap = 5f;

	private const int MaxExtra = 48;

	private static int _installed;

	private static bool _logged;

	private static readonly string[] BuiltinFaces = new string[8] { "Text.set_text", "TMP_Text.set_text", "TextMesh.set_text", "MessageHud.ShowMessage", "MessageHud.MessageAll", "MessageHud.QueueUnlockMsg", "MessageHud.ShowBiomeFoundMsg", "UITooltip.Set" };

	private static readonly string[] AllowPrefixes = new string[12]
	{
		"set_", "Set", "Show", "Add", "Append", "WriteLine", "Write", "Print", "Display", "Draw",
		"Update", "Message"
	};

	private static readonly string[] DenyFragments = new string[13]
	{
		".ctor", "Config", ".Bind", "Prefab", "Command", "Parse", "Load", "Save", "Register", "RPC",
		"net_", "TryGet", "TrySet"
	};

	internal static void Install(Harmony harmony)
	{
		_harmony = harmony;
	}

	internal static void Tick()
	{
		if (_harmony == null)
		{
			return;
		}
		float realtimeSinceStartup = Time.realtimeSinceStartup;
		if (realtimeSinceStartup < _next)
		{
			return;
		}
		_next = realtimeSinceStartup + 5f;
		try
		{
			Run();
		}
		catch (Exception)
		{
			LocEngine.NoteSilent("FaceHookInstaller.Tick");
		}
	}

	private static bool IsSafeFace(string typeName, string methodName)
	{
		if (string.IsNullOrEmpty(typeName) || string.IsNullOrEmpty(methodName))
		{
			return false;
		}
		if (methodName[0] == '<')
		{
			return false;
		}
		string text = typeName + "." + methodName;
		for (int i = 0; i < DenyFragments.Length; i++)
		{
			if (text.IndexOf(DenyFragments[i], StringComparison.OrdinalIgnoreCase) >= 0)
			{
				return false;
			}
		}
		for (int j = 0; j < AllowPrefixes.Length; j++)
		{
			if (methodName.StartsWith(AllowPrefixes[j], StringComparison.Ordinal))
			{
				return true;
			}
		}
		return false;
	}

	private static void Run()
	{
		if (_installed >= 48)
		{
			return;
		}
		List<string> list = FaceIndex.AllFaces();
		if (list.Count == 0)
		{
			return;
		}
		for (int i = 0; i < list.Count; i++)
		{
			if (_installed >= 48)
			{
				break;
			}
			string text = list[i];
			if (string.IsNullOrEmpty(text) || Done.Contains(text) || !text.StartsWith("api:", StringComparison.Ordinal))
			{
				continue;
			}
			string text2 = text.Substring("api:".Length);
			int num = text2.LastIndexOf('.');
			if (num <= 0 || num >= text2.Length - 1)
			{
				Done.Add(text);
				continue;
			}
			string text3 = text2.Substring(0, num);
			string methodName = text2.Substring(num + 1);
			if (IsBuiltin(text3, methodName))
			{
				Done.Add(text);
				continue;
			}
			if (!IsSafeFace(text3, methodName))
			{
				Done.Add(text);
				continue;
			}
			Type type = ResolveUniqueType(text3);
			if (type == null)
			{
				_resolveTries.TryGetValue(text, out var value);
				if (value >= 2)
				{
					Done.Add(text);
					if (ValheimCNPlugin.CfgVerbose != null && ValheimCNPlugin.CfgVerbose.Value)
					{
						ValheimCNPlugin.Log("[面驱动] 放弃解析 " + text + "（类型 " + text3 + " 解析不到或歧义，已标记不再重试）。");
					}
				}
				else
				{
					_resolveTries[text] = value + 1;
				}
			}
			else
			{
				Done.Add(text);
				int num2 = PatchStringOverloads(_harmony, type, methodName);
				if (num2 > 0)
				{
					_installed++;
					ValheimCNPlugin.Log("[面驱动] 按词典声明补挂出口 " + text + "（" + num2 + " 个重载）。");
				}
			}
		}
		if (!_logged && _installed > 0)
		{
			_logged = true;
			ValheimCNPlugin.Log("[面驱动] 已按词典 faces 补挂 " + _installed + " 个出口 hook。");
		}
	}

	private static bool IsBuiltin(string typeName, string methodName)
	{
		string b = typeName + "." + methodName;
		for (int i = 0; i < BuiltinFaces.Length; i++)
		{
			if (string.Equals(BuiltinFaces[i], b, StringComparison.OrdinalIgnoreCase))
			{
				return true;
			}
		}
		return false;
	}

	private static Type ResolveUniqueType(string shortName)
	{
		if (string.IsNullOrEmpty(shortName))
		{
			return null;
		}
		Type type = null;
		Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
		for (int i = 0; i < assemblies.Length; i++)
		{
			Type type2 = null;
			try
			{
				type2 = assemblies[i].GetType(shortName, throwOnError: false);
			}
			catch (Exception)
			{
				continue;
			}
			if (type2 == null)
			{
				try
				{
					type2 = assemblies[i].GetType("Valheim." + shortName, throwOnError: false);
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
		if (type != null)
		{
			return type;
		}
		Type type3 = null;
		for (int j = 0; j < assemblies.Length; j++)
		{
			Type[] types;
			try
			{
				types = assemblies[j].GetTypes();
			}
			catch (Exception)
			{
				continue;
			}
			for (int k = 0; k < types.Length; k++)
			{
				if (string.Equals(types[k].Name, shortName, StringComparison.Ordinal))
				{
					if (type3 != null && type3 != types[k])
					{
						return null;
					}
					type3 = types[k];
				}
			}
		}
		return type3;
	}

	private static int PatchStringOverloads(Harmony harmony, Type t, string methodName)
	{
		int num = 0;
		try
		{
			MethodInfo[] methods = t.GetMethods(BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			MethodInfo method = typeof(TextApiPatches).GetMethod("ArgsPrefix", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			if (method == null)
			{
				return 0;
			}
			foreach (MethodInfo methodInfo in methods)
			{
				if (methodInfo.Name != methodName)
				{
					continue;
				}
				bool flag = false;
				ParameterInfo[] parameters = methodInfo.GetParameters();
				for (int j = 0; j < parameters.Length; j++)
				{
					if (parameters[j].ParameterType == typeof(string))
					{
						flag = true;
						break;
					}
				}
				if (flag)
				{
					try
					{
						harmony.Patch(methodInfo, new HarmonyMethod(method));
						num++;
					}
					catch (Exception)
					{
					}
				}
			}
		}
		catch (Exception)
		{
		}
		return num;
	}
}
