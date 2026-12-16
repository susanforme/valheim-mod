using System;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace HypnoCode.Sea;

[HarmonyPatch(typeof(Player), "UpdatePlacementGhost")]
internal static class IslandNoBuild
{
	private static readonly FieldInfo Ghost = AccessTools.Field(typeof(Player), "m_placementGhost");

	private static readonly FieldInfo Status = AccessTools.Field(typeof(Player), "m_placementStatus");

	private static readonly MethodInfo Valid = AccessTools.Method(typeof(Player), "SetPlacementGhostValid");

	private static void Postfix(Player __instance)
	{
		try
		{
			GameObject gameObject = ((Ghost != null) ? (Ghost.GetValue(__instance) as GameObject) : null);
			if (!(gameObject == null) && gameObject.activeSelf && IslandProtect.Inside(gameObject.transform.position))
			{
				Status.SetValue(__instance, Player.PlacementStatus.NoBuildZone);
				Valid.Invoke(__instance, new object[1] { false });
			}
		}
		catch (Exception)
		{
		}
	}
}
