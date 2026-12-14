// Adapted from OdinPlus TeleportCreatures 0.4.0. See Modules.md.
using System;
using TMPro;
using UnityEngine;
using AllInOne;

namespace TeleportCreatures;

internal static class PortalAllyDisplay
{
	private const float RefreshIntervalSeconds = 0.25f;

	private const float StaleTimeoutSeconds = 1f;

	private const float FadeDurationSeconds = 2f;

	private const string TranslationKey = "$tc_transporting_allies_message";

	private const string CompletionTranslationKey = "$tc_transported_allies_message";

	private static TeleportWorld? _trackedPortal;

	private static TMP_Text? _counterText;

	private static CanvasGroup? _counterCanvasGroup;

	private static AllyTransportMessageMode _counterMode;

	private static float _nextRefreshTime;

	private static float _lastShownTime;

	private static bool _reportedUpdateError;

	public static void UpdateForPortal(TeleportWorld portal)
	{
		try
		{
			UpdateForPortalSafely(portal);
		}
		catch (Exception ex)
		{
			Hide();
			if (!_reportedUpdateError)
			{
				_reportedUpdateError = true;
				TransportModule.Log.LogWarning("Could not update the local portal ally counter: " + ex.Message);
			}
		}
	}

	public static void ShowCompletionMessage(int allyCount)
	{
		if (allyCount > 0 && !(Player.m_localPlayer == null) && !Player.m_localPlayer.IsDead() && !(MessageHud.instance == null) && Localization.instance != null)
		{
			MessageHud.instance.ShowMessage(MessageHud.MessageType.TopLeft, LocalizeCompletionCount(allyCount));
		}
	}

	public static void ShowEnemyCompletionMessage(int enemyCount)
	{
		if (enemyCount > 0 && !(Player.m_localPlayer == null) && !Player.m_localPlayer.IsDead() && !(MessageHud.instance == null) && Localization.instance != null)
		{
			AllyTransportMessageMode enemyTransportMessageMode = TransportModule.EnemyTransportMessageMode;
			if (AllyTransportDisplayPolicy.ShouldShowMessage(enemyTransportMessageMode, enemyCount))
			{
				MessageHud.MessageType type = ((enemyTransportMessageMode == AllyTransportMessageMode.TopLeft) ? MessageHud.MessageType.TopLeft : MessageHud.MessageType.Center);
				MessageHud.instance.ShowMessage(type, TransportLanguage.Text("$tc_transported_enemies_message", enemyCount.ToString()));
			}
		}
	}

	public static void Dispose()
	{
		if (_counterText != null)
		{
			UnityEngine.Object.Destroy(_counterText.gameObject);
		}
		_counterText = null;
		_trackedPortal = null;
		_nextRefreshTime = 0f;
		_lastShownTime = 0f;
		_counterCanvasGroup = null;
		_reportedUpdateError = false;
	}

