using System;
using System.Collections.Generic;
using BepInEx.Logging;
using UnityEngine;

namespace Magic_Supremacy;

internal static class PrefabOwnerBinderConfig
{
	internal static readonly HashSet<string> AllowList = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
	{
		"aoe_totemcaller_shield_break_DO", "aoe_totemcaller_staff_boomerang_orbit_DO", "aura_mushroomcaller_set_DO", "projectile_mushroomcaller_set_DO", "aoe_mushroomcaller_set_DO", "aura_deathcaller_set_DO", "aoe_deathcaller_death_poison_DO", "aura_frostcaller_set_DO", "projectile_frostcaller_staff_shotgun_rain_DO", "spawner_frostcaller_staff_shotgun_rain_DO",
		"aoe_frostcaller_staff_shotgun_rain_1_DO", "aoe_frostcaller_staff_shotgun_rain_2_DO", "aoe_frostcaller_staff_bow_trap_DO", "aoe_firecaller_staff_ring_orbit_DO", "aoe_firecaller_shield_break_DO", "aura_lightcaller_set_DO", "fx_stormcaller_jump_horizontal_attach_DO", "aoe_stormcaller_staff_sphere_trap_DO", "aoe_stormcaller_staff_shocker_orbit_DO", "aura_bloodcaller_set_DO",
		"projectile_bloodcaller_staff_shotgun_DO", "aoe_bloodcaller_death_heal_DO", "aoe_bloodcaller_staff_debuff_DO"
	};
	internal const bool DEBUG_LOG = false;
	private static ManualLogSource _log;
	internal static ManualLogSource Log => _log ?? (_log = BepInEx.Logging.Logger.CreateLogSource("PrefabOwnerBinder"));
	internal static bool IsAllowed(string prefabName)
	{
		return AllowList.Contains(prefabName);
	}

	internal static string GetPrefabName(GameObject go)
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

	internal static Character ResolveOwnerCandidate(GameObject contextGO)
	{
		if (!contextGO)
		{
			return null;
		}
		Character componentInParent = contextGO.GetComponentInParent<Character>();
		if (componentInParent != null)
		{
			return componentInParent;
		}
		Projectile componentInParent2 = contextGO.GetComponentInParent<Projectile>();
		if (componentInParent2 != null && componentInParent2.m_owner != null)
		{
			return componentInParent2.m_owner;
		}
		return Player.m_localPlayer;
	}

	internal static string OwnerSourceTag(GameObject contextGO)
	{
		if (!contextGO)
		{
			return "None";
		}
		if (contextGO.GetComponentInParent<Character>() != null)
		{
			return "ParentCharacter";
		}
		Projectile componentInParent = contextGO.GetComponentInParent<Projectile>();
		if (componentInParent != null && componentInParent.m_owner != null)
		{
			return "ProjectileOwner";
		}
		return "LocalPlayer";
	}
}
