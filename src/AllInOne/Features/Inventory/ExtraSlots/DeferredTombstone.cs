using System;
using System.Collections.Generic;
using UnityEngine;
using HarmonyLib;

namespace ExtraSlots;

internal static class DeferredTombstone
{
	private sealed class Entry
	{
		internal string PrefabName;

		internal string PreferredSlotId;

		internal bool RestoreEquipped;

		internal int OriginalStack;

		internal string ItemPackageBase64;
	}

	[HarmonyPatch(typeof(TombStone), "Setup")]
	private static class TombStone_Setup_TransferOpaqueDeferred
	{
		[HarmonyPriority(0)]
		private static void Postfix(TombStone __instance)
		{
			TransferRemainingPlayerPayload(__instance);
		}
	}

	[HarmonyPatch(typeof(TombStone), "Interact")]
	private static class TombStone_Interact_MaterializeOpaqueDeferred
	{
		[HarmonyPriority(0)]
		private static bool Prefix(TombStone __instance, Humanoid character, bool hold, bool alt, ref bool __result)
		{
			if (!HasPayload(__instance))
			{
				return true;
			}
			MaterializeAvailable(__instance);
			if (HasPayload(__instance))
			{
				Container container = __instance.m_container;
				if ((object)container == null || !(container.GetInventory()?.NrOfItems() > 0))
				{
					if (hold)
					{
						return true;
					}
					__instance.m_localOpened = true;
					__result = __instance.m_container != null && __instance.m_container.Interact(character, hold: false, alt);
					return false;
				}
			}
			return true;
		}
	}

	[HarmonyPatch(typeof(TombStone), "EasyFitInInventory")]
	private static class TombStone_EasyFitInInventory_OpaqueDeferredGuard
	{
		[HarmonyPriority(0)]
		private static void Postfix(TombStone __instance, ref bool __result)
		{
			if (HasPayload(__instance))
			{
				__result = false;
			}
		}
	}

	[HarmonyPatch(typeof(TombStone), "GetHoverText")]
	private static class TombStone_GetHoverText_ShowOpaqueDeferred
	{
		[HarmonyPriority(0)]
		private static void Postfix(TombStone __instance, ref string __result)
		{
			if (string.IsNullOrEmpty(__result) && HasPayload(__instance))
			{
				ZNetView nview = __instance.m_nview;
				if ((object)nview != null && nview.IsValid())
				{
					string text = __instance.m_text + " " + __instance.GetOwnerName();
					__result = Localization.instance.Localize(text + "\n[<color=yellow><b>$KEY_Use</b></color>] $piece_container_open");
				}
			}
		}
	}

	[HarmonyPatch]
	internal static class GraveAccess
	{
		// The current owner reconciles the payload before vanilla transfers ownership or
		// MultiUserChest grants shared access. A response alone never grants write authority.
		[HarmonyPrefix, HarmonyPriority(Priority.First), HarmonyPatch(typeof(Container), nameof(Container.RPC_RequestOpen))]
		private static bool Open(Container __instance, long uid, long playerID) =>
			PrepareGrave(__instance, uid, playerID, nameof(Container.RPC_OpenResponse));

		[HarmonyPrefix, HarmonyPriority(Priority.First), HarmonyPatch(typeof(Container), nameof(Container.RPC_RequestTakeAll))]
		private static bool TakeAll(Container __instance, long uid, long playerID) =>
			PrepareGrave(__instance, uid, playerID, nameof(Container.RPC_TakeAllResponse));

		private static bool PrepareGrave(Container box, long sender, long playerId, string response)
		{
			var view = box.m_nview;
			if (!view || !view.IsValid() || !view.IsOwner()) return true;
			var grave = box.GetComponentInParent<TombStone>();
			if (!grave || !HasPayload(grave)) return true;
			var player = Player.GetPlayer(playerId);
			if (!AllInOne.Settings.Ready || !player || player.IsDead() || !player.m_nview || !player.m_nview.IsValid() ||
				player.m_nview.GetZDO().GetOwner() != sender || !box.CheckAccess(playerId) ||
				(box.m_checkGuardStone && !AllInOne.WardAccess.Allows(box.transform.position, playerId)) ||
				Vector3.Distance(player.transform.position, box.transform.position) >
					player.m_maxInteractDistance + 1f + Mathf.Max(0f, box.m_hoverOffset))
			{
				view.InvokeRPC(sender, response, false);
				return false;
			}
			if (!box.IsInUse() && MaterializeAvailable(grave) > 0 && sender != ZNet.GetUID())
				ZDOMan.instance.ForceSendZDO(sender, view.GetZDO().m_uid);
			return true;
		}
	}

