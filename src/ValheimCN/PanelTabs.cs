using System;
using System.Collections.Generic;
using System.IO;
using BepInEx;
using BepInEx.Bootstrap;
using UnityEngine;
using UnityEngine.UI;

namespace ValheimCN;

internal static class PanelTabs
{
	private const float RowH = 36f;

	private const float Gap = 3f;

	private const float RowTop = 33f;

	private static readonly HashSet<string> LibraryGuids = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "denikson-BepInExPack_Valheim", "BepInEx.Harmony", "BepInEx.Preloader", "com.jotunn.jotunn", "Jotunn", "YamlDotNet", "com.ValheimModding.NewtonsoftJsonDetector", "com.ValheimModding.YamlDotNetDetector", "_shudnal.ConditionalConfigSync", ValheimCNPlugin.GUID };

	private const string RequestFormUrl = "https://docs.qq.com/form/page/DUHhtbW9RdXF3Z0dJ";

	private static HashSet<string> _requested;

	private static readonly string RequestedFile = Path.Combine(LocEngine.DictDir, "requested.txt");

	private static float W(RectTransform content)
	{
		return content.rect.width;
	}

	private static void SetContentHeight(RectTransform content, float bottomY, float pad)
	{
		float num = 0f - bottomY + pad;
		if (num < 0f)
		{
			num = 0f;
		}
		content.sizeDelta = new Vector2(content.sizeDelta.x, num);
	}

	internal static void BuildLocalized(RectTransform content)
	{
		IList<ModDictionary> dictionaries = LocEngine.Dictionaries;
		if (dictionaries == null || dictionaries.Count == 0)
		{
			EmptyHint(content, "还没有安装任何汉化词典。", "把词典 JSON 放进 BepInEx/config/ValheimCN/ 后重启游戏。");
			SetContentHeight(content, -170f, 8f);
			return;
		}
		float w = W(content);
		List<ModDictionary> list = new List<ModDictionary>();
		int num = 0;
		for (int i = 0; i < dictionaries.Count; i++)
		{
			if (dictionaries[i].Active)
			{
				list.Add(dictionaries[i]);
			}
			else
			{
				num++;
			}
		}
		int num2 = 0;
		int num3 = 0;
		for (int j = 0; j < list.Count; j++)
		{
			num2 += list[j].Regexes.Count + list[j].GlobalExact.Count + list[j].GlobalRegexes.Count + list[j].GlobalAnchors.Count + list[j].DeclaredTokens.Count;
			num3 += list[j].ConfigSections.Count + list[j].ConfigNames.Count + list[j].ConfigDescriptions.Count + list[j].ConfigValues.Count;
		}
		UICore.Place(UICore.Rect(UICore.Label(content, "Summary", $"已生效 {list.Count} 个 MOD，共 {num2} 条词条、{num3} 条配置。", 14, UICore.GrayText, TextAnchor.MiddleLeft).gameObject), 0f, 0f, w, 22f);
		float num4 = -33f;
		for (int k = 0; k < list.Count; k++)
		{
			BuildDictRow(content, list[k], num4, k % 2 == 1);
			num4 -= 39f;
		}
		num4 += 3f;
		List<string> list2 = new List<string>();
		for (int l = 0; l < list.Count; l++)
		{
			if (!string.IsNullOrEmpty(list[l].MismatchNote))
			{
				list2.Add(RowNameOf(list[l]));
			}
		}
		string text = null;
		if (num > 0)
		{
			text = $"另有 {num} 份词典未生效（未订阅对应的原版 MOD），见「未生效」页。";
		}
		if (list2.Count > 0)
		{
			string text2 = ((list2.Count <= 3) ? string.Join("、", list2) : (list2[0] + $" 等 {list2.Count} 个 MOD")) + " 出了新版本。已汉化的文字照常生效；如发现未翻译的文案，请到「请求汉化」页提交反馈。";
			text = ((text == null) ? "" : (text + "\n")) + "「MOD 有新版」：" + text2;
		}
		float num5 = 0f;
		if (text != null)
		{
			num5 = ((list2.Count > 0) ? 58f : 30f);
			UICore.Place(UICore.Rect(UICore.Paragraph(content, "Note", text, 12, (list2.Count > 0) ? UICore.WarnColor : UICore.DimText, TextAnchor.UpperLeft).gameObject), 0f, num4 - 6f, w, num5);
		}
		SetContentHeight(content, num4 - 6f - num5, 8f);
	}

	private static string RowNameOf(ModDictionary d)
	{
		if (!string.IsNullOrEmpty(d.DisplayName))
		{
			return d.DisplayName;
		}
		if (!string.IsNullOrEmpty(d.TargetName))
		{
			return d.TargetName;
		}
		return Path.GetFileNameWithoutExtension(d.FilePath);
	}

	private static void BuildDictRow(RectTransform content, ModDictionary d, float y, bool alt)
	{
		Image image = UICore.MakeRowStretch(content, "Row", y, 36f, alt ? UICore.RowAltColor : UICore.RowColor);
		bool flag = d.Active && !string.IsNullOrEmpty(d.MismatchNote);
		Transform transform = image.transform;
		UnityEngine.Color color;
		if (d.Active)
		{
			color = (flag ? UICore.WarnColor : UICore.OkColor);
		}
		else
		{
			color = UICore.DimText;
		}
		UICore.Place(UICore.Rect(UICore.Box(transform, "Bar", color).gameObject), 0f, 0f, 4f, 36f);
		UICore.PlaceFill(UICore.Rect(UICore.LabelFit(text: RowNameOf(d), parent: image.transform, name: "Name", size: 15, minSize: 11, color: UICore.TextColor, anchor: TextAnchor.MiddleLeft).gameObject), 12f, 514f, 0f, 36f);
		UICore.PlaceRight(UICore.Rect(UICore.Label(image.transform, "Ver", string.IsNullOrEmpty(d.TargetVersion) ? "" : ("v" + d.TargetVersion), 12, UICore.DimText, TextAnchor.MiddleLeft).gameObject), 432f, 0f, 70f, 36f);
		int num = d.GlobalExact.Count + d.GlobalAnchors.Count + d.DeclaredTokens.Count;
		int num2 = d.Regexes.Count + d.GlobalRegexes.Count;
		int num3 = d.ConfigSections.Count + d.ConfigNames.Count + d.ConfigDescriptions.Count + d.ConfigValues.Count;
		int count = d.LoadingTips.Count;
		List<string> list = new List<string>();
		if (num > 0)
		{
			list.Add($"词条 {num}");
		}
		if (num2 > 0)
		{
			list.Add($"模板 {num2}");
		}
		if (num3 > 0)
		{
			list.Add($"配置说明 {num3}");
		}
		if (count > 0)
		{
			list.Add($"加载提示 {count}");
		}
		UICore.PlaceRight(UICore.Rect(UICore.Label(image.transform, "Count", string.Join(" · ", list), 12, UICore.GrayText, TextAnchor.MiddleLeft).gameObject), 124f, 0f, 300f, 36f);
		UICore.PlaceRight(UICore.Rect(UICore.Label(text: (!d.Active) ? "未生效" : (flag ? "已生效·有新版" : "已生效"), color: (!d.Active) ? UICore.DimText : (flag ? UICore.WarnColor : UICore.OkColor), parent: image.transform, name: "Status", size: 13, anchor: TextAnchor.MiddleRight).gameObject), 12f, 0f, 104f, 36f);
	}

	internal static void BuildInactive(RectTransform content)
	{
		IList<ModDictionary> dictionaries = LocEngine.Dictionaries;
		List<ModDictionary> list = new List<ModDictionary>();
		if (dictionaries != null)
		{
			for (int i = 0; i < dictionaries.Count; i++)
			{
				if (!dictionaries[i].Active)
				{
					list.Add(dictionaries[i]);
				}
			}
		}
		if (list.Count == 0)
		{
			EmptyHint(content, "所有词典均已生效。", "未启用源 MOD（未订阅或未安装）的词典才会显示在这里。");
			SetContentHeight(content, -170f, 8f);
			return;
		}
		float w = W(content);
		UICore.Place(UICore.Rect(UICore.Label(content, "Summary", $"未生效 {list.Count} 份词典。", 14, UICore.GrayText, TextAnchor.MiddleLeft).gameObject), 0f, 0f, w, 22f);
		UICore.Place(UICore.Rect(UICore.Paragraph(content, "Explain", "这些词典对应的原版 MOD 未订阅（或未安装、加载失败），当前不起作用。\n词典会自动跳过、不会出错；订阅/安装原版 MOD 后重启游戏，会自动转为已生效。", 12, UICore.DimText, TextAnchor.UpperLeft).gameObject), 0f, -26f, w, 40f);
		float num = -77f;
		for (int j = 0; j < list.Count; j++)
		{
			BuildDictRow(content, list[j], num, j % 2 == 1);
			num -= 39f;
		}
		num += 3f;
		SetContentHeight(content, num - 6f, 8f);
	}

	internal static void BuildRequest(RectTransform content)
	{
		float w = W(content);
		UICore.Place(UICore.Rect(UICore.Paragraph(content, "Intro", "以下 MOD 已经加载，但还没有对应的汉化词典。点右侧「请求」按钮，会自动复制 MOD 名并打开收集表，回到网页粘贴到第 1 题提交即可。", 14, UICore.GrayText, TextAnchor.UpperLeft).gameObject), 0f, 0f, w, 40f);
		Text status = UICore.Label(content, "Status", "", 13, UICore.OkColor, TextAnchor.MiddleLeft);
		UICore.Place(UICore.Rect(status.gameObject), 0f, -42f, w, 20f);
		List<(string, string)> pendingMods = GetPendingMods();
		UICore.Place(UICore.Rect(UICore.Label(content, "Head", $"待汉化名单（{pendingMods.Count}）", 15, UICore.AccentColor, TextAnchor.MiddleLeft).gameObject), 0f, -70f, w, 24f);
		if (pendingMods.Count == 0)
		{
			UICore.Place(UICore.Rect(UICore.Paragraph(content, "None", "当前加载的 MOD 都已有汉化，暂时没有待办项。", 13, UICore.OkColor, TextAnchor.UpperLeft).gameObject), 0f, -100f, w, 28f);
			SetContentHeight(content, -128f, 8f);
			return;
		}
		float num = -100f;
		float num2 = 39f;
		float num3 = 64f;
		for (int i = 0; i < pendingMods.Count; i++)
		{
			(string, string) tuple = pendingMods[i];
			float y = num - (float)i * num2;
			Image image = UICore.MakeRowStretch(content, "Row" + i, y, 36f, (i % 2 == 1) ? UICore.RowAltColor : UICore.RowColor);
			UICore.PlaceFill(UICore.Rect(UICore.LabelFit(image.transform, "Name", tuple.Item2, 14, 11, UICore.TextColor, TextAnchor.MiddleLeft).gameObject), 12f, num3 + 24f, 0f, 36f);
			string g = tuple.Item1;
			string n = tuple.Item2;
			bool flag = HasRequested(g, n);
			Button reqBtn = UICore.MakeButton(image.transform, flag ? "已请求" : "请求", 0f, 4f, num3, 28f, null);
			UICore.PlaceRight(UICore.Rect(reqBtn.gameObject), 8f, -4f, num3, 28f);
			if (flag)
			{
				reqBtn.interactable = false;
				continue;
			}
			reqBtn.onClick.AddListener(() =>
			{
				RecordRequest(g, n, status, reqBtn);
			});
		}
		float num4 = num - (float)(pendingMods.Count - 1) * num2 - 36f;
		UICore.Place(UICore.Rect(UICore.Paragraph(content, "Tip", "已请求的 MOD 会保持「已请求」禁用态，不重复计数；想重新提交可删掉 config/ValheimCN/requested.txt。", 12, UICore.DimText, TextAnchor.UpperLeft).gameObject), 0f, num4 - 12f, w, 30f);
		SetContentHeight(content, num4 - 12f - 30f, 8f);
	}

	private static void RecordRequest(string guid, string name, Text status, Button btn)
	{
		string systemCopyBuffer = (string.IsNullOrEmpty(guid) ? name : (name + " (" + guid + ")"));
		try
		{
			GUIUtility.systemCopyBuffer = systemCopyBuffer;
		}
		catch
		{
		}
		Application.OpenURL("https://docs.qq.com/form/page/DUHhtbW9RdXF3Z0dJ".Replace("{mod}", Uri.EscapeDataString(name ?? "")).Replace("{guid}", Uri.EscapeDataString(guid ?? "")));
		if (status != null)
		{
			status.text = "已打开收集表：" + name + "（名称已复制，去网页 Ctrl+V 粘贴到第 1 题后提交）";
		}
		MarkRequested(guid, name);
		SetRequested(btn);
	}

	private static void SetRequested(Button btn)
	{
		if (!(btn == null))
		{
			Text componentInChildren = btn.GetComponentInChildren<Text>();
			if (componentInChildren != null)
			{
				componentInChildren.text = "已请求";
			}
			btn.interactable = false;
		}
	}

	private static void EnsureRequested()
	{
		if (_requested != null)
		{
			return;
		}
		_requested = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		try
		{
			if (!File.Exists(RequestedFile))
			{
				return;
			}
			string[] array = File.ReadAllLines(RequestedFile);
			for (int i = 0; i < array.Length; i++)
			{
				string text = array[i].Trim();
				if (text.Length > 0)
				{
					_requested.Add(text);
				}
			}
		}
		catch
		{
		}
	}

	private static string ReqKey(string guid, string name)
	{
		if (!string.IsNullOrEmpty(guid))
		{
			return guid;
		}
		return name;
	}

	private static bool HasRequested(string guid, string name)
	{
		EnsureRequested();
		return _requested.Contains(ReqKey(guid, name));
	}

	private static void MarkRequested(string guid, string name)
	{
		EnsureRequested();
		string text = ReqKey(guid, name);
		if (_requested.Contains(text))
		{
			return;
		}
		_requested.Add(text);
		try
		{
			File.AppendAllText(RequestedFile, text + "\n");
		}
		catch
		{
		}
	}

	private static List<(string guid, string name)> GetPendingMods()
	{
		HashSet<string> hashSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		IList<ModDictionary> dictionaries = LocEngine.Dictionaries;
		if (dictionaries != null)
		{
			for (int i = 0; i < dictionaries.Count; i++)
			{
				for (int j = 0; j < dictionaries[i].TargetGuids.Length; j++)
				{
					hashSet.Add(dictionaries[i].TargetGuids[j]);
				}
				if (!string.IsNullOrEmpty(dictionaries[i].TargetName))
				{
					hashSet.Add(dictionaries[i].TargetName);
				}
			}
		}
		List<(string, string)> list = new List<(string, string)>();
		HashSet<string> hashSet2 = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		try
		{
			foreach (KeyValuePair<string, PluginInfo> pluginInfo in Chainloader.PluginInfos)
			{
				PluginInfo value = pluginInfo.Value;
				if (value != null && !LibraryGuids.Contains(pluginInfo.Key) && !hashSet.Contains(pluginInfo.Key) && !hashSet.Contains(value.Metadata?.Name ?? ""))
				{
					string text = value.Metadata?.Name;
					if (string.IsNullOrEmpty(text))
					{
						text = pluginInfo.Key;
					}
					if (!hashSet2.Contains(text))
					{
						hashSet2.Add(text);
						list.Add((pluginInfo.Key, text));
					}
				}
			}
		}
		catch (Exception)
		{
		}
		list.Sort(((string guid, string name) a, (string guid, string name) b) => string.Compare(a.name, b.name, StringComparison.OrdinalIgnoreCase));
		return list;
	}

	private static void EmptyHint(RectTransform content, string title, string sub)
	{
		float w = W(content);
		UICore.Place(UICore.Rect(UICore.Label(content, "EmptyTitle", title, 15, UICore.TextColor, TextAnchor.MiddleCenter).gameObject), 0f, -100f, w, 26f);
		UICore.Place(UICore.Rect(UICore.Paragraph(content, "EmptySub", sub, 13, UICore.DimText, TextAnchor.UpperCenter).gameObject), 0f, -130f, w, 40f);
	}
}
