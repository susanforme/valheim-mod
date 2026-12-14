// Adapted from More Vanilla Build Prefabs 1.7.3 by Searica.
using System.Collections.Generic;
using HarmonyLib;
using BuildingPieces.Extensions;
using UnityEngine;
using MagicaCloth2;

namespace BuildingPieces.Patches
{
	// The asset cannot own scene objects. Supply a missing control anchor only on a live ship.
	[HarmonyPatch(typeof(Ship), nameof(Ship.Awake))]
	internal static class TrailerShipControls
	{
		private static void Postfix(Ship __instance)
		{
			if (AllInOne.Settings.Dedicated || __instance.m_controlGuiPos || !__instance.m_nview ||
				!__instance.m_nview.IsValid() || global::Utils.GetPrefabName(__instance.gameObject) != "Trailership") return;
			var anchor = __instance.transform.Find("ControlGui");
			if (!anchor)
			{
				anchor = new GameObject("ControlGui").transform;
				anchor.SetParent(__instance.transform, false);
				anchor.localPosition = new Vector3(1f, 1.696f, -6.54f);
			}
			__instance.m_controlGuiPos = anchor;
		}
	}

	[HarmonyPatch]
	internal static class ArmorStandPatches
	{
		public const int ArmorStandMaleHash = 639316453;

		public const int ArmorStandFemaleHash = 826840908;

		[HarmonyPostfix]
		[HarmonyPatch(typeof(ArmorStand), "CanAttach")]
		private static void CanAttachPostfix(ArmorStand __instance, ItemDrop.ItemData item, ref bool __result)
		{
			if (__result && !CanAttachItemToArmorStand(__instance, item))
			{
				__result = false;
			}
		}

		public static bool CanAttachItemToArmorStand(ArmorStand armorStand, ItemDrop.ItemData item)
		{
			if (!armorStand.m_nview || !armorStand.m_nview.IsValid() || item == null) return true;
			int prefab = armorStand.m_nview.GetZDO().GetPrefab();
			if (prefab != ArmorStandMaleHash && prefab != ArmorStandFemaleHash)
			{
				return true;
			}
			if ((bool)item.m_dropPrefab && item.m_dropPrefab.TryGetComponentInChildren<MagicaCloth>(out var _, includeInactive: true))
			{
				Log.LogInfo("Cannot attach item " + item.m_dropPrefab.name + " to ArmorStand due to MagicaCloth incompatibility.");
				return false;
			}
			return true;
		}

		[HarmonyPrefix]
		[HarmonyPatch(typeof(VisEquipment), "SetupCloth")]
		private static void SetupClothPrefix(VisEquipment __instance, ref List<ColliderComponent> __state)
		{
			if (__instance.m_isArmorStand)
			{
				__state = __instance.m_clothColliders;
				__instance.m_clothColliders = new List<ColliderComponent>();
			}
		}

		[HarmonyPostfix]
		[HarmonyPatch(typeof(VisEquipment), "SetupCloth")]
		private static void SetupClothPostfix(VisEquipment __instance, List<ColliderComponent> __state)
		{
			if (__instance.m_isArmorStand)
			{
				__instance.m_clothColliders = __state;
			}
		}
	}
	[HarmonyPatch(typeof(EffectList))]
	internal static class EffectListPatch
	{
		[HarmonyPrefix]
		[HarmonyPatch("Create")]
		private static void CreatePrefix(ref EffectList __instance)
		{
			EffectList.EffectData[] effectPrefabs = __instance.m_effectPrefabs;
			if (effectPrefabs == null) return;
			foreach (EffectList.EffectData effectData in effectPrefabs)
			{
				if (effectData != null && effectData.m_enabled && !effectData.m_prefab)
				{
					effectData.m_enabled = false;
				}
			}
		}
	}
	[HarmonyPatch(typeof(MineRock))]
	internal static class MineRockPatch
	{
		[HarmonyPrefix]
		[HarmonyPatch("UpdateVisability")]
		private static bool UpdateVisabilityPrefix(MineRock __instance)
		{
			Log.LogInfo("MineRock.UpdateVisability patch applied", Log.InfoLevel.High);
			if ((bool)__instance)
			{
				return __instance.m_nview != null;
			}
			return false;
		}
	}
	[HarmonyPatch(typeof(Door))]
	internal static class SecretDoorPatch
	{
		[HarmonyPrefix]
		[HarmonyPatch("RPC_UseDoor")]
		private static void UseDoorPrefix(Door __instance, out int? __state)
		{
			__state = GetDoorState(ref __instance);
		}

		[HarmonyPostfix]
		[HarmonyPatch("RPC_UseDoor")]
		private static void UseDoorPostfix(Door __instance, int? __state)
		{
			int? doorState = GetDoorState(ref __instance);
			if (doorState.HasValue && __state.HasValue && __instance.gameObject.GetPrefabName() == "dvergrtown_secretdoor" && (__state == -1 || __state == 1) && doorState == 0 && __instance.gameObject.TryGetComponent<ZNetView>(out var component) && component != null && component.IsValid())
			{
				if (!component.IsOwner()) return;
				__instance.m_animator.Rebind();
				__instance.m_animator.Update(0f);
			}
		}

		private static int? GetDoorState(ref Door door)
		{
			if (door.m_nview.IsValid())
			{
				return door.m_nview.GetZDO().GetInt(ZDOVars.s_state);
			}
			return null;
		}
	}
}
