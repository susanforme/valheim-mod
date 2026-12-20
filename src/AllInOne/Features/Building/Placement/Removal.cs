// Adapted from More Vanilla Build Prefabs 1.7.3 by Searica.
using System;
using System.Collections.Generic;
using System.Linq;
using AllInOne;
using HarmonyLib;
using BuildingPieces.Extensions;
using BuildingPieces.PieceManagement;
using BuildingPieces.PrefabManagement;
using UnityEngine;
using PackSettings = AllInOne.Settings;

namespace BuildingPieces.Functions
{
	internal static class Removal
	{
		[HarmonyPatch(typeof(Player))]
		internal static class PlayerPatch
		{
			private static readonly int VanillaPieceRemovalMask = LayerMask.GetMask("piece", "piece_nonsolid");

			private static readonly int PieceRemovalMask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "piece_nonsolid", "terrain", "vehicle", "item", "piece_nonsolid");

			[HarmonyPrefix]
			[HarmonyPriority(Priority.High)]
			[HarmonyPatch("RemovePiece")]
			internal static bool AllInOne_RemovePiece(Player __instance, ref bool __result)
			{
				if (PackSettings.Dedicated || __instance != Player.m_localPlayer || !GameCamera.instance) return true;
				PieceTable buildPieces = __instance.GetRightItem()?.m_shared.m_buildPieces;
				if ((bool)buildPieces)
				{
					Transform transform = GameCamera.instance.transform;
					if (Physics.Raycast(transform.position, transform.forward, out var hitInfo, 50f, PieceRemovalMask) && Vector3.Distance(hitInfo.point, __instance.m_eye.position) < __instance.m_maxPlaceDistance)
					{
						Piece componentInParent = hitInfo.collider.GetComponentInParent<Piece>(includeInactive: false);
						if (!componentInParent)
						{
							return true;
						}
						if (!PieceTableManager.CanToolRemovePiece(buildPieces, componentInParent))
						{
							__result = false;
							return false;
						}
						if (componentInParent.TryGetComponent<TorchView>(out _))
						{
							__result = componentInParent.m_nview && PrefabAuthority.RequestRemoval(componentInParent.m_nview);
							return false;
						}
						if (PiecePrefabRegistry.IsManaged(componentInParent))
						{
							__result = RemoveCustomPiece(__instance, componentInParent);
							return false;
						}
					}
				}
				return true;
			}

			private static bool RemoveCustomPiece(Player player, Piece piece)
			{
				if (!piece)
				{
					return false;
				}
				if (!PieceCatalog.Ready || !PrefabAuthority.CanRemove(piece))
				{
					return false;
				}
				if (Location.IsInsideNoBuildLocation(piece.transform.position))
				{
					player.Message(MessageHud.MessageType.Center, "$msg_nobuildzone");
					return false;
				}
				if (!PrivateArea.CheckAccess(piece.transform.position))
				{
					player.Message(MessageHud.MessageType.Center, "$msg_privatezone");
					return false;
				}
				if (!player.CheckCanRemovePiece(piece))
				{
					return false;
				}
				if (!piece.TryGetComponent<ZNetView>(out var component))
				{
					return false;
				}
				if (!piece.CanBeRemoved())
				{
					player.Message(MessageHud.MessageType.Center, "$msg_cantremovenow");
					return false;
				}
				if (!PrefabAuthority.RequestRemoval(component)) return false;
				ItemDrop.ItemData rightItem = player.GetRightItem();
				if (rightItem != null)
				{
					player.FaceLookDirection();
					player.m_zanim.SetTrigger(rightItem.m_shared.m_attack.m_attackAnimation);
				}
				return true;
			}

			internal static void RemoveOwned(Piece piece)
			{
				if (piece.TryGetComponent<WearNTear>(out var wear))
					wear.Remove();
				else if (!RemoveDestructiblePiece(piece) && !RemoveMineRock5Piece(piece) && !RemoveMineRockPiece(piece))
				{
					piece.DropResources();
					piece.m_placeEffect?.Create(piece.transform.position, piece.transform.rotation, piece.transform);
					ZNetScene.instance.Destroy(piece.gameObject);
				}
			}

