using System;
using System.Linq;

namespace ImmersiveTrader.Roots;

internal sealed class FoodCommandRequest
{
	internal bool Valid;

	internal string Action;

	internal string Id;

	internal int Amount = 1;

	internal int Tier = 1;

	internal static FoodCommandRequest Parse(string[] args)
	{
		FoodCommandRequest result = new FoodCommandRequest();
		if (args.Length == 0)
		{
			return result;
		}
		result.Action = args[0].ToLowerInvariant();
		if (result.Action == "list" || result.Action == "status")
		{
			result.Valid = args.Length == 1;
			return result;
		}
		if (result.Action != "spawn")
		{
			return result;
		}
		int num = 1;
		if (num < args.Length && args[num].Equals("food", StringComparison.OrdinalIgnoreCase))
		{
			num++;
		}
		if (num < args.Length && args[num].StartsWith("F", StringComparison.OrdinalIgnoreCase))
		{
			result.Id = args[num++].ToUpperInvariant();
			if (!FoodCatalog.All.Any((FoodDefinition d) => d.Id == result.Id))
			{
				return result;
			}
		}
		if (num < args.Length && (!int.TryParse(args[num++], out result.Amount) || result.Amount < 1 || result.Amount > 20))
		{
			return result;
		}
		if (num < args.Length && (!int.TryParse(args[num++], out result.Tier) || result.Tier < 1 || result.Tier > 3))
		{
			return result;
		}
		result.Valid = num == args.Length;
		return result;
	}
}
