using System;
using System.Collections.Generic;

namespace EpicLoot;

[Serializable]
public class TooltipSet
{
	public string SetId = "";

	public string Name = "";

	public bool IsMundane;

	public bool Known = true;

	public int Equipped;

	public int Full;

	public List<TooltipSetPiece> Pieces = new List<TooltipSetPiece>();

	public List<TooltipSetBonus> Bonuses = new List<TooltipSetBonus>();
}