	[HarmonyPatch(typeof(TombStone), "UpdateDespawn")]
	internal static class TombStone_UpdateDespawn_PreserveOpaqueDeferred
	{
		private static void Prefix(TombStone __instance, out bool __state)
		{
			__state = false;
			if (!HasPayload(__instance))
			{
				return;
			}
			MaterializeAvailable(__instance);
			if (HasPayload(__instance) && !(__instance.m_container == null) && !__instance.m_container.IsInUse())
			{
				Inventory inventory = __instance.m_container.GetInventory();
				if (inventory == null || inventory.NrOfItems() <= 0)
				{
					__instance.m_container.m_inUse = true;
					__state = true;
				}
			}
		}

		[HarmonyFinalizer]
		private static void Finalizer(TombStone __instance, bool __state)
		{
			if (__state && __instance?.m_container != null)
			{
				__instance.m_container.m_inUse = false;
			}
		}
	}

	private const string PayloadKey = AllInOne.SaveKeys.ExtraSlotsDeferredTombstone;

	private static readonly int payloadHash = AllInOne.SaveKeys.ExtraSlotsDeferredTombstone.GetStableHashCode();

	private static readonly HashSet<string> unavailablePrefabsLogged = new HashSet<string>(StringComparer.Ordinal);

	internal static bool HasPayload(TombStone tombstone)
	{
		return !string.IsNullOrEmpty(GetPayload(tombstone));
	}

	private static string GetPayload(TombStone tombstone)
	{
		if ((object)tombstone == null || tombstone.m_nview?.IsValid() != true)
		{
			return "";
		}
		return tombstone.m_nview.GetZDO()?.GetString(payloadHash) ?? "";
	}

	private static bool TransferRemainingPlayerPayload(TombStone tombstone)
	{
		Player currentPlayer = Slots.CurrentPlayer;
		if (currentPlayer == null || (object)tombstone == null || tombstone.m_nview?.IsValid() != true || !tombstone.m_nview.IsOwner())
		{
			return false;
		}
		if (!currentPlayer.m_customData.TryGetValue(AllInOne.SaveKeys.ExtraSlotsDeferredInventory, out var value) || string.IsNullOrEmpty(value))
		{
			return false;
		}
		ZDO zDO = tombstone.m_nview.GetZDO();
		if (zDO == null)
		{
			return false;
		}
		string text = zDO.GetString(payloadHash);
		if (!string.IsNullOrEmpty(text) && !string.Equals(text, value, StringComparison.Ordinal))
		{
			ExtraSlots.LogWarning("Tombstone already contains a different opaque deferred payload. Player deferred data was preserved instead of overwriting grave ownership.");
			return false;
		}
		zDO.Set(payloadHash, value);
		if (!string.Equals(zDO.GetString(payloadHash), value, StringComparison.Ordinal))
		{
			ExtraSlots.LogWarning("Failed to persist opaque deferred ownership on tombstone. Player deferred data was left intact.");
			return false;
		}
		currentPlayer.m_customData.Remove(AllInOne.SaveKeys.ExtraSlotsDeferredInventory);
		DeferredInventory.EnsureLoaded(currentPlayer);
		ExtraSlots.LogMessage("Remaining opaque deferred item data was transferred to tombstone ownership.");
		return true;
	}

