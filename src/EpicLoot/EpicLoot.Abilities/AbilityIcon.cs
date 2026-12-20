using System;
using EpicLoot.Config;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace EpicLoot.Abilities;

public class AbilityIcon : MonoBehaviour
{
	public Image Icon;

	public Image CooldownProgress;

	public Text Binding;

	public Text CooldownText;

	protected int _index = -1;

	private bool _shownGamepad;

	private bool _shownModifier;

	private InputLayout _shownLayout;

	private KeyCode _shownButton;

	private string _shownKey;

	private string _shownModifierPath;

	private Gamepad _shownPad;

	private string _shownIconAsset;

	private int _shownSeconds = -1;

	public virtual void Awake()
	{
		Icon = transform.Find("Icon").GetComponent<Image>();
		CooldownProgress = transform.Find("CooldownProgress").GetComponent<Image>();
		Binding = transform.Find("Binding").GetComponent<Text>();
		Binding.horizontalOverflow = HorizontalWrapMode.Wrap;
		Binding.resizeTextForBestFit = true;
		Binding.resizeTextMaxSize = Binding.fontSize;
		Binding.resizeTextMinSize = Mathf.Max(6, Binding.fontSize / 2);
		CooldownText = transform.Find("CooldownText").GetComponent<Text>();
		Material material = Hud.instance.m_pieceIconPrefab.transform.Find("icon").GetComponent<Image>().material;
		Icon.material = material;
	}

	public void SetIndex(int index)
	{
		_index = index;
	}

	public virtual void Refresh(Ability ability)
	{
		if (_index >= 0 && ability != null && ability.AbilityDef != null)
		{
			if (!Icon.sprite || _shownIconAsset != ability.AbilityDef.IconAsset)
			{
				_shownIconAsset = ability.AbilityDef.IconAsset;
				Icon.sprite = EpicLoot.LoadAsset<Sprite>(_shownIconAsset);
			}
			RefreshBinding(ability);
			bool flag = ability.IsOnCooldown();
			CooldownText.enabled = flag;
			CooldownProgress.enabled = flag;
			if (flag)
			{
				int seconds = (int)ability.TimeUntilCooldownEnds();
				if (_shownSeconds != seconds)
				{
					_shownSeconds = seconds;
					CooldownText.text = TimeSpan.FromSeconds(seconds).ToString("m\\:ss");
				}
				CooldownProgress.fillAmount = 1f - ability.PercentCooldownComplete();
			}
			Icon.color = (flag ? new Color(1f, 0f, 1f, 0f) : Color.white);
		}
	}

	private void RefreshBinding(Ability ability)
	{
		bool flag = ZInput.IsGamepadActive();
		bool flag2 = ELConfig.AbilityGamepadUseAltKey?.Value ?? true;
		InputLayout inputLayout = ZInput.InputLayout;
		KeyCode keyCode = (flag ? AbilityController.GetGamepadButton(_index) : KeyCode.None);
		string text = (flag ? null : ELConfig.AbilityKeyCodes[_index].Value);
		string text2 = ((flag & flag2) ? AbilityController.GamepadModifierPath() : null);
		Gamepad gamepad = (flag ? Gamepad.current : null);
		Binding.enabled = ability.IsActivatedAbility() && (flag ? (keyCode != KeyCode.None) : (!string.IsNullOrEmpty(text)));
		if (flag != _shownGamepad || flag2 != _shownModifier || inputLayout != _shownLayout || keyCode != _shownButton || !(text == _shownKey) || !(text2 == _shownModifierPath) || gamepad != _shownPad)
		{
			_shownGamepad = flag;
			_shownModifier = flag2;
			_shownLayout = inputLayout;
			_shownButton = keyCode;
			_shownKey = text;
			_shownModifierPath = text2;
			_shownPad = gamepad;
			Binding.text = (flag ? AbilityController.GamepadBindingLabel(_index) : (text?.ToUpperInvariant() ?? string.Empty));
		}
	}
}
