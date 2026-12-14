using System;
using System.Collections.Generic;
using System.Linq;
using AdventureBackpacks.API;
using AdventureBackpacks.Assets.Effects;
using Vapok.Common.Abstractions;
using Vapok.Common.Managers.Configuration;

namespace AdventureBackpacks.Assets.Factories;

public class EffectsFactory : FactoryBase
{
	private static Dictionary<BackpackEffect, EffectsBase> _effectList = new Dictionary<BackpackEffect, EffectsBase>();

	private static HashSet<EffectsBase> _externalEffects = new HashSet<EffectsBase>();

	private static HashSet<EffectsBase> _allEffects = new HashSet<EffectsBase>();

	private static readonly List<EffectsBase> PerFrameToggleEffects = new List<EffectsBase>();

	private static bool _registerEffectsCompleted;

	public static EffectsFactory Instance;

	public static HashSet<EffectsBase> AllEffects => _allEffects;

	public static Dictionary<BackpackEffect, EffectsBase> EffectList => _effectList;

	public EffectsFactory(ILogIt logger, ConfigSyncBase configs)
		: base(logger, configs)
	{
		Instance = this;
	}

	public static HashSet<StatusEffect> GetRegisteredEffects()
	{
		HashSet<StatusEffect> hashSet = new HashSet<StatusEffect>();
		foreach (KeyValuePair<BackpackEffect, EffectsBase> effect in _effectList)
		{
			hashSet.Add(effect.Value.GetStatusEffect());
		}
		foreach (EffectsBase externalEffect in _externalEffects)
		{
			hashSet.Add(externalEffect.GetStatusEffect());
		}
		return hashSet;
	}

	public static void RegisterExternalEffect(ABAPI.EffectDefinition effectDefinition)
	{
		if (_externalEffects.Any((EffectsBase x) => x.EffectName.Equals(effectDefinition.EffectName)))
		{
			return;
		}
		ExternalEffect externalEffect = new ExternalEffect(effectDefinition);
		_externalEffects.Add(externalEffect);
		if (_registerEffectsCompleted)
		{
			externalEffect.RegisterEffectConfiguration();
			_allEffects.Add(externalEffect);
			if (externalEffect.RequiresPerFrameToggle)
			{
				PerFrameToggleEffects.Add(externalEffect);
			}
		}
	}

	public void RegisterEffects()
	{
		_effectList.Clear();
		_allEffects.Clear();
		_effectList.Add(BackpackEffect.FeatherFall, new FeatherFall("Feather Fall", "When activated allows you to slow fall gracefully and without damage from high elevations."));
		_effectList.Add(BackpackEffect.ColdResistance, new ColdResistance("Cold Immunity", "When activated keeps you from feeling cold. Does not prevent freezing."));
		_effectList.Add(BackpackEffect.Demister, new global::AdventureBackpacks.Assets.Effects.Demister("Demister", "When activated provides you with the Wisplight Effect, which clears mist from a small area around you while in the Mistlands."));
		_effectList.Add(BackpackEffect.WaterResistance, new Waterproof("Water Resistance", "When activated allows you to stay dry from the rain. Will still get wet if swimming."));
		_effectList.Add(BackpackEffect.FrostResistance, new FrostResistance("Frost Resistance", "When activated allows you to stay warm in freezing conditions, negating the freezing debuff."));
		_effectList.Add(BackpackEffect.TrollArmor, new TrollArmor("Troll Armor Set", "When activated the backpack acts as the Shoulder Set piece of the Troll Armor Set allowing the set to complete for the Sneak Effect"));
		foreach (BackpackEffect value in Enum.GetValues(typeof(BackpackEffect)))
		{
			switch (value)
			{
			case BackpackEffect.ExternalEffect:
				foreach (EffectsBase externalEffect in _externalEffects)
				{
					_allEffects.Add(externalEffect);
					externalEffect.RegisterEffectConfiguration();
				}
				break;
			case BackpackEffect.FeatherFall:
			case BackpackEffect.ColdResistance:
			case BackpackEffect.Demister:
			case BackpackEffect.WaterResistance:
			case BackpackEffect.FrostResistance:
			case BackpackEffect.TrollArmor:
			case BackpackEffect.NecromancyArmor:
				if (EffectList.ContainsKey(value))
				{
					_allEffects.Add(EffectList[value]);
					EffectList[value].RegisterEffectConfiguration();
				}
				break;
			}
		}
		_registerEffectsCompleted = true;
		RebuildPerFrameToggleList();
	}

	private static void RebuildPerFrameToggleList()
	{
		PerFrameToggleEffects.Clear();
		foreach (EffectsBase allEffect in _allEffects)
		{
			if (allEffect.RequiresPerFrameToggle)
			{
				PerFrameToggleEffects.Add(allEffect);
			}
		}
	}

	public void ToggleEffects()
	{
		for (int i = 0; i < PerFrameToggleEffects.Count; i++)
		{
			if (PerFrameToggleEffects[i] != null)
			{
				PerFrameToggleEffects[i].ToggleEffect();
			}
		}
	}
}
