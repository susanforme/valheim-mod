using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using EpicLoot.src.Magic.MagicItemEffects.Helpers;
using HarmonyLib;
using UnityEngine;

namespace EpicLoot.MagicItemEffects;

public static class Artillery
{
	[HarmonyPatch(typeof(Attack), "FireProjectileBurst")]
	private static class Attack_FireProjectileBurst_Patch
	{
		private static readonly MethodInfo Instantiator = (from m in AccessTools.GetDeclaredMethods(typeof(Object))
			where m.Name == "Instantiate" && m.GetGenericArguments().Length == 1
			select m.MakeGenericMethod(typeof(GameObject))).First((MethodInfo m) => m.GetParameters().Length == 3 && m.GetParameters()[1].ParameterType == typeof(Vector3));

		private static readonly MethodInfo Spawner = AccessTools.DeclaredMethod(typeof(Artillery), "SpawnProjectile");

		[HarmonyTranspiler]
		[HarmonyPriority(0)]
		private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
		{
			bool replaced = false;
			foreach (CodeInstruction instruction in instructions)
			{
				if (!replaced && instruction.opcode == OpCodes.Call && instruction.OperandIs(Instantiator))
				{
					replaced = true;
					yield return new CodeInstruction(OpCodes.Ldarg_0).MoveLabelsFrom(instruction);
					yield return new CodeInstruction(OpCodes.Call, Spawner);
				}
				else
				{
					yield return instruction;
				}
			}
			if (!replaced)
			{
				EpicLoot.LogWarning("Artillery: could not find the projectile spawn in Attack.FireProjectileBurst; crossbow shots stay bolts.");
			}
		}
	}

	[HarmonyPatch(typeof(Projectile), "Setup")]
	private static class Projectile_Setup_Patch
	{
		[HarmonyPostfix]
		private static void Postfix(Projectile __instance, Vector3 velocity)
		{
			if (!(_pendingShot == null) && !(__instance.gameObject != _pendingShot))
			{
				_pendingShot = null;
				Launch(__instance, velocity, _pendingValue);
			}
		}
	}

	public const float DefaultMaxDistance = 60f;

	public const float DefaultGravity = 30f;

	public const float DefaultArcHeight = 0.2f;

	public const float DefaultRadius = 2.5f;

	public const float DefaultTripleShotSpread = 0.15f;

	private const string MaxDistanceKey = "MaxDistance";

	private const string GravityKey = "Gravity";

	private const string ArcHeightKey = "ArcHeight";

	private const string RadiusKey = "Radius";

	private const string TripleShotSpreadKey = "TripleShotSpread";

	private const string FireballPrefab = "staff_fireball_projectile";

	private const float MinArcHeight = 1f;

	private const float CeilingClearance = 0.5f;

	private static GameObject _pendingShot;

	private static float _pendingValue;

	private static bool _missingPrefabLogged;

	private static int _aimMask;

	private static int _ceilingMask;

	private static readonly RaycastHit[] RayHits = new RaycastHit[32];

	private static float MaxDistance => EffectConfig.GetClamped(MagicEffectType.Artillery, "MaxDistance", 60f, 5f, 300f);

	private static float Gravity => Mathf.Max(1f, EffectConfig.Get(MagicEffectType.Artillery, "Gravity", 30f));

	private static float ArcHeight => Mathf.Max(0f, EffectConfig.Get(MagicEffectType.Artillery, "ArcHeight", 0.2f));

	private static float Radius => Mathf.Max(0f, EffectConfig.Get(MagicEffectType.Artillery, "Radius", 2.5f));

	private static float TripleShotSpread => EffectConfig.GetClamped(MagicEffectType.Artillery, "TripleShotSpread", 0.15f, 0f, 1f);

