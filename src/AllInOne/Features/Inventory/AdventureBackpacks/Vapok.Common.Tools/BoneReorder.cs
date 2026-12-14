using System;
using System.Collections.Generic;
using HarmonyLib;
using Jotunn.Managers;
using UnityEngine;
using Vapok.Common.Abstractions;
using Vapok.Common.Managers;

namespace Vapok.Common.Tools;

internal static class BoneReorder
{
	private static bool applied;

	private static ILogIt? _log;

	public static void ApplyOnEquipmentChanged(string pluginId)
	{
		if (!GUIManager.IsHeadless() && !applied)
		{
			_log = LogManager.GetLogger(pluginId);
			new Harmony(pluginId).PatchAll(typeof(BoneReorder));
			applied = true;
		}
	}

	public static bool IsReorderingEnabled()
	{
		return applied;
	}

	[HarmonyPatch(typeof(VisEquipment), "SetLegEquipped")]
	[HarmonyPostfix]
	private static void VisEquipmentOnSetLegEquiped(VisEquipment __instance, int hash, ref bool __result)
	{
		if (__result && __instance.m_legItemInstances != null)
		{
			ReorderBones(__instance, hash, __instance.m_legItemInstances);
		}
	}

	[HarmonyPatch(typeof(VisEquipment), "SetHelmetEquipped")]
	[HarmonyPostfix]
	private static void VisEquipmentOnSetHelmetEquiped(VisEquipment __instance, int hash, int hairHash, ref bool __result)
	{
		if (__result && __instance.m_helmetItemInstance != null)
		{
			ReorderBones(__instance, hash, new List<GameObject> { __instance.m_helmetItemInstance });
		}
	}

	[HarmonyPatch(typeof(VisEquipment), "SetChestEquipped")]
	[HarmonyPostfix]
	private static void VisEquipmentOnSetChestEquiped(VisEquipment __instance, int hash, ref bool __result)
	{
		if (__result && __instance.m_chestItemInstances != null)
		{
			ReorderBones(__instance, hash, __instance.m_chestItemInstances);
		}
	}

	[HarmonyPatch(typeof(VisEquipment), "SetShoulderEquipped")]
	[HarmonyPostfix]
	private static void VisEquipmentOnSetShoulderEquiped(VisEquipment __instance, int hash, int variant, ref bool __result)
	{
		if (__result && __instance.m_shoulderItemInstances != null)
		{
			ReorderBones(__instance, hash, __instance.m_shoulderItemInstances);
		}
	}

	[HarmonyPatch(typeof(VisEquipment), "SetUtilityEquipped")]
	[HarmonyPostfix]
	private static void VisEquipmentOnSetUtilityEquiped(VisEquipment __instance, int hash, ref bool __result)
	{
		if (__result && __instance.m_utilityItemInstances != null)
		{
			ReorderBones(__instance, hash, __instance.m_utilityItemInstances);
		}
	}

	private static void ReorderBones(VisEquipment visEquipment, int itemPrefabHash, List<GameObject> instancesToFix)
	{
		if (GUIManager.IsHeadless() || !(visEquipment != null) || !(ObjectDB.instance != null))
		{
			return;
		}
		try
		{
			Transform transform = visEquipment.transform.Find("Visual/Armature/Hips");
			GameObject itemPrefab = ObjectDB.instance.GetItemPrefab(itemPrefabHash);
			if (!transform || !itemPrefab)
			{
				_log?.Debug($"Prefab missing components. Skipping {itemPrefab} {transform}");
				return;
			}
			_log?.Debug("Reordering bones");
			int childCount = itemPrefab.transform.childCount;
			int num = 0;
			for (int i = 0; i < childCount; i++)
			{
				Transform child = itemPrefab.transform.GetChild(i);
				if (child.name.StartsWith("attach_skin"))
				{
					int num2 = 0;
					SkinnedMeshRenderer[] componentsInChildren = instancesToFix[num].GetComponentsInChildren<SkinnedMeshRenderer>(includeInactive: true);
					SkinnedMeshRenderer[] componentsInChildren2 = child.GetComponentsInChildren<SkinnedMeshRenderer>(includeInactive: true);
					foreach (SkinnedMeshRenderer skinnedMeshRenderer in componentsInChildren2)
					{
						componentsInChildren[num2].SetBones(skinnedMeshRenderer.GetBoneNames(), transform);
						num2++;
					}
					num++;
				}
			}
		}
		catch (Exception arg)
		{
			_log?.Debug($"Exception caught while reordering bones: {arg}");
		}
	}

	private static void SetBones(this SkinnedMeshRenderer skinnedMeshRenderer, string[] boneNames, Transform skeletonRoot)
	{
		Transform[] array = new Transform[skinnedMeshRenderer.bones.Length];
		for (int i = 0; i < array.Length; i++)
		{
			array[i] = FindInChildren(skeletonRoot, boneNames[i]);
		}
		skinnedMeshRenderer.bones = array;
		skinnedMeshRenderer.rootBone = skeletonRoot;
	}

	private static string[] GetBoneNames(this SkinnedMeshRenderer skinnedMeshRenderer)
	{
		List<string> list = new List<string>();
		Transform[] bones = skinnedMeshRenderer.bones;
		foreach (Transform transform in bones)
		{
			list.Add(transform.name);
		}
		return list.ToArray();
	}

	private static Transform FindInChildren(Transform transform, string name)
	{
		if (transform.name == name)
		{
			return transform;
		}
		for (int i = 0; i < transform.childCount; i++)
		{
			Transform transform2 = FindInChildren(transform.GetChild(i), name);
			if (transform2 != null)
			{
				return transform2;
			}
		}
		return null;
	}
}
