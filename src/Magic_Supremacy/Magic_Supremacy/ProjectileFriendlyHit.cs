using System;
using System.Collections.Generic;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace Magic_Supremacy;

[HarmonyPatch]
public static class ProjectileFriendlyHit
{
	private class PFH_Tracker : MonoBehaviour
	{
		public bool initialized;
		public Vector3 lastPos;
		public float bornTime;
		public float ttl;
		public bool forcedOnce;
		public bool seApplied;
	}

	private static readonly ManualLogSource Log = BepInEx.Logging.Logger.CreateLogSource("ProjectileFriendlyHit");
	private const bool DEBUG = false;
	private static readonly HashSet<string> AllowList = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "projectile_bloodcaller_staff_heal_DO" };
	private static readonly Dictionary<string, string> SeMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { { "projectile_bloodcaller_staff_heal_DO", "SE_BloodcallerHeal_DO" } };
	[HarmonyPatch(typeof(Projectile), "Awake")]
	[HarmonyPostfix]
	private static void Awake_Postfix(Projectile __instance)
	{
		string item = SafePrefabName(__instance.gameObject);
		if (AllowList.Contains(item))
		{
			PFH_Tracker pFH_Tracker = __instance.gameObject.GetComponent<PFH_Tracker>() ?? __instance.gameObject.AddComponent<PFH_Tracker>();
			pFH_Tracker.initialized = false;
			pFH_Tracker.forcedOnce = false;
			pFH_Tracker.seApplied = false;
			pFH_Tracker.bornTime = Time.time;
			float value = Traverse.Create(__instance).Field<float>("m_ttl").Value;
			pFH_Tracker.ttl = ((value > 0f) ? value : 6f);
		}
	}

	[HarmonyPatch(typeof(Projectile), "OnHit")]
	[HarmonyPrefix]
	private static bool OnHit_Prefix(Projectile __instance, Collider collider, Vector3 hitPoint, bool water, Vector3 normal)
	{
		string text = SafePrefabName(__instance ? __instance.gameObject : null);
		if (!AllowList.Contains(text))
		{
			return true;
		}
		try
		{
			Character character = __instance.m_owner ?? Player.m_localPlayer;
			if (character == null)
			{
				return true;
			}
			if (water)
			{
				return true;
			}
			if (collider == null)
			{
				return true;
			}
			Character componentInParent = collider.GetComponentInParent<Character>();
			if (componentInParent == null)
			{
				return true;
			}
			if ((object)componentInParent == character)
			{
				return false;
			}
			PFH_Tracker component = __instance.GetComponent<PFH_Tracker>();
			if (IsFriendlyTo(character, componentInParent))
			{
				if (component != null && !component.seApplied)
				{
					TryApplyMappedSE(text, character, componentInParent);
					component.seApplied = true;
				}
				return true;
			}
			return false;
		}
		catch (Exception ex)
		{
			Log.LogWarning("[PFH] OnHit exception: " + ex.Message);
			return true;
		}
	}

	[HarmonyPatch(typeof(Projectile), "FixedUpdate")]
	[HarmonyPostfix]
	private static void FixedUpdate_Postfix(Projectile __instance)
	{
		string item = SafePrefabName(__instance ? __instance.gameObject : null);
		if (AllowList.Contains(item))
		{
			GameObject gameObject = __instance.gameObject;
			PFH_Tracker component = gameObject.GetComponent<PFH_Tracker>();
			if (!(component == null) && Time.time - component.bornTime > component.ttl + 0.5f && (bool)ZNetScene.instance && (bool)gameObject)
			{
				ZNetScene.instance.Destroy(gameObject);
			}
		}
	}

	private static void TryApplyMappedSE(string projName, Character owner, Character target)
	{
		if (!SeMap.TryGetValue(projName, out var value) || string.IsNullOrWhiteSpace(value))
		{
			return;
		}
		ObjectDB instance = ObjectDB.instance;
		if ((bool)instance)
		{
			int stableHashCode = value.GetStableHashCode();
			StatusEffect statusEffect = instance.GetStatusEffect(stableHashCode);
			if (!(statusEffect == null))
			{
				target.GetSEMan()?.AddStatusEffect(statusEffect, resetTime: true, 0, 0f, -1);
			}
		}
	}

	private static bool IsFriendlyTo(Character owner, Character target)
	{
		try
		{
			if (target.IsTamed())
			{
				return true;
			}
		}
		catch
		{
		}
		if (target.IsPlayer())
		{
			Player player = owner as Player;
			Player player2 = target as Player;
			bool num = player != null && player.IsPVPEnabled();
			bool flag = player2 != null && player2.IsPVPEnabled();
			if (!num && !flag)
			{
				return true;
			}
		}
		if (!BaseAI.IsEnemy(owner, target) && !BaseAI.IsEnemy(target, owner))
		{
			return true;
		}
		return false;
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
