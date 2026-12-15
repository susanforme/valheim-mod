using System;

namespace DreadRifts.Core;

[Serializable]
public sealed class BattleScore
{
	public long PlayerId;
	public string Name = "";
	public float Damage;
	public int Kills;
	public int Rescues;
	public int Deaths;
}
