using System;
using System.Collections.Generic;

namespace EpicLoot.Adventure;

[Serializable]
public class BountiesConfig
{
	public int RefreshInterval;

	public int IronMinLevel = 1;

	public int IronMaxLevel = 1;

	public float IronHealthMultiplier = 1f;

	public int GoldMinLevel = 1;

	public int GoldMaxLevel = 1;

	public float GoldHealthMultiplier = 1f;

	public int AddsMinLevel = 1;

	public int AddsMaxLevel = 1;

	public float AddsHealthMultiplier = 1f;

	public List<BountyTargetConfig> Targets = new List<BountyTargetConfig>();

	public List<BountyBossConfig> Bosses = new List<BountyBossConfig>();

	public BountyTargetNameConfig Names;
}
