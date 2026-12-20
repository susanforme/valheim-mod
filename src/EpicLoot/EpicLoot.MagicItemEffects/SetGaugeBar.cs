using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace EpicLoot.MagicItemEffects;

internal sealed class SetGaugeBar
{
	private const float RowOffset = 20f;

	private const float BaseY = 130f;

	private const float RaisedBaseY = 320f;

	private const float PulseRate = 4f;

	private static readonly int VisibleParam = Animator.StringToHash("Visible");

	private static readonly int FlashParam = Animator.StringToHash("Flash");

	private readonly string _name;

	private readonly float _width;

	private readonly Color _fillColor;

	private readonly Color _fullColor;

	private readonly Color _slowColor;

	private Hud _hud;

	private RectTransform _root;

	private Animator _animator;

	private GuiBar _fast;

	private GuiBar _slow;

	private TMP_Text _text;

	private bool _wasFull;

	private string _shownText;

	internal SetGaugeBar(string name, float width, Color fillColor, Color fullColor, Color slowColor)
	{
		_name = name;
		_width = width;
		_fillColor = fillColor;
		_fullColor = fullColor;
		_slowColor = slowColor;
	}

	internal void Refresh(Hud hud, bool show, float value, string text)
	{
		if (_hud != hud)
		{
			_hud = hud;
			Build(hud);
		}
		if (_root == null)
		{
			return;
		}
		Player localPlayer = Player.m_localPlayer;
		show &= localPlayer != null && !localPlayer.IsDead();
		if (_animator != null)
		{
			_animator.SetBool(VisibleParam, show);
		}
		if (!show)
		{
			_wasFull = false;
			return;
		}
		value = Mathf.Clamp01(value);
		bool flag = value >= 0.999f;
		if (flag && !_wasFull && _animator != null)
		{
			_animator.SetTrigger(FlashParam);
		}
		_wasFull = flag;
		float num = (((hud.m_buildHud != null && hud.m_buildHud.activeSelf) || (hud.m_shipHudRoot != null && hud.m_shipHudRoot.activeSelf)) ? 320f : 130f);
		if (localPlayer.GetAdrenaline() > 0f)
		{
			num -= 20f;
		}
		_root.anchoredPosition = new Vector2(0f, num);
		_root.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, _width + hud.m_staminaBarBorderBuffer);
		Color color = _fillColor;
		if (flag)
		{
			color = Color.Lerp(_fillColor, _fullColor, 0.5f + 0.5f * Mathf.Sin(Time.time * 4f));
		}
		if (_fast != null)
		{
			_fast.SetWidth(_width);
			_fast.SetValue(value);
			_fast.SetColor(color);
		}
		if (_slow != null)
		{
			_slow.SetWidth(_width);
			_slow.SetValue(value);
			_slow.SetColor(_slowColor);
		}
		if (_text != null && text != _shownText)
		{
			_shownText = text;
			_text.text = text;
		}
	}

	private void Build(Hud hud)
	{
		_root = null;
		_animator = null;
		_fast = null;
		_slow = null;
		_text = null;
		_wasFull = false;
		_shownText = null;
		RectTransform rectTransform = ((hud != null) ? hud.m_adrenalineBarRoot : null);
		if (!(rectTransform == null))
		{
			GameObject gameObject = Object.Instantiate(rectTransform.gameObject, rectTransform.parent, worldPositionStays: false);
			gameObject.name = _name;
			gameObject.SetActive(value: true);
			_root = (RectTransform)gameObject.transform;
			_animator = gameObject.GetComponent<Animator>();
			_fast = FindCounterpart<GuiBar>(rectTransform, _root, hud.m_adrenalineBarFast);
			_slow = FindCounterpart<GuiBar>(rectTransform, _root, hud.m_adrenalineBarSlow);
			_text = FindCounterpart<TMP_Text>(rectTransform, _root, hud.m_adrenalineText);
			if (_animator != null)
			{
				_animator.SetBool(VisibleParam, value: false);
			}
		}
	}

	private static T FindCounterpart<T>(Transform sourceRoot, Transform cloneRoot, Component source) where T : Component
	{
		if (source == null)
		{
			return null;
		}
		List<string> list = new List<string>();
		Transform transform = source.transform;
		while (transform != null && transform != sourceRoot)
		{
			list.Add(transform.name);
			transform = transform.parent;
		}
		if (transform == null)
		{
			return null;
		}
		Transform transform2 = cloneRoot;
		int num = list.Count - 1;
		while (num >= 0 && transform2 != null)
		{
			transform2 = transform2.Find(list[num]);
			num--;
		}
		if (!(transform2 != null))
		{
			return null;
		}
		return transform2.GetComponent<T>();
	}
}