			private static bool RemoveDestructiblePiece(Piece piece)
			{
				if (piece.gameObject.TryGetComponent<Destructible>(out var component))
				{
					Log.LogDebug("Removing destructible piece");
					if (!CreateHitEffects(component) && !SfxManager.HasSfx(component.m_destroyedEffect))
					{
						SfxManager.CreateRemovalSfx(piece);
					}
					component.DestroyNow();
					return true;
				}
				return false;
			}

			private static bool CreateHitEffects(Destructible destructible)
			{
				Log.LogDebug("Creating hit effects");
				EffectList.EffectData[] array = destructible.m_hitEffect?.m_effectPrefabs;
				if (array != null && array.Length != 0)
				{
					destructible.m_hitEffect.Create(destructible.gameObject.transform.position, destructible.gameObject.transform.rotation, destructible.gameObject.transform);
					EffectList.EffectData[] array2 = array;
					foreach (EffectList.EffectData effectData in array2)
					{
						if (effectData != null && effectData.m_prefab.name.StartsWith("sfx_"))
						{
							return true;
						}
					}
				}
				return false;
			}

			private static bool RemoveMineRock5Piece(Piece piece)
			{
				if (piece.gameObject.TryGetComponent<MineRock5>(out var component))
				{
					Log.LogDebug("Removing MineRock5 piece");
					component.DestroyMineRock5Piece();
					return true;
				}
				return false;
			}

			private static bool RemoveMineRockPiece(Piece piece)
			{
				if (piece.gameObject.TryGetComponent<MineRock>(out var component))
				{
					Log.LogDebug("Removing MineRock5 piece");
					component.DestroyMineRockPiece();
					return true;
				}
				return false;
			}
		}

		[HarmonyPatch(typeof(Piece))]
		internal static class PiecePatch
		{
			[HarmonyPrefix, HarmonyPriority(Priority.First), HarmonyPatch(nameof(Piece.DropResources))]
			private static bool BeforeDrop(Piece __instance, out Piece.Requirement[] __state)
			{
				__state = null;
				if (!PiecePrefabRegistry.IsManaged(__instance)) return true;
				if (__instance.IsPlacedByPlayer())
				{
					var view = __instance.m_nview;
					if (!view || !view.IsValid() || !view.IsOwner()) return false;
					var zdo = view.GetZDO();
					if (zdo.GetBool(SaveKeys.PrefabRefunded)) return false;
					zdo.Set(SaveKeys.PrefabRefunded, true);
				}
				__state = __instance.m_resources;
				__instance.m_resources = DropResources_m_resources_Delegate(__instance);
				return true;
			}

			[HarmonyFinalizer, HarmonyPatch(nameof(Piece.DropResources))]
			private static void Restore(Piece __instance, Piece.Requirement[] __state)
			{
				if (__instance && __state != null) __instance.m_resources = __state;
			}

			private static Piece.Requirement[] DropResources_m_resources_Delegate(Piece piece)
			{
				if (!piece)
				{
					return Array.Empty<Piece.Requirement>();
				}
				if (!PiecePrefabRegistry.IsManaged(piece))
				{
					return piece.m_resources;
				}
				Log.LogDebug("Dropping resources for MVBP piece");
				if (!piece.IsPlacedByPlayer() && PiecePrefabRegistry.TryGetVanillaPieceResources(piece.gameObject, out var defaultResources) && defaultResources != null)
				{
					return defaultResources;
				}
				Piece.Requirement[] array = PrefabConfigManager.TryGetPrefabConfig(piece.gameObject, out var config, true) ? config.Piece.m_resources : piece.m_resources;
				if (!piece.gameObject)
				{
					return array;
				}
				if (piece.gameObject.TryGetComponent<MineRock5>(out var component))
				{
					array = PieceReqsManager.RemoveMineRock5DropsFromRequirements(array, component);
				}
				if (piece.gameObject.TryGetComponent<MineRock>(out var component2))
				{
					array = PieceReqsManager.RemoveMineRockDropsFromRequirements(array, component2);
				}
				if (!piece.gameObject.TryGetComponent<ZNetView>(out var component3))
				{
					return array;
				}
				ItemStand[] componentsInChildren = piece.GetComponentsInChildren<ItemStand>();
				foreach (ItemStand obj in componentsInChildren)
				{
					bool canBeRemoved = obj.m_canBeRemoved;
					obj.m_canBeRemoved = true;
					component3.InvokeRPC("RPC_DropItem");
					obj.m_canBeRemoved = canBeRemoved;
				}
				if (piece.gameObject.TryGetComponent<Pickable>(out var component4))
				{
					array = PieceReqsManager.RemovePickableFromRequirements(array, component4);
				}
				return array;
			}
		}

