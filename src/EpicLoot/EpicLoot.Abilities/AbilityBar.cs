using System.Collections.Generic;
using Common;
using EpicLoot.Config;
using UnityEngine;
using UnityEngine.UI;

namespace EpicLoot.Abilities;

public class AbilityBar : ConfigPositionedElement
{
	public List<AbilityIcon> AbilityIcons = new List<AbilityIcon>();

	protected HorizontalLayoutGroup _horizontalLayoutGroup;

	protected Player _player;

	protected AbilityController _abilityController;

	public override void Awake()
	{
		_horizontalLayoutGroup = GetComponent<HorizontalLayoutGroup>();
		base.Awake();
		for (int i = 0; i < 3; i++)
		{
			AbilityIcon abilityIcon = transform.GetChild(i).gameObject.AddComponent<AbilityIcon>();
			AbilityIcons.Add(abilityIcon);
			abilityIcon.SetIndex(i);
			abilityIcon.gameObject.SetActive(value: false);
		}
	}

	public override void Update()
	{
		base.Update();
		if (_player == null)
		{
			_player = Player.m_localPlayer;
			if (_player != null)
			{
				_abilityController = _player.GetComponent<AbilityController>();
			}
		}
		if (_player == null || _abilityController == null)
		{
			return;
		}
		for (int i = 0; i < AbilityIcons.Count; i++)
		{
			AbilityIcon abilityIcon = AbilityIcons[i];
			Ability currentAbility = _abilityController.GetCurrentAbility(i);
			abilityIcon.gameObject.SetActive(currentAbility != null);
			if (currentAbility != null)
			{
				abilityIcon.Refresh(currentAbility);
			}
		}
	}

	public override void EnsureCorrectPosition()
	{
		AnchorConfig = ELConfig.AbilityBarAnchor;
		PositionConfig = ELConfig.AbilityBarPosition;
		base.EnsureCorrectPosition();
		if (_horizontalLayoutGroup.childAlignment != ELConfig.AbilityBarLayoutAlignment.Value || !Mathf.Approximately(_horizontalLayoutGroup.spacing, ELConfig.AbilityBarIconSpacing.Value))
		{
			_horizontalLayoutGroup.childAlignment = ELConfig.AbilityBarLayoutAlignment.Value;
			_horizontalLayoutGroup.spacing = ELConfig.AbilityBarIconSpacing.Value;
		}
	}
}
