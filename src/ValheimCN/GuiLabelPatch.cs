using System;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace ValheimCN;

internal static class GuiLabelPatch
{
	private static bool _imguiNoted;

	internal static int Apply(Harmony harmony)
	{
		int num = 0;
		num += Patch(harmony, typeof(GUI), "Label", new Type[3]
		{
			typeof(Rect),
			typeof(string),
			typeof(GUIStyle)
		});
		num += Patch(harmony, typeof(GUI), "Label", new Type[2]
		{
			typeof(Rect),
			typeof(string)
		});
		num += Patch(harmony, typeof(GUI), "Button", new Type[3]
		{
			typeof(Rect),
			typeof(string),
			typeof(GUIStyle)
		});
		num += Patch(harmony, typeof(GUI), "Button", new Type[2]
		{
			typeof(Rect),
			typeof(string)
		});
		num += Patch(harmony, typeof(GUI), "Toggle", new Type[4]
		{
			typeof(Rect),
			typeof(bool),
			typeof(string),
			typeof(GUIStyle)
		});
		num += Patch(harmony, typeof(GUI), "Toggle", new Type[3]
		{
			typeof(Rect),
			typeof(bool),
			typeof(string)
		});
		num += Patch(harmony, typeof(GUI), "Box", new Type[3]
		{
			typeof(Rect),
			typeof(string),
			typeof(GUIStyle)
		});
		num += Patch(harmony, typeof(GUI), "Box", new Type[2]
		{
			typeof(Rect),
			typeof(string)
		});
		num += Patch(harmony, typeof(GUI), "Window", new Type[4]
		{
			typeof(int),
			typeof(Rect),
			typeof(GUI.WindowFunction),
			typeof(string)
		});
		num += Patch(harmony, typeof(GUI), "Window", new Type[5]
		{
			typeof(int),
			typeof(Rect),
			typeof(GUI.WindowFunction),
			typeof(string),
			typeof(GUIStyle)
		});
		num += Patch(harmony, typeof(GUI), "Window", new Type[4]
		{
			typeof(int),
			typeof(Rect),
			typeof(Func<int>),
			typeof(string)
		});
		num += Patch(harmony, typeof(GUI), "Label", new Type[2]
		{
			typeof(Rect),
			typeof(GUIContent)
		});
		num += Patch(harmony, typeof(GUI), "Label", new Type[3]
		{
			typeof(Rect),
			typeof(GUIContent),
			typeof(GUIStyle)
		});
		num += Patch(harmony, typeof(GUI), "Button", new Type[2]
		{
			typeof(Rect),
			typeof(GUIContent)
		});
		num += Patch(harmony, typeof(GUI), "Button", new Type[3]
		{
			typeof(Rect),
			typeof(GUIContent),
			typeof(GUIStyle)
		});
		num += Patch(harmony, typeof(GUI), "Toggle", new Type[3]
		{
			typeof(Rect),
			typeof(bool),
			typeof(GUIContent)
		});
		num += Patch(harmony, typeof(GUI), "Toggle", new Type[4]
		{
			typeof(Rect),
			typeof(bool),
			typeof(GUIContent),
			typeof(GUIStyle)
		});
		num += Patch(harmony, typeof(GUI), "Box", new Type[2]
		{
			typeof(Rect),
			typeof(GUIContent)
		});
		num += Patch(harmony, typeof(GUI), "Box", new Type[3]
		{
			typeof(Rect),
			typeof(GUIContent),
			typeof(GUIStyle)
		});
		num += Patch(harmony, typeof(GUILayout), "Label", new Type[2]
		{
			typeof(string),
			typeof(GUILayoutOption[])
		});
		num += Patch(harmony, typeof(GUILayout), "Label", new Type[3]
		{
			typeof(string),
			typeof(GUIStyle),
			typeof(GUILayoutOption[])
		});
		num += Patch(harmony, typeof(GUILayout), "Box", new Type[2]
		{
			typeof(string),
			typeof(GUILayoutOption[])
		});
		num += Patch(harmony, typeof(GUILayout), "Box", new Type[3]
		{
			typeof(string),
			typeof(GUIStyle),
			typeof(GUILayoutOption[])
		});
		num += Patch(harmony, typeof(GUILayout), "Button", new Type[2]
		{
			typeof(string),
			typeof(GUILayoutOption[])
		});
		num += Patch(harmony, typeof(GUILayout), "Button", new Type[3]
		{
			typeof(string),
			typeof(GUIStyle),
			typeof(GUILayoutOption[])
		});
		num += Patch(harmony, typeof(GUILayout), "Toggle", new Type[3]
		{
			typeof(bool),
			typeof(string),
			typeof(GUILayoutOption[])
		});
		num += Patch(harmony, typeof(GUILayout), "Toggle", new Type[4]
		{
			typeof(bool),
			typeof(string),
			typeof(GUIStyle),
			typeof(GUILayoutOption[])
		});
		num += Patch(harmony, typeof(GUILayout), "Window", new Type[5]
		{
			typeof(int),
			typeof(Rect),
			typeof(GUI.WindowFunction),
			typeof(string),
			typeof(GUILayoutOption[])
		});
		num += Patch(harmony, typeof(GUILayout), "Window", new Type[6]
		{
			typeof(int),
			typeof(Rect),
			typeof(GUI.WindowFunction),
			typeof(string),
			typeof(GUIStyle),
			typeof(GUILayoutOption[])
		});
		num += Patch(harmony, typeof(GUILayout), "Label", new Type[2]
		{
			typeof(GUIContent),
			typeof(GUILayoutOption[])
		});
		num += Patch(harmony, typeof(GUILayout), "Label", new Type[3]
		{
			typeof(GUIContent),
			typeof(GUIStyle),
			typeof(GUILayoutOption[])
		});
		num += Patch(harmony, typeof(GUILayout), "Button", new Type[2]
		{
			typeof(GUIContent),
			typeof(GUILayoutOption[])
		});
		num += Patch(harmony, typeof(GUILayout), "Button", new Type[3]
		{
			typeof(GUIContent),
			typeof(GUIStyle),
			typeof(GUILayoutOption[])
		});
		num += Patch(harmony, typeof(GUILayout), "Box", new Type[2]
		{
			typeof(GUIContent),
			typeof(GUILayoutOption[])
		});
		num += Patch(harmony, typeof(GUILayout), "Box", new Type[3]
		{
			typeof(GUIContent),
			typeof(GUIStyle),
			typeof(GUILayoutOption[])
		});
		num += Patch(harmony, typeof(GUILayout), "Toggle", new Type[3]
		{
			typeof(bool),
			typeof(GUIContent),
			typeof(GUILayoutOption[])
		});
		num += Patch(harmony, typeof(GUILayout), "Toggle", new Type[4]
		{
			typeof(bool),
			typeof(GUIContent),
			typeof(GUIStyle),
			typeof(GUILayoutOption[])
		});
		num += PatchArray(harmony, typeof(GUI), "Toolbar", new Type[3]
		{
			typeof(Rect),
			typeof(int),
			typeof(string[])
		});
		num += PatchArray(harmony, typeof(GUI), "Toolbar", new Type[4]
		{
			typeof(Rect),
			typeof(int),
			typeof(string[]),
			typeof(GUIStyle)
		});
		num += PatchArray(harmony, typeof(GUI), "SelectionGrid", new Type[4]
		{
			typeof(Rect),
			typeof(int),
			typeof(string[]),
			typeof(int)
		});
		num += PatchArray(harmony, typeof(GUI), "SelectionGrid", new Type[5]
		{
			typeof(Rect),
			typeof(int),
			typeof(string[]),
			typeof(int),
			typeof(GUIStyle)
		});
		num += PatchArray(harmony, typeof(GUILayout), "Toolbar", new Type[3]
		{
			typeof(int),
			typeof(string[]),
			typeof(GUILayoutOption[])
		});
		num += PatchArray(harmony, typeof(GUILayout), "Toolbar", new Type[4]
		{
			typeof(int),
			typeof(string[]),
			typeof(GUIStyle),
			typeof(GUILayoutOption[])
		});
		num += PatchArray(harmony, typeof(GUILayout), "SelectionGrid", new Type[4]
		{
			typeof(int),
			typeof(string[]),
			typeof(int),
			typeof(GUILayoutOption[])
		});
		num += PatchArray(harmony, typeof(GUILayout), "SelectionGrid", new Type[5]
		{
			typeof(int),
			typeof(string[]),
			typeof(int),
			typeof(GUIStyle),
			typeof(GUILayoutOption[])
		});
		num += PatchArrayContent(harmony, typeof(GUI), "Toolbar", new Type[3]
		{
			typeof(Rect),
			typeof(int),
			typeof(GUIContent[])
		});
		num += PatchArrayContent(harmony, typeof(GUI), "SelectionGrid", new Type[4]
		{
			typeof(Rect),
			typeof(int),
			typeof(GUIContent[]),
			typeof(int)
		});
		num += PatchArrayContent(harmony, typeof(GUILayout), "Toolbar", new Type[3]
		{
			typeof(int),
			typeof(GUIContent[]),
			typeof(GUILayoutOption[])
		});
		num += PatchArrayContent(harmony, typeof(GUILayout), "SelectionGrid", new Type[4]
		{
			typeof(int),
			typeof(GUIContent[]),
			typeof(int),
			typeof(GUILayoutOption[])
		});
		if (num > 0)
		{
			ValheimCNPlugin.Log($"已拦截 {num} 个 IMGUI 文本入口（GUI + GUILayout，string + GUIContent）。");
		}
		return num;
	}

