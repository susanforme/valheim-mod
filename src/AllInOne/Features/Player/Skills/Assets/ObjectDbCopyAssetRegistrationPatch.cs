using System;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.SkillFeatures;

[HarmonyPatch(typeof(ObjectDB), "CopyOtherDB", new Type[] { typeof(ObjectDB) })]
internal static class ObjectDbCopyAssetRegistrationPatch
{
	private static void Prefix(ObjectDB other)
	{
		try
		{
			ModResourceLoader modResourceLoader = SkillServices.ModResourceLoader;
			if (!(other == null))
			{
				modResourceLoader?.AddItemsToObjectDB(other);
			}
		}
		catch (Exception ex)
		{
			AllInOnePlugin.Log.LogError("[BalrondExtraSkills] ObjectDB.CopyOtherDB asset registration failed: " + ex);
		}
	}
}
