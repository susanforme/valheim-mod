using System;
using System.Collections.Generic;

namespace EpicLoot.Adventure;

[Serializable]
public class SecretStashConfig
{
	public int RefreshInterval;

	public List<SecretStashItemConfig> Materials = new List<SecretStashItemConfig>();

	public List<int> RollsPerRarity = new List<int>();

	public List<SecretStashItemConfig> RandomItems = new List<SecretStashItemConfig>();

	public int RandomItemsCount;

	public List<SecretStashItemConfig> OtherItems = new List<SecretStashItemConfig>();
}