	private static void UpdateForPortalSafely(TeleportWorld portal)
	{
		if (TransportModule.AllyTransportMessageMode == AllyTransportMessageMode.NoMessages || !TransportModule.IsEnabled || !TransportModule.Policy.ShouldScanAlliesFor(TransportTransitionKind.Portal, TransportModule.BasementsInstalled))
		{
			Hide();
			return;
		}
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null || localPlayer.IsDead())
		{
			AllyTransport.InvalidatePortalPreviewCounts();
			if (portal != null)
			{
				HideIfTracked(portal);
			}
			return;
		}
		if (portal == null || portal.m_proximityRoot == null || !IsPlayerWithinRange(localPlayer, portal))
		{
			AllyTransport.InvalidatePortalPreviewCounts(portal);
			if (portal != null)
			{
				HideIfTracked(portal);
			}
			return;
		}
		if (!portal.HaveTarget() || !localPlayer.IsTeleportable(portal.m_allowAllItems))
		{
			AllyTransport.InvalidatePortalPreviewCounts(portal);
			HideIfTracked(portal);
			return;
		}
		_trackedPortal = portal;
		if (Time.time < _nextRefreshTime)
		{
			return;
		}
		_nextRefreshTime = Time.time + 0.25f;
		if (!PortalContextReader.TryRead(portal, out PortalContext context))
		{
			AllyTransport.InvalidatePortalPreviewCounts(portal);
			Hide();
			return;
		}
		int allyCount = AllyTransport.GetPortalPreviewCounts(localPlayer, portal, context).AllyCount;
		if (!AllyTransportDisplayPolicy.ShouldShowMessage(TransportModule.AllyTransportMessageMode, allyCount))
		{
			EndPreviewIfTracked(portal);
			return;
		}
		TMP_Text orCreateCounter = GetOrCreateCounter(TransportModule.AllyTransportMessageMode);
		if (!(orCreateCounter == null))
		{
			orCreateCounter.text = LocalizeCount(allyCount);
			orCreateCounter.gameObject.SetActive(value: true);
			if (_counterCanvasGroup != null)
			{
				_counterCanvasGroup.alpha = 1f;
			}
			_lastShownTime = Time.time;
		}
	}

	public static void HideIfStale()
	{
		if (_counterText == null || !_counterText.gameObject.activeSelf || _counterCanvasGroup == null)
		{
			return;
		}
		float num = Time.time - _lastShownTime;
		if (_counterMode != AllyTransportMessageMode.TopCenter)
		{
			if (num > 1f)
			{
				Hide();
			}
		}
		else if (!(num <= 0.25f))
		{
			float num2 = 1f - (num - 0.25f) / 2f;
			_counterCanvasGroup.alpha = Mathf.Clamp01(num2);
			if (num2 <= 0f)
			{
				Hide();
			}
		}
	}

	public static void Hide()
	{
		if (_counterText != null)
		{
			_counterText.gameObject.SetActive(value: false);
		}
		_trackedPortal = null;
		_nextRefreshTime = 0f;
	}

	private static bool IsPlayerWithinRange(Player player, TeleportWorld portal)
	{
		return (player.transform.position - portal.m_proximityRoot.position).sqrMagnitude <= portal.m_activationRange * portal.m_activationRange;
	}

	private static TMP_Text? GetOrCreateCounter(AllyTransportMessageMode mode)
	{
		if (_counterText != null && _counterMode == mode)
		{
			return _counterText;
		}
		if (_counterText != null)
		{
			UnityEngine.Object.Destroy(_counterText.gameObject);
		}
		TMP_Text tMP_Text = ((mode != AllyTransportMessageMode.TopLeft) ? Hud.instance?.m_hoverName : MessageHud.instance?.m_messageText);
		if (tMP_Text == null)
		{
			return null;
		}
		_counterText = UnityEngine.Object.Instantiate(tMP_Text, tMP_Text.transform.parent);
		_counterText.name = "TeleportCreaturesAllyCounter";
		_counterText.textWrappingMode = TextWrappingModes.NoWrap;
		_counterText.fontSize = 18f;
		_counterCanvasGroup = _counterText.GetComponent<CanvasGroup>() ?? _counterText.gameObject.AddComponent<CanvasGroup>();
		_counterCanvasGroup.alpha = 1f;
		switch (mode)
		{
		case AllyTransportMessageMode.TopLeft:
			_counterText.alignment = TextAlignmentOptions.TopLeft;
			_counterText.rectTransform.anchoredPosition = tMP_Text.rectTransform.anchoredPosition + new Vector2(0f, -36f);
			break;
		case AllyTransportMessageMode.TopCenter:
			_counterText.color = new Color(1f, 0.82f, 0.25f);
			_counterText.fontSize = 22f;
			_counterText.alignment = TextAlignmentOptions.Center;
			_counterText.rectTransform.anchorMin = new Vector2(0.5f, 1f);
			_counterText.rectTransform.anchorMax = new Vector2(0.5f, 1f);
			_counterText.rectTransform.pivot = new Vector2(0.5f, 1f);
			_counterText.rectTransform.anchoredPosition = new Vector2(0f, -120f);
			break;
		default:
			_counterText.alignment = TextAlignmentOptions.Center;
			_counterText.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
			_counterText.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
			_counterText.rectTransform.pivot = new Vector2(0.5f, 0.5f);
			_counterText.rectTransform.anchoredPosition = new Vector2(0f, 72f);
			break;
		}
		_counterMode = mode;
		_counterText.gameObject.SetActive(value: false);
		return _counterText;
	}

	private static string LocalizeCount(int allyCount)
	{
		return TransportLanguage.Text("$tc_transporting_allies_message", allyCount.ToString());
	}

	private static string LocalizeCompletionCount(int allyCount)
	{
		return TransportLanguage.Text("$tc_transported_allies_message", allyCount.ToString());
	}

	private static void HideIfTracked(TeleportWorld portal)
	{
		EndPreviewIfTracked(portal);
	}

	private static void EndPreviewIfTracked(TeleportWorld portal)
	{
		if (!(_trackedPortal != portal))
		{
			_trackedPortal = null;
			_nextRefreshTime = 0f;
			if (_counterText != null && _counterMode != AllyTransportMessageMode.TopCenter)
			{
				_counterText.gameObject.SetActive(value: false);
			}
		}
	}
}

internal static class PortalEnemyDisplay
{
	private const float RefreshIntervalSeconds = 0.25f;

	private const float StaleTimeoutSeconds = 1f;

	private const float FadeDurationSeconds = 2f;

