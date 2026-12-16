using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using HypnoCode;
using UnityEngine;

namespace ImmersiveTrader;

internal static class BenchCostRow
{
	[HarmonyPatch(typeof(InventoryGui), "UpdateRecipe")]
	internal static class RowPatch
	{
		private static void Prefix(InventoryGui __instance, Player player)
		{
			try
			{
				CraftingStation craftingStation = ((player != null) ? player.GetCurrentCraftingStation() : null);
				if (craftingStation != null && craftingStation.m_name == "$it_traders_bench")
				{
					On(__instance);
				}
				else
				{
					Off();
				}
			}
			catch (Exception ex)
			{
				LogLimit.Warn(Plugin.Log, "bench.row", "The Traders bench's cost row could not be laid: " + ex.Message);
			}
		}
	}

	private const float Size = 0.73f;

	private const int Tiles = 6;

	private static InventoryGui? window;

	private static GameObject[]? games;

	private static GameObject[]? six;

	private static RectTransform[] row = Array.Empty<RectTransform>();

	private static Vector2[] places = Array.Empty<Vector2>();

	private static Vector3[] scales = Array.Empty<Vector3>();

	private static float[] across = Array.Empty<float>();

	private static bool laid;

	private static void Build(InventoryGui gui)
	{
		window = gui;
		games = (six = null);
		laid = false;
		GameObject[] recipeRequirementList = gui.m_recipeRequirementList;
		RectTransform star = ((gui.m_minStationLevelIcon != null) ? (gui.m_minStationLevelIcon.transform.parent as RectTransform) : null);
		if (recipeRequirementList == null || recipeRequirementList.Length != 4 || star == null || recipeRequirementList.Any((GameObject tile) => tile == null || tile.transform.parent != star.parent))
		{
			Plugin.Log.LogWarning("Traders bench: the cost row is not the game's (another mod changed the crafting window); it is left as it is.");
			return;
		}
		List<RectTransform> list = recipeRequirementList.Select((GameObject tile) => (RectTransform)tile.transform).ToList();
		RectTransform[] source = new RectTransform[1] { star }.Concat(list).ToArray();
		places = source.Select((RectTransform tile) => tile.anchoredPosition).ToArray();
		scales = source.Select((RectTransform tile) => tile.localScale).ToArray();
		for (int num = list.Count; num < 6; num++)
		{
			GameObject gameObject = UnityEngine.Object.Instantiate(recipeRequirementList[3], recipeRequirementList[3].transform.parent, worldPositionStays: false);
			gameObject.name = "IT_res_bkg_" + (num + 1);
			list.Add((RectTransform)gameObject.transform);
		}
		games = recipeRequirementList;
		six = list.Select((RectTransform tile) => tile.gameObject).ToArray();
		row = new RectTransform[1] { star }.Concat(list).ToArray();
		float width = list[0].rect.width;
		float gap = Mathf.Max(0f, list[1].anchoredPosition.x - list[0].anchoredPosition.x - width);
		float left = star.anchoredPosition.x - star.rect.width * 0.5f;
		across = row.Select((RectTransform _, int i) => left + (float)i * (width * 0.73f + gap) + width * 0.73f * 0.5f).ToArray();
		Plugin.Log.Check($"Traders bench: the cost row is the star and {6} ingredient tiles at {73f:0} % ({width * 0.73f:0.#} of {width:0.#}), {gap:0.#} apart, {(float)row.Length * width * 0.73f + (float)(row.Length - 1) * gap:0.#} wide.");
	}

	private static void On(InventoryGui gui)
	{
		if (window != gui)
		{
			Build(gui);
		}
		if (six != null)
		{
			gui.m_recipeRequirementList = six;
			for (int i = 0; i < row.Length; i++)
			{
				row[i].anchoredPosition = new Vector2(across[i], places[Math.Min(i, 1)].y);
				row[i].localScale = scales[Math.Min(i, 1)] * 0.73f;
			}
			for (int j = games.Length; j < six.Length; j++)
			{
				six[j].SetActive(value: true);
			}
			laid = true;
		}
	}

	private static void Off()
	{
		if (laid && !(window == null) && six != null && games != null)
		{
			laid = false;
			window.m_recipeRequirementList = games;
			for (int i = 0; i < places.Length; i++)
			{
				row[i].anchoredPosition = places[i];
				row[i].localScale = scales[i];
			}
			for (int j = games.Length; j < six.Length; j++)
			{
				six[j].SetActive(value: false);
			}
		}
	}
}
