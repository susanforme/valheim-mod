using System;
using UnityEngine;

namespace AllInOne;

// Run at the authoritative handler and again at the owning peer. This is a
// scheduling hint, never a grant of access or permission to transfer ownership.
internal static class ResourceTurn
{
	private static readonly ResourceBatch<Component, ZDOID, (ZNetView View, ZDOID Id, int Revision)> Batch = new();

	internal static void Manual(ZDO record)
	{
		if (record != null && record.IsValid()) Batch.Manual(record.m_uid);
	}

	internal static void Manual(Container box)
	{
		if (box && box.m_nview && box.m_nview.IsValid()) Manual(box.m_nview.GetZDO());
	}

	internal static bool CanAutomate(ZDO record) =>
		Settings.Ready && record != null && record.IsValid() && Batch.CanAutomate(record.m_uid) &&
		!VehicleAccess.Busy(record.m_uid) && !Logistics.LogisticsModule.Reserved(record);

	internal static bool CanAutomate(Container box) =>
		box && box.m_nview && box.m_nview.IsValid() && CanAutomate(box.m_nview.GetZDO());

	internal static void ManualStation(Component station)
	{
		if (station && station.TryGetComponent(out ZNetView view) && view.IsValid()) Manual(view.GetZDO());
	}

	internal static void Defer<T>(T station, Action<T> operation) where T : Component
	{
		if (!Settings.Ready || !station || !station.TryGetComponent(out ZNetView view) ||
			!view.IsValid() || !view.IsOwner()) return;
		var record = view.GetZDO();
		Batch.Defer(station, operation, (view, record.m_uid, record.OwnerRevision));
	}

	// The object may have changed hands and returned to the same peer since
	// Update. Recheck the ownership epoch, not just the current owner.
	private static bool Active(Component station, (ZNetView View, ZDOID Id, int Revision) source)
	{
		if (!Settings.Ready || !station || !station.gameObject.activeInHierarchy ||
			station is Behaviour behaviour && !behaviour.isActiveAndEnabled ||
			!source.View || !source.View.IsValid() || !source.View.IsOwner() ||
			!Batch.CanAutomate(source.Id)) return false;
		var current = source.View.GetZDO();
		return current.m_uid == source.Id && current.OwnerRevision == source.Revision &&
			Production.CanRunDeferred(station, current);
	}

	internal static void Flush() => Batch.Flush(
		static error => AllInOnePlugin.Log.LogWarning(string.Format("Station automation failed. {0}", error)), Active);

	internal static void Reset() => Batch.Reset();
}
