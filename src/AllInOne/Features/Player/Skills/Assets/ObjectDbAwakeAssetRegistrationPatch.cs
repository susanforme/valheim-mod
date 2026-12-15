using System;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.SkillFeatures;

[HarmonyPatch(typeof(ObjectDB), "Awake")]
internal static class ObjectDbAwakeAssetRegistrationPatch
{
	private static void Prefix(ObjectDB __instance)
	{
		try
		{
			ModResourceLoader modResourceLoader = SkillServices.ModResourceLoader;
			if (!(__instance == null))
			{
				modResourceLoader?.AddItemsToObjectDB(__instance);
			}
		}
		catch (Exception ex)
		{
			AllInOnePlugin.Log.LogError("[BalrondExtraSkills] ObjectDB.Awake asset registration failed: " + ex);
		}
	}
}
