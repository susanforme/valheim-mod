using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace HypnoCode.ItIsle;

internal static class LevCastlePatches
{
	[HarmonyPatch(typeof(Container), "Interact")]
	internal static class ChestTry
	{
		private static bool Prefix(Container __instance, Humanoid character, bool hold, ref bool __result)
		{
			if (hold || !IsChest(__instance))
			{
				return true;
			}
			LevCastle levCastle = Near(__instance.transform.position);
			if (levCastle == null)
			{
				return true;
			}
			int num = levCastle.KeeperStage();
			switch (num)
			{
			case 2:
				return true;
			case 0:
				levCastle.AskSummon(__instance);
				break;
			}
			if (character != null)
			{
				character.Message(MessageHud.MessageType.Center, (num == 0) ? "The keeper of the treasure answers." : "The chest will not open while its keeper lives.");
			}
			__result = true;
			return false;
		}
	}

	[HarmonyPatch(typeof(Container), "GetHoverText")]
	internal static class ChestText
	{
		private static void Postfix(Container __instance, ref string __result)
		{
			if (IsChest(__instance))
			{
				LevCastle levCastle = Near(__instance.transform.position);
				if (levCastle != null && levCastle.KeeperStage() == 1)
				{
					__result = "Island treasure\n<color=#ff8a70>(shut: its keeper lives)</color>";
				}
			}
		}
	}

	[HarmonyPatch(typeof(SpawnSystem), "Spawn")]
	internal static class NoSpawns
	{
		private static bool Prefix(Vector3 spawnPoint)
		{
			foreach (LevCastle item in LevCastle.All)
			{
				if (item != null && item.OnLand(spawnPoint))
				{
					return false;
				}
			}
			return true;
		}
	}

	[HarmonyPatch(typeof(Player), "UpdatePlacementGhost")]
	internal static class BeachOnly
	{
		private static readonly FieldInfo Ghost = AccessTools.Field(typeof(Player), "m_placementGhost");

		private static readonly FieldInfo Status = AccessTools.Field(typeof(Player), "m_placementStatus");

		private static readonly MethodInfo Valid = AccessTools.Method(typeof(Player), "SetPlacementGhostValid");

		private static void Postfix(Player __instance)
		{
			if (LevCastle.All.Count == 0)
			{
				return;
			}
			GameObject gameObject = Ghost.GetValue(__instance) as GameObject;
			if (gameObject == null || !gameObject.activeSelf)
			{
				return;
			}
			Vector3 position = gameObject.transform.position;
			bool flag = false;
			foreach (LevCastle item in LevCastle.All)
			{
				if (item != null && item.Forbids(position))
				{
					flag = true;
					break;
				}
			}
			if (flag)
			{
				Status.SetValue(__instance, Player.PlacementStatus.NoBuildZone);
				Valid.Invoke(__instance, new object[1] { false });
			}
		}
	}

	private static LevCastle Near(Vector3 point)
	{
		foreach (LevCastle item in LevCastle.All)
		{
			if (item != null && item.Island != null && item.Island.Covers(point))
			{
				return item;
			}
		}
		return null;
	}

	private static bool IsChest(Container box)
	{
		if (box != null)
		{
			return Utils.GetPrefabName(box.gameObject) == LevCastle.ChestName;
		}
		return false;
	}
}
