using EpicLoot.Abilities;

namespace EpicLoot.MagicItemEffects;

public class UndyingAbility : Ability
{
	public const string ID = "Undying";

	protected bool _triggered;

	protected override bool ShouldTrigger()
	{
		bool triggered = _triggered;
		_triggered = false;
		return triggered && CanActivate();
	}

	protected override void ActivateCustomAction()
	{
		StatusEffect statusEffect = ObjectDB.instance.GetStatusEffect("UndyingStatusEffect".GetStableHashCode());
		if (statusEffect == null)
		{
			EpicLoot.LogError("Tried to activate a status effect ability Undying but the status effect is missing from ObjectDB");
		}
		else
		{
			_player.GetSEMan().AddStatusEffect(statusEffect, resetTime: false, 0, 0f, -1);
		}
	}

	public void Trigger()
	{
		_triggered = true;
	}
}
