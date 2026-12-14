using System.ComponentModel;
using BepInEx.Configuration;

namespace Vapok.ItemManager;

internal struct Requirement
{
	public string itemName;

	public int amount;

	public ConfigEntry<int>? amountConfig;

	[Description("Set to a non-zero value to apply the requirement only for a specific quality")]
	public int quality;
}
