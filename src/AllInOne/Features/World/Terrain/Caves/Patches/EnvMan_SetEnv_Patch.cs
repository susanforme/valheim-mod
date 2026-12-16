using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.Terrain.Caves.Patches;

[HarmonyPatch(typeof(EnvMan), "SetEnv")]
internal static class EnvMan_SetEnv_Patch
{
	private static readonly int WetShaderId = Shader.PropertyToID("_Wet");

	private static readonly List<GameObject> Matched = new();

	private static GameObject[]? _held;

	private static bool _wetHeld;

	private static float _wetBefore;

	private static string? _rawNames;

	private static string[] _names = Array.Empty<string>();

	internal static string BlockedCount
	{
		get
		{
			if (_held != null)
			{
				return Matched.Count.ToString();
			}
			return "no";
		}
	}

	private static void Prefix()
	{
		_wetHeld = CaveShelter.PlayerSheltered();
		if (_wetHeld)
		{
			_wetBefore = Shader.GetGlobalFloat(WetShaderId);
		}
	}

	private static void Postfix(EnvMan __instance, EnvSetup env, float dt)
	{
		if (_wetHeld)
		{
			_wetHeld = false;
			float value = Mathf.MoveTowards(_wetBefore, 0f, dt / Mathf.Max(0.01f, __instance.m_wetTransitionDuration));
			Shader.SetGlobalFloat(WetShaderId, value);
		}
		GameObject[] array = (CaveShelter.PlayerSheltered() ? __instance.m_currentPSystems : null);
		if (_held == array)
		{
			return;
		}
		if (_held != null)
		{
			if (_held == __instance.m_currentPSystems)
			{
				SetMatchedEnabled(_held, enabled: true);
			}
			_held = null;
		}
		if (array != null && array.Length != 0)
		{
			SetMatchedEnabled(array, enabled: false);
			_held = array;
		}
	}

	private static void SetMatchedEnabled(GameObject[] systems, bool enabled)
	{
		Collect(systems);
		foreach (GameObject item in Matched)
		{
			ParticleSystem[] componentsInChildren = item.GetComponentsInChildren<ParticleSystem>();
			foreach (ParticleSystem particleSystem in componentsInChildren)
			{
				ParticleSystem.EmissionModule emission = particleSystem.emission;
				emission.enabled = enabled;
				if (!enabled)
				{
					particleSystem.Clear(withChildren: true);
				}
			}
		}
	}

	internal static string DescribeMatches(GameObject[]? systems)
	{
		if (systems == null)
		{
			return Loc.T("cave.none");
		}
		Collect(systems);
		if (Matched.Count == 0)
		{
			return Loc.T("cave.weather.empty");
		}
		string text = "";
		foreach (GameObject item in Matched)
		{
			text = text + ((text.Length > 0) ? "+" : "") + item.name;
		}
		return text;
	}

	private static void Collect(GameObject[] systems)
	{
		Matched.Clear();
		ParseNames();
		foreach (GameObject gameObject in systems)
		{
			if (gameObject == null)
			{
				continue;
			}
			string name = gameObject.name;
			string[] names = _names;
			foreach (string value in names)
			{
				if (name.IndexOf(value, StringComparison.OrdinalIgnoreCase) >= 0)
				{
					Matched.Add(gameObject);
					break;
				}
			}
		}
	}

	private static void ParseNames()
	{
		string value = CaveSettings.CaveWeatherParticles.Value;
		if ((object)value == _rawNames)
		{
			return;
		}
		_rawNames = value;
		List<string> list = new();
		string[] array = value.Split(new char[1] { ',' });
		for (int i = 0; i < array.Length; i++)
		{
			string text = array[i].Trim();
			if (text.Length > 0)
			{
				list.Add(text);
			}
		}
		_names = list.ToArray();
	}

	internal static void Reset()
	{
		if (_held != null && EnvMan.instance && _held == EnvMan.instance.m_currentPSystems)
			SetMatchedEnabled(_held, true);
		_held = null;
		Matched.Clear();
		_wetHeld = false;
	}
}
