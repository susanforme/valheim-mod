using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace EpicLoot;

public static class PendingChestLoot
{
	public const string PendingKey = "EpicLoot.ChestLootPending";

	public static readonly int PendingKeyHash = "EpicLoot.ChestLootPending".GetStableHashCode();

	private static readonly HashSet<Container> Pending = new HashSet<Container>();

	private const float SweepInterval = 5f;

	private static float _nextSweepTime;

	private static readonly Queue<Container> DeferredRolls = new Queue<Container>();

	private static readonly HashSet<Container> Queued = new HashSet<Container>();

	private static readonly HashSet<Container> DirectRollRequests = new HashSet<Container>();

	private static bool _rolling;

	private const int MaxRollsPerFrame = 2;

	public static bool AnyPending => Pending.Count > 0;

	public static void Register(Container container)
	{
		Pending.Add(container);
		PendingChestLootDriver.Ensure();
	}

	internal static void SweepUnloaded()
	{
		if (Pending.Count != 0 && !(Time.unscaledTime < _nextSweepTime))
		{
			_nextSweepTime = Time.unscaledTime + 5f;
			Pending.RemoveWhere((Container x) => x == null);
		}
	}

	public static bool TryGetLootTables(Container container, out string containerName, out List<LootTable> lootTables)
	{
		containerName = null;
		lootTables = null;
		if (container == null || container.m_piece == null)
		{
			return false;
		}
		containerName = container.m_piece.name.Replace("(Clone)", "").Trim();
		lootTables = LootRoller.GetLootTable(containerName);
		if (lootTables != null)
		{
			return lootTables.Count > 0;
		}
		return false;
	}

	public static void Roll(Container container, string containerName, List<LootTable> lootTables)
	{
		if (_rolling)
		{
			EpicLoot.LogWarning("Re-entrant chest roll blocked for " + containerName + "; deferring it instead.");
			RequestDirectRoll(container);
			return;
		}
		_rolling = true;
		try
		{
			RollInternal(container, containerName, lootTables);
		}
		finally
		{
			_rolling = false;
		}
	}

	private static void RollInternal(Container container, string containerName, List<LootTable> lootTables)
	{
		List<ItemDrop.ItemData> list = LootRoller.RollLootTable(lootTables, 1, containerName, container.transform.position);
		ContainerCapacity.AddItems(container, list);
		if (!EpicLoot.IsLogEnabled(LogLevel.Info))
		{
			return;
		}
		EpicLoot.Log("Rolling on loot table: " + containerName + ", " + string.Format("spawned {0} items at drop point({1}).", list.Count, container.transform.position.ToString("0")));
		foreach (ItemDrop.ItemData item in list)
		{
			EpicLoot.Log("  - " + item.m_shared.m_name + (item.IsMagic() ? (": " + string.Join(", ", item.GetMagicItem().Effects.Select((MagicItemEffect x) => x.EffectType.ToString()))) : ""));
		}
	}

	public static void TryRoll(Container container)
	{
		if (container == null || !Pending.Contains(container) || Player.m_localPlayer == null || ZNetScene.instance == null || ObjectDB.instance == null)
		{
			return;
		}
		ZNetView nview = container.m_nview;
		ZDO zDO = ((nview == null) ? null : nview.GetZDO());
		if (zDO == null || !zDO.IsValid() || container.m_inventory == null)
		{
			return;
		}
		if (!zDO.GetBool(PendingKeyHash))
		{
			Pending.Remove(container);
			return;
		}
		if (!nview.IsOwner())
		{
			nview.ClaimOwnership();
		}
		if (!TryGetLootTables(container, out var containerName, out var lootTables))
		{
			Pending.Remove(container);
			zDO.Set(PendingKeyHash, value: false);
			return;
		}
		Pending.Remove(container);
		zDO.Set(PendingKeyHash, value: false);
		container.Load();
		Roll(container, containerName, lootTables);
	}

	public static void DeAliasInventory(Container container, string containerName)
	{
		List<ItemDrop.ItemData> list = ((container == null || container.m_inventory == null) ? null : container.m_inventory.m_inventory);
		if (list == null || list.Count < 2)
		{
			return;
		}
		HashSet<ItemDrop.ItemData> hashSet = new HashSet<ItemDrop.ItemData>();
		int num = 0;
		for (int i = 0; i < list.Count; i++)
		{
			ItemDrop.ItemData itemData = list[i];
			if (itemData != null && !hashSet.Add(itemData))
			{
				ItemDrop.ItemData itemData2 = itemData.Clone();
				itemData2.m_gridPos = itemData.m_gridPos;
				list[i] = itemData2;
				hashSet.Add(itemData2);
				num++;
			}
		}
		if (num > 0)
		{
			EpicLoot.LogWarning($"Container '{containerName}' was given {num} duplicate " + "ItemData reference(s) by another mod's drop-table multiplier; cloned them so the slots are independent items.");
		}
	}

	public static void RequestRoll(Container container)
	{
		if (!(container == null) && Pending.Contains(container))
		{
			Enqueue(container);
		}
	}

	public static void RequestDirectRoll(Container container)
	{
		if (!(container == null))
		{
			DirectRollRequests.Add(container);
			Enqueue(container);
		}
	}

	private static void Enqueue(Container container)
	{
		if (Queued.Add(container))
		{
			DeferredRolls.Enqueue(container);
			PendingChestLootDriver.Ensure();
		}
	}

	public static void PumpDeferredRolls()
	{
		for (int i = 0; i < 2; i++)
		{
			if (DeferredRolls.Count <= 0)
			{
				break;
			}
			Container container = DeferredRolls.Dequeue();
			Queued.Remove(container);
			bool flag = DirectRollRequests.Remove(container);
			if (container == null)
			{
				continue;
			}
			if (flag)
			{
				if (TryGetLootTables(container, out var containerName, out var lootTables))
				{
					Roll(container, containerName, lootTables);
				}
			}
			else if (Pending.Contains(container))
			{
				TryRoll(container);
			}
		}
	}
}
