using System;

namespace DreadRifts.Core;

[Serializable]
public sealed class StageDefinition
{
	public string NameRu;
	public string NameEn;
	public string BossPrefab;
	public string Location;
	public string[] Enemies;
	public string[] Elites;
	public string[] Materials;
	public string[] BossPhases;
	public StageDefinition(string ru, string en, string boss, string location, string[] enemies, string[] elites, string[] materials, string[] bossPhases = null)
	{
		NameRu = ru;
		NameEn = en;
		BossPrefab = boss;
		Location = location;
		Enemies = enemies;
		Elites = elites;
		Materials = materials;
		BossPhases = bossPhases ?? new string[1] { boss };
	}
}
