using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

namespace ValheimCN;

internal static class WriteSideLedgerPatch
{
	internal static int Install(Harmony harmony)
	{
		return 0 + PatchConfigSink(harmony) + PatchJotunnSinks(harmony);
	}

	private static int PatchGameLocalizationSink(Harmony harmony)
	{
		try
		{
			MethodBase methodBase = AccessTools.Method(typeof(Localization), "AddWord", new Type[2]
			{
				typeof(string),
				typeof(string)
			});
			if (methodBase == null)
			{
				ValheimCNPlugin.Warn("写端台账：未找到 Localization.AddWord(string,string)，token 写端记账停用。");
				return 0;
			}
			harmony.Patch(methodBase, null, new HarmonyMethod(typeof(WriteSideLedgerPatch), "AddWordPostfix"));
			ValheimCNPlugin.Log("写端台账：已拦截 Localization.AddWord（token 键值记账）。");
			return 1;
		}
		catch (Exception ex)
		{
			ValheimCNPlugin.Warn("挂 Localization.AddWord 失败：" + ex.Message);
			return 0;
		}
	}

	private static void AddWordPostfix(string __0, string __1)
	{
		try
		{
			if (!string.IsNullOrEmpty(__0) && !string.IsNullOrEmpty(__1))
			{
				string text = LocEngine.WalkEmittingMod();
				if (!string.IsNullOrEmpty(text))
				{
					OwnerLedger.NoteWord(text, __0, __1);
				}
			}
		}
		catch (Exception)
		{
		}
	}

	private static int PatchConfigSink(Harmony harmony)
	{
		int num = 0;
		try
		{
			MethodBase constructor = typeof(ConfigDefinition).GetConstructor(new Type[2]
			{
				typeof(string),
				typeof(string)
			});
			if (constructor != null)
			{
				harmony.Patch(constructor, null, new HarmonyMethod(typeof(WriteSideLedgerPatch), "ConfigDefinitionPostfix"));
				num++;
			}
			else
			{
				ValheimCNPlugin.Warn("未能定位 ConfigDefinition(string,string) 构造器，cfg 台账不可用。");
			}
		}
		catch (Exception ex)
		{
			ValheimCNPlugin.Warn("挂 ConfigDefinition 构造器失败：" + ex.Message);
		}
		if (num > 0)
		{
			ValheimCNPlugin.Log("写端台账：已拦截 ConfigDefinition 构造器（cfg 节/键记账）。");
		}
		return num;
	}

	private static void ConfigDefinitionPostfix(object __instance)
	{
		try
		{
			ConfigDefinition configDefinition = __instance as ConfigDefinition;
			if (!(configDefinition == null))
			{
				string text = LocEngine.WalkEmittingMod();
				if (!string.IsNullOrEmpty(text))
				{
					OwnerLedger.NoteCfg(text, configDefinition.Section, configDefinition.Key);
				}
			}
		}
		catch (Exception)
		{
		}
	}

	private static int PatchJotunnSinks(Harmony harmony)
	{
		int num = 0;
		try
		{
			Type type = GameTypes.FindQualified("Jotunn.Managers.PrefabManager");
			if (type != null)
			{
				num += PatchMethod(harmony, type, "AddPrefab", new Type[1] { typeof(GameObject) }, "AddPrefabPostfix");
				num += PatchMethod(harmony, type, "AddPrefab", null, "AddPrefabAnyPostfix");
			}
			Type type2 = GameTypes.FindQualified("Jotunn.Managers.LocalizationManager");
			if (type2 != null)
			{
				num += PatchMethod(harmony, type2, "AddToken", null, "AddTokenPostfix");
				num += PatchMethod(harmony, type2, "AddLocalization", null, "AddLocalizationPostfix");
			}
		}
		catch (Exception ex)
		{
			ValheimCNPlugin.Warn("挂 Jotunn 注册 sink 失败：" + ex.Message);
		}
		if (num > 0)
		{
			ValheimCNPlugin.Log("写端台账：已拦截 " + num + " 个 Jotunn 注册方法（prefab / token）。");
		}
		else
		{
			ValheimCNPlugin.Log("写端台账：未发现 Jotunn 注册 API（未装 Jotunn 或版本不同），不影响既有功能。");
		}
		return num;
	}

