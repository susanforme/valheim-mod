using System;
using System.Collections.Generic;
using UnityEngine;

namespace AllInOne.Terrain.Caves.Digging;

internal static class MeleeAim
{
	private sealed class DistanceOrder : IComparer<RaycastHit>
	{
		public static readonly DistanceOrder Instance = new();

		public int Compare(RaycastHit firstHit, RaycastHit secondHit)
		{
			return firstHit.distance.CompareTo(secondHit.distance);
		}
	}

	private const float SweepStep = 4f;

	private static readonly RaycastHit[] Hits = new RaycastHit[64];

	private static int _terrainMask;

	private static int TerrainMask
	{
		get
		{
			if (_terrainMask == 0)
			{
				return _terrainMask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "piece_nonsolid", "terrain", "character", "character_net", "character_ghost", "hitbox", "character_noenv", "vehicle");
			}
			return _terrainMask;
		}
	}

	public static bool WillDig(Player? player, ItemDrop.ItemData? weapon)
	{
		Vector3 point;
		Vector3 normal;
		if (player != null && weapon != null)
		{
			return Predict(player, weapon, out point, out normal);
		}
		return false;
	}

	public static bool Predict(Player player, ItemDrop.ItemData weapon, out Vector3 point, out Vector3 normal)
	{
		point = Vector3.zero;
		normal = Vector3.up;
		Attack attack = weapon.m_shared?.m_attack;
		if (player == null || attack == null)
		{
			return false;
		}
		Transform transform = player.transform;
		Transform transform2 = transform;
		if (!string.IsNullOrEmpty(attack.m_attackOriginJoint))
		{
			Transform transform3 = ((player.GetVisual() != null) ? player.GetVisual().transform : null);
			Transform transform4 = ((transform3 != null) ? Utils.FindChild(transform3, attack.m_attackOriginJoint) : null);
			if (transform4 != null)
			{
				transform2 = transform4;
			}
		}
		Vector3 forward = transform.forward;
		Vector3 lookDir = player.GetLookDir();
		Vector3 normalized = new Vector3(forward.x, lookDir.y, forward.z).normalized;
		Vector3 vector = Vector3.RotateTowards(forward, normalized, (float)Math.PI / 180f * attack.m_maxYAngle, 10f);
		Vector3 vector2 = transform2.position + Vector3.up * attack.m_attackHeight + transform.right * attack.m_attackOffset;
		Vector3 vector3 = transform.InverseTransformDirection(vector);
		float num = attack.m_attackAngle / 2f;
		float attackRange = attack.m_attackRange;
		float attackRayWidth = attack.m_attackRayWidth;
		bool flag = false;
		bool flag2 = false;
		bool flag3 = false;
		Vector3 vector4 = Vector3.zero;
		Vector3 vector5 = Vector3.zero;
		Vector3 zero = Vector3.zero;
		Vector3 vector6 = Vector3.up;
		Vector3 vector7 = Vector3.up;
		float num2 = float.MaxValue;
		int num3 = 0;
		for (float num4 = 0f - num; num4 <= num; num4 += 4f)
		{
			Vector3 direction = transform.TransformDirection(attack.m_attackType switch
			{
				Attack.AttackType.Horizontal => Quaternion.Euler(0f, 0f - num4, 0f),
				Attack.AttackType.Vertical => Quaternion.Euler(num4, 0f, 0f),
				_ => Quaternion.identity,
			} * vector3);
			int num5 = ((attackRayWidth > 0f) ? Physics.SphereCastNonAlloc(vector2, attackRayWidth, direction, Hits, Mathf.Max(0f, attackRange - attackRayWidth), TerrainMask, QueryTriggerInteraction.Ignore) : Physics.RaycastNonAlloc(vector2, direction, Hits, attackRange, TerrainMask, QueryTriggerInteraction.Ignore));
			if (num5 <= 0)
			{
				continue;
			}
			Array.Sort(Hits, 0, num5, DistanceOrder.Instance);
			for (int i = 0; i < num5; i++)
			{
				RaycastHit raycastHit = Hits[i];
				if (raycastHit.collider == null || raycastHit.collider.gameObject == player.gameObject || (attack.m_attackAngle < 180f && Vector3.Dot(raycastHit.point - vector2, vector) <= 0f))
				{
					continue;
				}
				Character componentInParent = raycastHit.collider.GetComponentInParent<Character>();
				if (componentInParent != null && !player.IsPVPEnabled() && !BaseAI.IsEnemy(player, componentInParent))
				{
					BaseAI baseAI = componentInParent.GetBaseAI();
					if ((object)baseAI == null || !baseAI.IsAggravatable())
					{
						continue;
					}
				}
				bool flag4 = raycastHit.collider.GetComponentInParent<Heightmap>() != null;
				if (!flag2)
				{
					flag2 = true;
					flag3 = flag4;
				}
				if (flag4)
				{
					if (!flag)
					{
						flag = true;
						vector4 = raycastHit.point;
						vector6 = raycastHit.normal;
					}
					zero += raycastHit.point;
					num3++;
					if (raycastHit.distance < num2)
					{
						num2 = raycastHit.distance;
						vector5 = raycastHit.point;
						vector7 = raycastHit.normal;
					}
				}
				break;
			}
		}
		if (!flag)
		{
			return false;
		}
		if (attack.m_pickaxeSpecial && !flag3)
		{
			return false;
		}
		switch (attack.m_hitPointtype)
		{
		case Attack.HitPointType.Closest:
			point = vector5;
			normal = vector7;
			break;
		case Attack.HitPointType.First:
			point = vector4;
			normal = vector6;
			break;
		default:
			point = zero / num3;
			normal = vector7;
			break;
		}
		return true;
	}
}
