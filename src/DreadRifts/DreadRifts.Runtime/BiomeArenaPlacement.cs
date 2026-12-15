using System.Collections.Generic;
using System.Reflection;
using DreadRifts.Core;
using HarmonyLib;
using UnityEngine;

namespace DreadRifts.Runtime;

internal static class BiomeArenaPlacement
{
	[HarmonyPatch(typeof(ZoneSystem), "InsideClearArea")]
	private static class ClearNewFootprints
	{
		private static void Postfix(Vector3 point, ref bool __result)
		{
			if (__result || !ZNet.instance || !ZNet.instance.IsServer())
			{
				return;
			}
			foreach (ArenaSite value in reservations.Values)
			{
				float num = point.x - value.Origin.X;
				float num2 = point.z - value.Origin.Z;
				if (num * num + num2 * num2 <= 1444f)
				{
					__result = true;
					break;
				}
			}
		}
	}

	private static readonly MethodInfo generated = AccessTools.Method(typeof(ZoneSystem), "IsZoneGenerated");
	private static readonly Dictionary<string, ArenaSite> reservations = new Dictionary<string, ArenaSite>();
	private static readonly HashSet<string> committed = new HashSet<string>();
	public static void Register(ArenaSite site)
	{
		reservations[site.Id] = site;
	}

	public static void AuthorizePreparation(ArenaSite site)
	{
		Register(site);
		committed.Add(site.Id);
	}

	public static bool CanPrepare(ArenaSite site)
	{
		if (site.TerrainVersion != 0)
		{
			return committed.Contains(site.Id);
		}
		return true;
	}

	public static void Reset()
	{
		reservations.Clear();
		committed.Clear();
		NativeArenaGround.Reset();
	}

	public static bool IsFreshFootprint(Vector3 origin)
	{
		Vector2s zone = ZoneSystem.GetZone(origin - new Vector3(38f, 0f, 38f));
		Vector2s zone2 = ZoneSystem.GetZone(origin + new Vector3(38f, 0f, 38f));
		for (int i = zone.x; i <= zone2.x; i++)
		{
			for (int j = zone.y; j <= zone2.y; j++)
			{
				if ((bool)generated.Invoke(ZoneSystem.instance, new object[1]
				{
					new Vector2s(i, j)
				}))
				{
					return false;
				}
			}
		}
		return true;
	}
}
