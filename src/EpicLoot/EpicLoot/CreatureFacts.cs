using System.Collections.Generic;

namespace EpicLoot;

public sealed class CreatureFacts
{
	public string Name;

	public string Token;

	public string Faction;

	public float Health;

	public bool Boss;

	public bool HasCharacterDrop;

	public bool AchievementExcluded;

	public bool StartsTamed;

	public bool IsOffspring;

	public bool IsPassive;

	public List<string> DropItems = new List<string>();

	public List<string> SpawnBiomes = new List<string>();

	public List<string> AltSpawnBiomes = new List<string>();

	public List<string> RaidBiomes = new List<string>();

	public List<string> GatedSpawnBiomes = new List<string>();

	public List<string> GatedRaidBiomes = new List<string>();

	public List<string> LocationBiomes = new List<string>();
}