	private static int PatchArray(Harmony harmony, Type owner, string name, Type[] signature)
	{
		return PatchArrayCore(harmony, owner, name, signature, content: false);
	}

	private static int PatchArrayContent(Harmony harmony, Type owner, string name, Type[] signature)
	{
		return PatchArrayCore(harmony, owner, name, signature, content: true);
	}

	private static int PatchArrayCore(Harmony harmony, Type owner, string name, Type[] signature, bool content)
	{
		try
		{
			MethodInfo methodInfo = AccessTools.Method(owner, name, signature);
			if (methodInfo == null)
			{
				return 0;
			}
			string methodName;
			if (content)
			{
				string text = null;
				ParameterInfo[] parameters = methodInfo.GetParameters();
				foreach (ParameterInfo parameterInfo in parameters)
				{
					if (parameterInfo.ParameterType == typeof(GUIContent[]))
					{
						text = parameterInfo.Name;
						break;
					}
				}
				methodName = ((text == "content") ? "PrefixContentArrayContent" : "PrefixContentArray");
			}
			else
			{
				methodName = "PrefixTextArray";
			}
			harmony.Patch(methodInfo, new HarmonyMethod(typeof(GuiLabelPatch), methodName));
			return 1;
		}
		catch (Exception ex)
		{
			ValheimCNPlugin.Warn("拦截 " + owner.Name + "." + name + " 失败：" + ex.Message);
			return 0;
		}
	}

