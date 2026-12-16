using System.Collections.Generic;
using HarmonyLib;
using AllInOne.Terrain.Caves.Voxels;
using UnityEngine;

namespace AllInOne.Terrain.Caves.Patches;

[HarmonyPatch(typeof(Character), "CustomFixedUpdate")]
internal static class Character_CustomFixedUpdate_Patch
{
	private readonly struct Anchor(Vector3 position, float since)
	{
		public readonly Vector3 Position = position;

		public readonly float Since = since;
	}

	private const float MaxPinSeconds = 30f;

	private static readonly Dictionary<Character, Anchor> Anchors = new();

	private static readonly List<Character> Dead = new();

	private static int _nextSweepFrame;

	private static void Prefix(Character __instance)
	{
		if (__instance.m_nview == null || !__instance.m_nview.IsValid() || !__instance.m_nview.IsOwner())
		{
			return;
		}
		if (Rescue.IsNoClipping(__instance))
		{
			if (Anchors.Count > 0)
			{
				Anchors.Remove(__instance);
			}
			return;
		}
		if (Anchors.Count > 0)
		{
			Sweep();
		}
		if (__instance.IsTeleporting())
		{
			if (Anchors.Count > 0)
			{
				Anchors.Remove(__instance);
			}
			return;
		}
		Vector3 position = __instance.transform.position;
		if (!VoxelWorld.IsGroundPendingAt(position))
		{
			if (Anchors.Count > 0)
			{
				Anchors.Remove(__instance);
			}
			return;
		}
		if (!Anchors.TryGetValue(__instance, out var value))
		{
			value = new Anchor(position, Time.time);
			Anchors[__instance] = value;
		}
		else if (Time.time - value.Since > 30f)
		{
			return;
		}
		Rescue.PlaceAt(__instance, value.Position);
	}

	private static void Sweep()
	{
		if (Time.frameCount < _nextSweepFrame)
		{
			return;
		}
		_nextSweepFrame = Time.frameCount + 600;
		Dead.Clear();
		foreach (Character key in Anchors.Keys)
		{
			if (key == null)
			{
				Dead.Add(key);
			}
		}
		foreach (Character item in Dead)
		{
			Anchors.Remove(item);
		}
		Dead.Clear();
	}

	internal static void Reset()
	{
		Anchors.Clear(); Dead.Clear(); _nextSweepFrame = 0;
	}
}
