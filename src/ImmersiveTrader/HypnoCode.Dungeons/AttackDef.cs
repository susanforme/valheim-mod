using System;
using System.Collections.Generic;

namespace HypnoCode.Dungeons;

[Serializable]
public class AttackDef
{
	public string Name;

	public string Type;

	public string BaseItem;

	public string Animation;

	public string Clip;

	public string ClipIn;

	public string DamageType;

	public string Projectile;

	public string Sound;

	public string Source;

	public string Status;

	public float StatusChance;

	public float HitTime;

	public float Damage;

	public float Range;

	public float AttackAngle;

	public float AttackHeight;

	public float Cooldown;

	public float AIRange;

	public float Stagger = 1f;

	public float Stamina;

	public float Eitr;

	public float Push = 1f;

	public string[] Effects;

	public string[] HitEffects;

	public Dictionary<string, float> Params;

	public Dictionary<string, string[]> Vfx;

	public Dictionary<string, string> Replaces;
}
