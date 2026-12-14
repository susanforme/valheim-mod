// Adapted from More Vanilla Build Prefabs 1.7.3 by Searica.
using System;
using System.Collections.Generic;
using HarmonyLib;
using Jotunn.Managers;
using BuildingPieces.Extensions;
using BuildingPieces.PrefabManagement;
using UnityEngine;

namespace BuildingPieces.Functions
{
	[HarmonyPatch]
	internal static class PlacedPiecePatcher
	{
		private static readonly int PieceLayer = LayerMask.NameToLayer("piece");

		private static readonly int CharacterTriggerLayer = LayerMask.NameToLayer("character_trigger");

		private static readonly int AllLayer = LayerMask.NameToLayer("All");

		private const float timeout = 1E+30f;

		private static readonly Dictionary<string, int> FortressPiecesToPatch = new Dictionary<string, int>
		{
			{ "Ashland_Stair", -1 },
			{ "Ashlands_Wall_2x2_cornerL", -1 },
			{ "Ashlands_Wall_2x2_cornerL_top", -1 },
			{ "Ashlands_Wall_2x2_cornerR", -1 },
			{ "Ashlands_Wall_2x2_cornerR_top", -1 },
			{ "Ashlands_Wall_2x2_edge", -1 },
			{ "Ashlands_Wall_2x2_edge2", -1 },
			{ "Ashlands_Wall_2x2_edge2_top", -1 },
			{ "Ashlands_Wall_2x2_top", -1 }
		};

		private static readonly HashSet<string> ShouldProvideSupport = new HashSet<string> { "dvergrprops_shelf", "dvergrprops_table" };

		private static readonly HashSet<string> HasNullFragments = new HashSet<string> { "obsidian_pile" };

		private static readonly Dictionary<string, float> ShouldFixLOD = new Dictionary<string, float>
		{
			{ "Morkhalla_WallChain1", 0.04f },
			{ "Pickable_DvergrStein", 0.005f }
		};

		[HarmonyPostfix]
		[HarmonyPriority(700)]
		[HarmonyPatch(typeof(Piece), "Awake")]
		private static void PieceAwakePostfix(Piece __instance)
		{
			ApplyPlayerBuiltPiecePatches(__instance);
		}

		[HarmonyPostfix]
		[HarmonyPriority(700)]
		[HarmonyPatch(typeof(Piece), "SetCreator")]
		private static void PieceSetCreatorPostfix(Piece __instance)
		{
			ApplyPlayerBuiltPiecePatches(__instance);
		}

		private static void ApplyPlayerBuiltPiecePatches(Piece piece)
		{
			if (!PieceCatalog.Ready || !piece || !piece.gameObject || !piece.IsPlacedByPlayer())
			{
				return;
			}
			string prefabName = piece.gameObject.GetPrefabName();
			if (PiecePrefabRegistry.IsManaged(prefabName))
			{
				if (!PiecePrefabRegistry.IsNonRemovablePiece(piece))
				{
					piece.m_canBeRemoved = true;
				}
				if (piece.TryGetComponent<WearNTear>(out var component))
				{
					ApplyWearNTearSupportPatch(prefabName, component);
					ApplyProvidesSupportPatches(prefabName, component);
					ApplyFortressPiecePatches(prefabName, component);
					PreventNullFragmentsOnDestroy(prefabName, component);
				}
				if (piece.TryGetComponent<Destructible>(out var component2))
				{
					EditDestructibleSpawn(prefabName, component2);
				}
				if (ShouldFixLOD.TryGetValue(prefabName, out var value))
				{
					ApplyLODGroupFix(prefabName, piece, value);
				}
				ApplyDvergrPortalPatches(prefabName, piece);
				ApplyDoorPatches(prefabName, piece);
				ApplyTimedDestructionPatch(piece);
				ApplyContainerPatches(prefabName, piece);
				ApplyFireWarmthPatches(prefabName, piece);
				if (PieceCatalog.PlayerBasePatchesEnabled)
				{
					ApplyPlayerBasePatches(prefabName, piece.gameObject);
				}
				if (PieceCatalog.IsEnableBedPatches && !piece.GetComponent<Bed>())
				{
					ApplyBedPatches(prefabName, piece.gameObject);
				}
				if (PieceCatalog.IsEnableFermenterPatches && !piece.GetComponent<Fermenter>())
				{
					ApplyFermenterPatches(prefabName, piece.gameObject);
				}
				if (PieceCatalog.PatchDvergrWoodTexture)
				{
					TextureManager.ApplyNewDvergrTexture(prefabName, piece.gameObject);
				}
				if (PieceCatalog.PatchPortalTexture)
				{
					TextureManager.ApplyPortalTexturePatch(prefabName, piece.gameObject);
				}
			}
		}

