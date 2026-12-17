using System;
using HarmonyLib;
using AllInOne.Terrain.Caves.Voxels;
using UnityEngine;

namespace AllInOne.Terrain.Caves.Patches;

[HarmonyPatch(typeof(EnvMan), "GetEnvironmentOverride")]
internal static class EnvMan_GetEnvironmentOverride_Patch
{
	private static float _nextCaveCheck;

	private static bool _inCave;

	private static string? _rawConfigValue;

	private static string? _resolvedEnv;

	private static void Postfix(EnvMan __instance, ref string? __result)
	{
		if (!string.IsNullOrEmpty(__result) || !CaveSettings.DiggingEnabled)
		{
			return;
		}
		string value = CaveSettings.UndergroundEnvironment.Value;
		if ((object)value != _rawConfigValue)
		{
			ResolveEnvName(__instance, value);
		}
		if (_resolvedEnv == null)
		{
			return;
		}
		Player localPlayer = Player.m_localPlayer;
		if (!(localPlayer == null))
		{
			if (Time.time >= _nextCaveCheck)
			{
				_nextCaveCheck = Time.time + 1f;
				_inCave = VoxelWorld.IsInCaveAt(localPlayer.transform.position, CaveSettings.UndergroundEnvironmentDepth.Value);
			}
			if (_inCave)
			{
				__result = _resolvedEnv;
			}
		}
	}

	private static void ResolveEnvName(EnvMan environmentManager, string configuredName)
	{
		_rawConfigValue = configuredName;
		_resolvedEnv = null;
		string text = configuredName.Trim();
		if (text.Length == 0)
		{
			return;
		}
		for (int i = 0; i < environmentManager.m_environments.Count; i++)
		{
			EnvSetup envSetup = environmentManager.m_environments[i];
			if (string.Equals(envSetup.m_name, text, StringComparison.OrdinalIgnoreCase))
			{
				_resolvedEnv = envSetup.m_name;
				return;
			}
		}
		AllInOnePlugin.Log.LogWarning(string.Format("Unknown cave environment {0}. Try Crypt, SunkenCrypt, Caves or InfectedMine.", text));
	}

	internal static void Invalidate() => _nextCaveCheck = 0;

	internal static void Reset()
	{
		_nextCaveCheck = 0; _inCave = false; _rawConfigValue = _resolvedEnv = null;
	}
}
