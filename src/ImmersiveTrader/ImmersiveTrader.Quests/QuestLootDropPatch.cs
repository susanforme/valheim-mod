using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace ImmersiveTrader.Quests;

[HarmonyPatch(typeof(CharacterDrop), "OnDeath")]
internal static class QuestLootDropPatch
{
	private static bool Prefix(CharacterDrop __instance, bool ___m_dropsEnabled)
	{
		try
		{
			string text = QuestLoot.TagOf(__instance.gameObject);
			if (text == null)
			{
				return true;
			}
			if (!___m_dropsEnabled)
			{
				return false;
			}
			Character component = __instance.GetComponent<Character>();
			Vector3 vector = (component ? component.GetCenterPoint() : __instance.transform.position);
			foreach (KeyValuePair<GameObject, int> item in __instance.GenerateDropList())
			{
				for (int i = 0; i < item.Value; i++)
				{
					GameObject gameObject = UnityEngine.Object.Instantiate(item.Key, vector + UnityEngine.Random.insideUnitSphere * 0.5f, Quaternion.Euler(0f, UnityEngine.Random.Range(0, 360), 0f));
					ItemDrop component2 = gameObject.GetComponent<ItemDrop>();
					if ((bool)component2)
					{
						component2.m_itemData.m_worldLevel = (byte)Game.m_worldLevel;
					}
					QuestLoot.Tag(gameObject, text);
					Rigidbody component3 = gameObject.GetComponent<Rigidbody>();
					if ((bool)component3)
					{
						Vector3 insideUnitSphere = UnityEngine.Random.insideUnitSphere;
						insideUnitSphere.y = Mathf.Abs(insideUnitSphere.y);
						component3.AddForce(insideUnitSphere * 5f, ForceMode.VelocityChange);
					}
				}
			}
			return false;
		}
		catch (Exception ex)
		{
			Plugin.Instance.LoggerGarden("Quest drop patch: " + ex.Message);
			return true;
		}
	}
}
