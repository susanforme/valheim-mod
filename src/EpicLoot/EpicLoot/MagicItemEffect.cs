using System;
using EpicLoot.MagicItemEffects;

namespace EpicLoot;

[Serializable]
public class MagicItemEffect
{
	public const float DefaultValue = 1f;

	public int Version = 1;

	public float EffectValue;

	public string EffectType { get; set; }

	public MagicItemEffect(string type, float value = 1f)
	{
		EffectType = type;
		EffectValue = value;
		Version = IncreaseDrop.VersionFor(type);
	}
}
