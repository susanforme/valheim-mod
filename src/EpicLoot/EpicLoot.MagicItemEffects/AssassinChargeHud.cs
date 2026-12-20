using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EpicLoot.MagicItemEffects;

internal static class AssassinChargeHud
{
	private const string LabelToken = "$mod_epicloot_assassin_charge";

	private const float RingSize = 56f;

	private const float LabelGap = 4f;

	private const float LabelFontSize = 16f;

	private const float MinAlpha = 0.35f;

	private static readonly Color TrackColor = new Color(1f, 1f, 1f, 0.15f);

	private static readonly Color ChargeColor = new Color(0.55f, 1f, 0.6f);

	private static Hud _hud;

	private static GameObject _root;

	private static Image _fill;

	private static TMP_Text _label;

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
		float chargeProgress = Assassin.ChargeProgress;
		bool flag = chargeProgress >= 0f && hud.m_crosshair != null && hud.m_crosshair.gameObject.activeSelf;
		if (_root.activeSelf != flag)
		{
			_root.SetActive(flag);
			if (flag && _label != null)
			{
				_label.text = Localization.instance.Localize("$mod_epicloot_assassin_charge");
			}
		}
		if (flag)
		{
			Color chargeColor = ChargeColor;
			chargeColor.a = Mathf.Lerp(0.35f, 1f, chargeProgress);
			_fill.fillAmount = chargeProgress;
			_fill.color = chargeColor;
			if (_label != null)
			{
				_label.color = chargeColor;
			}
		}
	}

	private static void Build(Hud hud)
	{
		_root = null;
		_fill = null;
		_label = null;
		Image crosshairBow = hud.m_crosshairBow;
		if (!(crosshairBow == null))
		{
			_root = new GameObject("EL_AssassinCharge", typeof(RectTransform));
			RectTransform rectTransform = (RectTransform)_root.transform;
			rectTransform.SetParent(crosshairBow.transform.parent, worldPositionStays: false);
			Vector2 vector = (rectTransform.pivot = new Vector2(0.5f, 0.5f));
			Vector2 anchorMin = (rectTransform.anchorMax = vector);
			rectTransform.anchorMin = anchorMin;
			rectTransform.anchoredPosition = ((RectTransform)crosshairBow.transform).anchoredPosition;
			rectTransform.sizeDelta = new Vector2(56f, 56f);
			CloneRing(crosshairBow, rectTransform, "Track").color = TrackColor;
			_fill = CloneRing(crosshairBow, rectTransform, "Fill");
			_fill.type = Image.Type.Filled;
			_fill.fillMethod = Image.FillMethod.Radial360;
			_fill.fillOrigin = 2;
			_fill.fillClockwise = true;
			_fill.fillAmount = 0f;
			TextMeshProUGUI hoverName = hud.m_hoverName;
			if (hoverName != null)
			{
				GameObject gameObject = Object.Instantiate(hoverName.gameObject, rectTransform, worldPositionStays: false);
				gameObject.name = "Label";
				_label = gameObject.GetComponent<TMP_Text>();
				_label.text = "";
				_label.fontSize = 16f;
				_label.alignment = TextAlignmentOptions.Bottom;
				_label.textWrappingMode = TextWrappingModes.NoWrap;
				_label.raycastTarget = false;
				RectTransform rectTransform2 = (RectTransform)gameObject.transform;
				anchorMin = (rectTransform2.anchorMax = new Vector2(0.5f, 1f));
				rectTransform2.anchorMin = anchorMin;
				rectTransform2.pivot = new Vector2(0.5f, 0f);
				rectTransform2.anchoredPosition = new Vector2(0f, 4f);
				rectTransform2.sizeDelta = new Vector2(300f, 32f);
				rectTransform2.localScale = Vector3.one;
			}
			_root.SetActive(value: false);
		}
	}

	private static Image CloneRing(Image bow, RectTransform parent, string name)
	{
		GameObject gameObject = Object.Instantiate(bow.gameObject, parent, worldPositionStays: false);
		gameObject.name = name;
		gameObject.SetActive(value: true);
		RectTransform rectTransform = (RectTransform)gameObject.transform;
		rectTransform.anchorMin = Vector2.zero;
		rectTransform.anchorMax = Vector2.one;
		rectTransform.pivot = new Vector2(0.5f, 0.5f);
		rectTransform.anchoredPosition = Vector2.zero;
		rectTransform.sizeDelta = Vector2.zero;
		rectTransform.localScale = Vector3.one;
		Image component = gameObject.GetComponent<Image>();
		component.raycastTarget = false;
		return component;
	}
}
