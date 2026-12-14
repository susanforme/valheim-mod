using Vapok.Common.Managers.StatusEffects;
using Vapok.Common.Shared;

namespace AdventureBackpacks.Assets.Effects;

public class ColdResistance : EffectsBase
{
	private StatusEffect _externalStatusEffect;

	public ColdResistance(string effectName, string effectDesc)
		: base(effectName, effectDesc)
	{
	}

	private void LoadExternalStatusEffect()
	{
		if (_externalStatusEffect == null && ObjectDB.instance != null)
		{
			StatusEffect statusEffect = ObjectDB.instance.GetStatusEffect("Cold".GetStableHashCode());
			CustomSE customSE = new CustomSE(Enums.StatusEffects.Stats, "SE_vapok_ab_cold_immunity");
			customSE.Effect.m_name = "$vapok_mod_se_cold_immunity";
			customSE.Effect.m_icon = ((statusEffect != null) ? statusEffect.m_icon : null);
			_externalStatusEffect = customSE.Effect;
			SetStatusEffect(_externalStatusEffect);
		}
	}

	public override void LoadStatusEffect()
	{
		LoadExternalStatusEffect();
	}

	public override bool HasActiveStatusEffect(Humanoid human, out StatusEffect statusEffect)
	{
		LoadExternalStatusEffect();
		SetStatusEffect(_externalStatusEffect);
		return base.HasActiveStatusEffect(human, out statusEffect);
	}

	public override bool HasActiveStatusEffect(ItemDrop.ItemData item, out StatusEffect statusEffect)
	{
		LoadExternalStatusEffect();
		SetStatusEffect(_externalStatusEffect);
		return base.HasActiveStatusEffect(item, out statusEffect);
	}

	public override void OnUpdateEnvStatusEffects(Player player)
	{
		if (!(player == null) && IsEffectActive(player))
		{
			SEMan sEMan = player.GetSEMan();
			if (sEMan != null && sEMan.HaveStatusEffect(SEMan.s_statusEffectCold))
			{
				sEMan.RemoveStatusEffect(SEMan.s_statusEffectCold, quiet: true);
			}
		}
	}
}
