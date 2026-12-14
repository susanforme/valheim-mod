using System;
using UnityEngine;

namespace ImpactfulSkills.patches;

internal class HaulingXPTracker : MonoBehaviour
{
	internal static HaulingXPTracker instance;

	private Player trackedPlayer;

	private Vector3 lastPosition;

	internal static void Create()
	{
		if (!(instance != null))
		{
			GameObject obj = new GameObject("ImpactfulSkills_HaulingXPTracker");
			UnityEngine.Object.DontDestroyOnLoad(obj);
			obj.AddComponent<HaulingXPTracker>();
		}
	}

	private void Awake()
	{
		instance = this;
		Reschedule();
	}

	internal void Reschedule()
	{
		CancelInvoke("CheckHaulingXP");
		float num = Mathf.Max(1f, ValConfig.HaulingXPCheckInterval.Value);
		Logger.LogDebug($"Scheduling hauling XP checks every {num} seconds.");
		InvokeRepeating("CheckHaulingXP", num, num);
	}

	internal static void OnIntervalChanged(object sender, EventArgs e)
	{
		if (instance != null)
		{
			instance.Reschedule();
		}
	}

	private void CheckHaulingXP()
	{
		if (!ValConfig.EnableHauling.Value)
		{
			return;
		}
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null)
		{
			trackedPlayer = null;
			return;
		}
		if (trackedPlayer != localPlayer)
		{
			trackedPlayer = localPlayer;
			lastPosition = localPlayer.transform.position;
			return;
		}
		float num = Vector3.Distance(lastPosition, localPlayer.transform.position);
		if (localPlayer.IsTeleporting() || localPlayer.IsDead() || localPlayer.InIntro() || localPlayer.IsAttachedToShip() || localPlayer.GetStandingOnShip() != null || num > (float)ValConfig.HaulingXPCheckInterval.Value * 50f)
		{
			lastPosition = localPlayer.transform.position;
		}
		else if (!(num < ValConfig.HaulingXPMinDistance.Value))
		{
			lastPosition = localPlayer.transform.position;
			GrantCartXP(localPlayer);
			GrantCarryWeightXP(localPlayer);
		}
	}

	private static void GrantCartXP(Player player)
	{
		Vagon vagon = null;
		foreach (Vagon instance in Vagon.m_instances)
		{
			if (instance != null && instance.IsAttached(player))
			{
				vagon = instance;
				break;
			}
		}
		if (!(vagon == null) && vagon.m_bodies != null)
		{
			float num = 0f;
			Rigidbody[] bodies = vagon.m_bodies;
			foreach (Rigidbody rigidbody in bodies)
			{
				num += rigidbody.mass;
			}
			Logger.LogDebug($"Raising hauling skill: {ValConfig.HaulingXPRate.Value * (num * 0.3f)} = {num} * 0.3 * {ValConfig.HaulingXPRate.Value}");
			player.RaiseSkill(Hauling.HaulingSkill, ValConfig.HaulingXPRate.Value * (num * 0.3f));
		}
	}

	private static void GrantCarryWeightXP(Player player)
	{
		if (!ValConfig.EnableHaulingCarryWeightXP.Value)
		{
			return;
		}
		float totalWeight = player.GetInventory().GetTotalWeight();
		if (!(totalWeight < ValConfig.HaulingCarryWeightXPMinWeight.Value))
		{
			float maxCarryWeight = player.GetMaxCarryWeight();
			if (!(maxCarryWeight <= 0f))
			{
				float num = Mathf.Min(totalWeight / maxCarryWeight, ValConfig.HaulingMaxLoadRatio.Value);
				float num2 = ValConfig.HaulingCarryWeightXPRate.Value * num;
				Logger.LogDebug($"Raising hauling skill from carried weight: {num2} = {num} load ratio * {ValConfig.HaulingCarryWeightXPRate.Value}");
				player.RaiseSkill(Hauling.HaulingSkill, num2);
			}
		}
	}
}
