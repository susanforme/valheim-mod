using UnityEngine;

namespace AllInOne.TerrainTools;

internal static class RiverSound
{
	private const string ClipName = "river_loop.wav";

	private const float Range = 40f;

	private const float SearchInterval = 0.15f;

	private const float FollowRate = 5f;

	private const float FadeRate = 0.8f;

	private static GameObject holder;

	private static AudioSource source;

	private static bool failed;

	private static float nextSearch;

	private static bool hasTarget;

	private static Vector3 target;

	private static float targetVolume;

	private static float volume;

	internal static void Update()
	{
		if (failed || LandscapeTools.IsHeadless())
		{
			return;
		}
		Camera mainCamera = Utils.GetMainCamera();
		if (Time.time >= nextSearch)
		{
			nextSearch = Time.time + 0.15f;
			Search(mainCamera);
		}
		if (source == null)
		{
			if (!hasTarget || !Create())
			{
				return;
			}
			source.transform.position = target;
		}
		float deltaTime = Time.deltaTime;
		if (hasTarget)
		{
			source.transform.position = Vector3.Lerp(source.transform.position, target, 1f - Mathf.Exp(-5f * deltaTime));
		}
		volume = Mathf.MoveTowards(volume, targetVolume, 0.8f * deltaTime);
		source.volume = volume;
		if (volume <= 0f)
		{
			if (source.isPlaying)
			{
				source.Pause();
			}
		}
		else if (!source.isPlaying)
		{
			source.UnPause();
			if (!source.isPlaying)
			{
				source.Play();
			}
		}
	}

	private static void Search(Camera camera)
	{
		hasTarget = false;
		targetVolume = 0f;
		float value = LandscapeSettings.riverSoundVolume.Value;
		if (!(camera == null) && !(value <= 0f) && !(Player.m_localPlayer == null) && RiverWater.TryGetNearest(camera.transform.position, 40f, out var nearest, out var slope))
		{
			hasTarget = true;
			target = nearest + Vector3.up * 0.3f;
			targetVolume = value * Mathf.Lerp(0.7f, 1f, Mathf.Clamp01(slope * 10f));
		}
	}

	private static bool Create()
	{
		AudioClip audioClip = EmbeddedSound.Get("river_loop.wav");
		if (audioClip == null)
		{
			failed = true;
			return false;
		}
		holder = new GameObject("MyDirtyHoe_RiverSound");
		Object.DontDestroyOnLoad(holder);
		source = holder.AddComponent<AudioSource>();
		source.clip = audioClip;
		source.loop = true;
		source.playOnAwake = false;
		source.spatialBlend = 1f;
		source.dopplerLevel = 0f;
		source.rolloffMode = AudioRolloffMode.Linear;
		source.minDistance = 4f;
		source.maxDistance = 45f;
		source.volume = 0f;
		if (AudioMan.instance != null)
		{
			source.outputAudioMixerGroup = AudioMan.instance.m_ambientMixer;
		}
		volume = 0f;
		source.time = Random.Range(0f, audioClip.length);
		source.Play();
		return true;
	}

	internal static void Dispose()
	{
		if (holder != null)
		{
			Object.Destroy(holder);
		}
		holder = null;
		source = null;
	}
}
