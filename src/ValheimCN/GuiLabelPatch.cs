using System;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace ValheimCN;

internal static class GuiLabelPatch
{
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
		num += Patch(harmony, typeof(GUI), "Toolbar", new Type[3]
		{
			typeof(Rect),
			typeof(int),
			typeof(string[])
		});
		num += Patch(harmony, typeof(GUI), "Toolbar", new Type[4]
		{
			typeof(Rect),
			typeof(int),
			typeof(string[]),
			typeof(GUIStyle)
		});
		num += Patch(harmony, typeof(GUI), "SelectionGrid", new Type[4]
		{
			typeof(Rect),
			typeof(int),
			typeof(string[]),
			typeof(int)
		});
		num += Patch(harmony, typeof(GUI), "SelectionGrid", new Type[5]
		{
			typeof(Rect),
			typeof(int),
			typeof(string[]),
			typeof(int),
			typeof(GUIStyle)
		});
		num += Patch(harmony, typeof(GUILayout), "Toolbar", new Type[3]
		{
			typeof(int),
			typeof(string[]),
			typeof(GUILayoutOption[])
		});
		num += Patch(harmony, typeof(GUILayout), "Toolbar", new Type[4]
		{
			typeof(int),
			typeof(string[]),
			typeof(GUIStyle),
			typeof(GUILayoutOption[])
		});
		num += Patch(harmony, typeof(GUILayout), "SelectionGrid", new Type[4]
		{
			typeof(int),
			typeof(string[]),
			typeof(int),
			typeof(GUILayoutOption[])
		});
		num += Patch(harmony, typeof(GUILayout), "SelectionGrid", new Type[5]
		{
			typeof(int),
			typeof(string[]),
			typeof(int),
			typeof(GUIStyle),
			typeof(GUILayoutOption[])
		});
		num += Patch(harmony, typeof(GUI), "Toolbar", new Type[3]
		{
			typeof(Rect),
			typeof(int),
			typeof(GUIContent[])
		});
		num += Patch(harmony, typeof(GUI), "SelectionGrid", new Type[4]
		{
			typeof(Rect),
			typeof(int),
			typeof(GUIContent[]),
			typeof(int)
		});
		num += Patch(harmony, typeof(GUILayout), "Toolbar", new Type[3]
		{
			typeof(int),
			typeof(GUIContent[]),
			typeof(GUILayoutOption[])
		});
		num += Patch(harmony, typeof(GUILayout), "SelectionGrid", new Type[4]
		{
			typeof(int),
			typeof(GUIContent[]),
			typeof(int),
			typeof(GUILayoutOption[])
		});
		num += Patch(harmony, typeof(GUI), "Toolbar", new[] { typeof(Rect), typeof(int), typeof(GUIContent[]), typeof(GUIStyle) });
		num += Patch(harmony, typeof(GUI), "SelectionGrid", new[] { typeof(Rect), typeof(int), typeof(GUIContent[]), typeof(int), typeof(GUIStyle) });
		num += Patch(harmony, typeof(GUILayout), "Toolbar", new[] { typeof(int), typeof(GUIContent[]), typeof(GUIStyle), typeof(GUILayoutOption[]) });
		num += Patch(harmony, typeof(GUILayout), "SelectionGrid", new[] { typeof(int), typeof(GUIContent[]), typeof(int), typeof(GUIStyle), typeof(GUILayoutOption[]) });
		if (num > 0)
		{
			ValheimCNPlugin.Log($"已拦截 {num} 个 IMGUI 文本入口（GUI + GUILayout，string + GUIContent）。");
		}
		return num;
	}

	private static int Patch(Harmony harmony, Type owner, string name, Type[] signature)
	{
		try
		{
			MethodInfo methodInfo = owner.GetMethod(name, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic, null, signature, null);
			if (methodInfo == null)
			{
				return 0;
			}
			harmony.Patch(methodInfo, new HarmonyMethod(typeof(GuiLabelPatch), nameof(Prefix)));
			return 1;
		}
		catch (Exception ex)
		{
			ValheimCNPlugin.Warn("拦截 " + owner.Name + "." + name + " 失败：" + ex.Message);
			return 0;
		}
	}

	private static void Prefix(object[] __args, MethodBase __originalMethod)
	{
		try
		{
			GUIStyle style = null;
			int contentIndex = -1;
			for (int i = 0; i < __args.Length; i++)
			{
				if (__args[i] is GUIStyle explicitStyle)
				{
					style = explicitStyle;
				}
				else if (__args[i] is string or GUIContent or string[] or GUIContent[])
				{
					contentIndex = i;
				}
			}
			if (contentIndex < 0)
			{
				return;
			}

			string method = __originalMethod.Name;
			style ??= method switch
			{
				"Label" => GUI.skin.label,
				"Box" => GUI.skin.box,
				"Toggle" => GUI.skin.toggle,
				"Window" => GUI.skin.window,
				_ => GUI.skin.button
			};
			bool segmented = method == "Toolbar";
			__args[contentIndex] = __args[contentIndex] switch
			{
				string text => TranslateLabel(text, style.richText, arrayItem: false),
				GUIContent content => TranslateContent(content, style.richText, arrayItem: false),
				string[] texts => TranslateArray(texts, style, segmented, TranslateArrayLabel),
				GUIContent[] contents => TranslateArray(contents, style, segmented, TranslateArrayContent),
				_ => __args[contentIndex]
			};
		}
		catch (Exception)
		{
		}
	}

	private static T[] TranslateArray<T>(T[] items, GUIStyle style, bool segmented, Func<T, bool, T> translate)
		where T : class
	{
		GUIStyle first = style;
		GUIStyle middle = style;
		GUIStyle last = style;
		if (segmented && items.Length > 1)
		{
			middle = GUI.skin.FindStyle(style.name + "mid") ?? style;
			first = GUI.skin.FindStyle(style.name + "left") ?? middle;
			last = GUI.skin.FindStyle(style.name + "right") ?? middle;
		}

		T[] output = null;
		for (int i = 0; i < items.Length; i++)
		{
			GUIStyle itemStyle = i == 0 ? first : i == items.Length - 1 ? last : middle;
			T value = translate(items[i], itemStyle.richText);
			if (!Equals(value, items[i]))
			{
				// The same options can be drawn elsewhere with a different style.
				output ??= (T[])items.Clone();
				output[i] = value;
			}
		}
		return output ?? items;
	}

	private static string TranslateArrayLabel(string text, bool richText)
	{
		return TranslateLabel(text, richText, arrayItem: true);
	}

	private static GUIContent TranslateArrayContent(GUIContent content, bool richText)
	{
		return TranslateContent(content, richText, arrayItem: true);
	}

	private static string TranslateLabel(string original, bool richText, bool arrayItem)
	{
		if (string.IsNullOrEmpty(original))
		{
			return original;
		}
		string translated = arrayItem ? TranslateArrayItem(original) : PrefixCore(original);
		return LocEngine.FormatDisplayText(LocEngine.SanitizeOutput(original, translated), richText);
	}

	private static GUIContent TranslateContent(GUIContent content, bool richText, bool arrayItem)
	{
		if (content == null)
		{
			return null;
		}
		string text = TranslateLabel(content.text, richText, arrayItem);
		string tooltip = content.tooltip;
		if (!string.IsNullOrEmpty(tooltip) && (arrayItem ||
			(!ConfigManagerPatches.SuppressImgui && string.IsNullOrEmpty(ConfigManagerPatches.CurrentGuid))))
		{
			try
			{
				tooltip = LocEngine.TranslateGlobalOnly(tooltip);
			}
			catch (Exception)
			{
			}
		}
		// Tooltips can be drawn with a different style from the label.
		return text == content.text && tooltip == content.tooltip
			? content
			: new GUIContent(content) { text = text, tooltip = tooltip };
	}

	private static string TranslateArrayItem(string text)
	{
		if (ConfigManagerPatches.SuppressImgui)
		{
			StringCapturer.Record(text, null);
			return text;
		}
		string currentGuid = ConfigManagerPatches.CurrentGuid;
		if (!string.IsNullOrEmpty(currentGuid))
		{
			string configValue = LocEngine.ConfigValue(currentGuid, text);
			if (!string.IsNullOrEmpty(configValue))
			{
				return configValue;
			}
		}
		string original = text;
		try
		{
			text = LocEngine.TranslateGlobalOnly(original);
		}
		catch
		{
		}
		StringCapturer.Record(original, null);
		return text;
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
}