		[HarmonyPatch(typeof(Destructible))]
		internal static class DestructiblePatch
		{
			[HarmonyPrefix]
			[HarmonyPatch("Destroy")]
			private static bool DestroyPrefix(Destructible __instance)
			{
				if (__instance && __instance.m_nview && __instance.m_nview.IsValid() && __instance.m_nview.IsOwner() && PiecePrefabRegistry.IsManaged(__instance.gameObject))
				{
					Piece component = __instance.GetComponent<Piece>();
					if ((bool)component && component.IsPlacedByPlayer())
					{
						component.DropResources();
						if (!__instance || !__instance.m_nview.IsValid() || !__instance.m_nview.IsOwner())
						{
							Log.LogDebug("Piece nview was destroyed during DropResources()");
							return false;
						}
					}
				}
				return true;
			}
		}

		[HarmonyPatch(typeof(Pickable))]
		internal static class PickablePatch
		{
			private static readonly DropTable emptyDrops = new DropTable();

			[HarmonyPrefix]
			[HarmonyPatch("RPC_Pick")]
			private static void RPC_PickPrefix(Pickable __instance, out DropTable __state)
			{
				if (PiecePrefabRegistry.IsManaged(__instance) && __instance.TryGetComponent<Piece>(out var component) && component.IsPlacedByPlayer())
				{
					__state = __instance.m_extraDrops;
					__instance.m_extraDrops = emptyDrops;
				}
				else
				{
					__state = null;
				}
			}

			[HarmonyPostfix]
			[HarmonyPatch("RPC_Pick")]
			private static void RPC_PickPostfix(Pickable __instance, DropTable __state)
			{
				if (__state != null)
				{
					__instance.m_extraDrops = __state;
				}
			}
		}

		[HarmonyPatch(typeof(MineRock))]
		internal static class MineRockPatch
		{
			[HarmonyPostfix]
			[HarmonyPatch("AllDestroyed")]
			private static void AllDestroyed(MineRock __instance, ref bool __result)
			{
				if (__result && __instance && PiecePrefabRegistry.IsManaged(__instance) && (bool)__instance.gameObject && __instance.gameObject.TryGetComponent<Piece>(out var component))
				{
					component.DropResources();
				}
			}
		}

		[HarmonyPatch(typeof(MineRock5))]
		internal static class MineRock5Patch
		{
			[HarmonyPostfix]
			[HarmonyPatch("AllDestroyed")]
			private static void AllDestroyedPostfix(MineRock5 __instance, ref bool __result)
			{
				if (__result && __instance && PiecePrefabRegistry.IsManaged(__instance) && __instance.TryGetComponent<Piece>(out var component))
				{
					component.DropResources();
				}
			}
		}

		[HarmonyPatch(typeof(DropOnDestroyed))]
		internal static class DropOnDestroyedPatch
		{
			[HarmonyPrefix]
			[HarmonyPatch("OnDestroyed")]
			private static bool OnDestroyedPrefix(DropOnDestroyed __instance)
			{
				if ((bool)__instance && PiecePrefabRegistry.IsManaged(__instance) && __instance.TryGetComponent<Piece>(out var component) && component.IsPlacedByPlayer())
				{
					Log.LogDebug("Disabling OnDestroyed drops for player-built object");
					return false;
				}
				return true;
			}
		}

		[HarmonyPatch(typeof(WearNTear))]
		internal static class WearNTearPatch
		{
			[HarmonyPrefix]
			[HarmonyPatch("Destroy")]
			private static void DestroyPrefix(WearNTear __instance, out EffectList __state)
			{
				if (PiecePrefabRegistry.IsManaged(__instance) && !SfxManager.HasSfx(__instance.m_destroyedEffect))
				{
					__state = __instance.m_destroyedEffect;
					__instance.m_destroyedEffect = SfxManager.FixRemovalSfx(__instance);
				}
				else
				{
					__state = null;
				}
			}

			[HarmonyPostfix]
			[HarmonyPatch("Destroy")]
			private static void DestroyPostfix(WearNTear __instance, EffectList __state)
			{
				if (__state != null)
				{
					__instance.m_destroyedEffect = __state;
				}
			}
		}
	}
}
