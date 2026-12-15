using System;
using System.Collections.Generic;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace Magic_Supremacy;

[HarmonyPatch(typeof(Projectile), "OnHit")]
public static class ProjectileLifeSteal
{
	private enum LifeStealType
	{
		Percent,
		Flat
	}

	private class LifeStealEntry
	{
		public LifeStealType Type;
		public float Value;
		public LifeStealEntry(LifeStealType type, float value)
		{
			Type = type;
			Value = value;
		}
	}

	private static readonly ManualLogSource Log = BepInEx.Logging.Logger.CreateLogSource("ProjectileLifeSteal");
	private const bool DEBUG = false;
	private static readonly Dictionary<string, LifeStealEntry> LifeStealMap = new Dictionary<string, LifeStealEntry>(StringComparer.OrdinalIgnoreCase) {
	{
		"projectile_bloodcaller_staff_shotgun_DO",
		new LifeStealEntry(LifeStealType.Flat, 1.5f)
	} };
	[HarmonyPrefix]
	private static void Prefix(Projectile __instance, Collider collider, Vector3 hitPoint, bool water, Vector3 normal)
	{
		try
		{
			if ((collider == null) | water)
			{
				return;
			}
			string key = SafePrefabName(__instance?.gameObject);
			if (!LifeStealMap.TryGetValue(key, out var value))
			{
				return;
			}
			Character character = __instance.m_owner ?? Player.m_localPlayer;
			if (character == null)
			{
				return;
			}
			Character componentInParent = collider.GetComponentInParent<Character>();
			if (!(componentInParent == null) && !(componentInParent == character) && BaseAI.IsEnemy(character, componentInParent))
			{
				float num = GetProjectileDamage(__instance);
				if (num <= 0f)
				{
					num = 10f;
				}
				float num2 = 0f;
				if (value.Type == LifeStealType.Percent)
				{
					num2 = num * value.Value;
				}
				else if (value.Type == LifeStealType.Flat)
				{
					num2 = value.Value;
				}
				if (num2 > 0f)
				{
					character.Heal(num2);
				}
			}
		}
		catch (Exception)
		{
		}
	}

	private static float GetProjectileDamage(Projectile proj)
	{
		try
		{
			HitData value = Traverse.Create(proj).Field<HitData>("m_lastHit").Value;
			if (value != null)
			{
				return value.GetTotalDamage();
			}
		}
		catch
		{
		}
		try
		{
			return Traverse.Create(proj).Field<HitData.DamageTypes>("m_damage").Value.GetTotalDamage();
		}
		catch
		{
		}
		return 0f;
	}

	private static string SafePrefabName(GameObject go)
	{
		if (!go)
		{
			return string.Empty;
		}
		try
		{
			return Utils.GetPrefabName(go);
		}
		catch
		{
			string name = go.name;
			int num = name.IndexOf('(');
			return (num > 0) ? name.Substring(0, num) : name;
		}
	}
}
