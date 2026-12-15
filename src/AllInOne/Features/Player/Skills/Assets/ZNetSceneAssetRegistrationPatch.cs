using System;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.SkillFeatures;

[HarmonyPatch(typeof(ZNetScene), "Awake")]
internal static class ZNetSceneAssetRegistrationPatch
{
	private static bool s_ranShaderFix;

	private static void Prefix(ZNetScene __instance)
	{
		try
		{
			ModResourceLoader modResourceLoader = SkillServices.ModResourceLoader;
			if (__instance == null || modResourceLoader == null)
			{
				return;
			}
			modResourceLoader.AddPrefabsToZnetScene(__instance);
			if (!s_ranShaderFix)
			{
				ZNet instance = ZNet.instance;
				if (!(instance != null) || !instance.IsDedicated())
				{
					ShaderReplacment.runMaterialFix();
					s_ranShaderFix = true;
				}
			}
		}
		catch (Exception ex)
		{
			AllInOnePlugin.Log.LogError("[BalrondExtraSkills] ZNetScene asset registration failed: " + ex);
		}
	}
}
