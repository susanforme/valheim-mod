using System.Collections.Generic;
using BepInEx.Configuration;
using Jotunn.Managers;
using UnityEngine;

namespace Common;

internal static class PieceConfigDrawer
{
	private static readonly Dictionary<string, bool> Expanded = new Dictionary<string, bool>();

	private static readonly Dictionary<object, List<string[]>> CostRows = new Dictionary<object, List<string[]>>();

	private static int _order = 0;

	internal static void Attach(PieceLoader.BuildPiece jp)
	{
		ConfigDrawHelpers.Hide(jp.Cfgs.RequiresWorkbench);
		ConfigDrawHelpers.Hide(jp.Cfgs.Workbench);
		ConfigDrawHelpers.Hide(jp.Cfgs.PieceCategory);
		ConfigDrawHelpers.Hide(jp.Cfgs.PieceCost);
		ConfigurationManagerAttributes attributes = ConfigDrawHelpers.GetAttributes(jp.Cfgs.Enabled);
		if (attributes != null)
		{
			attributes.CustomDrawer = (ConfigEntryBase _) =>
			{
				Draw(jp);
			};
			attributes.HideSettingName = true;
			attributes.HideDefaultButton = true;
			attributes.Category = "Building Pieces";
			attributes.Order = _order--;
		}
	}

	private static void Draw(PieceLoader.BuildPiece jp)
	{
		ConfigDrawHelpers.EnsureStyles();
		GUILayout.BeginVertical(GUI.skin.box);
		bool flag = Expanded.TryGetValue(jp.Name, out var value) & value;
		if (GUILayout.Button((flag ? "▾ " : "▸ ") + EpicText.Display(jp.Name), ConfigDrawHelpers.HeaderButton))
		{
			flag = !flag;
			Expanded[jp.Name] = flag;
		}
		if (flag)
		{
			int num;
			if (SynchronizationManager.Instance != null)
			{
				num = (SynchronizationManager.Instance.PlayerIsAdmin ? 1 : 0);
				if (num == 0)
				{
					GUILayout.Label(EpicText.Display("Server-controlled – admin only."), ConfigDrawHelpers.Dim);
				}
			}
			else
			{
				num = 1;
			}
			bool enabled = GUI.enabled;
			GUI.enabled = (byte)num != 0;
			ConfigDrawHelpers.GroupHeader("Settings");
			ConfigDrawHelpers.DrawBool("Enabled", jp.Cfgs.Enabled);
			ConfigDrawHelpers.DrawBool("Requires workbench", jp.Cfgs.RequiresWorkbench);
			ConfigDrawHelpers.DrawString("Workbench", jp.Cfgs.Workbench);
			ConfigDrawHelpers.DrawChoice("Piece category", jp.Cfgs.PieceCategory);
			DrawCostEditor(jp);
			GUI.enabled = enabled;
		}
		GUILayout.EndVertical();
	}

	private static void DrawCostEditor(PieceLoader.BuildPiece jp)
	{
		ConfigEntry<string> pieceCost = jp.Cfgs.PieceCost;
		ConfigDrawHelpers.GroupHeader("Building Cost");
		if (!CostRows.TryGetValue(pieceCost, out var value))
		{
			value = ItemConfigDrawer.ParseCsv(pieceCost.Value, 3);
			CostRows[pieceCost] = value;
		}
		GUILayout.BeginHorizontal();
		GUILayout.Label(EpicText.Display("Resource (prefab)"), GUILayout.Width(200f));
		GUILayout.Label(EpicText.Display("Amount"), GUILayout.Width(60f));
		GUILayout.Label(EpicText.Display("Refund"), GUILayout.Width(90f));
		GUILayout.EndHorizontal();
		for (int i = 0; i < value.Count; i++)
		{
			string[] array = value[i];
			GUILayout.BeginHorizontal();
			array[0] = GUILayout.TextField(array[0] ?? "", GUILayout.Width(200f));
			array[1] = ItemConfigDrawer.DigitsOnly(GUILayout.TextField(array[1] ?? "", GUILayout.Width(60f)));
			bool flag = (array[2] ?? "").Trim().ToLower() != "false";
			bool flag2 = GUILayout.Toggle(flag, flag ? " refundable" : " no refund", GUILayout.Width(110f));
			array[2] = (flag2 ? "true" : "false");
			bool flag3 = GUILayout.Button("✕", GUILayout.Width(26f));
			GUILayout.EndHorizontal();
			if (flag3)
			{
				value.RemoveAt(i);
				i--;
			}
		}
		GUILayout.BeginHorizontal();
		if (GUILayout.Button(EpicText.Display("Add resource"), GUILayout.Width(120f)))
		{
			value.Add(new string[3] { "", "1", "true" });
		}
		if (GUILayout.Button(EpicText.Display("Apply"), GUILayout.Width(80f)))
		{
			pieceCost.Value = ItemConfigDrawer.SerializeCsv(value);
		}
		if (GUILayout.Button(EpicText.Display("Reload"), GUILayout.Width(80f)))
		{
			CostRows[pieceCost] = ItemConfigDrawer.ParseCsv(pieceCost.Value, 3);
		}
		GUILayout.EndHorizontal();
		GUILayout.Label(EpicText.Display("Applied: ") + pieceCost.Value, ConfigDrawHelpers.Dim);
	}
}
