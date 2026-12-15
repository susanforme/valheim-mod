using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace Magic_Supremacy.Patches;

[HarmonyPatch(typeof(Aoe), "OnHit")]
public static class AoeOneHit
{
	private const bool DebugLogs = false;
	private static readonly Dictionary<string, string> OneHitAoeRegistry = new Dictionary<string, string>
	{
		{ "aoe_mushroomcaller_set_DO", "fx_mushroomcaller_staff_trap_hit_DO" },
		{ "aoe_mushroomcaller_staff_trap_DO", "fx_mushroomcaller_staff_trap_hit_DO" },
		{ "aoe_lightcaller_staff_sigil_DO", "fx_lightcaller_staff_sigil_hit_DO" },
		{ "aoe_frostcaller_staff_bow_trap_DO", "fx_frostcaller_staff_bow_trap_hit_DO" },
		{ "aoe_stormcaller_staff_sphere_trap_DO", "fx_stormcaller_staff_sphere_trap_hit_DO" }
	};
	private static readonly HashSet<int> PendingDestroyInstanceIds = new HashSet<int>();
	private static void Postfix(Aoe __instance, bool __result)
	{
		try
		{
			if (!__result)
			{
				return;
			}
			if (__instance == null)
			{
				Log("Postfix skipped: __instance is null.");
				return;
			}
			GameObject gameObject = __instance.gameObject;
			if (gameObject == null)
			{
				Log("Postfix skipped: AOE gameObject is null.");
				return;
			}
			string text = NormalizeName(gameObject.name);
			if (!OneHitAoeRegistry.TryGetValue(text, out var value))
			{
				return;
			}
			int instanceID = gameObject.GetInstanceID();
			if (PendingDestroyInstanceIds.Contains(instanceID))
			{
				Log("Destroy skipped (already pending): " + text);
				return;
			}
			PendingDestroyInstanceIds.Add(instanceID);
			Log("One-hit AOE triggered: " + text);
			if (!string.IsNullOrWhiteSpace(value))
			{
				SpawnCenterFx(value, __instance.transform.position, __instance.transform.rotation, text);
			}
			else
			{
				Log("No center FX configured for: " + text);
			}
			if (ZNetScene.instance != null)
			{
				Log("Destroying AOE via ZNetScene.Destroy: " + text);
				ZNetScene.instance.Destroy(gameObject);
			}
			else
			{
				Log("ZNetScene.instance is null, fallback Object.Destroy: " + text);
				UnityEngine.Object.Destroy(gameObject);
			}
		}
		catch (Exception arg)
		{
			Debug.LogError($"[AoeOneHit] Exception in Postfix: {arg}");
		}
	}

	private static void SpawnCenterFx(string fxPrefabName, Vector3 position, Quaternion rotation, string aoePrefabName)
	{
		GameObject gameObject = FindPrefab(fxPrefabName);
		if (gameObject == null)
		{
			Log("Center FX prefab not found for AOE '" + aoePrefabName + "': " + fxPrefabName);
			return;
		}
		UnityEngine.Object.Instantiate(gameObject, position, rotation);
		Log($"Spawned center FX '{fxPrefabName}' for AOE '{aoePrefabName}' at {position}");
	}

	private static GameObject FindPrefab(string prefabName)
	{
		if (string.IsNullOrWhiteSpace(prefabName))
		{
			return null;
		}
		string name = NormalizeName(prefabName);
		if (ZNetScene.instance != null)
		{
			GameObject prefab = ZNetScene.instance.GetPrefab(name);
			if (prefab != null)
			{
				return prefab;
			}
		}
		if (ObjectDB.instance != null)
		{
			GameObject itemPrefab = ObjectDB.instance.GetItemPrefab(name);
			if (itemPrefab != null)
			{
				return itemPrefab;
			}
		}
		return null;
	}

	private static string NormalizeName(string name)
	{
		if (string.IsNullOrEmpty(name))
		{
			return string.Empty;
		}
		int num = name.IndexOf("(Clone)");
		if (num >= 0)
		{
			name = name.Substring(0, num);
		}
		return name.Trim();
	}

	private static void Log(string message)
	{
	}
}
