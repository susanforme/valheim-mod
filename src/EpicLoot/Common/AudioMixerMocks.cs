using Jotunn;
using Jotunn.Managers;
using UnityEngine;
using UnityEngine.Audio;

namespace Common;

public static class AudioMixerMocks
{
	public static void Resolve(GameObject root, string fallbackGroup = null)
	{
		if (root == null)
		{
			return;
		}
		AudioSource[] componentsInChildren = root.GetComponentsInChildren<AudioSource>(includeInactive: true);
		foreach (AudioSource audioSource in componentsInChildren)
		{
			audioSource.FixReferences();
			if (audioSource.outputAudioMixerGroup == null && fallbackGroup != null)
			{
				audioSource.outputAudioMixerGroup = PrefabManager.Cache.GetPrefab<AudioMixerGroup>(fallbackGroup);
			}
		}
	}
}
