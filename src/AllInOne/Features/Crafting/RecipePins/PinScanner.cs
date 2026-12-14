using System.Collections.Generic;
using UnityEngine;

namespace AllInOne.RecipePins;

// A read-only snapshot. Reuse the container list and filters, never claim ownership.
internal sealed class PinScanner
{
	internal readonly Dictionary<string, int> ContainerCache = new();
	private readonly HashSet<Inventory> seen = new();
	private readonly HashSet<string> reserved = new();
	private readonly Dictionary<string, int> totals = new();
	private float nextCheck;
	private Vector3 lastCenter;
	internal int CacheSignature { get; private set; }

	internal void Invalidate()
	{
		nextCheck = 0;
		if (ContainerCache.Count == 0) return;
		ContainerCache.Clear();
		CacheSignature++;
	}

	internal void UpdateScanning()
	{
		bool useCraftRules = CraftFromContainers.Enabled;
		if (!PinModule.Enabled || !PinModule.EnableChestScanning.Value || (useCraftRules && !CraftFromContainers.AllowByKey()))
		{
			Invalidate();
			return;
		}
		var player = Player.m_localPlayer;
		var center = player.transform.position;
		if (Time.unscaledTime < nextCheck && (lastCenter - center).sqrMagnitude < 4f) return;
		nextCheck = Time.unscaledTime + PinModule.ChestScanInterval.Value;
		lastCenter = center;
		totals.Clear();
		seen.Clear();
		seen.Add(player.GetInventory());

		float range = PinModule.ChestScanRange.Value;
		bool leaveOne = useCraftRules && CraftFromContainers.leaveOne.Value;
		var containers = useCraftRules ? CraftFromContainers.GetNearbyContainers(center)
			: ContainerScanner.GetNearbyWithOpen(center, range);
		long playerId = player.GetPlayerID();
		foreach (var container in containers)
		{
			if (!container || (container.transform.position - center).sqrMagnitude > range * range ||
				!WardAccess.Allows(container.transform.position, playerId)) continue;
			var inventory = container.GetInventory();
			if (inventory == null || !seen.Add(inventory)) continue;
			reserved.Clear();
			foreach (var item in inventory.GetAllItems())
			{
				var name = item?.m_shared?.m_name;
				if (string.IsNullOrEmpty(name) || item.m_stack <= 0) continue;
				// Match CraftFromContainers.GetPullAmount while traversing each inventory only once.
				int count = item.m_stack - (leaveOne && reserved.Add(name) ? 1 : 0);
				totals.TryGetValue(name, out var previous);
				totals[name] = previous + count;
			}
		}
		seen.Clear();
		if (SameCounts()) return;
		ContainerCache.Clear();
		foreach (var pair in totals) ContainerCache.Add(pair.Key, pair.Value);
		CacheSignature++;
	}

	private bool SameCounts()
	{
		if (ContainerCache.Count != totals.Count) return false;
		foreach (var pair in totals)
			if (!ContainerCache.TryGetValue(pair.Key, out var old) || old != pair.Value) return false;
		return true;
	}
}