	private static void PrefixTextArray(string[] texts)
	{
		if (texts == null)
		{
			return;
		}
		for (int i = 0; i < texts.Length; i++)
		{
			string text = texts[i];
			if (!string.IsNullOrEmpty(text))
			{
				texts[i] = TranslateArrayItem(text);
			}
		}
	}

	private static void PrefixContentArray(GUIContent[] contents)
	{
		RewriteContentArray(contents);
	}

	private static void PrefixContentArrayContent(GUIContent[] content)
	{
		RewriteContentArray(content);
	}

	private static void RewriteContentArray(GUIContent[] arr)
	{
		if (arr == null)
		{
			return;
		}
		foreach (GUIContent gUIContent in arr)
		{
			if (gUIContent == null || string.IsNullOrEmpty(gUIContent.text))
			{
				continue;
			}
			gUIContent.text = TranslateArrayItem(gUIContent.text);
			if (!string.IsNullOrEmpty(gUIContent.tooltip))
			{
				try
				{
					gUIContent.tooltip = LocEngine.StripRichTags(LocEngine.TranslateGlobalOnly(gUIContent.tooltip));
				}
				catch
				{
				}
			}
		}
	}

	private static void NoteImguiOutlet()
	{
		if (!_imguiNoted)
		{
			_imguiNoted = true;
			ValheimCNPlugin.Log("出口取证：IMGUI（OnGUI/自绘面板，host=null）不解析富文本 ⇒ <color=…> 会被当普通文本显示。该出口若出现标签字面量，属出口能力而非词典缺陷。");
		}
	}

