using System;
using HarmonyLib;
using UnityEngine;

namespace BalrondExtraSkills;

[HarmonyPatch(typeof(ObjectDB), "CopyOtherDB", new Type[] { typeof(ObjectDB) })]
internal static class ObjectDbCopyAssetRegistrationPatch
{
	private static void Prefix(ObjectDB other)
	{
		try
		{
			ModResourceLoader modResourceLoader = BesRuntime.ModResourceLoader;
			if (!(other == null))
			{
				modResourceLoader?.AddItemsToObjectDB(other);
			}
		}
		catch (Exception ex)
		{
			Debug.LogError("[BalrondExtraSkills] ObjectDB.CopyOtherDB asset registration failed: " + ex);
		}
	}
}
