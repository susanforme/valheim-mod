using System;
using System.Collections.Generic;

namespace AllInOne.Combat;

[Serializable]
public class RecipeConfig
{
	public string name = "";

	public string item = "";

	public int amount = 1;

	public string craftingStation = "";

	public int minStationLevel = 1;

	public bool enabled = true;

	public string repairStation = "";

	public List<RecipeRequirementConfig> resources = new List<RecipeRequirementConfig>();
}
