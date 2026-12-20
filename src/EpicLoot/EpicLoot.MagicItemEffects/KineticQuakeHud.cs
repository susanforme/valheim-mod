using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace EpicLoot.MagicItemEffects;

internal static class KineticQuakeHud
{
	private const float BarWidth = 160f;

	private const float RowOffset = 20f;

	private const float BaseY = 130f;

	private const float RaisedBaseY = 320f;

	private const float PulseRate = 4f;

	private static readonly Color ChargeColor = new Color(0.78f, 0.55f, 0.25f);

	private static readonly Color ArmedColor = new Color(1f, 0.8f, 0.35f);

	private static readonly Color SlowColor = new Color(0.45f, 0.3f, 0.12f);

	private static readonly int VisibleParam = Animator.StringToHash("Visible");

	private static readonly int FlashParam = Animator.StringToHash("Flash");

	private static Hud _hud;

	private static RectTransform _root;

	private static Animator _animator;

	private static GuiBar _fast;

	private static GuiBar _slow;

	private static TMP_Text _text;

	private static bool _wasArmed;

	private static int _shownCharges = -1;

	private static int _shownNeeded = -1;

	internal static void Refresh(Hud hud)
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
		int charges = 0;
		int needed = 0;
		bool flag = localPlayer != null && !localPlayer.IsDead() && KineticQuake.TryGetLocalState(localPlayer, out charges, out needed);
		if (_animator != null)
		{
			_animator.SetBool(VisibleParam, flag);
		}
		if (!flag)
		{
			_wasArmed = false;
			return;
		}
		bool flag2 = charges >= needed;
		if (flag2 && !_wasArmed && _animator != null)
		{
			_animator.SetTrigger(FlashParam);
		}
		_wasArmed = flag2;
		float num = (((hud.m_buildHud != null && hud.m_buildHud.activeSelf) || (hud.m_shipHudRoot != null && hud.m_shipHudRoot.activeSelf)) ? 320f : 130f);
		if (localPlayer.GetAdrenaline() > 0f)
		{
			num -= 20f;
		}
		_root.anchoredPosition = new Vector2(0f, num);
		_root.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, 160f + hud.m_staminaBarBorderBuffer);
		float value = (float)charges / (float)needed;
		Color color = ChargeColor;
		if (flag2)
		{
			color = Color.Lerp(ChargeColor, ArmedColor, 0.5f + 0.5f * Mathf.Sin(Time.time * 4f));
		}
		if (_fast != null)
		{
			_fast.SetWidth(160f);
			_fast.SetValue(value);
			_fast.SetColor(color);
		}
		if (_slow != null)
		{
			_slow.SetWidth(160f);
			_slow.SetValue(value);
			_slow.SetColor(SlowColor);
		}
		if (_text != null && (charges != _shownCharges || needed != _shownNeeded))
		{
			_shownCharges = charges;
			_shownNeeded = needed;
			_text.text = $"{charges}/{needed}";
		}
	}

	private static void Build(Hud hud)
	{
		_root = null;
		_animator = null;
		_fast = null;
		_slow = null;
		_text = null;
		_wasArmed = false;
		_shownCharges = -1;
		_shownNeeded = -1;
		RectTransform rectTransform = ((hud != null) ? hud.m_adrenalineBarRoot : null);
		if (!(rectTransform == null))
		{
			GameObject gameObject = Object.Instantiate(rectTransform.gameObject, rectTransform.parent, worldPositionStays: false);
			gameObject.name = "EL_KineticQuakeBar";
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
