using System;
using System.Collections.Generic;

namespace EpicLoot.CraftingV2;

[Serializable]
public class MaterialConversion
{
	public string Name = "";

	public string Product = "";

	public int Amount = 1;

	public MaterialConversionType Type;

	public List<MaterialConversionRequirement> Resources = new List<MaterialConversionRequirement>();
}
