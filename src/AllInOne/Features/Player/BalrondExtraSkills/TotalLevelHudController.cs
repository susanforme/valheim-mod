using System;
using BalrondExtraSkills.Compatibility;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BalrondExtraSkills;

internal sealed class TotalLevelHudController : MonoBehaviour, IPointerDownHandler, IEventSystemHandler, IDragHandler, IPointerUpHandler
{
	private RectTransform _root;

	private CanvasGroup _canvasGroup;

	private TMP_Text _title;

	private TMP_Text _level;

	private TMP_Text _progress;

	private TMP_Text _secondary;

	private Image _fill;

	private bool _dragging;

	private bool _scaling;

	private Vector2 _startPointer;

	private Vector2 _startPos;

	private float _startScale;

	private float _fontRetryAt;

	private float _nextDataRefreshAt;

	private bool _fontBound;

	private int _fontAttempts;

	private float _fontRetryDelay = 2f;

	private bool _visibilityKnown;

	private bool _lastVisible;

	private int _lastWholeLevel = int.MinValue;

	private float _lastProgress = -1f;

	private bool _lastShowPercent;

	private bool _lastShowSecondary;

	private float _lastSecondary = float.NaN;

	internal void Bind()
	{
		_root = base.transform as RectTransform;
		_canvasGroup = GetComponent<CanvasGroup>();
		if (_canvasGroup == null)
		{
			_canvasGroup = base.gameObject.AddComponent<CanvasGroup>();
		}
		_title = FindText("BES_HUD_Title");
		_level = FindText("BES_HUD_Level");
		_progress = FindText("BES_HUD_ProgressText");
		_secondary = FindText("BES_HUD_Secondary");
		Transform transform = FindRecursive(base.transform, "BES_HUD_ProgressFill");
		_fill = ((transform != null) ? transform.GetComponent<Image>() : null);
		if (_fill != null)
		{
			_fill.type = Image.Type.Filled;
			_fill.fillMethod = Image.FillMethod.Horizontal;
			_fill.fillOrigin = 0;
		}
		ValidateContract();
		_fontAttempts = 1;
		_fontBound = TryBindGameFont();
		if (!_fontBound)
		{
			_fontRetryAt = Time.unscaledTime + _fontRetryDelay;
		}
	}

	private TMP_Text FindText(string name)
	{
		Transform transform = FindRecursive(base.transform, name);
		return (transform != null) ? transform.GetComponent<TMP_Text>() : null;
	}

	internal static Transform FindRecursive(Transform root, string name)
	{
		if (root == null)
		{
			return null;
		}
		if (root.name == name)
		{
			return root;
		}
		for (int i = 0; i < root.childCount; i++)
		{
			Transform transform = FindRecursive(root.GetChild(i), name);
			if (transform != null)
			{
				return transform;
			}
		}
		return null;
	}

	private void Update()
	{
		ExtraSkillsConfig settings = BesRuntime.Settings;
		Player localPlayer = Player.m_localPlayer;
		bool flag = ShouldDisplay(settings, localPlayer);
		SetVisible(flag);
		if (!flag)
		{
			return;
		}
		if (!_fontBound && _fontAttempts < 5 && Time.unscaledTime >= _fontRetryAt)
		{
			_fontAttempts++;
			_fontBound = TryBindGameFont();
			if (!_fontBound)
			{
				_fontRetryDelay = Mathf.Min(30f, _fontRetryDelay * 2f);
				_fontRetryAt = Time.unscaledTime + _fontRetryDelay;
			}
		}
		if (Time.unscaledTime < _nextDataRefreshAt)
		{
			return;
		}
		_nextDataRefreshAt = Time.unscaledTime + 0.25f;
		TotalLevelSnapshot totalLevelSnapshot = TotalLevelService.Get(localPlayer);
		string text = BesLocalization.Text("$tag_bes_total_level");
		if (_title != null && !string.Equals(_title.text, text, StringComparison.Ordinal))
		{
			_title.text = text;
		}
		if (_level != null && _lastWholeLevel != totalLevelSnapshot.WholeLevel)
		{
			_level.text = totalLevelSnapshot.WholeLevel.ToString();
		}
		bool value = settings.TotalHudShowPercent.Value;
		if (_progress != null && (_lastWholeLevel != totalLevelSnapshot.WholeLevel || _lastShowPercent != value || !Mathf.Approximately(_lastProgress, totalLevelSnapshot.Progress01)))
		{
			_progress.text = (value ? ((totalLevelSnapshot.Progress01 * 100f).ToString("0.00") + "%") : string.Empty);
		}
		if (_fill != null && !Mathf.Approximately(_lastProgress, totalLevelSnapshot.Progress01))
		{
			_fill.fillAmount = Mathf.Clamp01(totalLevelSnapshot.Progress01);
		}
		bool flag2 = totalLevelSnapshot.SkillsReworkedPrimary && settings.TotalHudShowSkillAverageWithSR.Value;
		if (_secondary != null)
		{
			if (_lastShowSecondary != flag2 || _secondary.gameObject.activeSelf != flag2)
			{
				_secondary.gameObject.SetActive(flag2);
			}
			if (flag2 && (_lastShowSecondary != flag2 || float.IsNaN(_lastSecondary) || !Mathf.Approximately(_lastSecondary, totalLevelSnapshot.SecondarySkillAverage)))
			{
				_secondary.text = BesLocalization.Format("$tag_bes_skill_average_value", totalLevelSnapshot.SecondarySkillAverage.ToString("0.00"));
			}
		}
		_lastWholeLevel = totalLevelSnapshot.WholeLevel;
		_lastProgress = totalLevelSnapshot.Progress01;
		_lastShowPercent = value;
		_lastShowSecondary = flag2;
		_lastSecondary = totalLevelSnapshot.SecondarySkillAverage;
	}