	private const float CursorOffsetPixels = 182f;

	private const float TopCenterOffsetPixels = 120f;

	private const float TopLeftLineOffsetPixels = 72f;

	private const string TranslationKey = "$tc_enemies_nearby_message";

	private const string BlockedAlertTranslationKey = "$tc_vikings_dont_run_alert";

	private static readonly Color EnemyColor = new Color(1f, 0.2f, 0.2f);

	private static TMP_Text? _counterText;

	private static CanvasGroup? _counterCanvasGroup;

	private static RectTransform? _canvasRect;

	private static TeleportWorld? _trackedPortal;

	private static float _nextRefreshTime;

	private static float _lastShownTime;

	private static AllyTransportMessageMode _counterMode;

	private static bool _reportedUpdateError;

	private static int _lastBlockedAlertFrame = -1;

	public static void ShowVikingsDontRunAlert(Player player, int enemyCount)
	{
		MessageHud instance = MessageHud.instance;
		Localization instance2 = Localization.instance;
		if (!(player == null) && DirectTeleportDecision.ShouldShowVikingsDontRunAlert(player == Player.m_localPlayer, TransportModule.IsEnabled, !player.IsDead(), instance != null, instance2 != null, enemyCount, Time.frameCount, _lastBlockedAlertFrame))
		{
			_lastBlockedAlertFrame = Time.frameCount;
			string text = TransportLanguage.Text("$tc_vikings_dont_run_alert", enemyCount.ToString());
			instance.ShowMessage(MessageHud.MessageType.Center, text);
		}
	}

	public static void UpdateForPortal(TeleportWorld portal)
	{
		try
		{
			UpdateForPortalSafely(portal);
		}
		catch (Exception ex)
		{
			EndPreviewIfTracked(portal);
			if (!_reportedUpdateError)
			{
				_reportedUpdateError = true;
				TransportModule.Log.LogWarning("Could not update the local enemy portal preview: " + ex.Message);
			}
		}
	}

	public static void HideIfStale()
	{
		if (_counterText == null || !_counterText.gameObject.activeSelf || _counterCanvasGroup == null)
		{
			return;
		}
		float num = Time.time - _lastShownTime;
		if (!(num <= 1f))
		{
			float num2 = 1f - (num - 1f) / 2f;
			_counterCanvasGroup.alpha = Mathf.Clamp01(num2);
			if (num2 <= 0f)
			{
				Hide();
			}
		}
	}

	public static void Hide()
	{
		if (_counterText != null)
		{
			_counterText.gameObject.SetActive(value: false);
		}
		if (_counterCanvasGroup != null)
		{
			_counterCanvasGroup.alpha = 1f;
		}
		_trackedPortal = null;
		_nextRefreshTime = 0f;
	}

	public static void Dispose()
	{
		if (_counterText != null)
		{
			UnityEngine.Object.Destroy(_counterText.gameObject);
		}
		_counterText = null;
		_counterCanvasGroup = null;
		_canvasRect = null;
		_trackedPortal = null;
		_nextRefreshTime = 0f;
		_lastShownTime = 0f;
		_reportedUpdateError = false;
		_lastBlockedAlertFrame = -1;
	}