		private static bool TryGetZDO(Piece piece, out ZDO zdo)
		{
			if (!piece.m_nview || !piece.m_nview.IsValid())
			{
				zdo = null;
				return false;
			}
			zdo = piece.m_nview.GetZDO();
			return zdo != null;
		}

		private static bool TryGetZDO(WearNTear wearNTear, out ZDO zdo)
		{
			if (!wearNTear.m_nview || !wearNTear.m_nview.IsValid())
			{
				zdo = null;
				return false;
			}
			zdo = wearNTear.m_nview.GetZDO();
			return zdo != null;
		}

		private static bool TryGetZDO(Destructible destructible, out ZDO zdo)
		{
			if (!destructible.m_nview || !destructible.m_nview.IsValid())
			{
				zdo = null;
				return false;
			}
			zdo = destructible.m_nview.GetZDO();
			return zdo != null;
		}

		private static void ApplyLODGroupFix(string prefabName, Piece piece, float lodVal)
		{
			LODGroup componentInChildren = piece.GetComponentInChildren<LODGroup>();
			if ((bool)componentInChildren)
			{
				LOD[] lODs = componentInChildren.GetLODs();
				for (int i = 0; i < lODs.Length; i++)
				{
					lODs[i].screenRelativeTransitionHeight = lodVal;
				}
				componentInChildren.SetLODs(lODs);
			}
		}

		private static void ApplyWearNTearSupportPatch(string prefabName, WearNTear wearNTear)
		{
			if (!wearNTear.m_noSupportWear)
			{
				wearNTear.m_noSupportWear = !PieceCatalog.IgnoreWearNTearPatchesSet.Contains(prefabName) && !wearNTear.GetComponent<Vagon>() && !wearNTear.GetComponent<Ship>() && !wearNTear.GetComponent<Floating>() && !wearNTear.GetComponent<Rigidbody>();
				if (TryGetZDO(wearNTear, out var zdo))
				{
					if (zdo.IsOwner()) zdo.Set("HasFields", value: true);
					if (zdo.IsOwner()) zdo.Set("HasFieldsWearNTear", value: true);
					if (zdo.IsOwner()) zdo.Set("WearNTear.m_noSupportWear", wearNTear.m_noSupportWear);
				}
			}
		}

		private static void PreventNullFragmentsOnDestroy(string prefabName, WearNTear wearNTear)
		{
			if (HasNullFragments.Contains(prefabName))
			{
				wearNTear.m_autoCreateFragments = false;
				if (TryGetZDO(wearNTear, out var zdo))
				{
					if (zdo.IsOwner()) zdo.Set("HasFields", value: true);
					if (zdo.IsOwner()) zdo.Set("HasFieldsWearNTear", value: true);
					if (zdo.IsOwner()) zdo.Set("WearNTear.m_autoCreateFragments", value: false);
				}
			}
		}

		private static void ApplyProvidesSupportPatches(string prefabName, WearNTear wearNTear)
		{
			if (ShouldProvideSupport.Contains(prefabName))
			{
				wearNTear.m_supports = true;
				if (TryGetZDO(wearNTear, out var zdo))
				{
					if (zdo.IsOwner()) zdo.Set("HasFields", value: true);
					if (zdo.IsOwner()) zdo.Set("HasFieldsWearNTear", value: true);
					if (zdo.IsOwner()) zdo.Set("WearNTear.m_supports", value: true);
				}
			}
		}

		private static void ApplyDvergrPortalPatches(string prefabName, Piece piece)
		{
			if (!(prefabName != "portal") && (bool)piece.GetComponent<TeleportWorld>() && TryGetZDO(piece, out var zdo))
			{
				if (zdo.IsOwner()) zdo.Set("HasFields", value: true);
				if (zdo.IsOwner()) zdo.Set("HasFieldsTeleportWorld", value: true);
				if (zdo.IsOwner()) zdo.Set("TeleportWorld.m_allowAllItems", value: true);
				if (zdo.IsOwner()) zdo.Set("HasFieldsPiece", value: true);
				if (zdo.IsOwner()) zdo.Set("Piece.m_description", "$piece_portal_stone_description");
			}
		}

