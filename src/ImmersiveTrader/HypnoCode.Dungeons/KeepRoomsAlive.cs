using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace HypnoCode.Dungeons;

[HarmonyPatch(typeof(ZDOMan), "FindSectorObjects", new Type[]
{
	typeof(Vector2s),
	typeof(SimulationDistance),
	typeof(List<ZDO>),
	typeof(List<ZDO>)
})]
internal static class KeepRoomsAlive
{
	// Append rooms after AllInOne captures the base sector list, including on
	// cache hits. The active run and reference position can change at any time.
	[HarmonyAfter("Anonymous.AllInOne")]
	private static void Postfix(Vector2s sector, List<ZDO> sectorObjects)
	{
		try
		{
			if (sectorObjects == null || ZNet.instance == null)
			{
				return;
			}
			var player = Player.m_localPlayer;
			bool hasRun = player && player.m_customData.ContainsKey("itdung_run");
			if (!hasRun && TemplateRoom.All.Count == 0)
			{
				return;
			}
			Vector3 referencePosition = ZNet.instance.GetReferencePosition();
			Vector2s zone = ZoneSystem.GetZone(referencePosition);
			if (zone.x != sector.x || zone.y != sector.y)
			{
				return;
			}
			var active = hasRun ? DungeonGuard.RunRoomZdo() : null;
			if (active != null && !sectorObjects.Contains(active))
			{
				sectorObjects.Add(active);
			}
			foreach (TemplateRoom item in TemplateRoom.All)
			{
				if (!(item == null) && !(Vector3.Distance(item.transform.position, referencePosition) > 500f))
				{
					ZDO rootZdo = item.RootZdo;
					if (rootZdo != null && rootZdo != active && !sectorObjects.Contains(rootZdo))
					{
						sectorObjects.Add(rootZdo);
					}
				}
			}
		}
		catch (Exception)
		{
		}
	}
}
