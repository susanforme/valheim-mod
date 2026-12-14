using System.Collections.Generic;
using AdventureBackpacks.Components;
using AdventureBackpacks.Extensions;
using Vapok.Common.Managers.StatusEffects;
using Vapok.Common.Shared;

namespace AdventureBackpacks.Assets.Effects;

public class FrostResistance : EffectsBase
{
	private StatusEffect _externalStatusEffect;

	public static HitData.DamageModPair EffectMod = new HitData.DamageModPair
	{
		m_type = HitData.DamageType.Frost,
		m_modifier = HitData.DamageModifier.Resistant
	};

	public FrostResistance(string effectName, string effectDesc)
		: base(effectName, effectDesc)
	{
	}

	private void LoadExternalStatusEffect()
	{
		if (_externalStatusEffect == null && ObjectDB.instance != null)
		{
			StatusEffect statusEffect = ObjectDB.instance.GetStatusEffect("Freezing".GetStableHashCode());
			CustomSE customSE = new CustomSE(Enums.StatusEffects.Stats, "SE_vapok_ab_frost_resistance");
			customSE.Effect.m_name = "$vapok_mod_se_frost_resistance";
			customSE.Effect.m_icon = ((statusEffect != null) ? statusEffect.m_icon : null);
			((SE_Stats)customSE.Effect).m_mods = new List<HitData.DamageModPair> { EffectMod };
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

	public override bool IsEffectActive(Humanoid human)
	{
		if (human is Player player)
		{
			BackpackComponent equippedBackpack = player.GetEquippedBackpack();
			if (equippedBackpack == null || EnabledEffect == null || !EnabledEffect.Value)
			{
				return false;
			}
			ItemDrop.ItemData item = equippedBackpack.Item;
			return IsEffectActive(item);
		}
		return false;
	}
}
