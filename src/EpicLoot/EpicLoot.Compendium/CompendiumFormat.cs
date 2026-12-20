using System;
using System.Collections.Generic;
using UnityEngine;

namespace EpicLoot.Compendium;

internal static class CompendiumFormat
{
	public const string BetterColor = "#8aff8aff";

	public const string WorseColor = "#ff8a8aff";

	public const string NeutralColor = "#c0c0c0ff";

	public const string Dash = "<color=#808080ff>-</color>";

	public static MagicTextTable AddStatTable(MagicPages instance, string firstHeader = "$mod_epicloot_vitals_col_stat")
	{
		return instance.MagicPagesTextArea.AddTable(new MagicTableColumn
		{
			Header = firstHeader,
			Weight = 0.34f,
			Outline = true
		}, new MagicTableColumn
		{
			Header = "$mod_epicloot_vitals_col_base",
			Weight = 0.22f,
			Alignment = TextAnchor.MiddleCenter
		}, new MagicTableColumn
		{
			Header = "$mod_epicloot_vitals_col_epicloot",
			Weight = 0.22f,
			Alignment = TextAnchor.MiddleCenter
		}, new MagicTableColumn
		{
			Header = "$mod_epicloot_vitals_col_total",
			Weight = 0.22f,
			Alignment = TextAnchor.MiddleRight
		});
	}

	public static void AddRow(MagicTextTable table, string name, string baseText, float magicDelta, string totalText, List<string> detail, Func<float, string> formatDelta, bool higherIsBetter = true)
	{
		bool flag = Mathf.Abs(magicDelta) < 0.005f;
		bool flag2 = (higherIsBetter ? (magicDelta > 0f) : (magicDelta < 0f));
		string text;
		if (flag)
		{
			text = "#c0c0c0ff";
		}
		else
		{
			text = (flag2 ? "#8aff8aff" : "#ff8a8aff");
		}
		string[] cells = new string[4]
		{
			name,
			baseText,
			flag ? "<color=#808080ff>-</color>" : formatDelta(magicDelta),
			"<color=" + text + ">" + totalText + "</color>"
		};
		table.AddRow(cells, detail, expanded: true);
	}

	public static string Grey(string text)
	{
		return StatSourceLines.Grey(text);
	}

	public static string Whole(float value)
	{
		return Mathf.RoundToInt(value).ToString();
	}

	public static string OneDecimal(float value)
	{
		return value.ToString("0.#");
	}

	public static string Times(float value)
	{
		return value.ToString("0.#") + "x";
	}

	public static string Percent(float fraction)
	{
		return $"{Mathf.RoundToInt(fraction * 100f)}%";
	}

	public static string SignedPercent(float fraction)
	{
		return Signed(fraction * 100f) + "%";
	}

	public static string Signed(float value, string format = "0")
	{
		string text = Mathf.Abs(value).ToString(format);
		if (!(value < 0f))
		{
			return "+" + text;
		}
		return "-" + text;
	}
}
