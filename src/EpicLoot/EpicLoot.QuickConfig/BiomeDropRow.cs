using System.Collections.Generic;
using System.Globalization;

namespace EpicLoot.QuickConfig;

internal sealed class BiomeDropRow
{
	internal string Biome = "Other";

	internal string Object = "";

	internal int Occurrence;

	internal int? Level;

	internal string Label = "";

	internal List<WeightEntry> Amount;

	internal List<WeightEntry> Rarity;

	internal bool Mixed;

	internal int RarityLength;

	internal string Id => string.Format("{0}#{1}@{2}", Object, Occurrence, Level.HasValue ? Level.Value.ToString(CultureInfo.InvariantCulture) : "-");

	internal BiomeDropRow Clone()
	{
		return new BiomeDropRow
		{
			Biome = Biome,
			Object = Object,
			Occurrence = Occurrence,
			Level = Level,
			Label = Label,
			Amount = WeightTable.Clone(Amount),
			Rarity = WeightTable.Clone(Rarity),
			Mixed = Mixed,
			RarityLength = RarityLength
		};
	}

	internal static bool Same(BiomeDropRow a, BiomeDropRow b)
	{
		if (a.Id == b.Id && WeightTable.Same(a.Amount, b.Amount))
		{
			return WeightTable.Same(a.Rarity, b.Rarity);
		}
		return false;
	}
}
