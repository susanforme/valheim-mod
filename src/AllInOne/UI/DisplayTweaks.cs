// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using HarmonyLib;
using UnityEngine;

namespace AllInOne;

[HarmonyPatch(typeof(Hud), "DamageFlash")]
internal static class Patch_Hud_DamageFlash
{
	private static bool Prefix()
	{
		if (AllInOnePlugin.NoDamageFlash != null)
		{
			return !AllInOnePlugin.NoDamageFlash.Value;
		}
		return true;
	}
}

[HarmonyPatch(typeof(GameCamera), "AddShake")]
internal static class Patch_GameCamera_AddShake
{
	private static bool Prefix(ref float strength)
	{
		if (AllInOnePlugin.CameraShakePercent == null)
		{
			return true;
		}
		float num = Mathf.Clamp(AllInOnePlugin.CameraShakePercent.Value, 0f, 100f);
		if (num >= 99.99f)
		{
			return true;
		}
		if (num <= 0.01f)
		{
			return false;
		}
		strength *= num / 100f;
		return true;
	}
}

internal static class DisplayTweaks
{
	private static GUIStyle _clockStyle;

	internal const float VanillaFov = 65f;

	internal const float VanillaDistance = 6f;

	private static float _baseMax = -1f;

	private static float _baseBoat = -1f;

	private static float _appliedFov = -1f;

	private static AccessTools.FieldRef<GameCamera, float> _fovBaseRef;

	private static AccessTools.FieldRef<GameCamera, float> _fovTargetRef;

	internal static void DrawClock()
	{
		if (AllInOnePlugin.ShowClock != null && AllInOnePlugin.ShowClock.Value && !(EnvMan.instance == null) && !(Player.m_localPlayer == null) && !(Hud.instance == null) && !Hud.IsUserHidden() && (!(Minimap.instance != null) || Minimap.instance.m_mode != Minimap.MapMode.Large) && Event.current.type == EventType.Repaint)
		{
			int num = Mathf.FloorToInt(EnvMan.instance.GetDayFraction() * 24f * 60f) % 1440;
			string text = Loc.T("clock_text", EnvMan.instance.GetDay(), num / 60, num % 60);
			if (_clockStyle == null)
			{
				_clockStyle = new GUIStyle(GUI.skin.label)
				{
					alignment = TextAnchor.UpperCenter,
					fontSize = 18,
					fontStyle = FontStyle.Bold
				};
			}
			GameplayWindows.EnsureStyles();
			if (GameplayWindows.LabelStyle != null)
			{
				_clockStyle.font = GameplayWindows.LabelStyle.font;
			}
			float num2 = Mathf.Clamp(AllInOnePlugin.ClockSize.Value, 50f, 200f) / 100f;
			_clockStyle.fontSize = Mathf.RoundToInt(18f * num2);
			float num3 = 300f * num2;
			float num4 = 28f * num2;
			float num5 = 6f;
			float num6 = Mathf.Clamp01(AllInOnePlugin.ClockX.Value);
			float num7 = Mathf.Clamp01(AllInOnePlugin.ClockY.Value);
			_clockStyle.alignment = ((!(num6 < 0.25f)) ? ((!(num6 > 0.75f)) ? TextAnchor.UpperCenter : TextAnchor.UpperRight) : TextAnchor.UpperLeft);
			Rect position = new Rect(num5 + num6 * (UiScale.Width - num3 - num5 * 2f), num5 + num7 * (UiScale.Height - num4 - num5 * 2f), num3, num4);
			_clockStyle.normal.textColor = new Color(0f, 0f, 0f, 0.8f);
			GUI.Label(new Rect(position.x + 1f, position.y + 1f, position.width, position.height), text, _clockStyle);
			_clockStyle.normal.textColor = new Color(1f, 0.92f, 0.7f, 1f);
			GUI.Label(position, text, _clockStyle);
		}
	}

	internal static void ApplyCamera(GameCamera cam)
	{
		if (cam == null)
		{
			return;
		}
		if (_baseMax < 0f)
		{
			_baseMax = cam.m_maxDistance;
			_baseBoat = cam.m_maxDistanceBoat;
		}
		float num = ((AllInOnePlugin.CameraMaxDistance != null) ? AllInOnePlugin.CameraMaxDistance.Value : 6f);
		if (Mathf.Abs(num - 6f) < 0.01f)
		{
			cam.m_maxDistance = _baseMax;
			cam.m_maxDistanceBoat = _baseBoat;
		}
		else
		{
			cam.m_maxDistance = num;
			cam.m_maxDistanceBoat = Mathf.Max(num, _baseBoat);
		}
		float num2 = ((AllInOnePlugin.CameraFov != null) ? AllInOnePlugin.CameraFov.Value : 65f);
		if (Mathf.Abs(num2 - _appliedFov) < 0.01f)
		{
			return;
		}
		if (_appliedFov < 0f && Mathf.Abs(num2 - 65f) < 0.01f)
		{
			_appliedFov = num2;
			return;
		}
		if (_fovBaseRef == null)
		{
			_fovBaseRef = AccessTools.FieldRefAccess<GameCamera, float>("m_fovBase");
			_fovTargetRef = AccessTools.FieldRefAccess<GameCamera, float>("m_fovTarget");
		}
		float num3 = _fovBaseRef(cam);
		bool flag = num3 > 0f && Mathf.Abs(_fovTargetRef(cam) - num3) > 0.01f;
		if (num3 > 0f)
		{
			_fovBaseRef(cam) = num2;
			if (!flag)
			{
				_fovTargetRef(cam) = num2;
			}
		}
		if (!flag)
		{
			cam.m_fov = num2;
		}
		_appliedFov = num2;
	}
}

[HarmonyPatch(typeof(GameCamera), "UpdateCamera")]
internal static class Patch_GameCamera_UpdateCamera_Display
{
	private static void Prefix(GameCamera __instance)
	{
		using var frameTrace = global::AllInOne.FrameTrace.Measure(global::AllInOne.Phase.DisplayCamera);
		DisplayTweaks.ApplyCamera(__instance);
	}
}
