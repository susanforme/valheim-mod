// Searica AdvancedTerrainModifiers 1.6.2. Tool IDs match existing worlds and the Chinese dictionary.
using System;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.TerrainTools;

internal static class TerrainModule
{
	internal static ConfigEntry<bool> Enabled, Radius, Sharpness, Shovel, Hover, HoeStaminaUsage;
	internal static ConfigEntry<float> MaxRadius, CheckRadius;
	private static ConfigEntry<float> radiusStep, sharpnessStep;
	private static ConfigEntry<KeyCode> radiusKey, sharpnessKey;
	private static bool dirty, wasReady;
	private static ZNet session;
	private static Piece selected;
	private static float size, edge, height;
	private static Transform preview;
	private static Vector3 originalScale;
	private static bool scrolling;
	private static int lastWheel = -1;
	internal static bool Active => Enabled?.Value == true && Settings.Ready;
	internal static void Initialize()
	{
		string main = "Terrain - Global", group = Loc.T("TerrainModule.Terrain_tool");
		Enabled = Settings.Module(main, "Enabled", true, group, Loc.T("TerrainModule.Enabled"),
			Loc.T("config.TerrainModule.Enabled.help"));
		HoeStaminaUsage = Settings.Module(main, "HoeStaminaUsage", false, group, Loc.T("terrain.hoeStamina.name"),
			Loc.T("terrain.hoeStamina.help"));
		Shovel = Settings.Module("Terrain - Shovel", "Shovel", true, group, Loc.T("TerrainModule.Shovel"),
			Loc.T("config.TerrainModule.Shovel.help"));
		CheckRadius = Settings.Module(main, "placementCheckRadius", .9f, group, Loc.T("TerrainModule.placement_Check_Radius"),
			Loc.T("config.TerrainModule.placementCheckRadius.help"), range: new AcceptableValueRange<float>(0, 1));
		Hover = Settings.Module(main, "HoverInfo", true, group, Loc.T("TerrainModule.Hover_Info"), Loc.T("config.TerrainModule.HoverInfo.help"), local: true);
		const string r = "Terrain - Radius", s = "Terrain - Sharpness";
		Radius = Settings.Module(r, "Radius Modifier", true, group, Loc.T("TerrainModule.Radius_Modifier"), Loc.T("config.TerrainModule.Radius_Modifier.help"));
		MaxRadius = Settings.Module(r, "Max Radius", 10f, group, Loc.T("TerrainModule.Max_Radius"), Loc.T("config.TerrainModule.Max_Radius.help"),
			range: new AcceptableValueRange<float>(4, 20));
		radiusKey = Settings.Module(r, "Adjust Radius Key", KeyCode.LeftShift, group, Loc.T("TerrainModule.Adjust_Radius_Key"), Loc.T("config.TerrainModule.Adjust_Radius_Key.help"), local: true);
		radiusStep = Settings.Module(r, "Radius Scroll Speed", .1f, group, Loc.T("TerrainModule.Radius_Scroll_Speed"), Loc.T("config.TerrainModule.Radius_Scroll_Speed.help"), local: true,
			range: new AcceptableValueRange<float>(-1, 1));
		Sharpness = Settings.Module(s, "Sharpness Modifier", true, group, Loc.T("TerrainModule.Sharpness_Modifier"), Loc.T("config.TerrainModule.Sharpness_Modifier.help"));
		sharpnessKey = Settings.Module(s, "Adjust Sharpness Key", KeyCode.LeftAlt, group, Loc.T("TerrainModule.Adjust_Sharpness_Key"), Loc.T("config.TerrainModule.Adjust_Sharpness_Key.help"), local: true);
		sharpnessStep = Settings.Module(s, "Sharpness Scroll Speed", .3f, group, Loc.T("TerrainModule.Sharpness_Scroll_Speed"), Loc.T("config.TerrainModule.Sharpness_Scroll_Speed.help"), local: true,
			range: new AcceptableValueRange<float>(-1, 1));
		foreach (var option in new[] { Enabled, Shovel, Radius, Sharpness }) option.SettingChanged += Refresh;
		MaxRadius.SettingChanged += Refresh;
		foreach (var tool in TerrainCatalog.Tools)
		{
			if (!tool.Custom) continue;
			string section = tool.Item switch { "Cultivator" => "Cultivator", "ATM_Shovel" => "Shovel", _ => "Hoe" };
			string label = section switch { "Cultivator" => Loc.T("TerrainModule.Cultivator"), "Shovel" => Loc.T("TerrainCatalog.Shovel"), _ => Loc.T("Rules.Hoe") };
			tool.Option = Settings.Module("Terrain - " + section, tool.Id, true, Loc.T("TerrainModule.Terrain_tools") + label, Loc.PieceName(tool.Name), Loc.PieceName(tool.Description));
			tool.Option.SettingChanged += Refresh;
		}
		dirty = true;
	}

	private static void Refresh(object sender, EventArgs args) => dirty = true;

	internal static void Tick()
	{
		if (!ReferenceEquals(session, ZNet.instance))
		{
			session = ZNet.instance;
			TerrainAuthority.Reset();
			dirty = true;
		}
		if (dirty || wasReady != Settings.Ready)
		{
			wasReady = Settings.Ready;
			dirty = false;
			ClearPreview();
			TerrainCatalog.Refresh();
		}
		if (!session) return;
		TerrainCatalog.EnsureInstalled();
		TerrainAuthority.Poll(session);
		if (!Settings.Dedicated && (!Active || !Player.m_localPlayer || !Player.m_localPlayer.InPlaceMode() || Hud.IsPieceSelectionVisible())) ClearPreview();
	}

