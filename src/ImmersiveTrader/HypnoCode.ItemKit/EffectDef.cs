using System.Collections.Generic;

namespace HypnoCode.ItemKit;

internal sealed class EffectDef
{
	public string Name;

	public string Icon;

	public string Tooltip;

	public float RunStamina;

	public float JumpStamina;

	public float AttackStamina;

	public float BlockStamina;

	public float DodgeStamina;

	public float SwimStamina;

	public float SneakStamina;

	public float HealthRegen;

	public float StaminaRegen;

	public float EitrRegen;

	public float Speed;

	public float CarryWeight;

	public float Noise;

	public float Stealth;

	public Dictionary<string, float> Skills = new Dictionary<string, float>();

	public Dictionary<string, string> Resist = new Dictionary<string, string>();
}
