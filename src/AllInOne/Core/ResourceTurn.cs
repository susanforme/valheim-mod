using System;
using UnityEngine;

namespace AllInOne;

// Run at the authoritative handler and again at the owning peer. This is a
// scheduling hint, never a grant of access or permission to transfer ownership.
internal static class ResourceTurn
{
	private static readonly ResourceBatch<Component, ZDOID> Batch = new();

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

	internal static void Defer<T>(T station, Action<T> operation) where T : Component
	{
		if (station && Settings.Ready) Batch.Defer(station, operation);
	}

	internal static void Flush() => Batch.Flush(
		static error => AllInOnePlugin.Log.LogWarning(Loc.T("resources.operationFailed", error)),
		static station => station && station.gameObject.activeInHierarchy && Settings.Ready);

	internal static void Reset() => Batch.Reset();
}