	private static int PatchMethod(Harmony harmony, Type t, string name, Type[] paramTypes, string postfixName)
	{
		int num = 0;
		try
		{
			MethodInfo[] methods = t.GetMethods(BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			foreach (MethodInfo methodInfo in methods)
			{
				if (methodInfo.Name != name || methodInfo.ContainsGenericParameters)
				{
					continue;
				}
				if (paramTypes != null)
				{
					ParameterInfo[] parameters = methodInfo.GetParameters();
					if (parameters.Length != paramTypes.Length)
					{
						continue;
					}
					bool flag = true;
					for (int j = 0; j < parameters.Length; j++)
					{
						if (parameters[j].ParameterType != paramTypes[j])
						{
							flag = false;
							break;
						}
					}
					if (!flag)
					{
						continue;
					}
				}
				try
				{
					harmony.Patch(methodInfo, null, new HarmonyMethod(typeof(WriteSideLedgerPatch), postfixName));
					num++;
				}
				catch (Exception)
				{
				}
			}
		}
		catch (Exception)
		{
		}
		return num;
	}

	private static void AddPrefabPostfix(object[] __args)
	{
		try
		{
			if (__args != null && __args.Length != 0)
			{
				GameObject gameObject = __args[0] as GameObject;
				if (!(gameObject == null))
				{
					RecordPrefab(gameObject.name);
				}
			}
		}
		catch (Exception)
		{
		}
	}

	private static void AddPrefabAnyPostfix(object[] __args)
	{
		try
		{
			if (__args == null || __args.Length == 0)
			{
				return;
			}
			object obj = __args[0];
			if (obj == null)
			{
				return;
			}
			if (obj is GameObject gameObject)
			{
				RecordPrefab(gameObject.name);
				return;
			}
			string text = ReadStringMember(obj, "Name");
			if (string.IsNullOrEmpty(text) && ReadMember(obj, "Prefab") is GameObject gameObject2)
			{
				text = gameObject2.name;
			}
			RecordPrefab(text);
		}
		catch (Exception)
		{
		}
	}

	private static void AddTokenPostfix(object[] __args)
	{
		try
		{
			if (__args == null || __args.Length < 2)
			{
				return;
			}
			string text = __args[0] as string;
			string text2 = __args[1] as string;
			string text3 = LocEngine.WalkEmittingMod();
			if (!string.IsNullOrEmpty(text3))
			{
				if (!string.IsNullOrEmpty(text))
				{
					OwnerLedger.NoteToken(text3, text);
				}
				if (!string.IsNullOrEmpty(text2))
				{
					OwnerLedger.NoteText(text3, text2);
				}
			}
		}
		catch (Exception)
		{
		}
	}

	private static void AddLocalizationPostfix(object[] __args)
	{
		try
		{
			if (__args == null || __args.Length < 2 || !(__args[1] is IDictionary<string, string> dictionary))
			{
				return;
			}
			string text = LocEngine.WalkEmittingMod();
			if (string.IsNullOrEmpty(text))
			{
				return;
			}
			foreach (KeyValuePair<string, string> item in dictionary)
			{
				if (!string.IsNullOrEmpty(item.Key))
				{
					OwnerLedger.NoteToken(text, item.Key);
				}
				if (!string.IsNullOrEmpty(item.Value))
				{
					OwnerLedger.NoteText(text, item.Value);
				}
			}
		}
		catch (Exception)
		{
		}
	}

	private static void RecordPrefab(string name)
	{
		if (!string.IsNullOrEmpty(name))
		{
			string text = LocEngine.WalkEmittingMod();
			if (!string.IsNullOrEmpty(text))
			{
				OwnerLedger.NotePrefab(text, name);
			}
		}
	}

	private static object ReadMember(object o, string member)
	{
		try
		{
			Type type = o.GetType();
			PropertyInfo property = type.GetProperty(member, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			if (property != null && property.CanRead)
			{
				return property.GetValue(o, null);
			}
			FieldInfo field = type.GetField(member, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			if (field != null)
			{
				return field.GetValue(o);
			}
		}
		catch (Exception)
		{
		}
		return null;
	}

	private static string ReadStringMember(object o, string member)
	{
		return ReadMember(o, member) as string;
	}
}