	private static int MaterializeAvailable(TombStone tombstone)
	{
		if ((object)tombstone == null || tombstone.m_nview?.IsValid() != true || !tombstone.m_nview.IsOwner())
		{
			return 0;
		}
		Container container = ((tombstone.m_container != null) ? tombstone.m_container : tombstone.GetComponent<Container>());
		Inventory inventory = container?.GetInventory();
		if (inventory == null || inventory.m_temoraryInventory || container.m_loading || container.IsInUse() ||
			container.m_nview?.IsValid() != true || !container.m_nview.IsOwner())
		{
			return 0;
		}
		container.Load();
		string payload = GetPayload(tombstone);
		if (string.IsNullOrEmpty(payload) || !TryReadPayload(payload, out var result))
		{
			return 0;
		}
		int height = inventory.m_height;
		int num = 0;
		long owner = tombstone.GetOwner();
		int num2 = 0;
		while (num2 < result.Count)
		{
			Entry entry = result[num2];
			if (!TryMaterialize(entry, out var item))
			{
				num2++;
				continue;
			}
			if (!string.IsNullOrEmpty(entry.PreferredSlotId) && owner != 0)
			{
				item.m_customData[AllInOne.SaveKeys.ExtraSlotsEquippedBy] = owner.ToString();
				item.m_customData[AllInOne.SaveKeys.ExtraSlotsEquippedSlot] = entry.PreferredSlotId;
			}
			item.m_equipped = false;
			int height2 = inventory.m_height;
			Vector2i vector2i = FindAppendPosition(inventory, height);
			if (vector2i.x < 0 && inventory.m_height <= 255)
			{
				inventory.m_height++;
				vector2i = FindAppendPosition(inventory, height);
			}
			if (vector2i.x < 0 || vector2i.x > 255 || vector2i.y > 255)
			{
				inventory.m_height = height2;
				num2++;
				continue;
			}
			List<ItemDrop.ItemData> collection = new List<ItemDrop.ItemData>(inventory.m_inventory);
			ZDO zDO = container.m_nview.GetZDO();
			byte[] array = zDO.GetByteArray(ZDOVars.s_items);
			if (array == null)
			{
				ZPackage zPackage = new ZPackage();
				inventory.Save(zPackage);
				array = zPackage.GetArray();
			}
			string payload2 = GetPayload(tombstone);
			int height3 = container.m_height;
			bool loading = container.m_loading;
			try
			{
				container.m_loading = true;
				int stack = item.m_stack;
				if (!inventory.AddItem(item, stack, vector2i.x, vector2i.y))
				{
					throw new InvalidOperationException("Unable to insert tombstone-owned item " + entry.PrefabName + ".");
				}
				container.m_height = Math.Max(container.m_height, inventory.m_height);
				container.Save();
				result.RemoveAt(num2);
				PersistPayload(tombstone, result);
				container.m_lastRevision = zDO.DataRevision;
				num++;
			}
			catch (Exception arg)
			{
				inventory.m_inventory.Clear();
				inventory.m_inventory.AddRange(collection);
				inventory.m_height = height2;
				inventory.UpdateTotalWeight();
				container.m_height = height3;
				if (!result.Contains(entry))
				{
					result.Insert(num2, entry);
				}
				zDO.Set(ZDOVars.s_items, array);
				zDO.Set(payloadHash, payload2);
				PersistDimensions(container);
				container.m_lastRevision = zDO.DataRevision;
				ExtraSlots.LogWarning($"Tombstone materialization rolled back; opaque item {entry.PrefabName} was retained:\n{arg}");
				num2++;
			}
			finally
			{
				container.m_loading = loading;
			}
		}
		if (num > 0)
		{
			container.m_width = Math.Max(container.m_width, inventory.m_width);
			container.m_height = Math.Max(container.m_height, inventory.m_height);
			PersistDimensions(container);
		}
		return num;
	}

	private static bool TryReadPayload(string payload, out List<Entry> result)
	{
		result = new List<Entry>();
		try
		{
			ZPackage zPackage = new ZPackage(payload);
			int num = zPackage.ReadInt();
			if (num != 1)
			{
				ExtraSlots.LogWarning($"Tombstone deferred payload uses unsupported envelope version {num}. Opaque data will remain attached to the grave.");
				return false;
			}
			int num2 = zPackage.ReadInt();
			if (num2 < 0)
			{
				throw new InvalidOperationException($"Invalid tombstone deferred entry count {num2}.");
			}
			for (int i = 0; i < num2; i++)
			{
				string prefabName = zPackage.ReadString();
				string preferredSlotId = zPackage.ReadString();
				bool restoreEquipped = zPackage.ReadBool();
				int originalStack = zPackage.ReadInt();
				string text = zPackage.ReadString();
				if (string.IsNullOrEmpty(text))
				{
					throw new InvalidOperationException($"Tombstone deferred entry {i} has an empty item package.");
				}
				result.Add(new Entry
				{
					PrefabName = prefabName,
					PreferredSlotId = preferredSlotId,
					RestoreEquipped = restoreEquipped,
					OriginalStack = originalStack,
					ItemPackageBase64 = text
				});
			}
			return true;
		}
		catch (Exception arg)
		{
			result.Clear();
			ExtraSlots.LogWarning($"Failed to read tombstone deferred payload. Opaque data will remain attached to the grave:\n{arg}");
			return false;
		}
	}

