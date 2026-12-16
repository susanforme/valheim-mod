using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace HypnoCode.Sea;

[HarmonyPatch(typeof(Attack), "DoMeleeAttack")]
internal static class BlowThroughHull
{
	private static void Prefix(Attack __instance, ref List<KeyValuePair<GameObject, int>> __state)
	{
		__state = null;
		try
		{
			Character character = PirateHits.AttackerField(__instance);
			if (character == null)
			{
				return;
			}
			bool flag = character.IsPlayer();
			if (!flag && character.GetComponent<SeaCorsair>() == null)
			{
				return;
			}
			HashSet<Ship> hashSet = new HashSet<Ship>();
			if (flag)
			{
				foreach (PirateShip item in PirateShip.All)
				{
					if (!(item == null) && item.CrewAlive)
					{
						Ship component = item.GetComponent<Ship>();
						if (component != null && (character.GetStandingOnShip() == component || CrewInReach(component, character, __instance)))
						{
							hashSet.Add(component);
						}
					}
				}
			}
			if (OpponentInReach(character, __instance, flag))
			{
				foreach (IMonoUpdater instance in Ship.Instances)
				{
					Ship ship = instance as Ship;
					if (ship != null && Vector3.Distance(ship.transform.position, character.transform.position) < 40f)
					{
						hashSet.Add(ship);
					}
				}
			}
			if (hashSet.Count == 0)
			{
				return;
			}
			__state = new List<KeyValuePair<GameObject, int>>();
			foreach (Ship item2 in hashSet)
			{
				Collider[] componentsInChildren = item2.GetComponentsInChildren<Collider>();
				foreach (Collider collider in componentsInChildren)
				{
					if (!(collider == null) && !collider.isTrigger && collider.gameObject.layer != 2)
					{
						__state.Add(new KeyValuePair<GameObject, int>(collider.gameObject, collider.gameObject.layer));
						collider.gameObject.layer = 2;
					}
				}
			}
		}
		catch (Exception ex)
		{
			SeaLog.Limited("sea.blow.hull", "blow through hull: " + ex.Message);
		}
	}

	private static bool OpponentInReach(Character who, Attack attack, bool player)
	{
		Vector3 a = who.transform.position + Vector3.up * attack.m_attackHeight;
		if (player)
		{
			foreach (SeaCorsair item in SeaCorsair.All)
			{
				if (!(item == null) && item.Crew && !(item.Human == null) && !item.Human.IsDead() && Vector3.Distance(a, item.Human.GetCenterPoint()) - item.Human.GetRadius() <= attack.m_attackRange)
				{
					return true;
				}
			}
			return false;
		}
		foreach (Player allPlayer in Player.GetAllPlayers())
		{
			if (!(allPlayer == null) && !allPlayer.IsDead() && Vector3.Distance(a, allPlayer.GetCenterPoint()) - allPlayer.GetRadius() <= attack.m_attackRange)
			{
				return true;
			}
		}
		return false;
	}

	private static bool CrewInReach(Ship ship, Character who, Attack attack)
	{
		Vector3 a = who.transform.position + Vector3.up * attack.m_attackHeight;
		foreach (Character item in PirateHits.Crew(ship))
		{
			if (Vector3.Distance(a, item.GetCenterPoint()) - item.GetRadius() <= attack.m_attackRange)
			{
				return true;
			}
		}
		return false;
	}

	private static void Finalizer(List<KeyValuePair<GameObject, int>> __state)
	{
		if (__state == null)
		{
			return;
		}
		for (int num = __state.Count - 1; num >= 0; num--)
		{
			if (__state[num].Key != null)
			{
				__state[num].Key.layer = __state[num].Value;
			}
		}
	}
}
