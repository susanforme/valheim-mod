using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace EpicLoot.Magic.MagicItemEffects;

public static class Headhunter
{
	[HarmonyPatch(typeof(CharacterDrop), "GenerateDropList")]
	public static class IncreaseTrophyDropChance
	{
		private static void Postfix(CharacterDrop __instance)
		{
			if (__instance.m_character == null || CreatureLootGate.IsCancelled(__instance))
			{
				return;
			}
			float num = BestNearbyValue(__instance.m_character.transform.position);
			if (num <= 0f)
			{
				return;
			}
			foreach (CharacterDrop.Drop drop in __instance.m_drops)
			{
				if (drop.m_prefab != null && drop.m_prefab.name.Contains("Trophy"))
				{
					float num2 = Random.Range(0f, 1f);
					EpicLoot.Log($"Rolling for additional trophy drop: {num2} < {num} {num2 < num}");
					if (num2 < num)
					{
						DropTrophy(drop.m_prefab, __instance.transform.position);
					}
					break;
				}
			}
		}

		private static void DropTrophy(GameObject trophy, Vector3 position)
		{
			Vector3 insideUnitSphere = Random.insideUnitSphere;
			if (insideUnitSphere.y < 0f)
			{
				insideUnitSphere.y = 0f - insideUnitSphere.y;
			}
			Object.Instantiate(trophy, position + Vector3.up * 0.5f, Quaternion.Euler(0f, Random.Range(0, 360), 0f)).GetComponent<Rigidbody>().AddForce(insideUnitSphere * 5f, ForceMode.VelocityChange);
		}
	}

	private const float PlayerScanRange = 100f;

	public const string ZdoValueKey = "el-hh";

	private static float BestNearbyValue(Vector3 position)
	{
		List<Player> list = new List<Player>();
		Player.GetPlayersInRange(position, 100f, list);
		float num = 0f;
		foreach (Player item in list)
		{
			ZDO zDO = ((Character)item)?.m_nview?.GetZDO();
			if (zDO != null)
			{
				float num2 = zDO.GetFloat("el-hh");
				if (num2 > num)
				{
					num = num2;
				}
			}
		}
		return num * 0.01f;
	}
}
