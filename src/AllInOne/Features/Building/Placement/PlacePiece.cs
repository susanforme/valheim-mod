// Adapted from More Vanilla Build Prefabs 1.7.3 by Searica.
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using Jotunn;
using BuildingPieces.Extensions;
using BuildingPieces.PrefabManagement;
using BuildingPieces.Utils;
using UnityEngine;

namespace BuildingPieces.Functions
{
	[HarmonyPatch]
	internal static class Placement
	{
		private static readonly Type[] ComponentsToDisable = new Type[10]
		{
			typeof(MonsterAI),
			typeof(AnimalAI),
			typeof(TimedDestruction),
			typeof(Ragdoll),
			typeof(Tameable),
			typeof(SpawnArea),
			typeof(Humanoid),
			typeof(Animator),
			typeof(RandomSpawn),
			typeof(LODGroup)
		};

		[HarmonyTranspiler]
		[HarmonyPatch(typeof(Player), "SetupPlacementGhost")]
		private static IEnumerable<CodeInstruction> SetupPlacementGhostTranspiler(IEnumerable<CodeInstruction> instructions)
		{
			MethodInfo operand = ReflectionUtils.GetGenericMethod(typeof(UnityEngine.Object), "Instantiate", 1, new Type[1] { typeof(Type) }).MakeGenericMethod(typeof(GameObject));
			CodeMatch[] matches = new CodeMatch[2]
			{
				new CodeMatch(OpCodes.Call, operand),
				new CodeMatch(OpCodes.Stfld, AccessTools.Field(typeof(Player), "m_placementGhost"))
			};
			return new CodeMatcher(instructions).MatchForward(useEnd: false, matches).SetInstructionAndAdvance(Transpilers.EmitDelegate<Func<GameObject, GameObject>>(SetupPlacementGhostInstantiateDelegate)).InstructionEnumeration();
		}

		private static GameObject SetupPlacementGhostInstantiateDelegate(GameObject selectedPrefab)
		{
			if (!selectedPrefab)
			{
				return selectedPrefab;
			}
			if (!PiecePrefabRegistry.IsManaged(selectedPrefab))
			{
				return UnityEngine.Object.Instantiate(selectedPrefab);
			}
			bool flag = false;
			if (selectedPrefab.HasAnyComponent(ComponentsToDisable))
			{
				flag = selectedPrefab.activeSelf;
				selectedPrefab.SetActive(value: false);
			}
			string prefabName = selectedPrefab.GetPrefabName();
			GameObject gameObject = UnityEngine.Object.Instantiate(selectedPrefab);
			if (PrefabConfigManager.NeedsOffsetPatch(prefabName) && selectedPrefab.transform.localPosition != Vector3.zero)
			{
				gameObject.transform.Translate(-1f * selectedPrefab.transform.localPosition);
			}
			if (PrefabConfigManager.NeedsCollisionPatchForGhost(prefabName))
			{
				BuildingPieces.Utils.ColliderManager.PatchCollider(gameObject);
			}
			if (!flag)
			{
				return gameObject;
			}
			selectedPrefab.SetActive(value: true);
			Type[] componentsToDisable = ComponentsToDisable;
			foreach (Type type in componentsToDisable)
			{
				LODGroup component2;
				UnityEngine.Component component3;
				if (type == typeof(Humanoid) && gameObject.TryGetComponent<Humanoid>(out var component))
				{
					component.m_defaultItems = Array.Empty<GameObject>();
					component.m_randomWeapon = Array.Empty<GameObject>();
					Humanoid humanoid = component;
					if (humanoid.m_randomArmor == null)
					{
						humanoid.m_randomArmor = Array.Empty<GameObject>();
					}
					humanoid = component;
					if (humanoid.m_randomShield == null)
					{
						humanoid.m_randomShield = Array.Empty<GameObject>();
					}
					humanoid = component;
					if (humanoid.m_randomSets == null)
					{
						humanoid.m_randomSets = Array.Empty<Humanoid.ItemSet>();
					}
				}
				else if (type == typeof(LODGroup) && gameObject.TryGetComponent<LODGroup>(out component2))
				{
					component2.enabled = false;
				}
				else if (gameObject.TryGetComponent(type, out component3))
				{
					UnityEngine.Object.DestroyImmediate(component3);
				}
			}
			gameObject.SetActive(value: true);
			return gameObject;
		}

		[HarmonyPostfix]
		[HarmonyPatch(typeof(Player), "UpdatePlacementGhost")]
		private static void AllInOne_UpdatePlacementGhost(Player __instance)
		{
			PrefabConfig prefabConfig;
			if (__instance.m_placementGhost == null)
			{
				if (AllInOne.PlacementRules.Enabled && __instance.m_placementMarkerInstance)
				{
					__instance.m_placementMarkerInstance.SetActive(value: false);
				}
			}
			else if (PrefabConfigManager.TryGetPrefabConfig(__instance.m_placementGhost, out prefabConfig, checkIfBound: true) && prefabConfig.Rule.PlacementOffset != Vector3.zero)
			{
				Quaternion rotation = __instance.m_placementGhost.transform.rotation;
				Vector3 position = __instance.m_placementGhost.transform.position;
				__instance.m_placementGhost.transform.position = position + rotation * prefabConfig.Rule.PlacementOffset;
			}
		}

		[HarmonyPrefix]
		[HarmonyPatch(typeof(Piece), "SetCreator")]
		private static void PieceSetCreatorPrefix(Piece __instance)
		{
			ZNetView component = __instance.GetComponent<ZNetView>();
			if (!PieceCatalog.Ready || !PiecePrefabRegistry.IsManaged(__instance) ||
				!component || !component.IsValid() || !component.IsOwner()) return;
			// Both a hammer and a completed plan assign a creator. Existing containers must retain their inventory.
			if (!__instance.IsPlacedByPlayer() && __instance.TryGetComponent<Container>(out var container))
				container.GetInventory()?.RemoveAll();
			if (!component.m_persistent)
			{
				component.m_persistent = true;
				ZSyncTransform zSyncTransform = __instance.gameObject.GetComponent<ZSyncTransform>();
				if (!zSyncTransform)
				{
					zSyncTransform = __instance.gameObject.AddComponent<ZSyncTransform>();
				}
				zSyncTransform.m_syncPosition = true;
				zSyncTransform.m_syncRotation = true;
			}
		}
	}
}
