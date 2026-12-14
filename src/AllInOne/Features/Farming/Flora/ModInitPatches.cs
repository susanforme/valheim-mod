// Adapted from PlantEverything 1.21.4 by Advize. See Modules.md for provenance.
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.Flora;

[HarmonyPatch]
internal static class ModInitPatches
{
	[HarmonyPatch(typeof(ZNetScene), "Awake")]
	private static class ZNetScenePatches
	{
		private static List<GameObject> unfilteredPrefabs;

		[HarmonyPriority(800)]
		private static void Prefix(ZNetScene __instance)
		{
			unfilteredPrefabs = ((StaticMembers.moddedCropRefs.Count == 0 && StaticMembers.moddedSaplingRefs.Count == 0) ? new List<GameObject>(__instance.m_prefabs) : null);
		}

		private static void Postfix(ZNetScene __instance)
		{
			if (StaticMembers.isDedicatedServer)
			{
				PluginInitUtils.InitPrefabRefs();
			}
			ConfigEventHandlers.Apply(__instance);
		}

		[HarmonyPostfix]
		[HarmonyPriority(0)]
		private static void LastPostfix(ZNetScene __instance)
		{
			if (unfilteredPrefabs != null)
			{
				List<GameObject> list = __instance.m_prefabs.Except(unfilteredPrefabs).ToList();
				list.RemoveAll(x => !x || !x.GetComponent<Plant>() || !x.GetComponent<Piece>());
				list.RemoveAll(StaticMembers.saplingRefs.Select((SaplingDB x) => x.Prefab).ToList().Contains);
				foreach (ModdedPlantDB item in StaticContent.GenerateCustomPlantRefs(list))
				{
					if (item.Prefab.GetComponent<Plant>().m_grownPrefabs?.Any(x => x && x.GetComponent<TreeBase>()) == true)
					{
						StaticMembers.Dbgl("Adding modded sapling reference " + item.key);
						StaticMembers.moddedSaplingRefs.Add(item);
					}
					else
					{
						StaticMembers.Dbgl("Adding modded crop reference " + item.key);
						StaticMembers.moddedCropRefs.Add(item);
					}
				}
				if (StaticMembers.moddedCropRefs.Count > 0)
				{
					StaticMembers.Dbgl($"Added {StaticMembers.moddedCropRefs.Count} modded crop references");
					ConfigEventHandlers.CropSettingChanged(null, null);
				}
				if (StaticMembers.moddedSaplingRefs.Count > 0)
				{
					StaticMembers.Dbgl($"Added {StaticMembers.moddedSaplingRefs.Count} modded sapling references");
					ConfigEventHandlers.SaplingSettingChanged(null, null);
				}
				unfilteredPrefabs = null;
			}
			if (StaticMembers.resolveMissingReferences)
			{
				StaticMembers.Dbgl("Performing final attempt to resolve missing references for configured ExtraResources", forceLog: true);
				StaticMembers.resolveMissingReferences = false;
				if (PluginInitUtils.InitExtraResourceRefs(__instance, logErrors: true))
				{
					StaticMembers.Dbgl("One or more missing references for configured ExtraResources were successfully resolved", forceLog: true);
					ConfigEventHandlers.PieceSettingChanged(null, null);
				}
			}
		}
	}

	[HarmonyPatch(typeof(ZNet), "Shutdown"), HarmonyPostfix]
	private static void OnShutdown() => ConfigEventHandlers.Reset();

	[HarmonyPatch(typeof(ObjectDB), "Awake")]
	private static void Postfix()
	{
		if (!StaticMembers.isDedicatedServer)
		{
			PluginInitUtils.InitPrefabRefs();
		}
	}
}
