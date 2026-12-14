using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;

namespace ImpactfulSkills.common;

internal static class Util
{
	public static CodeMatcher CreateLabelOffset(this CodeMatcher matcher, out Label label, int offset = 0)
	{
		return matcher.CreateLabelAt(matcher.Pos + offset, out label);
	}

	public static bool TryMatchStartForward(this CodeMatcher matcher, string failureMessage, params CodeMatch[] matches)
	{
		matcher.MatchStartForward(matches);
		if (matcher.IsInvalid)
		{
			Logger.LogWarning(failureMessage + " Anchor instruction not found, it was likely consumed by another mod. Skipping this patch.");
			return false;
		}
		return true;
	}

	public static bool TryMatchEndForward(this CodeMatcher matcher, string failureMessage, params CodeMatch[] matches)
	{
		matcher.MatchEndForward(matches);
		if (matcher.IsInvalid)
		{
			Logger.LogWarning(failureMessage + " Anchor instruction not found, it was likely consumed by another mod. Skipping this patch.");
			return false;
		}
		return true;
	}

	public static CodeMatcher ExtractLabels(this CodeMatcher matcher, out List<Label> labels)
	{
		labels = matcher.Labels;
		foreach (Label label in labels)
		{
			Logger.LogDebug($"Extracted label: {label.GetHashCode()}");
		}
		matcher.Labels.Clear();
		return matcher;
	}

	public static List<ZNetPeer> ServerGetPeersInArea(Vector3 pos, float radius)
	{
		List<ZNetPeer> list = new List<ZNetPeer>();
		if (!ZNet.instance || !ZNet.instance.IsServer())
		{
			return list;
		}
		float num = radius * radius;
		foreach (ZNetPeer peer in ZNet.instance.m_peers)
		{
			if (peer.IsReady() && !(peer.m_characterID == ZDOID.None) && Utils.DistanceSqr(peer.m_refPos, pos) <= num)
			{
				list.Add(peer);
			}
		}
		return list;
	}
}
