using System;
using HarmonyLib;
using UnityEngine;

namespace HypnoCode.Sea;

internal static class SeaPushPatches
{
	[HarmonyPatch(typeof(Character), "RPC_Damage")]
	internal static class Blow
	{
		private static void Prefix(HitData hit, out Character __state)
		{
			__state = SeaPush.Attacker;
			SeaPush.Attacker = hit?.GetAttacker();
		}

		private static void Finalizer(Character __state)
		{
			SeaPush.Attacker = __state;
		}
	}

	[HarmonyPatch(typeof(Aoe), "OnHit")]
	internal static class Blast
	{
		private static readonly AccessTools.FieldRef<Aoe, Character> Owner = AccessTools.FieldRefAccess<Aoe, Character>("m_owner");

		private static void Prefix(Aoe __instance, out Character __state)
		{
			__state = SeaPush.Attacker;
			SeaPush.Attacker = Owner(__instance);
		}

		private static void Finalizer(Character __state)
		{
			SeaPush.Attacker = __state;
		}
	}

	[HarmonyPatch(typeof(Character), "ApplyPushback", new Type[]
	{
		typeof(Vector3),
		typeof(float)
	})]
	internal static class Short
	{
		private static bool Prefix(Character __instance, Vector3 dir, float pushForce)
		{
			if (pushForce <= 0f || !SeaPush.FromPirate(__instance))
			{
				return true;
			}
			SeaPush.Start(__instance, dir, pushForce);
			return false;
		}
	}

	[HarmonyPatch(typeof(Character), "ForceJump")]
	internal static class NoLaunch
	{
		private static bool Prefix(Character __instance)
		{
			return !SeaPush.FromPirate(__instance);
		}
	}

	[HarmonyPatch(typeof(Character), "AddPushbackForce")]
	internal static class Walk
	{
		private static void Postfix(Character __instance, ref Vector3 velocity)
		{
			SeaPush.Move(__instance, ref velocity);
		}
	}
}
