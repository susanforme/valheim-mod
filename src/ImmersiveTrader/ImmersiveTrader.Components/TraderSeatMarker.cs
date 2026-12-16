using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ImmersiveTrader.Components;

public sealed class TraderSeatMarker : MonoBehaviour
{
	public string Prefab = string.Empty;

	public Transform? Point;

	public string Animation = string.Empty;

	internal static List<(GameObject Holder, Transform? Point, string Animation)> Capture(GameObject copy)
	{
		return (from chair in copy.GetComponentsInChildren<Chair>(includeInactive: true)
			select (Holder: chair.gameObject, Point: chair.m_attachPoint, Animation: chair.m_attachAnimation ?? string.Empty)).ToList();
	}

	internal static void Attach(string prefab, List<(GameObject Holder, Transform? Point, string Animation)> seats)
	{
		foreach (var seat in seats)
		{
			if (!(seat.Holder == null))
			{
				TraderSeatMarker traderSeatMarker = seat.Holder.AddComponent<TraderSeatMarker>();
				traderSeatMarker.Prefab = prefab;
				traderSeatMarker.Point = ((seat.Point != null) ? seat.Point : seat.Holder.transform);
				traderSeatMarker.Animation = seat.Animation;
			}
		}
	}
}