		private static void ApplyContainerPatches(string prefabName, Piece piece)
		{
			Container componentInChildren = piece.gameObject.GetComponentInChildren<Container>();
			if (!componentInChildren || !TryGetZDO(piece, out var zdo))
			{
				return;
			}
			if (zdo.IsOwner()) zdo.Set("HasFields", value: true);
			if (zdo.IsOwner()) zdo.Set("HasFieldsContainer", value: true);
			if (zdo.IsOwner()) zdo.Set("Container.m_checkGuardStone", value: true);
			if (PrefabConfigManager.TryGetPrefabConfig(prefabName, out var prefabConfig, checkIfBound: true) && prefabConfig.InvWidth.HasValue && prefabConfig.InvHeight.HasValue)
			{
				Inventory inventory = componentInChildren.GetInventory();
				if (inventory != null)
				{
					int value = (int)prefabConfig.InvWidth.Value;
					int value2 = (int)prefabConfig.InvHeight.Value;
					if (zdo.IsOwner()) zdo.Set("HasFields", value: true);
					if (zdo.IsOwner()) zdo.Set("HasFieldsContainer", value: true);
					if (zdo.IsOwner()) zdo.Set("Container.m_width", value);
					if (zdo.IsOwner()) zdo.Set("Container.m_height", value2);
					if (zdo.IsOwner()) zdo.Set("HasFieldsInventory", value: true);
					if (zdo.IsOwner()) zdo.Set("Inventory.m_width", value);
					if (zdo.IsOwner()) zdo.Set("Inventory.m_height", value2);
					componentInChildren.m_width = value;
					componentInChildren.m_height = value2;
					inventory.m_width = value;
					inventory.m_height = value2;
				}
			}
		}

		private static void ApplyTimedDestructionPatch(Piece piece)
		{
			if (piece.gameObject.TryGetComponent<TimedDestruction>(out var component) && TryGetZDO(piece, out var zdo))
			{
				if (zdo.IsOwner()) zdo.Set("HasFields", value: true);
				if (zdo.IsOwner()) zdo.Set("HasFieldsTimedDestruction", value: true);
				if (zdo.IsOwner()) zdo.Set("TimedDestruction.m_timeout", 1E+30f);
				component.m_timeout = 1E+30f;
			}
		}

		private static void EditDestructibleSpawn(string name, Destructible destructible)
		{
			if (TryGetZDO(destructible, out var zdo) && PrefabConfigManager.TryGetPrefabConfig(name, out var prefabConfig, checkIfBound: true) && !string.IsNullOrEmpty(prefabConfig.SpawnOnDestroyed))
			{
				GameObject prefab = ZNetScene.instance.GetPrefab(prefabConfig.SpawnOnDestroyed);
				if ((bool)prefab)
				{
					if (zdo.IsOwner()) zdo.Set("HasFields", value: true);
					if (zdo.IsOwner()) zdo.Set("HasFieldsDestructible", value: true);
					if (zdo.IsOwner()) zdo.Set("Destructible.m_spawnWhenDestroyed", prefabConfig.SpawnOnDestroyed);
					destructible.m_spawnWhenDestroyed = prefab;
				}
			}
		}

		private static void ApplyPlayerBasePatches(string name, GameObject gameObject)
		{
			if (PrefabConfigManager.TryGetPrefabConfig(name, out var prefabConfig, checkIfBound: true) && prefabConfig.PlayerBasePatch)
			{
				AddPlayerBase(gameObject);
			}
		}

		private static void AddPlayerBase(GameObject gameObject)
		{
			if (gameObject.transform.Find("PlayerBase")) return;
			GameObject gameObject2 = new GameObject("PlayerBase");
			gameObject2.transform.parent = gameObject.transform;
			gameObject2.transform.localScale = Vector3.one;
			gameObject2.transform.localPosition = Vector3.zero;
			gameObject2.layer = CharacterTriggerLayer;
			SphereCollider sphereCollider = gameObject2.AddComponent<SphereCollider>();
			sphereCollider.center = Vector3.zero;
			sphereCollider.radius = 20f;
			sphereCollider.enabled = true;
			sphereCollider.isTrigger = true;
			EffectArea effectArea = gameObject2.AddComponent<EffectArea>();
			effectArea.enabled = true;
			effectArea.m_type = EffectArea.Type.PlayerBase;
		}

