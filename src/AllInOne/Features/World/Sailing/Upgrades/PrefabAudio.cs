using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Rendering;

namespace LongshipUpgrades;

internal static class PrefabAudio
{
	[HarmonyPatch(typeof(AudioMan), "Awake")]
	private static class AudioMan_Awake_RouteAudio
	{
		private static void Postfix(AudioMan __instance)
		{
			Apply(__instance);
		}
	}

	private static readonly HashSet<AudioSource> sources = new HashSet<AudioSource>();

	private static GameObject templates;

	private static AudioMixerGroup sfxGroup;

	private static AudioMixer warnedMixer;

	private static bool IsHeadless => SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null;

	internal static GameObject Clone(GameObject prefab)
	{
		if (prefab == null || IsHeadless)
		{
			return prefab;
		}
		if (templates == null)
		{
			templates = new GameObject("shudnal.LongshipUpgrades.AudioPrefabs");
			templates.SetActive(value: false);
			UnityEngine.Object.DontDestroyOnLoad(templates);
		}
		GameObject gameObject = UnityEngine.Object.Instantiate(prefab, templates.transform, worldPositionStays: false);
		gameObject.name = prefab.name;
		Register(gameObject);
		return gameObject;
	}

	internal static void Register(GameObject root)
	{
		if (root == null || IsHeadless)
		{
			return;
		}
		AudioSource[] componentsInChildren = root.GetComponentsInChildren<AudioSource>(includeInactive: true);
		foreach (AudioSource audioSource in componentsInChildren)
		{
			if (audioSource != null)
			{
				sources.Add(audioSource);
			}
		}
		Apply(AudioMan.instance);
	}

	internal static void Apply(AudioMan audioMan)
	{
		if (audioMan == null || audioMan != AudioMan.instance || audioMan.m_masterMixer == null || IsHeadless)
		{
			return;
		}
		sources.RemoveWhere((AudioSource source) => source == null);
		if (sources.Count == 0)
		{
			return;
		}
		AudioMixer masterMixer = audioMan.m_masterMixer;
		if (sfxGroup == null || sfxGroup.audioMixer != masterMixer)
		{
			sfxGroup = null;
			AudioMixerGroup[] array = masterMixer.FindMatchingGroups(string.Empty);
			foreach (AudioMixerGroup audioMixerGroup in array)
			{
				if (audioMixerGroup != null && string.Equals(audioMixerGroup.name, "Sfx", StringComparison.OrdinalIgnoreCase))
				{
					sfxGroup = audioMixerGroup;
					break;
				}
			}
		}
		if (sfxGroup == null)
		{
			if (warnedMixer != masterMixer)
			{
				warnedMixer = masterMixer;
				AllInOne.AllInOnePlugin.Log.LogWarning("shudnal.LongshipUpgrades: the game's Sfx mixer group was not found; audio routing was not changed.");
			}
			return;
		}
		warnedMixer = null;
		int num2 = 0;
		foreach (AudioSource source in sources)
		{
			if (!(source.outputAudioMixerGroup == sfxGroup))
			{
				source.outputAudioMixerGroup = sfxGroup;
				num2++;
			}
		}
		if (num2 > 0)
		{
			LongshipUpgrades.LogInfo($"Routed {num2} audio source(s) to the game's Sfx mixer.");
		}
	}

	internal static void Clear()
	{
		sources.Clear();
		sfxGroup = null;
		warnedMixer = null;
		if (templates != null)
		{
			UnityEngine.Object.Destroy(templates);
		}
		templates = null;
	}
}