	private static void UpdateForPortalSafely(TeleportWorld portal)
	{
		if (!TransportModule.IsEnabled || !TransportModule.Policy.ShouldScanEnemiesFor(TransportTransitionKind.Portal, TransportModule.BasementsInstalled))
		{
			Hide();
			return;
		}
		AllyTransportMessageMode enemyTransportMessageMode = TransportModule.EnemyTransportMessageMode;
		EnemyFilterConfig enemies = TransportModule.Policy.ServerPolicy.Enemies;
		if (enemyTransportMessageMode == AllyTransportMessageMode.NoMessages || (enemies.Enabled && enemies.Mode == EnemyPortalMode.VikingsDontRun))
		{
			Hide();
			return;
		}
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null || localPlayer.IsDead())
		{
			AllyTransport.InvalidatePortalPreviewCounts();
			EndPreviewIfTracked(portal);
			return;
		}
		if (portal == null || !portal.gameObject.activeInHierarchy || portal.m_proximityRoot == null || !IsPlayerWithinRange(localPlayer, portal))
		{
			AllyTransport.InvalidatePortalPreviewCounts(portal);
			EndPreviewIfTracked(portal);
			return;
		}
		bool flag = portal.HaveTarget() && localPlayer.IsTeleportable(portal.m_allowAllItems);
		if (!flag)
		{
			AllyTransport.InvalidatePortalPreviewCounts(portal);
			EndPreviewIfTracked(portal);
		}
		else
		{
			if (Time.time < _nextRefreshTime)
			{
				return;
			}
			_nextRefreshTime = Time.time + 0.25f;
			if (!PortalContextReader.TryRead(portal, out PortalContext context))
			{
				AllyTransport.InvalidatePortalPreviewCounts(portal);
				EndPreviewIfTracked(portal);
				return;
			}
			int enemyCount = AllyTransport.GetPortalPreviewCounts(localPlayer, portal, context).EnemyCount;
			if (!AllyTransportDisplayPolicy.ShouldShowEnemyPreview(flag, enemyCount) || Localization.instance == null || !TryGetOrCreateCounter(enemyTransportMessageMode))
			{
				EndPreviewIfTracked(portal);
				return;
			}
			_counterText.text = TransportLanguage.Text("$tc_enemies_nearby_message", enemyCount.ToString());
			if (enemyTransportMessageMode == AllyTransportMessageMode.Center && TryGetCursorLocalPoint(out var point))
			{
				_counterText.rectTransform.anchoredPosition = point + new Vector2(0f, 182f);
			}
			_counterText.gameObject.SetActive(value: true);
			_counterCanvasGroup.alpha = 1f;
			_trackedPortal = portal;
			_lastShownTime = Time.time;
		}
	}

	private static bool TryGetOrCreateCounter(AllyTransportMessageMode mode)
	{
		if (_counterText != null && _canvasRect != null && _counterMode == mode)
		{
			return true;
		}
		Dispose();
		TMP_Text tMP_Text = ((mode != AllyTransportMessageMode.TopLeft) ? Hud.instance?.m_hoverName : MessageHud.instance?.m_messageText);
		Canvas canvas = ((tMP_Text == null) ? null : tMP_Text.GetComponentInParent<Canvas>());
		if (tMP_Text == null || canvas == null)
		{
			return false;
		}
		_canvasRect = canvas.GetComponent<RectTransform>();
		Transform parent = ((mode == AllyTransportMessageMode.TopLeft && tMP_Text.transform.parent != null) ? tMP_Text.transform.parent : canvas.transform);
		_counterText = UnityEngine.Object.Instantiate(tMP_Text, parent);
		_counterText.name = "TeleportCreaturesEnemyPortalPreview";
		_counterText.textWrappingMode = TextWrappingModes.NoWrap;
		_counterText.alignment = ((mode == AllyTransportMessageMode.TopLeft) ? TextAlignmentOptions.TopLeft : TextAlignmentOptions.Center);
		TMP_Text counterText = _counterText;
		counterText.fontSize = mode switch
		{
			AllyTransportMessageMode.TopLeft => 18f,
			AllyTransportMessageMode.TopCenter => 24f,
			_ => 22f,
		};
		_counterText.color = EnemyColor;
		_counterCanvasGroup = _counterText.GetComponent<CanvasGroup>() ?? _counterText.gameObject.AddComponent<CanvasGroup>();
		_counterCanvasGroup.alpha = 1f;
		RectTransform rectTransform = _counterText.rectTransform;
		switch (mode)
		{
		case AllyTransportMessageMode.TopLeft:
			rectTransform.anchoredPosition = tMP_Text.rectTransform.anchoredPosition + new Vector2(0f, -72f);
			break;
		case AllyTransportMessageMode.TopCenter:
			rectTransform.anchorMin = new Vector2(0.5f, 1f);
			rectTransform.anchorMax = new Vector2(0.5f, 1f);
			rectTransform.pivot = new Vector2(0.5f, 1f);
			rectTransform.anchoredPosition = new Vector2(0f, -120f);
			break;
		default:
			rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
			rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
			rectTransform.pivot = new Vector2(0.5f, 0f);
			rectTransform.anchoredPosition = new Vector2(0f, 0f);
			break;
		}
		rectTransform.sizeDelta = new Vector2(420f, 48f);
		_counterMode = mode;
		_counterText.gameObject.SetActive(value: false);
		return true;
	}

	private static void EndPreviewIfTracked(TeleportWorld? portal)
	{
		if (!(portal == null) && !(_trackedPortal != portal))
		{
			_trackedPortal = null;
			_nextRefreshTime = 0f;
		}
	}

	private static bool IsPlayerWithinRange(Player player, TeleportWorld portal)
	{
		return (player.transform.position - portal.m_proximityRoot.position).sqrMagnitude <= portal.m_activationRange * portal.m_activationRange;
	}

	private static bool TryGetCursorLocalPoint(out Vector2 point)
	{
		point = default(Vector2);
		if (_canvasRect == null)
		{
			return false;
		}
		Canvas component = _canvasRect.GetComponent<Canvas>();
		Camera cam = ((component != null && component.renderMode != RenderMode.ScreenSpaceOverlay) ? component.worldCamera : null);
		return RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvasRect, Input.mousePosition, cam, out point);
	}
}