		private static void ApplyDoorPatches(string name, Piece piece)
		{
			if ((name == "dvergrtown_slidingdoor" || name == "dvergrtown_secretdoor") && piece.TryGetComponent<Door>(out var component) && TryGetZDO(piece, out var zdo))
			{
				component.m_canNotBeClosed = false;
				component.m_checkGuardStone = true;
				if (zdo.IsOwner()) zdo.Set("HasFields", value: true);
				if (zdo.IsOwner()) zdo.Set("HasFieldsDoor", value: true);
				if (zdo.IsOwner()) zdo.Set("Door.m_canNotBeClosed", value: false);
				if (zdo.IsOwner()) zdo.Set("Door.m_checkGuardStone", value: true);
			}
		}

		private static void ApplyBedPatches(string name, GameObject gameObject)
		{
			if (!(name == "goblin_bed"))
			{
				if (name == "dvergrprops_bed")
				{
					AddBed(gameObject, new Vector3(0f, 0.45f, 0f));
				}
			}
			else
			{
				AddBed(gameObject, new Vector3(0f, 0.45f, 0f));
			}
		}

		private static void AddBed(GameObject gameObject, Vector3 spawnPosition)
		{
			GameObject gameObject2 = new GameObject("spawnpoint");
			gameObject2.transform.parent = gameObject.transform;
			gameObject2.transform.localPosition = spawnPosition;
			gameObject2.layer = PieceLayer;
			gameObject.AddComponent<Bed>().m_spawnPoint = gameObject2.transform;
		}

		private static void ApplyFermenterPatches(string name, GameObject gameObject)
		{
			if (name == "dvergrprops_barrel")
			{
				GameObject obj = ZNetScene.instance?.GetPrefab("fermenter");
				GameObject gameObject2 = obj.transform.Find("add_button").gameObject.DeepCopy();
				GameObject gameObject3 = obj.transform.Find("tap_button").gameObject.DeepCopy();
				GameObject gameObject4 = obj.transform.Find("roofcheckpoint").gameObject.DeepCopy();
				GameObject gameObject5 = obj.transform.Find("output").gameObject.DeepCopy();
				GameObject gameObject6 = obj.transform.Find("_ready").gameObject.DeepCopy();
				GameObject gameObject7 = obj.transform.Find("_fermenting").gameObject.DeepCopy();
				Fermenter component = obj.GetComponent<Fermenter>();
				gameObject2.transform.parent = gameObject.transform;
				gameObject3.transform.parent = gameObject.transform;
				gameObject4.transform.parent = gameObject.transform;
				gameObject5.transform.parent = gameObject.transform;
				gameObject6.transform.parent = gameObject.transform;
				gameObject7.transform.parent = gameObject.transform;
				gameObject2.transform.localScale = Vector3.one;
				gameObject2.transform.localPosition = new Vector3(0f, 0.75f, 0f);
				gameObject3.transform.localPosition = new Vector3(0f, 0.5f, 0.9f);
				gameObject5.transform.localPosition = new Vector3(0f, 0.5f, 1.2f);
				gameObject4.transform.localPosition = new Vector3(0f, 1.5f, 0f);
				gameObject6.transform.localPosition = new Vector3(0f, 0.75f, 0f);
				gameObject7.transform.localPosition = new Vector3(0f, 0.75f, 0f);
				GameObject gameObject8 = new GameObject("_top");
				gameObject8.transform.parent = gameObject.transform;
				bool activeSelf = gameObject.activeSelf;
				gameObject.SetActive(value: false);
				Fermenter fermenter = gameObject.AddComponent<Fermenter>();
				fermenter.m_addSwitch = gameObject2.GetComponent<Switch>();
				fermenter.m_tapSwitch = gameObject3.GetComponent<Switch>();
				fermenter.m_roofCheckPoint = gameObject4.transform;
				fermenter.m_topObject = gameObject8;
				fermenter.m_readyObject = gameObject6;
				fermenter.m_fermentingObject = gameObject7;
				fermenter.m_outputPoint = gameObject5.transform;
				fermenter.m_tapDelay = component.m_tapDelay;
				fermenter.m_updateCoverTimer = component.m_updateCoverTimer;
				fermenter.m_fermentationDuration = component.m_fermentationDuration * 0.7f;
				fermenter.m_name = component.m_name;
				fermenter.m_addedEffects = component.m_addedEffects;
				fermenter.m_tapEffects = component.m_tapEffects;
				fermenter.m_spawnEffects = component.m_spawnEffects;
				fermenter.m_conversion = component.m_conversion;
				gameObject.SetActive(activeSelf);
				AddPlayerBase(gameObject);
			}
		}

