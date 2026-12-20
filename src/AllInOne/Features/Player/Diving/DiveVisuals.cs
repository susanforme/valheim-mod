// Underwater presentation adapted from VikingsDoSwim 1.4.2.
// Remember each surface's original transform (including non-ocean water and custom water levels).
using System.Collections.Generic;
using AllInOne.Diving.Utils;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Rendering;

namespace AllInOne.Diving;

[HarmonyPatch]
internal static class DiveVisuals
{
	private static readonly Dictionary<Renderer, (Quaternion Rotation, float Height, ShadowCastingMode Shadows)> Surfaces = new();
	private static GameCamera camera;
	private static float minDistance, cameraY, fogDensity;
	private static Color fogColor;
	private static bool underWater;

	[HarmonyPatch(typeof(GameCamera), "UpdateCamera"), HarmonyPrefix, HarmonyPriority(Priority.Last)]
	private static void UpdateCamera(GameCamera __instance, Camera ___m_camera)
	{
		using var frameTrace = global::AllInOne.FrameTrace.Measure(global::AllInOne.Phase.DiveCamera);
		var player = Player.m_localPlayer;
		var environment = EnvMan.instance ? EnvMan.instance.GetCurrentEnvironment() : null;
		if (!Settings.Ready || !player || !___m_camera || environment == null || BuildCamera.IsActive)
		{
			Restore();
			return;
		}
		DiveSettings._EnvName = environment.m_name;
		if ((!DiveSettings._IsSwimming && !DiveSettings._IsDiving) || !Helper.IsEnvAllowed())
		{
			Restore();
			return;
		}
		if (camera != __instance)
		{
			Restore();
			camera = __instance;
			minDistance = camera.m_minWaterDistance;
		}
		cameraY = ___m_camera.transform.position.y;
		bool submerged = cameraY < DiveSettings._WaterLevelCamera;
		camera.m_minWaterDistance = submerged || !DiveSettings._RestInWater ? -5000f : minDistance;
		if (!submerged || player.m_swimDepth <= 2.2f)
		{
			RestoreFog();
			return;
		}
		// DisplayTweaks sets the normal maximum each frame, before this prefix.
		camera.m_maxDistance = 4f;
		if (!underWater)
		{
			fogColor = RenderSettings.fogColor;
			fogDensity = RenderSettings.fogDensity;
			underWater = true;
		}
		var color = EnvMan.IsNight() ? environment.m_fogColorNight : environment.m_fogColorDay;
		color *= Mathf.Clamp01(1f + player.m_swimDepth * DiveSettings._colorBrightnessFactor.Value);
		color.a = 1f;
		RenderSettings.fogColor = color;
		RenderSettings.fogDensity = Mathf.Min(DiveSettings._minFogDensity.Value, DiveSettings._maxFogDensity.Value);
	}

	[HarmonyPatch(typeof(WaterVolume), "UpdateMaterials"), HarmonyPrefix]
	private static void AllInOne_UpdateSurface(WaterVolume __instance)
	{
		var surface = __instance.m_waterSurface;
		if (!surface || !camera || !Settings.Ready) return;
		var level = __instance.GetWaterSurface(camera.transform.position);
		DiveSettings._WaterLevelCamera = level;
		// A terrain-conforming mesh already contains different world heights.
		// Rotating or lifting it as a flat ocean mirrors channels across a zone.
		if (cameraY >= level || Terrain.Water.WaterSystem.HasMesh(__instance.m_heightmap))
		{
			RestoreIfMoved(surface);
			return;
		}
		var transform = surface.transform;
		var position = transform.position;
		if (!Surfaces.ContainsKey(surface))
		{
			Surfaces.Add(surface, (transform.rotation, position.y, surface.shadowCastingMode));
			transform.Rotate(180f, 0f, 0f);
			surface.shadowCastingMode = ShadowCastingMode.TwoSided;
		}
		position.y = level;
		transform.position = position;
	}

	internal static void RestoreIfMoved(Renderer surface)
	{
		if (surface && Surfaces.ContainsKey(surface)) RestoreSurface(surface);
	}

	private static void RestoreSurface(Renderer surface)
	{
		var saved = Surfaces[surface];
		Surfaces.Remove(surface);
		if (!surface) return;
		surface.transform.rotation = saved.Rotation;
		var position = surface.transform.position;
		position.y = saved.Height;
		surface.transform.position = position;
		surface.shadowCastingMode = saved.Shadows;
	}

	private static void RestoreFog()
	{
		if (!underWater) return;
		underWater = false;
		RenderSettings.fogColor = fogColor;
		RenderSettings.fogDensity = fogDensity;
	}

	internal static void Restore()
	{
		if (camera) camera.m_minWaterDistance = minDistance;
		camera = null;
		RestoreFog();
		if (Surfaces.Count == 0) return;
		foreach (var surface in new List<Renderer>(Surfaces.Keys)) RestoreSurface(surface);
	}

	[HarmonyPatch(typeof(ZNet), "Shutdown"), HarmonyPrefix]
	private static void EndSession() => Restore();
}
