using AdventureBackpacks.Components;
using AdventureBackpacks.Extensions;

namespace AdventureBackpacks.Assets.Effects;

public class TrollArmor(string effectName, string effectDesc) : EffectsBase(effectName, effectDesc, IsItemSetStatusEffect: true)
{
	private string _effectName = "SetEffect_TrollArmor";

	public override void LoadStatusEffect()
	{
		SetStatusEffect(_effectName);
	}

	public override bool HasActiveStatusEffect(ItemDrop.ItemData item, out StatusEffect statusEffect)
	{
		SetStatusEffect(_effectName);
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
