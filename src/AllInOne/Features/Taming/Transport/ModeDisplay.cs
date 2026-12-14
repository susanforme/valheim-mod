// Adapted from OdinPlus TeleportCreatures 0.4.0. See Modules.md.
using System;
using TMPro;
using UnityEngine;
using AllInOne;

namespace TeleportCreatures;

internal static class AllyModeCycle
{
	internal static readonly AllySelectionMode[] Order = new AllySelectionMode[5]
	{
		AllySelectionMode.None,
		AllySelectionMode.AllTamed,
		AllySelectionMode.OnlyFollow,
		AllySelectionMode.OnlyNamed,
		AllySelectionMode.AllTamedExceptNamed
	};

	public static AllySelectionMode Next(AllySelectionMode mode)
	{
		return Cycle(mode, 1);
	}

	public static AllySelectionMode Previous(AllySelectionMode mode)
	{
		return Cycle(mode, -1);
	}

	public static string LocalizationKey(AllySelectionMode mode)
	{
		return mode switch
		{
			AllySelectionMode.None => "$tc_ally_mode_none",
			AllySelectionMode.AllTamed => "$tc_ally_mode_all_tamed",
			AllySelectionMode.OnlyFollow => "$tc_ally_mode_only_follow",
			AllySelectionMode.OnlyNamed => "$tc_ally_mode_only_named",
			AllySelectionMode.AllTamedExceptNamed => "$tc_ally_mode_all_tamed_except_named",
			_ => "$tc_ally_mode_none",
		};
	}

	private static AllySelectionMode Cycle(AllySelectionMode mode, int direction)
	{
		int num = Array.IndexOf(Order, mode);
		if (num < 0)
		{
			num = 0;
		}
		return Order[(num + direction + Order.Length) % Order.Length];
	}
}

internal enum AllyTransportMessageMode
{
	NoMessages,
	TopLeft,
	TopCenter,
	Center
}

internal static class AllyTransportDisplayPolicy
{
	public static bool ShouldShowMessage(AllyTransportMessageMode mode, int allyCount)
	{
		if (mode != AllyTransportMessageMode.NoMessages)
		{
			return allyCount > 0;
		}
		return false;
	}

	public static bool ShouldShowEnemyPreview(bool portalReady, int enemyCount)
	{
		if (portalReady)
		{
			return enemyCount > 0;
		}
		return false;
	}

	public static AllyTransportMessageMode ParseMessageMode(string? value)
	{
		return value?.Trim().ToLowerInvariant() switch
		{
			"no messages" => AllyTransportMessageMode.NoMessages,
			"top left" => AllyTransportMessageMode.TopLeft,
			"top center" => AllyTransportMessageMode.TopCenter,
			_ => AllyTransportMessageMode.Center,
		};
	}
}

internal static class AllyModeSwitchDisplay
{
	private const float FadeInSeconds = 0.2f;

	private const float HoldSeconds = 1.2f;

	private const float FadeOutSeconds = 0.4f;

	private const float SwipeDistancePixels = 36f;

	private const float CursorOffsetPixels = 208f;

	private const string LabelTranslationKey = "$tc_ally_mode_label";

	private static readonly Color ModeColor = new Color(1f, 0.851f, 0.302f);

	private static GameObject? _root;

	private static CanvasGroup? _canvasGroup;

	private static TMP_Text? _labelText;

	private static TMP_Text? _modeText;

	private static RectTransform? _canvasRect;

	private static Vector2 _basePosition;

	private static float _shownAt;

	private static int _direction = 1;

	private static bool _reportedShowError;

	public static void Show(AllySelectionMode mode, int direction)
	{
		try
		{
			ShowSafely(mode, direction);
		}
		catch (Exception ex)
		{
			Hide();
			if (!_reportedShowError)
			{
				_reportedShowError = true;
				TransportModule.Log.LogWarning("Could not show the allies mode readout: " + ex.Message);
			}
		}
	}

