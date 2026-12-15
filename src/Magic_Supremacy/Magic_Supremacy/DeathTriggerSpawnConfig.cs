using BepInEx.Logging;

namespace Magic_Supremacy;

internal static class DeathTriggerSpawnConfig
{
	internal const bool DEBUG_LOG = false;
	private static ManualLogSource _log;
	internal static readonly DeathTriggerSpawnDef[] Defs;
	internal static ManualLogSource Log => _log ?? (_log = Logger.CreateLogSource("DeathTriggerSpawn"));
	static DeathTriggerSpawnConfig()
	{
		Defs = new DeathTriggerSpawnDef[2]
		{
			new DeathTriggerSpawnDef
			{
				RequiredDeathSE = "SE_DeathcallerDeathTrigger_DO",
				RecipientPlayerSE = "SE_DeathcallerArmor_DO",
				SpawnLocationMode = DeathTriggerSpawnLocationMode.AtDeadCharacter,
				SpawnPrefabName = "aoe_deathcaller_death_poison_DO",
				RecipientRadius = 24f
			},
			new DeathTriggerSpawnDef
			{
				RequiredDeathSE = "SE_BloodcallerDeathTrigger_DO",
				RecipientPlayerSE = "SE_BloodcallerArmor_DO",
				SpawnLocationMode = DeathTriggerSpawnLocationMode.AtPlayersNearby,
				SpawnPrefabName = "aoe_bloodcaller_death_heal_DO",
				RecipientRadius = 20f
			}
		};
		for (int i = 0; i < Defs.Length; i++)
		{
			Defs[i].Cache();
		}
	}
}
