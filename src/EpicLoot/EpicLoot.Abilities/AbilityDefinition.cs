using System;
using System.Collections.Generic;

namespace EpicLoot.Abilities;

[Serializable]
public class AbilityDefinition
{
	public string ID;

	public string IconAsset;

	public AbilityActivationMode ActivationMode;

	public float Cooldown;

	public AbilityAction Action;

	public List<string> ActionParams = new List<string>();
}
