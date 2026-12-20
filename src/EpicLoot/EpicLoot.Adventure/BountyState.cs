using System;

namespace EpicLoot.Adventure;

[Serializable]
public enum BountyState
{
	Available,
	InProgress,
	Complete,
	Claimed,
	Abandoned
}
