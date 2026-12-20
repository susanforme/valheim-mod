using System;
using System.Collections.Generic;

namespace EpicLoot_UnityLib;

[Serializable]
public class EnchantingFeatureValues
{
	public List<float[]> Sacrifice;

	public List<float[]> ConvertMaterials;

	public List<float[]> Enchant;

	public List<float[]> Augment;

	public List<float[]> Disenchant;

	public List<float[]> Rune;

	public List<float[]> Storage;
}
