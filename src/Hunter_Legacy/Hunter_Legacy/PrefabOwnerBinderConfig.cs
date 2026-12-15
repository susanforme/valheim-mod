using System;
using System.Collections.Generic;
using BepInEx.Logging;
using UnityEngine;

namespace Hunter_Legacy;

internal static class PrefabOwnerBinderConfig
{
	internal static readonly HashSet<string> AllowList = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "aoe_bow_heavy_buff_empty_DO", "aoe_bow_heavy_blood_buff_empty_DO", "aoe_crossbow_heavy_buff_empty_DO" };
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
