using JetBrains.Annotations;
using UnityEngine;

namespace EpicLoot.MagicItemEffects.Shards;

internal class StormFuryPulse : MonoBehaviour
{
	internal static StormFuryPulse instance;

	private float _scheduledInterval;

	internal static void Create()
	{
		if (!(instance != null))
		{
			GameObject gameObject = new GameObject("EL_StormFuryPulse");
			Object.DontDestroyOnLoad(gameObject);
			gameObject.AddComponent<StormFuryPulse>();
		}
	}

	[UsedImplicitly]
	private void Awake()
	{
		instance = this;
		Reschedule();
	}

	private void Reschedule()
	{
		_scheduledInterval = StormFury.GetTickInterval();
		CancelInvoke("Pulse");
		InvokeRepeating("Pulse", _scheduledInterval, _scheduledInterval);
	}

	[UsedImplicitly]
	private void Pulse()
	{
		if (!Mathf.Approximately(_scheduledInterval, StormFury.GetTickInterval()))
		{
			Reschedule();
		}
		Player localPlayer = Player.m_localPlayer;
		if (!(localPlayer == null) && StormRider.IsStorm() && localPlayer.HasActiveMagicEffect(MagicEffectType.StormFury, out var effectValue) && !(effectValue <= 0f))
		{
			StormFury.Pulse(localPlayer, effectValue);
		}
	}
}
