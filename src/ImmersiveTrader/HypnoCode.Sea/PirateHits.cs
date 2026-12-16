using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace HypnoCode.Sea;

internal static class PirateHits
{
	internal static readonly AccessTools.FieldRef<Attack, Character> AttackerField = AccessTools.FieldRefAccess<Attack, Character>("m_character");

	internal static bool CrewUp(Ship ship)
	{
		PirateShip pirateShip = ((ship != null) ? ship.GetComponent<PirateShip>() : null);
		if (pirateShip != null)
		{
			return pirateShip.CrewAlive;
		}
		return false;
	}

	internal static List<Character> Crew(Ship ship)
	{
		List<Character> list = new List<Character>();
		ZNetView zNetView = ((ship != null) ? ship.GetComponent<ZNetView>() : null);
		if (zNetView == null || !zNetView.IsValid())
		{
			return list;
		}
		ZDOID uid = zNetView.GetZDO().m_uid;
		foreach (SeaCorsair item in SeaCorsair.All)
		{
			if (!(item == null) && item.Crew && !(item.Human == null) && !item.Human.IsDead())
			{
				ZNetView component = item.GetComponent<ZNetView>();
				if (!(component == null) && component.IsValid() && !(component.GetZDO().GetZDOID(SeaNames.Key("hull")) != uid))
				{
					list.Add(item.Human);
				}
			}
		}
		return list;
	}

	internal static Character CrewNear(Ship ship, Vector3 point, float radius)
	{
		Character result = null;
		float num = radius;
		foreach (Character item in Crew(ship))
		{
			float num2 = Vector3.Distance(item.GetCenterPoint(), point);
			if (num2 < num)
			{
				num = num2;
				result = item;
			}
		}
		return result;
	}
}
