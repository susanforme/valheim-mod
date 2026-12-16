using UnityEngine;

namespace AllInOne;

internal static partial class Production
{
	internal static class BeeSound
	{
		private const float Range = 12f;
		private static readonly int HivePrefab = "piece_beehive".GetStableHashCode();
		private static AudioSource source;
		private static Beehive nearest;
		private static float nextScan;

		// Reuse the production registry. Garden planters also use Beehive, and
		// placement ghosts have no valid ZDO. Ownership and stored honey don't
		// determine whether the local player can hear the bees.
		private static bool Active(Beehive hive) =>
			hive && hive.isActiveAndEnabled && hive.m_beeEffect && hive.m_beeEffect.activeInHierarchy &&
			hive.m_nview && hive.m_nview.IsValid() && hive.m_nview.GetZDO().GetPrefab() == HivePrefab;

		private static Beehive FindNearest(Vector3 position)
		{
			Beehive best = null;
			float limit = Range * Range;
			foreach (var hive in Hives.Keys)
			{
				if (!Active(hive)) continue;
				float distance = (hive.transform.position - position).sqrMagnitude;
				if (distance >= limit) continue;
				best = hive;
				limit = distance;
			}
			return best;
		}

		internal static void Tick()
		{
			if (Hives.Count == 0 && !source) return;
			var player = Player.m_localPlayer;
			float volume = AllInOnePlugin.BeehiveVolume.Value;
			if (!PeerSession.Current || !Settings.Ready || !player || player.IsDead() || player.IsTeleporting() || volume <= 0f)
			{
				Reset();
				return;
			}

			var position = player.transform.position;
			if (Time.unscaledTime >= nextScan)
			{
				nearest = FindNearest(position);
				nextScan = Time.unscaledTime + .2f;
			}

			float target = 0f;
			if (Active(nearest))
			{
				var point = nearest.transform.position;
				float proximity = Mathf.Clamp01(1f - Vector3.Distance(point, position) / Range);
				target = volume * proximity * proximity;
				if (!source && target > 0f) StartLoop(point);
				if (source) source.transform.position = Vector3.Lerp(source.transform.position, point, 10f * Time.unscaledDeltaTime);
			}

			if (!source) return;
			source.volume = Mathf.MoveTowards(source.volume, target, 1.5f * Time.unscaledDeltaTime);
			if (source.volume <= 0f) Reset();
		}

		private static void StartLoop(Vector3 point)
		{
			if (!AudioMan.instance) return;
			var clip = EmbeddedSound.Get("beehive_loop.wav");
			if (!clip) return;
			var emitter = new GameObject("AllInOne.Beehive");
			emitter.transform.position = point;
			source = emitter.AddComponent<AudioSource>();
			source.playOnAwake = false;
			source.clip = clip;
			source.loop = true;
			source.volume = 0f;
			source.dopplerLevel = 0f;
			source.outputAudioMixerGroup = AudioMan.instance.m_ambientMixer;
			// Keep directional panning without a second falloff from camera zoom.
			source.spatialBlend = .8f;
			source.rolloffMode = AudioRolloffMode.Custom;
			source.SetCustomCurve(AudioSourceCurveType.CustomRolloff, AnimationCurve.Linear(0f, 1f, 1f, 1f));
			source.Play();
		}

		internal static void Reset()
		{
			if (source) Object.Destroy(source.gameObject);
			source = null;
			nearest = null;
			nextScan = 0f;
		}
	}
}
