using System;

namespace EpicLoot.Adventure.Feature;

[Serializable]
public class BountyKillLog
{
	public string BountyID = "";

	public string MonsterID = "";

	public bool IsAdd;
}
