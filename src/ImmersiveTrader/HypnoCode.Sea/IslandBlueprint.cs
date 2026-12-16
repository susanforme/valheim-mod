using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using UnityEngine;

namespace HypnoCode.Sea;

internal static class IslandBlueprint
{
	private static readonly Dictionary<string, List<StampPiece>> cache = new Dictionary<string, List<StampPiece>>();

	internal static List<StampPiece> Load(string file)
	{
		if (cache.TryGetValue(file, out var value))
		{
			return value;
		}
		value = new List<StampPiece>();
		int num = 0;
		try
		{
			using Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("ImmersiveTrader.Dungeons.assets." + file);
			if (stream == null)
			{
				SeaLog.Warn("the blueprint " + file + " is not in the DLL.");
				cache[file] = value;
				return value;
			}
			using StreamReader streamReader = new StreamReader(stream);
			bool flag = false;
			string text;
			while ((text = streamReader.ReadLine()) != null)
			{
				if (text.StartsWith("#"))
				{
					flag = text.StartsWith("#Pieces");
				}
				else
				{
					if (!flag || text.Length == 0)
					{
						continue;
					}
					string[] array = text.Split(';');
					if (array.Length < 9)
					{
						continue;
					}
					try
					{
						StampPiece item = new StampPiece
						{
							Prefab = array[0],
							Position = new Vector3(Num(array[2]), Num(array[3]), Num(array[4])),
							Rotation = new Quaternion(Num(array[5]), Num(array[6]), Num(array[7]), Num(array[8])),
							Scale = ((array.Length >= 13) ? new Vector3(Num(array[10]), Num(array[11]), Num(array[12])) : Vector3.one)
						};
						if (item.Scale == Vector3.zero)
						{
							item.Scale = Vector3.one;
						}
						if (IsStation(item.Prefab))
						{
							num++;
						}
						else
						{
							value.Add(item);
						}
					}
					catch (FormatException)
					{
					}
				}
			}
		}
		catch (Exception ex2)
		{
			SeaLog.Warn("the blueprint " + file + " could not be read: " + ex2.Message);
		}
		SeaLog.Info("blueprint " + file + ": " + value.Count + " piece(s)" + ((num > 0) ? (" (" + num + " crafting station(s) and extension(s) left out)") : "") + ".");
		cache[file] = value;
		return value;
	}

	internal static bool IsStation(string prefab)
	{
		ZNetScene instance = ZNetScene.instance;
		GameObject gameObject = ((instance != null) ? instance.GetPrefab(prefab) : null);
		if (gameObject != null)
		{
			if (!(gameObject.GetComponent<CraftingStation>() != null))
			{
				return gameObject.GetComponent<StationExtension>() != null;
			}
			return true;
		}
		string text = prefab.ToLowerInvariant();
		if (!text.Contains("workbench") && !text.Contains("forge") && !text.Contains("cauldron") && !text.Contains("stonecutter") && !text.Contains("blackforge") && !text.Contains("artisan") && !text.Contains("galdr") && !text.Contains("tanning") && !text.Contains("chopping_block"))
		{
			return text.Contains("_ext");
		}
		return true;
	}

	private static float Num(string s)
	{
		return float.Parse(s.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture);
	}

	internal static void StripShip(GameObject ship)
	{
		ParticleSystem[] componentsInChildren = ship.GetComponentsInChildren<ParticleSystem>(includeInactive: true);
		foreach (ParticleSystem particleSystem in componentsInChildren)
		{
			if (particleSystem != null)
			{
				UnityEngine.Object.Destroy((particleSystem.gameObject == ship) ? ((UnityEngine.Object)particleSystem) : ((UnityEngine.Object)particleSystem.gameObject));
			}
		}
		TrailRenderer[] componentsInChildren2 = ship.GetComponentsInChildren<TrailRenderer>(includeInactive: true);
		foreach (TrailRenderer trailRenderer in componentsInChildren2)
		{
			if (trailRenderer != null)
			{
				UnityEngine.Object.Destroy(trailRenderer);
			}
		}
		LineRenderer[] componentsInChildren3 = ship.GetComponentsInChildren<LineRenderer>(includeInactive: true);
		foreach (LineRenderer lineRenderer in componentsInChildren3)
		{
			if (lineRenderer != null && lineRenderer.gameObject != ship && lineRenderer.GetComponentInParent<MeshRenderer>() == null)
			{
				UnityEngine.Object.Destroy(lineRenderer.gameObject);
			}
		}
		AudioSource[] componentsInChildren4 = ship.GetComponentsInChildren<AudioSource>(includeInactive: true);
		foreach (AudioSource audioSource in componentsInChildren4)
		{
			if (audioSource != null)
			{
				UnityEngine.Object.Destroy(audioSource);
			}
		}
	}
}
