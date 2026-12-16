using System;
using System.Collections.Generic;

namespace HypnoCode.Dungeons;

[Serializable]
public class CreatureDef
{
	public CrRig Rig;

	public CrAnimations Animations;

	public string ID;

	public string Name;

	public string Template;

	public string Category;

	public string RagdollTemplate;

	public Dictionary<string, string> DamageMods;

	public CrVisual Visual = new CrVisual();

	public CrBody Body = new CrBody();

	public CrStats Stats = new CrStats();

	public CrAI AI = new CrAI();

	public string[] Attacks;

	public CrDrop[] Drops;

	public CrEffects Effects;

	public CrHandVfx HandVfx;
}
