using System;
using System.Reflection;
using HarmonyLib;

namespace ValheimCN;

internal static class ProductionLedgerPatch
{
	private static readonly string[][] Producers = new string[5][]
	{
		new string[2] { "ItemDrop+ItemData", "GetTooltip" },
		new string[2] { "ItemDrop", "GetHoverText" },
		new string[2] { "Container", "GetHoverText" },
		new string[2] { "SE_Stats", "GetTooltipString" },
		new string[2] { "StatusEffect", "GetTooltipString" }
	};

	private const int MaxHoverTypes = 96;

	private static readonly string[] HoverProducers = new string[2] { "GetHoverText", "GetHoverName" };

	internal static int Install(Harmony harmony)
	{
		int num = 0;
		int num2 = 0;
		for (int i = 0; i < Producers.Length; i++)
		{
			int num3 = PatchProducer(harmony, Producers[i][0], Producers[i][1]);
			if (num3 > 0)
			{
				num += num3;
			}
			else
			{
				num2++;
			}
		}
		int num4 = PatchHoverables(harmony, num);
		ValheimCNPlugin.Log("生产记账：显式清单挂 " + num + " 个（未找到 " + num2 + " 个）＋ Hoverable 枚举补挂 " + num4 + " 个；未找到不影响既有功能。");
		return num + num4;
	}

	private static int PatchHoverables(Harmony harmony, int already)
	{
		int num = 0;
		try
		{
			Type type = GameTypes.Find("Hoverable");
			if (type == null)
			{
				return 0;
			}
			Type[] types = type.Assembly.GetTypes();
			for (int i = 0; i < types.Length && num < 96; i++)
			{
				Type type2 = types[i];
				if (type2 == null || type2.IsInterface)
				{
					continue;
				}
				try
				{
					if (!type.IsAssignableFrom(type2))
					{
						continue;
					}
				}
				catch (Exception)
				{
					continue;
				}
				MethodInfo[] methods = type2.GetMethods(BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
				foreach (MethodInfo methodInfo in methods)
				{
					if (methodInfo.ReturnType != typeof(string) || methodInfo.ContainsGenericParameters)
					{
						continue;
					}
					bool flag = false;
					for (int k = 0; k < HoverProducers.Length; k++)
					{
						if (methodInfo.Name == HoverProducers[k])
						{
							flag = true;
							break;
						}
					}
					if (flag)
					{
						try
						{
							harmony.Patch(methodInfo, null, new HarmonyMethod(typeof(ProductionLedgerPatch), "Postfix"));
							num++;
						}
						catch (Exception)
						{
						}
					}
				}
			}
		}
		catch (Exception ex3)
		{
			ValheimCNPlugin.Warn("枚举 Hoverable 生产方法失败：" + ex3.Message);
		}
		return num;
	}

	private static int PatchProducer(Harmony harmony, string typeName, string methodName)
	{
		int num = 0;
		try
		{
			Type type = FindGameType(typeName);
			if (type == null)
			{
				return 0;
			}
			MethodInfo[] methods = type.GetMethods(BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			foreach (MethodInfo methodInfo in methods)
			{
				if (!(methodInfo.Name != methodName) && !(methodInfo.ReturnType != typeof(string)))
				{
					try
					{
						harmony.Patch(methodInfo, null, new HarmonyMethod(typeof(ProductionLedgerPatch), "Postfix"));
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

	private static void Postfix(object __instance, object[] __args, ref string __result)
	{
		try
		{
			if (string.IsNullOrEmpty(__result) || __result.Length > 8192)
			{
				return;
			}
			object obj = __instance;
			if (obj == null && __args != null)
			{
				foreach (object obj2 in __args)
				{
					if (obj2 != null)
					{
						Type type = obj2.GetType();
						if (!type.IsPrimitive && !(obj2 is string) && !type.IsEnum)
						{
							obj = obj2;
							break;
						}
					}
				}
			}
			if (obj == null)
			{
				return;
			}
			string text = OwnerLedger.GuidOfProducer(obj);
			if (string.IsNullOrEmpty(text))
			{
				return;
			}
			OwnerLedger.NoteText(text, __result);
			if (__result.Length < 2 || __result[0] != '$' || __result.IndexOf(' ') >= 0)
			{
				return;
			}
			bool flag = true;
			for (int j = 1; j < __result.Length; j++)
			{
				char c = __result[j];
				switch (c)
				{
				default:
					if ((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z'))
					{
						continue;
					}
					break;
				case '0':
				case '1':
				case '2':
				case '3':
				case '4':
				case '5':
				case '6':
				case '7':
				case '8':
				case '9':
				case '_':
					continue;
				}
				flag = false;
				break;
			}
			if (flag)
			{
				OwnerLedger.NoteToken(text, __result);
			}
		}
		catch (Exception)
		{
			LocEngine.NoteSilent("ProductionLedgerPatch.Postfix");
		}
	}

	private static Type FindGameType(string name)
	{
		return GameTypes.Find(name);
	}
}
