using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.TerrainTools;

internal static class PlantUndo
{
	private struct PlacedPlant
	{
		public ZDOID Id;

		public string PrefabName;

		public Piece.Requirement[] Refund;
	}

	[HarmonyPatch(typeof(Player), "PlacePiece")]
	private static class Player_PlacePiece_Patch
	{
		private static bool Prepare() => !Settings.Dedicated;

		private static void Prefix(Player __instance, Piece piece)
		{
			_placing = null;
			if (__instance == Player.m_localPlayer && Selection_Patches.IsUsingHoe(__instance) && PlantingCategory.IsPlantingPiece(piece))
			{
				_placing = piece;
				_placingRefunds = !__instance.m_noPlacementCost && !ZoneSystem.instance.GetGlobalKey(piece.FreeBuildKey());
			}
		}

		private static void Finalizer()
		{
			_placing = null;
		}
	}

	[HarmonyPatch(typeof(Piece), "SetCreator")]
	private static class Piece_SetCreator_Patch
	{
		private static void Postfix(Piece __instance)
		{
			if (_placing == null)
			{
				return;
			}
			ZNetView component = __instance.GetComponent<ZNetView>();
			if (!(component == null) && component.IsValid())
			{
				History.Add(new PlacedPlant
				{
					Id = component.GetZDO().m_uid,
					PrefabName = Utils.GetPrefabName(_placing.gameObject),
					Refund = (_placingRefunds ? _placing.m_resources : null)
				});
				int value = LandscapeSettings.undoSteps.Value;
				if (History.Count > value)
				{
					History.RemoveRange(0, History.Count - value);
				}
				_placing = null;
			}
		}
	}

	private static readonly List<PlacedPlant> History = new List<PlacedPlant>();

	private static Piece _placing;

	private static bool _placingRefunds;

	internal static int Count => History.Count;

	internal static void Clear()
	{
		History.Clear();
	}

	internal static void Update()
	{
		Player localPlayer = Player.m_localPlayer;
		if (!(localPlayer == null) && !TerrainReset_Patches.IgnoreKeyPresses() && !Hud.IsPieceSelectionVisible() && TerrainReset_Patches.CheckKeyDown(LandscapeSettings.rampCancelKey.Value) && Selection_Patches.IsUsingHoe(localPlayer) && PlantingCategory.IsPlantingPiece(localPlayer.m_buildPieces.GetSelectedPiece()))
		{
			if (History.Count == 0)
			{
				localPlayer.Message(MessageHud.MessageType.Center, RampText.Get("hoe_plant_undo_empty"));
				return;
			}
			var id = History[History.Count - 1].Id;
			var obj = ZDOMan.instance.GetZDO(id);
			if (obj == null)
			{
				History.RemoveAt(History.Count - 1);
				return;
			}
			HoeAuthority.Run(HoeAuthority.Operation.PlantUndo, obj.GetPosition(), 0, () =>
			{
				if (History.Count > 0 && History[History.Count - 1].Id == id && ZDOMan.instance.GetZDO(id) != null)
					localPlayer.Message(MessageHud.MessageType.Center, UndoLast(localPlayer));
			}, obj.GetPrefab(), target: id);
		}
	}

	private static string UndoLast(Player player)
	{
		while (History.Count > 0)
		{
			PlacedPlant placedPlant = History[History.Count - 1];
			if (ZDOMan.instance.GetZDO(placedPlant.Id) == null)
			{
				History.RemoveAt(History.Count - 1);
				continue;
			}
			GameObject gameObject = ZNetScene.instance.FindInstance(placedPlant.Id);
			if (gameObject == null)
			{
				return RampText.Get("hoe_plant_undo_too_far");
			}
			History.RemoveAt(History.Count - 1);
			if (Utils.GetPrefabName(gameObject) != placedPlant.PrefabName)
			{
				continue;
			}
			Remove(player, gameObject, placedPlant.Refund);
			return RampText.Get("hoe_plant_undo_done", History.Count);
		}
		return RampText.Get("hoe_plant_undo_empty");
	}

	private static void Remove(Player player, GameObject instance, Piece.Requirement[] refund)
	{
		Vector3 position = instance.transform.position;
		ZNetView component = instance.GetComponent<ZNetView>();
		if (component != null && component.IsValid())
		{
			if (!component.IsOwner()) component.ClaimOwnership();
		}
		if (!component || !component.IsValid() || !component.IsOwner()) return;
		ZNetScene.instance.Destroy(instance);
		(AddPrefabs.pickablePick ?? player.m_removeEffects).Create(position, Quaternion.identity, null, 1f, -1, player.GetZDOID());
		if (refund == null)
		{
			return;
		}
		Inventory inventory = player.GetInventory();
		foreach (Piece.Requirement requirement in refund)
		{
			int num = ((!(requirement.m_resItem == null)) ? requirement.GetAmount(0) : 0);
			if (num > 0)
			{
				GameObject gameObject = requirement.m_resItem.gameObject;
				if (!inventory.CanAddItem(gameObject, num) || !inventory.AddItem(gameObject, num))
				{
					ItemDrop.ItemData itemData = requirement.m_resItem.m_itemData.Clone();
					itemData.m_dropPrefab = gameObject;
					ItemDrop.DropItem(itemData, num, player.transform.position + Vector3.up, Quaternion.identity);
				}
			}
		}
	}
}