	internal static void Shutdown()
	{
		ClearPreview();
		TerrainAuthority.Reset();
		TerrainCatalog.Shutdown();
		TerrainPreview.Shutdown();
		TerrainRadius.Restore();
		session = null;
	}

	private static void ClearPreview()
	{
		TerrainPreview.Hide();
		if (preview) preview.localScale = originalScale;
		preview = null;
		selected = null;
		scrolling = false;
		size = edge = 0;
		height = 1;
	}

	internal static Brush Current(Tool tool, Vector3 point) =>
		new(tool, point, Radius.Value && !tool.Square ? size : 0, Sharpness.Value && !tool.Square ? edge : 0, tool.Precise ? height : 0);

	internal static void Preview(Player player)
	{
		if (Settings.Dedicated || player != Player.m_localPlayer) return;
		var piece = Active && player.InPlaceMode() && TerrainAuthority.Ghost(player) && !Hud.IsPieceSelectionVisible() ? player.GetSelectedPiece() : null;
		if (piece != selected || !piece && preview) ClearPreview();
		if (!piece || !TerrainCatalog.TryGet(piece, out var tool) || !tool.Allowed) return;
		selected = piece;
		var ghost = TerrainAuthority.Ghost(player).transform;
		var source = tool.Operation.m_settings;
		float original = source.GetRadius();
		scrolling = false;
		if (tool.Square)
		{
			var p = ghost.position;
			ghost.position = new Vector3(Mathf.Round(p.x), p.y, Mathf.Round(p.z));
		}
		float scroll = Time.frameCount == lastWheel ? 0 : Input.mouseScrollDelta.y;
		lastWheel = Time.frameCount;
		if (tool.Precise)
		{
			scrolling = true;
			if (scroll != 0) height = Mathf.Clamp01(Mathf.Round((height + .05f * Mathf.Sign(scroll)) * 20f) / 20f);
		}
		else if (!tool.Square && Radius.Value && Input.GetKey(radiusKey.Value))
		{
			scrolling = true;
			size = Mathf.Clamp(original + size + scroll * radiusStep.Value, .5f, MaxRadius.Value) - original;
		}
		else if (!tool.Square && Sharpness.Value && (source.m_smooth || source.m_raise) && Input.GetKey(sharpnessKey.Value))
		{
			scrolling = true;
			edge = source.m_raise
				? source.m_raisePower - Mathf.Clamp(source.m_raisePower - edge - scroll * sharpnessStep.Value * .05f, .05f, 1)
				: Mathf.Clamp(source.m_smoothPower + edge + scroll * sharpnessStep.Value, 1, 30) - source.m_smoothPower;
		}
		var brush = Current(tool, ghost.position);
		if (!preview)
		{
			preview = ghost.Find("_GhostOnly");
			if (preview) originalScale = preview.localScale;
		}
		if (tool.Square)
			TerrainPreview.Square(ghost.position, player.GetPlacementStatus() == Player.PlacementStatus.Valid, tool.Precise ? height : 0);
		if (preview) preview.localScale = tool.Square ? Vector3.zero : originalScale * (brush.Range / Mathf.Max(.01f, original));
		if (scrolling && scroll != 0)
		{
			float percent = source.m_raise ? (1 - source.m_raisePower + edge) / .95f : (source.m_smoothPower + edge - 1) / 29f;
			string hint = tool.Precise ? Loc.T("TerrainModule.Raise_m", height) : Loc.T("TerrainModule.Radius_m", brush.Range) +
				(source.m_raise || source.m_smooth ? Loc.T("TerrainModule.Hardness", Mathf.Clamp01(percent)) : "");
			player.Message(MessageHud.MessageType.TopLeft, hint);
		}
	}

	internal static bool Scrolling => scrolling && Active && selected;
	internal static void Draw()
	{
		if (!Active || !Hover.Value || !selected || !TerrainCatalog.TryGet(selected, out var tool) || !tool.Square ||
			!Player.m_localPlayer || !TerrainAuthority.Ghost(Player.m_localPlayer)) return;
		var p = TerrainAuthority.Ghost(Player.m_localPlayer).transform.position;
		if (!Heightmap.GetHeight(p, out float y)) return;
		var area = new Rect(UiScale.Width / 2 - 146, UiScale.Height / 2 + 48, 292, 46);
		GameplayWindows.Panel(area, .92f);
		GUI.Label(area,
			Loc.T("TerrainModule.Ground_height_m", y) + (tool.Precise ? Loc.T("TerrainModule.m", height) : ""), GameSkin.Center);
	}
}

[HarmonyPatch]
internal static class PreviewPatches
{
	[HarmonyPatch(typeof(Player), nameof(Player.UpdatePlacementGhost)), HarmonyPostfix, HarmonyPriority(Priority.Last)]
	private static void Ghost(Player __instance) => TerrainModule.Preview(__instance);

	[HarmonyPatch(typeof(Player), nameof(Player.CanRotatePiece)), HarmonyPostfix]
	private static void BlockZoom(Player __instance, ref bool __result)
	{
		if (!Settings.Dedicated && __instance == Player.m_localPlayer && TerrainModule.Scrolling) __result = true;
	}
}
