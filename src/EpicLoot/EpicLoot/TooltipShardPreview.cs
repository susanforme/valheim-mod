using System;
using System.Collections.Generic;

namespace EpicLoot;

[Serializable]
public class TooltipShardPreview
{
	public bool NoEffect;

	public bool Uniform;

	public List<TooltipShardSlot> Slots = new List<TooltipShardSlot>();

	public string Exclusive;

	public string BlanketRemoval = "Free";
}
