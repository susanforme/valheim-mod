using System.Collections.Generic;

namespace ImmersiveTrader;

public static class ContractTargetNames
{
	private static readonly IReadOnlyDictionary<string, string> Names = new Dictionary<string, string>
	{
		["Greydwarf_Shaman"] = Tr.N("Greydwarf Shaman"),
		["Greydwarf_Elite"] = Tr.N("Greydwarf Brute"),
		["Troll"] = Tr.N("Troll"),
		["Wraith"] = Tr.N("Wraith"),
		["BlobElite"] = Tr.N("Blob Elite"),
		["Abomination"] = Tr.N("Abomination"),
		["Fenring"] = Tr.N("Fenring"),
		["Hatchling"] = Tr.N("Drake"),
		["StoneGolem"] = Tr.N("Stone Golem"),
		["Deathsquito"] = Tr.N("Deathsquito"),
		["GoblinBrute"] = Tr.N("Fuling Berserker"),
		["Lox"] = "Lox",
		["Tick"] = Tr.N("Tick"),
		["SeekerBrute"] = Tr.N("Seeker Soldier"),
		["Gjall"] = Tr.N("Gjall"),
		["Charred_Mage"] = Tr.N("Charred Warlock"),
		["FallenValkyrie"] = Tr.N("Fallen Valkyrie"),
		["Morgen"] = Tr.N("Morgen"),
		["Skeleton_Hildir"] = Tr.N("Brenna"),
		["Fenring_Cultist_Hildir"] = Tr.N("Geirrhafa"),
		["GoblinBrute_Hildir"] = Tr.N("Thungr"),
		["GoblinShaman_Hildir"] = Tr.N("Zil"),
		["Dverger"] = Tr.N("Dvergr Rogue"),
		["Serpent"] = Tr.N("Sea Serpent"),
		["Ghost"] = Tr.N("Ghost"),
		["Fenring_Cultist"] = Tr.N("Cultist"),
		["Ulv"] = Tr.N("Ulv"),
		["GoblinShaman"] = Tr.N("Fuling Shaman"),
		["BlobTar"] = Tr.N("Growth"),
		["DvergerMageFire"] = Tr.N("Dvergr Mage"),
		["DvergerMageSupport"] = Tr.N("Dvergr Support Mage"),
		["Writhan"] = Tr.N("Writhan"),
		["Unbjorn"] = Tr.N("Vile"),
		["Draugr"] = Tr.N("Draugr"),
		["DraugrElite"] = Tr.N("Draugr Elite"),
		["Blob"] = Tr.N("Blob"),
		["Wolf"] = Tr.N("Wolf"),
		["Seeker"] = Tr.N("Seeker"),
		["Charred_Melee"] = Tr.N("Charred Soldier"),
		["Charred_Archer"] = Tr.N("Charred Archer"),
		["Goblin"] = Tr.N("Fuling"),
		["Bjorn"] = Tr.N("Bjorn"),
		["Leech"] = Tr.N("Leech"),
		["Surtling"] = Tr.N("Surtling"),
		["Skeleton"] = Tr.N("Skeleton"),
		["Skeleton_Swamps"] = Tr.N("Swamp Skeleton"),
		["Skeleton_Mountains"] = Tr.N("Mountain Skeleton"),
		["Volture"] = Tr.N("Volture"),
		["BlobLava"] = Tr.N("Lava Blob")
	};

	public static string DisplayName(string prefabName)
	{
		if (!Names.TryGetValue(prefabName, out string value))
		{
			return prefabName.Replace('_', ' ');
		}
		return Tr.T(value);
	}
}