		private static void ApplyFireWarmthPatches(string prefabName, Piece piece)
		{
			Transform transform = BuildingPieces.Extensions.TransformExtensions.FindDeepChild(piece.transform, "FireWarmth");
			if (!transform)
			{
				return;
			}
			if (piece.m_comfortGroup == Piece.ComfortGroup.None)
			{
				piece.m_comfortGroup = Piece.ComfortGroup.Fire;
				if (TryGetZDO(piece, out var zdo))
				{
					if (zdo.IsOwner()) zdo.Set("HasFields", value: true);
					if (zdo.IsOwner()) zdo.Set("HasFieldsPiece", value: true);
					if (zdo.IsOwner()) zdo.Set("Piece.m_comfortGroup", 1);
				}
			}
			SphereCollider component = transform.GetComponent<SphereCollider>();
			if ((bool)component && prefabName.Contains("brazier") && component.radius < 5f)
			{
				component.radius = 5f;
				if (component.gameObject.layer != CharacterTriggerLayer)
				{
					component.gameObject.layer = CharacterTriggerLayer;
				}
			}
		}

		internal static void ApplyShieldGeneratorPatches(string prefabName, Piece piece)
		{
			if (prefabName != "charred_shieldgenerator" || !piece.gameObject.TryGetComponent<ShieldGenerator>(out var component) || !component)
			{
				return;
			}
			GameObject prefab = PrefabManager.Instance.GetPrefab("pieceshield_generator");
			if ((bool)prefab && prefab.TryGetComponent<ShieldGenerator>(out var component2) && (bool)component2)
			{
				component.m_defaultFuel = 10;
				component.m_fuelPerDamage = 0f;
				component.m_startStopSpeed = 25f;
				component.m_energyParticles = component2.m_energyParticles;
				component.m_energyParticlesFlare = component2.m_energyParticlesFlare;
				if (TryGetZDO(piece, out var zdo))
				{
					if (zdo.IsOwner()) zdo.Set("HasFields", value: true);
					if (zdo.IsOwner()) zdo.Set("HasFieldsShieldGenerator", value: true);
					if (zdo.IsOwner()) zdo.Set("ShieldGenerator.m_defaultFuel", 10);
					if (zdo.IsOwner()) zdo.Set("ShieldGenerator.m_fuelPerDamage", 0f);
					if (zdo.IsOwner()) zdo.Set("ShieldGenerator.m_startStopSpeed", 25f);
				}
			}
		}

		internal static void ApplyFortressPiecePatches(string prefabName, WearNTear wearNTear)
		{
			if (FortressPiecesToPatch.ContainsKey(prefabName) && TryGetZDO(wearNTear, out var zdo))
			{
				int num = FortressPiecesToPatch[prefabName];
				if (num < 0)
				{
					num = PrefabManager.Instance.GetPrefab(prefabName).GetComponent<WearNTear>().m_minToolTier;
					FortressPiecesToPatch[prefabName] = num;
				}
				if (zdo.IsOwner()) zdo.Set("HasFields", value: true);
				if (zdo.IsOwner()) zdo.Set("HasFieldsWearNTear", value: true);
				if (PieceCatalog.FortressPiecePatchesEnabeld)
				{
					wearNTear.m_minToolTier = 5;
					if (zdo.IsOwner()) zdo.Set("WearNTear.m_minToolTier", 5);
				}
				else
				{
					wearNTear.m_minToolTier = num;
					if (zdo.IsOwner()) zdo.Set("WearNTear.m_minToolTier", num);
				}
			}
		}
	}
}