	private static int AimMask
	{
		get
		{
			if (_aimMask == 0)
			{
				return _aimMask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "piece_nonsolid", "terrain", "character", "character_net", "character_ghost", "hitbox", "character_noenv", "vehicle");
			}
			return _aimMask;
		}
	}

	private static int CeilingMask
	{
		get
		{
			if (_ceilingMask == 0)
			{
				return _ceilingMask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "terrain", "vehicle");
			}
			return _ceilingMask;
		}
	}

	public static void RegisterDisplayValues()
	{
		MagicItem.RegisterDisplayValues(MagicEffectType.Artillery, (float value) => new object[2]
		{
			value,
			GetRadius()
		});
	}

	private static float GetRadius()
	{
		return Mathf.Round(Radius * 100f) / 100f;
	}

	private static GameObject SpawnProjectile(GameObject prefab, Vector3 position, Quaternion rotation, Attack attack)
	{
		_pendingShot = null;
		GameObject fireball = GetFireball(attack, out var value);
		if (fireball == null)
		{
			return Object.Instantiate(prefab, position, rotation);
		}
		GameObject result = (_pendingShot = Object.Instantiate(fireball, position, rotation));
		_pendingValue = value;
		return result;
	}

	private static GameObject GetFireball(Attack attack, out float value)
	{
		value = 0f;
		if (attack == null || attack.m_character == null || attack.m_character != Player.m_localPlayer || attack.m_weapon == null || attack.m_weapon.m_shared.m_skillType != Skills.SkillType.Crossbows || !Player.m_localPlayer.HasActiveMagicEffect(MagicEffectType.Artillery, out value))
		{
			return null;
		}
		GameObject obj = ((ZNetScene.instance != null) ? ZNetScene.instance.GetPrefab("staff_fireball_projectile") : null);
		if (obj == null && !_missingPrefabLogged)
		{
			_missingPrefabLogged = true;
			EpicLoot.LogWarning("Artillery: could not find the 'staff_fireball_projectile' prefab; crossbow shots stay bolts.");
		}
		return obj;
	}

	private static void Launch(Projectile projectile, Vector3 firedVelocity, float value)
	{
		if (projectile.m_owner is Player player)
		{
			Vector3 position = projectile.transform.position;
			float gravity = Gravity;
			Vector3 vector = FindTarget(player);
			if (MultiShot.IsTripleShotFiring)
			{
				vector = Scatter(position, vector);
			}
			Vector3 vector2 = SolveArc(position, vector, gravity);
			Vector3 lookDir = player.GetLookDir();
			lookDir.y = 0f;
			firedVelocity.y = 0f;
			if (lookDir.sqrMagnitude > 0.0001f && firedVelocity.sqrMagnitude > 0.0001f)
			{
				vector2 = Quaternion.AngleAxis(Vector3.SignedAngle(lookDir, firedVelocity, Vector3.up), Vector3.up) * vector2;
			}
			projectile.m_vel = vector2;
			projectile.m_gravity = gravity;
			projectile.m_aoe = GetRadius();
			projectile.m_damage.Modify(1f + value / 100f);
			projectile.transform.rotation = Quaternion.LookRotation(vector2);
		}
	}

	private static Vector3 FindTarget(Player player)
	{
		float maxDistance = MaxDistance;
		Vector3 eyePoint = player.GetEyePoint();
		Vector3 lookDir = player.GetLookDir();
		int num = Physics.RaycastNonAlloc(eyePoint, lookDir, RayHits, maxDistance, AimMask, QueryTriggerInteraction.Ignore);
		float num2 = float.MaxValue;
		Vector3 result = Vector3.zero;
		for (int i = 0; i < num; i++)
		{
			RaycastHit raycastHit = RayHits[i];
			if (!(raycastHit.distance >= num2) && !(Projectile.FindHitObject(raycastHit.collider) == player.gameObject))
			{
				num2 = raycastHit.distance;
				result = raycastHit.point;
			}
		}
		if (num2 < float.MaxValue)
		{
			return result;
		}
		Vector3 vector = eyePoint + lookDir * maxDistance;
		if (Physics.Raycast(vector + Vector3.up, Vector3.down, out var hitInfo, 500f, AimMask, QueryTriggerInteraction.Ignore))
		{
			return hitInfo.point;
		}
		if (ZoneSystem.instance != null)
		{
			vector.y = ZoneSystem.instance.GetGroundHeight(vector);
		}
		return vector;
	}

	private static Vector3 Scatter(Vector3 from, Vector3 target)
	{
		Vector3 vector = target - from;
		vector.y = 0f;
		Vector2 vector2 = Random.insideUnitCircle * (vector.magnitude * TripleShotSpread);
		return target + new Vector3(vector2.x, 0f, vector2.y);
	}

	private static Vector3 SolveArc(Vector3 from, Vector3 to, float gravity)
	{
		Vector3 vector = to - from;
		vector.y = 0f;
		float num = Mathf.Max(from.y, to.y);
		float num2 = num + Mathf.Max(1f, vector.magnitude * ArcHeight);
		if (Physics.Raycast(from, Vector3.up, out var hitInfo, num2 - from.y + 0.5f, CeilingMask, QueryTriggerInteraction.Ignore))
		{
			num2 = Mathf.Max(hitInfo.point.y - 0.5f, num + 0.1f);
		}
		float num3 = Mathf.Sqrt(2f * gravity * (num2 - from.y));
		float num4 = num3 / gravity + Mathf.Sqrt(2f * (num2 - to.y) / gravity);
		return vector / num4 + Vector3.up * num3;
	}
}
