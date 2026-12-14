using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.CommunityPatch.Client;

internal enum SnowScope
{
	[LocalizedDescription("CommunityPatch.snow.Objects")] Objects,
	[LocalizedDescription("CommunityPatch.snow.ListedPieces")] ListedPieces,
	[LocalizedDescription("CommunityPatch.snow.AllPieces")] AllPieces
}

[HarmonyPatch(typeof(WearNTear), "UpdateSnowVisual")]
internal static class Snow
{
	private static ConfigEntry<float> percent;
	private static ConfigEntry<bool> north, enabled;
	private static ConfigEntry<SnowScope> scope;
	private static ConfigEntry<string> pieces;
	private static readonly HashSet<string> Listed = new(StringComparer.OrdinalIgnoreCase);
	private static ConditionalWeakTable<WearNTear, Target> targets = new();
	private sealed class Target { internal bool Selected; }

	internal static void Initialize()
	{
		enabled = ExtensionSettings.Bind("CommunityPatch", "Fixes", "Base game: snow cap on objects", true, local: true);
		north = ExtensionSettings.Bind("CommunityPatch", "Snow", "Cap Deep North too", false, local: true);
		percent = ExtensionSettings.Bind("CommunityPatch", "Snow", "Snow cap percent", 10f, new AcceptableValueRange<float>(0, 100), true);
		scope = ExtensionSettings.Bind("CommunityPatch", "Snow", "Cap applies to", SnowScope.Objects, local: true);
		pieces = ExtensionSettings.Bind("CommunityPatch", "Snow", "Capped pieces", "", local: true);
		enabled.SettingChanged += Changed;
		north.SettingChanged += Changed;
		percent.SettingChanged += Changed;
		scope.SettingChanged += Changed;
		pieces.SettingChanged += Changed;
		Configure();
	}

	private static void Configure()
	{
		targets = new();
		Listed.Clear();
		foreach (var id in pieces.Value.Split(',')) if (!string.IsNullOrWhiteSpace(id)) Listed.Add(id.Trim());
	}

	private static void Changed(object sender, EventArgs args)
	{
		Configure();
		if (Settings.Dedicated || !ZNetScene.instance) return;
		foreach (var piece in WearNTear.GetAllInstances())
			if (piece && piece.m_snow) piece.UpdateSnowVisual();
	}

	private static Target Classify(WearNTear item)
	{
		var name = Utils.GetPrefabName(item.gameObject);
		bool selected = scope.Value == SnowScope.AllPieces || Listed.Contains(name);
		if (!selected && scope.Value == SnowScope.Objects && item.TryGetComponent<Piece>(out var piece))
			selected = piece.m_category is Piece.PieceCategory.Crafting or Piece.PieceCategory.Furniture ||
				piece.m_comfortGroup != Piece.ComfortGroup.None || item.GetComponent<Container>() || item.GetComponent<MapTable>() ||
				name.IndexOf("_stack", StringComparison.OrdinalIgnoreCase) >= 0 || name.IndexOf("_pile", StringComparison.OrdinalIgnoreCase) >= 0;
		return new Target { Selected = selected };
	}

	private static void Prefix(WearNTear __instance, out float? __state)
	{
		__state = null;
		if (!enabled.Value || !__instance.m_snow || percent.Value >= 100) return;
		float limit = 0.25f + percent.Value * 0.0075f;
		if (__instance.m_snowBuildup <= limit || !targets.GetValue(__instance, Classify).Selected) return;
		if (!north.Value)
		{
			var biome = __instance.m_biome;
			if (biome == Heightmap.Biome.None) biome = Heightmap.FindBiome(__instance.transform.position);
			if (biome == Heightmap.Biome.DeepNorth) return;
		}
		__state = __instance.m_snowBuildup;
		__instance.m_snowBuildup = limit;
	}

	private static void Finalizer(WearNTear __instance, float? __state)
	{
		if (__state.HasValue) __instance.m_snowBuildup = __state.Value;
	}
}
