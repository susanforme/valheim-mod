using System.Linq;
using UnityEngine;

namespace ImmersiveTrader.Chains;

internal sealed class ChainFire : MonoBehaviour
{
	internal float Factor = 1f;

	private int frames;

	private void LateUpdate()
	{
		if (++frames < 3)
		{
			return;
		}
		foreach (Transform item in from t in GetComponentsInChildren<Transform>(includeInactive: true)
			where t.name == "TD skull fire"
			select t)
		{
			ParticleSystem[] componentsInChildren = item.GetComponentsInChildren<ParticleSystem>(includeInactive: true);
			foreach (ParticleSystem obj in componentsInChildren)
			{
				obj.Stop(withChildren: false, ParticleSystemStopBehavior.StopEmittingAndClear);
				ParticleSystem.MainModule main = obj.main;
				main.simulationSpace = ParticleSystemSimulationSpace.Local;
				main.playOnAwake = true;
				ParticleSystem.VelocityOverLifetimeModule velocityOverLifetime = obj.velocityOverLifetime;
				if (velocityOverLifetime.enabled)
				{
					velocityOverLifetime.xMultiplier *= Factor;
					velocityOverLifetime.yMultiplier *= Factor;
					velocityOverLifetime.zMultiplier *= Factor;
				}
				ParticleSystem.NoiseModule noise = obj.noise;
				if (noise.enabled)
				{
					noise.strengthMultiplier *= Factor;
				}
				obj.Play(withChildren: false);
			}
			Light[] componentsInChildren2 = item.GetComponentsInChildren<Light>(includeInactive: true);
			for (int num = 0; num < componentsInChildren2.Length; num++)
			{
				componentsInChildren2[num].range *= Factor;
			}
		}
		enabled = false;
	}
}