	public static void Tick()
	{
		if (_root == null || !_root.activeSelf || _canvasGroup == null)
		{
			return;
		}
		float num = Time.time - _shownAt;
		if (num >= 1.8000001f)
		{
			_root.SetActive(value: false);
			return;
		}
		float alpha;
		float x;
		if (num < 0.2f)
		{
			float num2 = num / 0.2f;
			alpha = num2;
			x = (1f - num2) * 36f * (float)_direction;
		}
		else if (num < 1.4000001f)
		{
			alpha = 1f;
			x = 0f;
		}
		else
		{
			alpha = 1f - (num - 0.2f - 1.2f) / 0.4f;
			x = 0f;
		}
		_canvasGroup.alpha = alpha;
		((RectTransform)_root.transform).anchoredPosition = _basePosition + new Vector2(x, 0f);
	}

	public static void Dispose()
	{
		if (_root != null)
		{
			UnityEngine.Object.Destroy(_root);
		}
		_root = null;
		_canvasGroup = null;
		_labelText = null;
		_modeText = null;
		_canvasRect = null;
		_reportedShowError = false;
	}

	private static void Hide()
	{
		if (_root != null)
		{
			_root.SetActive(value: false);
		}
	}

	private static void ShowSafely(AllySelectionMode mode, int direction)
	{
		if (!(Player.m_localPlayer == null) && !(Hud.instance == null) && Localization.instance != null && TryEnsureCreated())
		{
			_labelText.text = TransportLanguage.Text("$tc_ally_mode_label");
			_modeText.text = TransportLanguage.Text(AllyModeCycle.LocalizationKey(mode));
			_direction = ((direction >= 0) ? 1 : (-1));
			_shownAt = Time.time;
			if (TryGetCursorLocalPoint(out var point))
			{
				_basePosition = new Vector2(point.x, point.y - 208f);
			}
			_root.SetActive(value: true);
			Tick();
		}
	}

	private static bool TryEnsureCreated()
	{
		if (_root != null && _canvasRect != null)
		{
			return true;
		}
		Dispose();
		TMP_Text hoverName = Hud.instance.m_hoverName;
		Canvas canvas = ((hoverName == null) ? null : hoverName.GetComponentInParent<Canvas>());
		if (hoverName == null || canvas == null)
		{
			return false;
		}
		_canvasRect = canvas.GetComponent<RectTransform>();
		_root = new GameObject("TeleportCreaturesAllyModeSwitch", typeof(RectTransform), typeof(CanvasGroup));
		_root.transform.SetParent(canvas.transform, worldPositionStays: false);
		_canvasGroup = _root.GetComponent<CanvasGroup>();
		RectTransform rectTransform = (RectTransform)_root.transform;
		rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
		rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
		rectTransform.pivot = new Vector2(0.5f, 1f);
		rectTransform.sizeDelta = new Vector2(300f, 76f);
		_labelText = CreateLine(hoverName, rectTransform, "Label", 0f, 20f, Color.white);
		_modeText = CreateLine(hoverName, rectTransform, "Mode", -30f, 32f, ModeColor);
		_root.SetActive(value: false);
		return true;
	}

	private static TMP_Text CreateLine(TMP_Text template, RectTransform parent, string name, float y, float fontSize, Color color)
	{
		TMP_Text tMP_Text = UnityEngine.Object.Instantiate(template, parent);
		tMP_Text.name = name;
		tMP_Text.textWrappingMode = TextWrappingModes.NoWrap;
		tMP_Text.fontSize = fontSize;
		tMP_Text.color = color;
		tMP_Text.alignment = TextAlignmentOptions.Top;
		RectTransform rectTransform = tMP_Text.rectTransform;
		rectTransform.anchorMin = new Vector2(0.5f, 1f);
		rectTransform.anchorMax = new Vector2(0.5f, 1f);
		rectTransform.pivot = new Vector2(0.5f, 1f);
		rectTransform.anchoredPosition = new Vector2(0f, y);
		return tMP_Text;
	}

	private static bool TryGetCursorLocalPoint(out Vector2 point)
	{
		point = _basePosition;
		if (_canvasRect == null)
		{
			return false;
		}
		Canvas component = _canvasRect.GetComponent<Canvas>();
		Camera cam = ((component != null && component.renderMode != RenderMode.ScreenSpaceOverlay) ? component.worldCamera : null);
		return RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvasRect, Input.mousePosition, cam, out point);
	}
}
