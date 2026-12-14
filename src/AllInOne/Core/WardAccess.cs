using System;
using HarmonyLib;
using UnityEngine;

namespace AllInOne;

// PrivateArea.CheckAccess uses the local player. RPC handlers must check the sender instead.
internal static class WardAccess
{
	internal static readonly Func<PrivateArea, long, bool> Permitted =
		AccessTools.MethodDelegate<Func<PrivateArea, long, bool>>(AccessTools.Method(typeof(PrivateArea), "IsPermitted"));

	internal static bool Allows(Vector3 position, long playerId)
	{
		if (playerId == 0) return false;
		foreach (var ward in PrivateArea.m_allAreas)
		{
			if (!ward || !ward.IsEnabled() || !ward.IsInside(position, 0f)) continue;
			if (ward.m_piece && ward.m_piece.GetCreator() == playerId) continue;
			if (!Permitted(ward, playerId)) return false;
		}
		return true;
	}
}
