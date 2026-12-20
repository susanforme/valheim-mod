using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;

namespace EpicLoot.MagicItemEffects;

public static class PiercingBolts
{
	private sealed class PierceState : MonoBehaviour
	{
		public readonly HashSet<Character> Struck = new HashSet<Character>();

		public float Keep;
	}

	[HarmonyPatch(typeof(Projectile), "Setup")]
	private static class Projectile_Setup_Patch
	{
		[HarmonyPostfix]
		private static void Postfix(Projectile __instance, Character owner, ItemDrop.ItemData item)
		{
			if (!(owner == null) && !(owner != Player.m_localPlayer) && item != null && item.m_shared.m_skillType == Skills.SkillType.Crossbows && (__instance.m_type & ProjectileType.Bolt) != 0 && !(__instance.m_aoe > 0f) && Player.m_localPlayer.HasActiveMagicEffect(MagicEffectType.PiercingBolts, out var effectValue))
			{
				__instance.gameObject.AddComponent<PierceState>().Keep = Mathf.Clamp01(effectValue / 100f);
			}
		}
	}

	[HarmonyPatch(typeof(Projectile), "FixedUpdate")]
	private static class Projectile_FixedUpdate_Patch
	{
		[HarmonyTranspiler]
		private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
		{
			int replaced = 0;
			foreach (CodeInstruction instruction in instructions)
			{
				if ((instruction.opcode == OpCodes.Call || instruction.opcode == OpCodes.Callvirt) && instruction.OperandIs(OnHitMethod))
				{
					replaced++;
					yield return new CodeInstruction(OpCodes.Call, OnHitInFlightMethod).MoveLabelsFrom(instruction).MoveBlocksFrom(instruction);
				}
				else
				{
					yield return instruction;
				}
			}
			if (replaced == 0)
			{
				EpicLoot.LogWarning("PiercingBolts: could not find Projectile.OnHit in Projectile.FixedUpdate; crossbow bolts will not pierce.");
			}
		}
	}

	private static readonly MethodInfo OnHitMethod = AccessTools.DeclaredMethod(typeof(Projectile), "OnHit");

	private static readonly MethodInfo OnHitInFlightMethod = AccessTools.DeclaredMethod(typeof(PiercingBolts), "OnHitInFlight");

	private static void OnHitInFlight(Projectile projectile, Collider collider, Vector3 hitPoint, bool water, Vector3 normal)
	{
		if (water || collider == null || !projectile.TryGetComponent<PierceState>(out var component))
		{
			projectile.OnHit(collider, hitPoint, water, normal);
			return;
		}
		GameObject gameObject = Projectile.FindHitObject(collider);
		Character character = ((gameObject != null) ? gameObject.GetComponent<Character>() : null);
		if (character == null)
		{
			projectile.OnHit(collider, hitPoint, water, normal);
		}
		else if (!component.Struck.Contains(character) && !character.IsDead() && projectile.IsValidTarget((IDestructible)character))
		{
			component.Struck.Add(character);
			bool onlyStopOnTerrain = projectile.m_onlyStopOnTerrain;
			bool stayAfterHitDynamic = projectile.m_stayAfterHitDynamic;
			projectile.m_onlyStopOnTerrain = true;
			projectile.m_stayAfterHitDynamic = true;
			try
			{
				projectile.OnHit(collider, hitPoint, water, normal);
			}
			finally
			{
				projectile.m_onlyStopOnTerrain = onlyStopOnTerrain;
				projectile.m_stayAfterHitDynamic = stayAfterHitDynamic;
			}
			projectile.m_damage.Modify(component.Keep);
			projectile.m_attackForce *= component.Keep;
		}
	}
}