	private static bool TryMaterialize(Entry entry, out ItemDrop.ItemData item)
	{
		item = null;
		if (entry == null || string.IsNullOrEmpty(entry.PrefabName) || string.IsNullOrEmpty(entry.ItemPackageBase64))
		{
			return false;
		}
		if (ObjectDB.instance?.GetItemPrefab(entry.PrefabName) == null)
		{
			if (unavailablePrefabsLogged.Add(entry.PrefabName))
			{
				ExtraSlots.LogWarning("Tombstone deferred item prefab " + entry.PrefabName + " is unavailable. Opaque grave ownership will be preserved.");
			}
			return false;
		}
		try
		{
			ZPackage zPackage = new ZPackage(entry.ItemPackageBase64);
			Inventory inventory = new Inventory(AllInOne.SaveKeys.ExtraSlotsDeferredTombstone, null, 1, 1);
			InventorySerialization.Load(inventory, zPackage.ReadCompressedPackage());
			item = ((inventory.m_inventory.Count == 1) ? inventory.m_inventory[0] : null);
			if (item == null || item.m_stack != entry.OriginalStack || !string.Equals(item.m_dropPrefab?.name, entry.PrefabName, StringComparison.Ordinal))
			{
				item = null;
				ExtraSlots.LogWarning("Tombstone deferred item " + entry.PrefabName + " did not materialize as the expected single stack. Opaque grave ownership will be preserved.");
				return false;
			}
			inventory.m_inventory.Clear();
			item.m_equipped = false;
			return true;
		}
		catch (Exception arg)
		{
			item = null;
			ExtraSlots.LogWarning($"Failed to materialize tombstone deferred item {entry.PrefabName}. Opaque grave ownership will be preserved:\n{arg}");
			return false;
		}
	}

	private static void PersistPayload(TombStone tombstone, IReadOnlyList<Entry> graveEntries)
	{
		ZDO zDO = tombstone?.m_nview?.GetZDO();
		if (zDO == null)
		{
			return;
		}
		if (graveEntries == null || graveEntries.Count == 0)
		{
			zDO.Set(payloadHash, "");
			return;
		}
		ZPackage zPackage = new ZPackage();
		zPackage.Write(1);
		zPackage.Write(graveEntries.Count);
		foreach (Entry graveEntry in graveEntries)
		{
			zPackage.Write(graveEntry.PrefabName ?? "");
			zPackage.Write(graveEntry.PreferredSlotId ?? "");
			zPackage.Write(graveEntry.RestoreEquipped);
			zPackage.Write(graveEntry.OriginalStack);
			zPackage.Write(graveEntry.ItemPackageBase64 ?? "");
		}
		zDO.Set(payloadHash, zPackage.GetBase64());
	}

	private static Vector2i FindAppendPosition(Inventory inventory, int startHeight)
	{
		for (int i = Math.Max(0, startHeight); i < inventory.m_height; i++)
		{
			for (int j = 0; j < inventory.m_width; j++)
			{
				if (inventory.GetItemAt(j, i) == null)
				{
					return new Vector2i(j, i);
				}
			}
		}
		return Slots.emptyPosition;
	}

	private static bool PersistDimensions(Container container)
	{
		if ((object)container == null || container.m_nview?.IsValid() != true || !container.m_nview.IsOwner() || container.GetComponentInParent<TombStone>() == null)
		{
			return false;
		}
		string name = container.GetType().Name;
		ZDO zDO = container.m_nview.GetZDO();
		zDO.Set("HasFields", value: true);
		zDO.Set(("HasFields" + name).GetStableHashCode(), value: true);
		zDO.Set(name + ".m_width", container.m_width);
		zDO.Set(name + ".m_height", container.m_height);
		return true;
	}
}
