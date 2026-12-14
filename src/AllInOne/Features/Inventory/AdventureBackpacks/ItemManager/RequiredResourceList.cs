using System.Collections.Generic;
using BepInEx.Configuration;

namespace Vapok.ItemManager;

internal class RequiredResourceList
{
	public readonly List<Requirement> Requirements = new List<Requirement>();

	public bool Free;

	public void Add(string itemName, int amount, int quality = 0)
	{
		Requirements.Add(new Requirement
		{
			itemName = itemName,
			amount = amount,
			quality = quality
		});
	}

	public void Add(string itemName, ConfigEntry<int> amountConfig, int quality = 0)
	{
		Requirements.Add(new Requirement
		{
			itemName = itemName,
			amountConfig = amountConfig,
			quality = quality
		});
	}
}
