using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace Magic_Supremacy;

[HarmonyPatch(typeof(Character), "OnDeath")]
internal static class DeathTriggerSpawn_Character_OnDeath
{
	private static void Postfix(Character __instance)
	{
		if (__instance == null)
		{
			return;
		}
		try
		{
			SEMan sEMan = __instance.GetSEMan();
			if (sEMan == null)
			{
				return;
			}
			Vector3 position = __instance.transform.position;
			for (int i = 0; i < DeathTriggerSpawnConfig.Defs.Length; i++)
			{
				DeathTriggerSpawnDef deathTriggerSpawnDef = DeathTriggerSpawnConfig.Defs[i];
				if (deathTriggerSpawnDef != null && deathTriggerSpawnDef.RequiredDeathSEHash != 0 && sEMan.HaveStatusEffect(deathTriggerSpawnDef.RequiredDeathSEHash))
				{
					ProcessDef(__instance, position, deathTriggerSpawnDef, i);
				}
			}
		}
		catch (Exception)
		{
		}
	}

	private static void ProcessDef(Character deadCharacter, Vector3 deathPosition, DeathTriggerSpawnDef def, int defIndex)
	{
		if (ZNetScene.instance == null)
		{
			return;
		}
		GameObject prefab = ZNetScene.instance.GetPrefab(def.SpawnPrefabName);
		if (!(prefab == null))
		{
			List<Player> nearbyPlayers = FindNearbyPlayers(deathPosition, def.RecipientRadius);
			if (def.SpawnLocationMode == DeathTriggerSpawnLocationMode.AtPlayersNearby)
			{
				ProcessAtPlayersNearby(deadCharacter, deathPosition, prefab, def, defIndex, nearbyPlayers);
			}
			else if (def.SpawnLocationMode == DeathTriggerSpawnLocationMode.AtDeadCharacter)
			{
				ProcessAtDeadCharacter(deadCharacter, deathPosition, prefab, def, defIndex, nearbyPlayers);
			}
		}
	}

	private static void ProcessAtPlayersNearby(Character deadCharacter, Vector3 deathPosition, GameObject prefab, DeathTriggerSpawnDef def, int defIndex, List<Player> nearbyPlayers)
	{
		int num = 0;
		for (int i = 0; i < nearbyPlayers.Count; i++)
		{
			Player player = nearbyPlayers[i];
			if (player == null)
			{
				continue;
			}
			if (def.RecipientPlayerSEHash != 0)
			{
				SEMan sEMan = player.GetSEMan();
				if (sEMan == null || !sEMan.HaveStatusEffect(def.RecipientPlayerSEHash))
				{
					continue;
				}
			}
			SpawnAoe(prefab, player.transform.position, player);
			num++;
		}
	}

	private static void ProcessAtDeadCharacter(Character deadCharacter, Vector3 deathPosition, GameObject prefab, DeathTriggerSpawnDef def, int defIndex, List<Player> nearbyPlayers)
	{
		Player player = SelectOwnerForCorpseSpawn(nearbyPlayers, deathPosition, def.RecipientPlayerSEHash);
		if (!(player == null))
		{
			SpawnAoe(prefab, deathPosition, player);
		}
	}

	private static List<Player> FindNearbyPlayers(Vector3 center, float radius)
	{
		List<Player> list = new List<Player>();
		List<Player> allPlayers = Player.GetAllPlayers();
		if (allPlayers == null || allPlayers.Count == 0)
		{
			return list;
		}
		float num = radius * radius;
		for (int i = 0; i < allPlayers.Count; i++)
		{
			Player player = allPlayers[i];
			if (!(player == null) && (player.transform.position - center).sqrMagnitude <= num)
			{
				list.Add(player);
			}
		}
		return list;
	}

	private static Player SelectOwnerForCorpseSpawn(List<Player> nearbyPlayers, Vector3 deathPosition, int preferredSEHash)
	{
		Player player = null;
		float num = float.MaxValue;
		Player result = null;
		float num2 = float.MaxValue;
		for (int i = 0; i < nearbyPlayers.Count; i++)
		{
			Player player2 = nearbyPlayers[i];
			if (player2 == null)
			{
				continue;
			}
			float sqrMagnitude = (player2.transform.position - deathPosition).sqrMagnitude;
			if (sqrMagnitude < num2)
			{
				num2 = sqrMagnitude;
				result = player2;
			}
			if (preferredSEHash != 0)
			{
				SEMan sEMan = player2.GetSEMan();
				if (sEMan != null && sEMan.HaveStatusEffect(preferredSEHash) && sqrMagnitude < num)
				{
					num = sqrMagnitude;
					player = player2;
				}
			}
		}
		if (player != null)
		{
			return player;
		}
		return result;
	}

	private static GameObject SpawnAoe(GameObject prefab, Vector3 position, Character owner)
	{
		Quaternion rotation = ((owner != null) ? owner.transform.rotation : Quaternion.identity);
		GameObject gameObject = UnityEngine.Object.Instantiate(prefab, position, rotation);
		IProjectile projectile = gameObject.GetComponent<IProjectile>();
		if (projectile == null)
		{
			projectile = gameObject.GetComponentInChildren<IProjectile>(includeInactive: true);
		}
		projectile?.Setup(owner, Vector3.zero, 0f, null, null, null);
		return gameObject;
	}

	private static string SafeName(Character character)
	{
		if (!(character != null))
		{
			return "null";
		}
		return character.name;
	}
}
