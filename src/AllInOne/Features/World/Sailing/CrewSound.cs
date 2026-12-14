// Adapted from VikingOarsmen's RowingSound, Paulo Fabene (MIT).
using System;
using System.Collections.Generic;
using UnityEngine;

namespace AllInOne.Sailing;

internal static partial class RowingCrew
{
	private sealed class Chorus
	{
		internal AudioSource Source;
		internal int Gear, Count;
		internal long Beat;
		internal readonly int[] Gears = new int[5];
	}

	private static readonly Dictionary<ZDOID, Chorus> Sounds = new();
	private static readonly List<ZDOID> Silent = new();

	private static void StopSounds()
	{
		foreach (var track in Sounds.Values)
			if (track.Source) UnityEngine.Object.Destroy(track.Source.gameObject);
		Sounds.Clear();
		Silent.Clear();
	}

	internal static void CollectSound(ZDOID id, int gear)
	{
		if (!sound.Value || volume.Value <= 0 || !ZNetScene.instance) return;
		if (!Sounds.TryGetValue(id, out var track))
		{
			var ship = ZNetScene.instance.FindInstance(id);
			if (!ship) return;
			var obj = new GameObject("AllInOne.Rowing");
			obj.transform.SetParent(ship.transform, false);
			var source = obj.AddComponent<AudioSource>();
			source.playOnAwake = false;
			source.spatialBlend = 1;
			source.rolloffMode = AudioRolloffMode.Linear;
			source.minDistance = 4;
			source.maxDistance = 40;
			source.dopplerLevel = 0;
			global::LongshipUpgrades.PrefabAudio.Register(obj);
			Sounds.Add(id, track = new Chorus { Source = source });
		}
		track.Count++;
		track.Gears[gear + 1]++;
	}

	internal static void PlaySounds()
	{
		foreach (var pair in Sounds)
		{
			var track = pair.Value;
			if (!track.Source || track.Count == 0)
			{
				if (track.Source) UnityEngine.Object.Destroy(track.Source.gameObject);
				Silent.Add(pair.Key);
				continue;
			}
			// Use a single beat per ship. Tied crews follow the faster cadence.
			int gear = 3;
			for (int i = 2; i >= -1; i--)
				if (track.Gears[i + 1] > track.Gears[gear + 1]) gear = i;
			long beat = (long)Math.Floor(Cycle(gear) - (gear < 0 ? .55 : .10));
			if (track.Gear == gear && beat > track.Beat)
			{
				string name = track.Count > 1 ? "multiple" : "single";
				var clip = global::AllInOne.EmbeddedSound.Get("VikingOarsmen.Sounds." + name + ((beat & 1) == 0 ? ".wav" : "2.wav"));
				if (clip && track.Source.outputAudioMixerGroup) track.Source.PlayOneShot(clip, volume.Value);
			}
			track.Gear = gear;
			track.Beat = beat;
			Array.Clear(track.Gears, 0, track.Gears.Length);
			track.Count = 0;
		}
		foreach (var id in Silent) Sounds.Remove(id);
		Silent.Clear();
	}
}
