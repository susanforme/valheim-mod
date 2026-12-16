using System.Collections.Generic;
using AllInOne.Terrain.Caves.Util;
using AllInOne.Terrain.Caves.Voxels;
using UnityEngine;

namespace AllInOne.Terrain.Caves.Patches;

internal static class CaveShelter
{
	private const float RecheckInterval = 0.25f;

	private static float _nextCheck;

	private static bool _sheltered;

	internal static bool Enabled => CaveSettings.DiggingEnabled;

	internal static bool PlayerSheltered()
	{
		if (!Enabled)
		{
			return false;
		}
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null)
		{
			return false;
		}
		if (Time.time >= _nextCheck)
		{
			_nextCheck = Time.time + 0.25f;
			_sheltered = Evaluate(localPlayer);
		}
		return _sheltered;
	}

	private static bool Evaluate(Player player)
	{
		Vector3 centerPoint = player.GetCenterPoint();
		if (!VoxelWorld.IsInCaveAt(centerPoint))
		{
			return false;
		}
		Cover.GetCoverForPoint(centerPoint, out var coverPercentage, out var underRoof);
		if (underRoof)
		{
			return coverPercentage >= CaveSettings.CaveWeatherCover.Value;
		}
		return false;
	}

	internal static void Report(List<string> lines)
	{
		lines.Add(Loc.T("cave.weather.enabled", Enabled, CaveSettings.VoxelDigging.Value));
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null)
		{
			lines.Add(Loc.T("cave.command.world"));
			return;
		}
		Vector3 centerPoint = localPlayer.GetCenterPoint();
		bool flag = VoxelWorld.IsCarvedZoneAt(centerPoint);
		bool height = Heightmap.GetHeight(centerPoint, out var height2);
		bool flag2 = Physics.Raycast(centerPoint + Vector3.up * 0.5f, Vector3.up, out var hitInfo, 200f, Layers.Terrain);
		Cover.GetCoverForPoint(centerPoint, out var coverPercentage, out var underRoof);
		lines.Add(Loc.T("cave.weather.pos", new object[4]
		{
			centerPoint,
			flag,
			height ? height2.ToString("0.0") : "?",
			height ? (height2 - centerPoint.y).ToString("0.0") : "?"
		}));
		lines.Add(flag2 ? Loc.T("cave.weather.roof", hitInfo.distance, hitInfo.collider.name, LayerMask.LayerToName(hitInfo.collider.gameObject.layer)) : Loc.T("cave.weather.sky"));
		lines.Add(Loc.T("cave.weather.cover", coverPercentage, CaveSettings.CaveWeatherCover.Value, underRoof));
		lines.Add(Loc.T("cave.weather.check", VoxelWorld.IsInCaveAt(centerPoint), Evaluate(localPlayer), localPlayer.InShelter()));
		EnvMan instance = EnvMan.instance;
		if (instance == null)
		{
			lines.Add(Loc.T("cave.weather.missing"));
			return;
		}
		EnvSetup currentEnv = instance.m_currentEnv;
		GameObject[] array = currentEnv?.m_psystems;
		lines.Add(Loc.T("cave.weather.env", new object[6]
		{
			currentEnv?.m_name,
			instance.m_forceEnv,
			(array == null) ? "null" : array.Length.ToString(),
			currentEnv?.m_psystemsOutsideOnly,
			(instance.m_currentPSystems == null) ? "null" : instance.m_currentPSystems.Length.ToString(),
			EnvMan_SetEnv_Patch.BlockedCount
		}));
		lines.Add(Loc.T("cave.weather.names", CaveSettings.CaveWeatherParticles.Value, EnvMan_SetEnv_Patch.DescribeMatches(array)));
		if (array == null)
		{
			return;
		}
		GameObject[] array2 = array;
		foreach (GameObject gameObject in array2)
		{
			if (!(gameObject == null))
			{
				ParticleSystem[] componentsInChildren = gameObject.GetComponentsInChildren<ParticleSystem>();
				foreach (ParticleSystem particleSystem in componentsInChildren)
				{
					lines.Add(Loc.T("cave.weather.fx", new object[6]
					{
						gameObject.name,
						particleSystem.name,
						particleSystem.emission.enabled,
						particleSystem.particleCount,
						particleSystem.isPlaying,
						particleSystem.gameObject.activeInHierarchy
					}));
				}
			}
		}
	}

	internal static void Reset()
	{
		_nextCheck = 0; _sheltered = false;
	}
}