	internal static bool ShouldDisplay(ExtraSkillsConfig cfg, Player player)
	{
		if (cfg == null || !cfg.TotalHudEnabled.Value || player == null || Hud.instance == null)
		{
			return false;
		}
		if (player.IsDead() || player.IsTeleporting() || Hud.IsUserHidden())
		{
			return false;
		}
		if (Game.instance != null && Game.instance.WaitingForRespawn())
		{
			return false;
		}
		Hud instance = Hud.instance;
		if (instance.m_loadingScreen != null && instance.m_loadingScreen.gameObject.activeInHierarchy && instance.m_loadingScreen.alpha > 0.01f)
		{
			return false;
		}
		if (instance.m_teleportingProgress != null && instance.m_teleportingProgress.activeInHierarchy)
		{
			return false;
		}
		return true;
	}

	private void OnDestroy()
	{
		BaoHudEditorBridge.Withdrawn(_root);
		TotalLevelHud.OnRootDestroyed(base.gameObject);
	}

	private void SetVisible(bool visible)
	{
		if (!(_canvasGroup == null) && (!_visibilityKnown || _lastVisible != visible))
		{
			_visibilityKnown = true;
			_lastVisible = visible;
			_canvasGroup.alpha = (visible ? 1f : 0f);
			_canvasGroup.interactable = visible;
			_canvasGroup.blocksRaycasts = visible;
		}
	}

	private bool TryBindGameFont()
	{
		return BesGameFontResolver.ApplyToHierarchy(base.gameObject);
	}

	private void ValidateContract()
	{
		if (_level == null)
		{
			BesRuntime.Log?.LogWarning("[BES HUD] Missing TMP child 'BES_HUD_Level'.");
		}
		if (_progress == null)
		{
			BesRuntime.Log?.LogWarning("[BES HUD] Missing TMP child 'BES_HUD_ProgressText'.");
		}
		if (_fill == null)
		{
			BesRuntime.Log?.LogWarning("[BES HUD] Missing Image child 'BES_HUD_ProgressFill'.");
		}
		if (_title == null)
		{
			BesRuntime.Log?.LogWarning("[BES HUD] Optional TMP child 'BES_HUD_Title' was not found.");
		}
	}

	public void OnPointerDown(PointerEventData eventData)
	{
		if (eventData.button == PointerEventData.InputButton.Left && !(_root == null) && !BaoHudEditorBridge.IsRegistered)
		{
			if (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift))
			{
				_dragging = true;
				_startPointer = eventData.position;
				_startPos = _root.anchoredPosition;
			}
			else if (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl))
			{
				_scaling = true;
				_startPointer = eventData.position;
				_startScale = _root.localScale.x;
			}
		}
	}

	public void OnDrag(PointerEventData eventData)
	{
		ExtraSkillsConfig settings = BesRuntime.Settings;
		if (settings != null && !(_root == null))
		{
			if (_dragging)
			{
				_root.anchoredPosition = _startPos + (eventData.position - _startPointer);
			}
			else if (_scaling)
			{
				float num = (eventData.position.x - _startPointer.x) / 250f;
				float num2 = Mathf.Clamp(_startScale + num, 0.5f, 2.5f);
				_root.localScale = Vector3.one * num2;
			}
		}
	}

	public void OnPointerUp(PointerEventData eventData)
	{
		ExtraSkillsConfig settings = BesRuntime.Settings;
		if (settings != null && _root != null && (_dragging || _scaling))
		{
			settings.TotalHudPositionX.Value = _root.anchoredPosition.x;
			settings.TotalHudPositionY.Value = _root.anchoredPosition.y;
			settings.TotalHudScale.Value = _root.localScale.x;
			try
			{
				BesRuntime.Instance.Config.Save();
			}
			catch
			{
			}
		}
		_dragging = (_scaling = false);
	}
}
