using JetBrains.Annotations;
using UnityEngine;

namespace EpicLoot.MagicItemEffects.Shards;

internal class PoisonAdrenalinePulse : MonoBehaviour
{
	internal static PoisonAdrenalinePulse instance;

	private Player _trackedPlayer;

	private float _scheduledInterval;

	internal static void Create()
	{
		if (!(instance != null))
		{
			GameObject gameObject = new GameObject("EL_PoisonAdrenalinePulse");
			Object.DontDestroyOnLoad(gameObject);
			gameObject.AddComponent<PoisonAdrenalinePulse>();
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
		_scheduledInterval = GainAdrenalineWhenApplyingPoison.GetTickInterval();
		CancelInvoke("Pulse");
		InvokeRepeating("Pulse", _scheduledInterval, _scheduledInterval);
	}

	[UsedImplicitly]
	private void Pulse()
	{
		if (!Mathf.Approximately(_scheduledInterval, GainAdrenalineWhenApplyingPoison.GetTickInterval()))
		{
			Reschedule();
		}
		Player localPlayer = Player.m_localPlayer;
		float effectValue;
		if (localPlayer == null || _trackedPlayer != localPlayer)
		{
			_trackedPlayer = localPlayer;
			GainAdrenalineWhenApplyingPoison.ClearTracking();
		}
		else if (!localPlayer.HasActiveMagicEffect(MagicEffectType.GainAdrenalineWhenApplyingPoison, out effectValue) || effectValue <= 0f)
		{
			GainAdrenalineWhenApplyingPoison.ClearTracking();
		}
		else
		{
			GainAdrenalineWhenApplyingPoison.Pulse(localPlayer, effectValue);
		}
	}
}
