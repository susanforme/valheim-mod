using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace Warrior_Glory;

internal static class ProjectileSpawnOnTTL
{
	[HarmonyPatch(typeof(Projectile), "OnHit")]
	private static class OnHitPatch
	{
		private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
		{
			List<CodeInstruction> list = new List<CodeInstruction>(instructions);
			MethodInfo methodInfo = AccessTools.Method(typeof(Projectile), "SpawnOnHit", new Type[3]
			{
				typeof(GameObject),
				typeof(Collider),
				typeof(Vector3)
			});
			MethodInfo methodInfo2 = AccessTools.Method(typeof(ProjectileSpawnOnTTL), "SpawnOnImpact");
			int num = 0;
			foreach (CodeInstruction item in list)
			{
				if ((item.opcode == OpCodes.Call || item.opcode == OpCodes.Callvirt) && object.Equals(item.operand, methodInfo))
				{
					num++;
				}
			}
			if (methodInfo == null || methodInfo2 == null || num != 1)
			{
				Log.LogWarning("Projectile.OnHit structure changed; deferred spawn patch skipped.");
				return list;
			}
			foreach (CodeInstruction item2 in list)
			{
				if ((item2.opcode == OpCodes.Call || item2.opcode == OpCodes.Callvirt) && object.Equals(item2.operand, methodInfo))
				{
					item2.opcode = OpCodes.Call;
					item2.operand = methodInfo2;
				}
			}
			return list;
		}
	}

	private const bool EnableLogs = false;
	private static readonly ManualLogSource Log = BepInEx.Logging.Logger.CreateLogSource("WG:ProjectileSpawnOnTTL");
	private static readonly HashSet<string> ProjectileWhitelist = new HashSet<string>(StringComparer.Ordinal) { "projectile_throwing_javelin_wood_DO", "projectile_throwing_javelin_iron_DO", "projectile_throwing_javelin_silver_DO", "projectile_throwing_javelin_blackmetal_DO", "projectile_throwing_javelin_flametal_DO", "projectile_throwing_javelin_bloodgold_DO" };
	private static readonly Action<Projectile, GameObject, Collider, Vector3> OriginalSpawnOnHit = AccessTools.MethodDelegate<Action<Projectile, GameObject, Collider, Vector3>>(AccessTools.Method(typeof(Projectile), "SpawnOnHit", new Type[3]
	{
		typeof(GameObject),
		typeof(Collider),
		typeof(Vector3)
	}));
	private static bool ShouldDefer(Projectile projectile)
	{
		if (!projectile.m_spawnOnTtl || projectile.m_stayTTL <= 0f || !projectile.m_stayAfterHitStatic || !projectile.m_stayAfterHitDynamic || projectile.m_onlyStopOnTerrain)
		{
			return false;
		}
		string text = projectile.gameObject.name;
		if (text.EndsWith("(Clone)", StringComparison.Ordinal))
		{
			text = text.Substring(0, text.Length - "(Clone)".Length);
		}
		return ProjectileWhitelist.Contains(text);
	}

	private static void SpawnOnImpact(Projectile instance, GameObject go, Collider collider, Vector3 normal)
	{
		if (!ShouldDefer(instance))
		{
			OriginalSpawnOnHit(instance, go, collider, normal);
		}
	}
}
