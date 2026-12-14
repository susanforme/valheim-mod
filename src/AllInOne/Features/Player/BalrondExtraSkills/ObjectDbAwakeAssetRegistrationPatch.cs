using System;
using HarmonyLib;
using UnityEngine;

namespace BalrondExtraSkills;

[HarmonyPatch(typeof(ObjectDB), "Awake")]
internal static class ObjectDbAwakeAssetRegistrationPatch
{
	private static void Prefix(ObjectDB __instance)
	{
		try
		{
			ModResourceLoader modResourceLoader = BesRuntime.ModResourceLoader;
			if (!(__instance == null))
			{
				modResourceLoader?.AddItemsToObjectDB(__instance);
			}
		}
		catch (Exception ex)
		{
			Debug.LogError("[BalrondExtraSkills] ObjectDB.Awake asset registration failed: " + ex);
		}
	}
}
