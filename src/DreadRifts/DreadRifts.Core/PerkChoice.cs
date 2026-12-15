using System;

namespace DreadRifts.Core;

[Serializable]
public sealed class PerkChoice
{
	public string Encounter = "";
	public long PlayerId;
	public int[] Options = new int[0];
	public int Selected = -1;
}
