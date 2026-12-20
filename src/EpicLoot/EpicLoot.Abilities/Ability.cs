using System.Linq;
using UnityEngine;

namespace EpicLoot.Abilities;

public class Ability
{
	public AbilityDefinition AbilityDef;

	protected Player _player;

	protected ZNetView _netView;

	private string _cooldownId;
	private string _cooldownKey;

	public virtual string CooldownEndKey
	{
		get
		{
			if (_cooldownKey == null || _cooldownId != AbilityDef.ID)
			{
				_cooldownId = AbilityDef.ID;
				_cooldownKey = CooldownEndKeyFor(_cooldownId);
			}
			return _cooldownKey;
		}
	}

	internal static string CooldownEndKeyFor(string abilityID)
	{
		return "EpicLoot." + abilityID + ".CooldownEnd";
	}

	public virtual void Initialize(AbilityDefinition abilityDef, Player player)
	{
		AbilityDef = abilityDef;
		_player = player;
		_netView = _player.GetComponent<ZNetView>();
	}

	public virtual void OnUpdate()
	{
		if (AbilityDef.ActivationMode == AbilityActivationMode.Triggerable && ShouldTrigger())
		{
			TryActivate();
		}
	}

	protected virtual bool ShouldTrigger()
	{
		return false;
	}

	protected static float GetTime()
	{
		return (float)ZNet.instance.GetTimeSeconds();
	}

	public virtual bool IsOnCooldown()
	{
		if (HasCooldown())
		{
			return GetTime() < GetCooldownEndTime();
		}
		return false;
	}

	public virtual float TimeUntilCooldownEnds()
	{
		float cooldownEndTime = GetCooldownEndTime();
		return Mathf.Max(0f, cooldownEndTime - GetTime());
	}

	public virtual float PercentCooldownComplete()
	{
		if (HasCooldown() && IsOnCooldown())
		{
			return 1f - TimeUntilCooldownEnds() / AbilityDef.Cooldown;
		}
		return 1f;
	}

	public virtual bool CanActivate()
	{
		return !IsOnCooldown();
	}

	public virtual void TryActivate()
	{
		if (CanActivate())
		{
			Activate();
		}
	}

	protected virtual void Activate()
	{
		if (HasCooldown())
		{
			float cooldownEndTime = GetTime() + AbilityDef.Cooldown;
			SetCooldownEndTime(cooldownEndTime);
		}
		switch (AbilityDef.Action)
		{
		case AbilityAction.Custom:
			ActivateCustomAction();
			break;
		case AbilityAction.StatusEffect:
			ActivateStatusEffectAction();
			break;
		}
	}

	protected virtual void ActivateCustomAction()
	{
	}

	protected virtual void ActivateStatusEffectAction()
	{
		if (AbilityDef.Action != AbilityAction.StatusEffect)
		{
			EpicLoot.LogError("Tried to activate a status effect ability (" + AbilityDef.ID + ") that was not marked as Action=StatusEffect!");
			return;
		}
		string text = AbilityDef.ActionParams.FirstOrDefault();
		if (string.IsNullOrEmpty(text))
		{
			EpicLoot.LogError("Tried to activate a status effect ability (" + AbilityDef.ID + ") but the status effect name param was missing!");
			return;
		}
		StatusEffect statusEffect = ObjectDB.instance.GetStatusEffect(text.GetStableHashCode());
		if (statusEffect == null)
		{
			EpicLoot.LogError("Tried to activate a status effect ability (" + AbilityDef.ID + ") but the status effect asset could not be found (" + text + ") in ObjectDB!");
		}
		else
		{
			_player.GetSEMan().AddStatusEffect(statusEffect, resetTime: false, 0, 0f, -1);
		}
	}

	protected virtual bool HasCooldown()
	{
		return AbilityDef.Cooldown > 0f;
	}

	protected virtual void SetCooldownEndTime(float cooldownEndTime)
	{
		_netView?.GetZDO()?.Set(CooldownEndKey, cooldownEndTime);
	}

	public virtual float GetCooldownEndTime()
	{
		return (_netView?.GetZDO()?.GetFloat(CooldownEndKey)).GetValueOrDefault();
	}

	public bool IsActivatedAbility()
	{
		return AbilityDef.ActivationMode == AbilityActivationMode.Activated;
	}

	public void ResetCooldown()
	{
		SetCooldownEndTime(0f);
	}

	public virtual void OnRemoved()
	{
	}
}
