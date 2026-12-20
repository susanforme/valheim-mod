// Adapted from Azumatt Recycle_N_Reclaim 1.4.5. See Modules.md.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace AllInOne.Reclaim;

internal static class RecycleUndoManager
{
	private static ItemDrop.ItemData _lastItem;

	private static List<RecyclingAnalysisContext.ReclaimingYieldEntry> _lastEntries = new List<RecyclingAnalysisContext.ReclaimingYieldEntry>();

	private static float _recordedAt = float.MinValue;

	internal static bool CanUndo
	{
		get
		{
			if (_lastItem != null && ReclaimModule.UndoRecycleGracePeriodSeconds.Value > 0f)
			{
				return Time.time - _recordedAt <= ReclaimModule.UndoRecycleGracePeriodSeconds.Value;
			}
			return false;
		}
	}

	internal static void Record(ItemDrop.ItemData item, List<RecyclingAnalysisContext.ReclaimingYieldEntry> entries)
	{
		_lastItem = item.Clone();
		_lastEntries = entries.Where((RecyclingAnalysisContext.ReclaimingYieldEntry e) => e.Amount > 0 && !e.InitialRecipeHadZero).ToList();
		_recordedAt = Time.time;
	}

	internal static void TryUndo()
	{
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null)
		{
			return;
		}
		if (!CanUndo)
		{
			localPlayer.Message(MessageHud.MessageType.Center, ReclaimModule.Localize("$allinone_reclaim_undo_expired"));
			Clear();
			return;
		}
		Inventory inventory = localPlayer.GetInventory();
		if (!ReclaimModule.CanWrite(inventory)) return;
		var costs = _lastEntries.GroupBy(entry => (entry.RecipeItemData.m_shared.m_name, entry.mQuality))
			.Select(group => (group.Key.m_name, group.Key.mQuality, count: group.Sum(entry => entry.Amount))).ToList();
		bool committed = InventoryTransaction.Apply(inventory, () =>
		{
			foreach (var (name, quality, count) in costs)
			{
				int remaining = count;
				foreach (var item in inventory.GetAllItems().ToArray())
				{
					if (item.m_shared.m_name != name || item.m_quality != quality || item.m_equipped || Storage.KeptItems.Protects(inventory, item)) continue;
					int amount = Math.Min(remaining, item.m_stack);
					if (!inventory.RemoveItem(item, amount)) return false;
					remaining -= amount;
					if (remaining == 0) break;
				}
				if (remaining > 0) return false;
			}
			// Restore the complete original item, including custom enchantment and socket data.
			return inventory.AddItem(_lastItem);
		});
		Clear();
		localPlayer.Message(MessageHud.MessageType.Center, ReclaimModule.Localize(
			committed ? "$allinone_reclaim_undo_success" : "$allinone_reclaim_undo_failed"));
	}

	internal static void Clear()
	{
		_lastItem = null;
		_lastEntries.Clear();
	}
}

// All writes run synchronously on the owner. On failure restore the same item instances,
// including counts in partial stacks, instead of removing arbitrary materials by name.
internal static class InventoryTransaction
{
	internal static bool Busy { get; private set; }

	internal static bool Apply(Inventory inventory, Func<bool> perform)
	{
		if (Busy) return false;
		var prior = inventory.GetAllItems().Select(item => (item, item.m_stack, item.m_gridPos)).ToArray();
		Busy = true;
		bool committed = false;
		try
		{
			committed = perform();
			return committed;
		}
		catch (Exception error)
		{
			ReclaimModule.Log.LogError($"Reclaim rolled back: {error}");
			return false;
		}
		finally
		{
			Busy = false;
			if (!committed)
			{
				inventory.m_inventory.Clear();
				foreach (var (item, count, position) in prior)
				{
					item.m_stack = count;
					item.m_gridPos = position;
					inventory.m_inventory.Add(item);
				}
			}
			inventory.Changed();
		}
	}
}
