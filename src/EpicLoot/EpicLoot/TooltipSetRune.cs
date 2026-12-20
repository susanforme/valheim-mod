using System;
using System.Collections.Generic;

namespace EpicLoot;

[Serializable]
public class TooltipSetRune
{
	public string SetId = "";

	public bool Known;

	public string Name = "";

	public string Rarities = "";

	public List<TooltipSetRunePiece> Pieces = new List<TooltipSetRunePiece>();

	public List<TooltipSetBonus> Bonuses = new List<TooltipSetBonus>();
}
