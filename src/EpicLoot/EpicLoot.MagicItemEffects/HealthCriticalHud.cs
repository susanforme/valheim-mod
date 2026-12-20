using UnityEngine;
using UnityEngine.UI;

namespace EpicLoot.MagicItemEffects;

internal static class HealthCriticalHud
{
	private const float MarkerWidth = 2f;

	private const float EffectCheckInterval = 0.5f;

	private const float PulseSpeed = 6f;

	private const float BorderMinAlpha = 0.45f;

	private static readonly Color MarkerColor = new Color(1f, 0.92f, 0.7f, 0.9f);

	private static readonly Color BorderColor = new Color(1f, 0.6f, 0.15f);

	private static readonly Color BackgroundColor = new Color(0.6f, 0.15f, 0f, 0.7f);

	private static Hud _hud;

	private static RectTransform _marker;

	private static Image _border;

	private static Image _background;

	private static Color _backgroundBaseColor;

	private static bool _tinted;

	private static bool _hasEffects;

	private static float _nextEffectCheck;

	internal static void Refresh(Hud hud)
	{
		if (_hud != hud)
		{
			_hud = hud;
			Build(hud);
		}
		if (_marker == null)
		{
			return;
		}
		Player localPlayer = Player.m_localPlayer;
		if (Time.time >= _nextEffectCheck)
		{
			_nextEffectCheck = Time.time + 0.5f;
			_hasEffects = ModifyWithLowHealth.PlayerHasHealthCriticalEffects(localPlayer);
		}
		bool flag = localPlayer != null && _hasEffects;
		if (_marker.gameObject.activeSelf != flag)
		{
			_marker.gameObject.SetActive(flag);
		}
		if (flag)
		{
			float num = Mathf.Clamp01(ModifyWithLowHealth.GetLowHealthPercentage(localPlayer));
			if (!Mathf.Approximately(_marker.anchorMin.x, num))
			{
				_marker.anchorMin = new Vector2(num, 0f);
				_marker.anchorMax = new Vector2(num, 1f);
			}
		}
		if (flag && ModifyWithLowHealth.PlayerHasLowHealth(localPlayer))
		{
			SetTint(0.5f + 0.5f * Mathf.Sin(Time.time * 6f));
			_tinted = true;
		}
		else if (_tinted)
		{
			ClearTint();
			_tinted = false;
		}
	}

	private static void SetTint(float pulse)
	{
		if (_border != null)
		{
			Color borderColor = BorderColor;
			borderColor.a = Mathf.Lerp(0.45f, 1f, pulse);
			_border.color = borderColor;
			if (!_border.gameObject.activeSelf)
			{
				_border.gameObject.SetActive(value: true);
			}
		}
		if (_background != null)
		{
			_background.color = Color.Lerp(_backgroundBaseColor, BackgroundColor, pulse);
		}
	}

	private static void ClearTint()
	{
		if (_border != null)
		{
			_border.gameObject.SetActive(value: false);
		}
		if (_background != null)
		{
			_background.color = _backgroundBaseColor;
		}
	}

	private static void Build(Hud hud)
	{
		_marker = null;
		_border = null;
		_background = null;
		_tinted = false;
		_nextEffectCheck = 0f;
		if (!EpicLoot.HasAuga && !(hud.m_healthBarRoot == null))
		{
			RectTransform healthBarRoot = hud.m_healthBarRoot;
			Transform transform = healthBarRoot.Find("border");
			if (transform != null && transform.GetComponent<Image>() != null)
			{
				GameObject gameObject = Object.Instantiate(transform.gameObject, healthBarRoot, worldPositionStays: false);
				gameObject.name = "EL_HealthCriticalBorder";
				gameObject.transform.SetSiblingIndex(transform.GetSiblingIndex() + 1);
				_border = gameObject.GetComponent<Image>();
				_border.raycastTarget = false;
				gameObject.SetActive(value: false);
			}
			Transform transform2 = healthBarRoot.Find("bkg");
			if (transform2 != null && transform2.TryGetComponent<Image>(out _background))
			{
				_backgroundBaseColor = _background.color;
			}
			GameObject gameObject2 = new GameObject("EL_HealthCriticalMarker", typeof(RectTransform), typeof(Image))
			{
				layer = healthBarRoot.gameObject.layer
			};
			_marker = (RectTransform)gameObject2.transform;
			_marker.SetParent(healthBarRoot, worldPositionStays: false);
			_marker.pivot = new Vector2(0.5f, 0.5f);
			_marker.anchorMin = new Vector2(0f, 0f);
			_marker.anchorMax = new Vector2(0f, 1f);
			_marker.anchoredPosition = Vector2.zero;
			_marker.sizeDelta = new Vector2(2f, 0f);
			Image component = gameObject2.GetComponent<Image>();
			component.color = MarkerColor;
			component.raycastTarget = false;
			gameObject2.SetActive(value: false);
		}
	}
}
