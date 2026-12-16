using System.Collections.Generic;
using UnityEngine;

namespace HypnoCode.Sea;

internal static class ShoalSplash
{
	private struct Part
	{
		internal ParticleSystem System;

		internal Vector3 Offset;

		internal float After;

		internal int Count;
	}

	private struct Due
	{
		internal Part Part;

		internal float At;

		internal Vector3 Spot;
	}

	private static GameObject shared;

	private static readonly List<Part> parts = new List<Part>();

	private static readonly List<Due> due = new List<Due>();

	internal static void At(Vector3 spot)
	{
		if (!Ensure())
		{
			return;
		}
		foreach (Part part in parts)
		{
			if (part.After <= 0f)
			{
				Emit(part, spot);
				continue;
			}
			due.Add(new Due
			{
				Part = part,
				At = Time.time + part.After,
				Spot = spot
			});
		}
	}

	internal static void Tick()
	{
		for (int num = due.Count - 1; num >= 0; num--)
		{
			if (!(Time.time < due[num].At))
			{
				if (shared != null)
				{
					Emit(due[num].Part, due[num].Spot);
				}
				due[num] = due[due.Count - 1];
				due.RemoveAt(due.Count - 1);
			}
		}
	}

	internal static void Clear()
	{
		if (shared != null)
		{
			Object.Destroy(shared);
		}
		shared = null;
		parts.Clear();
		due.Clear();
	}

	private static void Emit(Part part, Vector3 spot)
	{
		if (!(part.System == null))
		{
			ParticleSystem.EmitParams emitParams = new ParticleSystem.EmitParams
			{
				position = spot + part.Offset,
				applyShapeToPosition = true
			};
			part.System.Emit(emitParams, part.Count);
		}
	}

	private static bool Ensure()
	{
		if (shared != null)
		{
			return true;
		}
		ZNetScene instance = ZNetScene.instance;
		GameObject gameObject = ((instance != null) ? instance.GetPrefab("Fish1") : null);
		Fish fish = ((gameObject != null) ? gameObject.GetComponent<Fish>() : null);
		GameObject gameObject2 = null;
		if (fish != null)
		{
			EffectList.EffectData[] effectPrefabs = fish.m_jumpEffects.m_effectPrefabs;
			foreach (EffectList.EffectData effectData in effectPrefabs)
			{
				if (effectData != null && effectData.m_enabled && effectData.m_prefab != null)
				{
					gameObject2 = effectData.m_prefab;
					break;
				}
			}
		}
		if (gameObject2 == null)
		{
			SeaLog.Limited("sea.splash", "shoal: the game's fish has no jump effect: the leaps make no splash.");
			return false;
		}
		parts.Clear();
		due.Clear();
		GameObject gameObject3 = new GameObject("SeaSplashHolder");
		gameObject3.SetActive(value: false);
		GameObject gameObject4 = Object.Instantiate(gameObject2, gameObject3.transform);
		TimedDestruction component = gameObject4.GetComponent<TimedDestruction>();
		float num = ((component != null) ? component.m_timeout : 3f);
		MonoBehaviour[] componentsInChildren = gameObject4.GetComponentsInChildren<MonoBehaviour>(includeInactive: true);
		foreach (MonoBehaviour monoBehaviour in componentsInChildren)
		{
			if (monoBehaviour != null)
			{
				Object.DestroyImmediate(monoBehaviour);
			}
		}
		ParticleSystem[] componentsInChildren2 = gameObject4.GetComponentsInChildren<ParticleSystem>(includeInactive: true);
		foreach (ParticleSystem particleSystem in componentsInChildren2)
		{
			ParticleSystem.MainModule main = particleSystem.main;
			ParticleSystem.EmissionModule emission = particleSystem.emission;
			Vector3 offset = particleSystem.transform.position - gameObject4.transform.position;
			if (emission.enabled)
			{
				ParticleSystem.Burst[] array = new ParticleSystem.Burst[emission.burstCount];
				emission.GetBursts(array);
				ParticleSystem.Burst[] array2 = array;
				for (int j = 0; j < array2.Length; j++)
				{
					ParticleSystem.Burst burst = array2[j];
					parts.Add(new Part
					{
						System = particleSystem,
						Offset = offset,
						After = burst.time,
						Count = Mathf.RoundToInt(burst.count.constant)
					});
				}
				float constant = emission.rateOverTime.constant;
				if (constant > 0f)
				{
					float num2 = Mathf.Min(main.loop ? num : main.duration, num - main.startLifetime.constantMax);
					for (float num3 = 1f / constant; num3 <= num2 + 0.001f; num3 += 1f / constant)
					{
						parts.Add(new Part
						{
							System = particleSystem,
							Offset = offset,
							After = num3,
							Count = 1
						});
					}
				}
			}
			emission.enabled = false;
			main.playOnAwake = false;
			main.loop = true;
			main.startDelay = 0f;
			main.maxParticles = 4000;
			main.simulationSpace = ParticleSystemSimulationSpace.World;
			main.stopAction = ParticleSystemStopAction.None;
			main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
		}
		gameObject4.transform.SetParent(null, worldPositionStays: false);
		gameObject4.transform.position = Vector3.zero;
		gameObject4.transform.rotation = Quaternion.identity;
		gameObject4.name = "SeaSplash";
		Object.Destroy(gameObject3);
		componentsInChildren2 = gameObject4.GetComponentsInChildren<ParticleSystem>(includeInactive: true);
		for (int i = 0; i < componentsInChildren2.Length; i++)
		{
			componentsInChildren2[i].Play(withChildren: false);
		}
		shared = gameObject4;
		SeaLog.Info("shoal: the splash of a leaping fish is the game's " + gameObject2.name + " (" + parts.Count + " emissions a leap).");
		return true;
	}
}