	private static string TranslateArrayItem(string t)
	{
		NoteImguiOutlet();
		if (ConfigManagerPatches.SuppressImgui)
		{
			StringCapturer.Record(t, null);
			return t;
		}
		string currentGuid = ConfigManagerPatches.CurrentGuid;
		if (!string.IsNullOrEmpty(currentGuid))
		{
			string text = LocEngine.ConfigValue(currentGuid, t);
			if (!string.IsNullOrEmpty(text))
			{
				return text;
			}
		}
		string text2 = t;
		try
		{
			t = LocEngine.TranslateGlobalOnly(text2);
		}
		catch
		{
		}
		StringCapturer.Record(text2, null);
		return LocEngine.StripRichTags(t);
	}

	private static int Patch(Harmony harmony, Type owner, string name, Type[] signature)
	{
		try
		{
			MethodInfo methodInfo = AccessTools.Method(owner, name, signature);
			if (methodInfo == null)
			{
				return 0;
			}
			bool flag = false;
			ParameterInfo[] parameters = methodInfo.GetParameters();
			for (int i = 0; i < parameters.Length; i++)
			{
				if (parameters[i].ParameterType == typeof(GUIContent))
				{
					flag = true;
					break;
				}
			}
			HarmonyMethod prefix = (flag ? new HarmonyMethod(typeof(GuiLabelPatch), "PrefixContent") : new HarmonyMethod(typeof(GuiLabelPatch), "Prefix"));
			harmony.Patch(methodInfo, prefix);
			return 1;
		}
		catch (Exception ex)
		{
			ValheimCNPlugin.Warn("拦截 " + owner.Name + "." + name + " 失败：" + ex.Message);
			return 0;
		}
	}

	private static void Prefix(ref string text)
	{
		if (!string.IsNullOrEmpty(text))
		{
			text = LocEngine.StripRichTags(PrefixCore(text));
		}
	}

	private static string PrefixCore(string text)
	{
		string original = text;
		string currentGuid = ConfigManagerPatches.CurrentGuid;
		if (!string.IsNullOrEmpty(currentGuid))
		{
			string text2 = LocEngine.ConfigValue(currentGuid, text);
			if (!string.IsNullOrEmpty(text2))
			{
				return text2;
			}
			if (ConfigManagerPatches.SuppressImgui)
			{
				RecordMiss(original, text);
				return text;
			}
			try
			{
				text = LocEngine.TranslateAttributedOnly(text);
			}
			catch (Exception)
			{
			}
			RecordMiss(original, text);
			return text;
		}
		if (ConfigManagerPatches.SuppressImgui)
		{
			RecordMiss(original, text);
			return text;
		}
		try
		{
			text = LocEngine.TranslateGlobalOnly(text);
		}
		catch (Exception)
		{
		}
		RecordMiss(original, text);
		return text;
	}

	private static void RecordMiss(string original, string result)
	{
		if (!string.IsNullOrEmpty(original))
		{
			StringCapturer.Record(original, null);
		}
	}

	private static void PrefixContent(ref GUIContent content)
	{
		if (content == null)
		{
			return;
		}
		string text = content.text;
		string currentGuid = ConfigManagerPatches.CurrentGuid;
		if (!string.IsNullOrEmpty(currentGuid))
		{
			bool flag = false;
			if (!string.IsNullOrEmpty(content.text))
			{
				string text2 = LocEngine.ConfigValue(currentGuid, content.text);
				if (!string.IsNullOrEmpty(text2))
				{
					content.text = text2;
					flag = true;
				}
			}
			if (!flag && !ConfigManagerPatches.SuppressImgui && !string.IsNullOrEmpty(content.text))
			{
				try
				{
					content.text = LocEngine.TranslateAttributedOnly(content.text);
				}
				catch (Exception)
				{
				}
			}
			RecordMiss(text, content.text);
			return;
		}
		if (ConfigManagerPatches.SuppressImgui)
		{
			RecordMiss(text, content.text);
			return;
		}
		try
		{
			if (!string.IsNullOrEmpty(content.text))
			{
				string text3 = content.text;
				content.text = LocEngine.TranslateGlobalOnly(content.text);
				RecordMiss(text3, content.text);
			}
			if (!string.IsNullOrEmpty(content.tooltip))
			{
				content.tooltip = LocEngine.TranslateGlobalOnly(content.tooltip);
			}
		}
		catch (Exception)
		{
		}
	}
}
