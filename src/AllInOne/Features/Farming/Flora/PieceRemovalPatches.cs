// Adapted from PlantEverything 1.21.4 by Advize. See Modules.md for provenance.
using HarmonyLib;
using UnityEngine;

namespace AllInOne.Flora;

[HarmonyPatch]
internal static class PieceRemovalPatches
{
	[HarmonyPatch(typeof(Player), "RemovePiece")]
	private static class PlayerRemovePiece
	{
		private static bool Prefix(Player __instance, ref bool __result)
		{
			if (__instance != Player.m_localPlayer || !PluginUtils.HoldingCultivator) return true;
			__result = false;
			if (!Settings.Ready || !GameCamera.instance) return false;
			var camera = GameCamera.instance.transform;
			var target = PlantRemovalTarget.FindTarget(__instance)?.GetComponent<Piece>();
			if (!target && Physics.Raycast(camera.position, camera.forward, out var hit, 50f, LayerMask.GetMask(StaticMembers.layersForPieceRemoval))
				&& PlantRemovalPolicy.InReach(hit.point, __instance.m_eye.position, __instance.m_maxPlaceDistance))
				target = hit.collider.GetComponentInParent<Piece>();

			if (PluginUtils.IsModdedPrefab(target))
				__result = FloraRemoval.Request(target, __instance);
			return false;
		}
	}

	[HarmonyPatch(typeof(Piece), "DropResources")]
	private static class PieceDropResources
	{
		private static void Prefix(Piece __instance, ref Piece.Requirement[] __state)
		{
			if (StaticMembers.config.RecoverResources && PluginUtils.IsModdedPrefab(__instance) && __instance.TryGetComponent<Pickable>(out var component))
			{
				__state = __instance.m_resources;
				__instance.m_resources = RemovePickableDropFromRequirements(__instance.m_resources, component);
			}
		}

		private static void Finalizer(Piece __instance, Piece.Requirement[] __state)
		{
			if (__state != null)
			{
				__instance.m_resources = __state;
			}
		}

		private static Piece.Requirement[] RemovePickableDropFromRequirements(Piece.Requirement[] requirements, Pickable pickable)
		{
			ItemDrop.ItemData itemData = pickable.m_itemPrefab.GetComponent<ItemDrop>().m_itemData;
			for (int i = 0; i < requirements.Length; i++)
			{
				Piece.Requirement requirement = requirements[i];
				if (requirement.m_resItem.m_itemData.m_shared.m_name == itemData.m_shared.m_name)
				{
					Piece.Requirement[] array = new Piece.Requirement[requirements.Length];
					requirements.CopyTo(array, 0);
					int scaledPickableDropAmount = GetScaledPickableDropAmount(pickable);
					array[i] = new Piece.Requirement
					{
						m_resItem = requirement.m_resItem,
						m_recover = requirement.m_recover,
						m_amount = Mathf.Clamp(requirement.m_amount - scaledPickableDropAmount, 0, requirement.m_amount)
					};
					return array;
				}
			}
			return requirements;
		}

		private static int GetScaledPickableDropAmount(Pickable pickable)
		{
			if (!pickable.m_dontScale)
			{
				return Mathf.Max(pickable.m_minAmountScaled, Game.instance.ScaleDrops(pickable.m_itemPrefab, pickable.m_amount));
			}
			return pickable.m_amount;
		}
	}

	[HarmonyPatch(typeof(Player), "CheckCanRemovePiece")]
	private static bool Prefix(Piece piece, ref bool __result)
	{
		if (PluginUtils.IsModdedPrefab(piece))
		{
			return __result = false;
		}
		return true;
	}
}
