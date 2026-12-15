using System;
using System.Linq;
using DreadRifts.Core;
using Jotunn.Managers;
using UnityEngine;

namespace DreadRifts.Runtime;

internal sealed class ArenaPortals : MonoBehaviour
{
	public string RunId = "";
	public string ArenaId = "";
	private readonly GameObject[] effects = new GameObject[12];
	private readonly Light[] lights = new Light[12];
	private readonly Renderer[] surfaces = new Renderer[12];
	private readonly ParticleSystem[][] particles = new ParticleSystem[12][];
	private float[][] emissionRates;
	private MaterialPropertyBlock surfaceColour;
	private float nextUpdate;
	private static readonly Color violet = new Color(0.65f, 0.2f, 1f, 1f);
	public int ActivePortal { get; private set; } = -1;
	public static Vector3 Direction(int portal)
	{
		if (portal < 0 || portal >= 12)
		{
			throw new ArgumentOutOfRangeException("portal");
		}
		float f = (56.25f + (float)portal * 22.5f) * ((float)Math.PI / 180f);
		return new Vector3(Mathf.Sin(f), 0f, 0f - Mathf.Cos(f));
	}

	public static ArenaPortals Create(Transform parent, Material black, int layer)
	{
		GameObject gameObject = new GameObject("DreadRifts Enemy Entrances");
		gameObject.transform.SetParent(parent, worldPositionStays: false);
		ArenaPortals arenaPortals = gameObject.AddComponent<ArenaPortals>();
		arenaPortals.emissionRates = new float[12][];
		bool flag = GUIManager.IsHeadless();
		if (!flag)
		{
			arenaPortals.surfaceColour = new MaterialPropertyBlock();
		}
		for (int i = 0; i < 12; i++)
		{
			arenaPortals.surfaces[i] = ArenaStartSide.Backing(gameObject.transform, Direction(i), black, layer, "DreadRifts Enemy Arch " + (i + 1));
			if (!flag)
			{
				arenaPortals.CreateEffects(i);
			}
		}
		return arenaPortals;
	}

	private void CreateEffects(int index)
	{
		Vector3 vector = Direction(index);
		GameObject gameObject = new GameObject("DreadRifts Arch Warning " + (index + 1));
		gameObject.SetActive(value: false);
		gameObject.transform.SetParent(transform, worldPositionStays: false);
		gameObject.transform.localPosition = vector * 29.1f;
		gameObject.transform.localRotation = Quaternion.LookRotation(-vector, Vector3.up);
		effects[index] = gameObject;
		GameObject gameObject2 = new GameObject("DreadRifts entrance light");
		gameObject2.transform.SetParent(gameObject.transform, worldPositionStays: false);
		gameObject2.transform.localPosition = new Vector3(0f, 3f, 1.3f);
		Light light = gameObject2.AddComponent<Light>();
		light.color = violet;
		light.range = 11f;
		light.intensity = 3.2f;
		light.shadows = LightShadows.None;
		lights[index] = light;
		GameObject prefab = PrefabManager.Instance.GetPrefab("vfx_prespawn");
		particles[index] = Array.Empty<ParticleSystem>();
		emissionRates[index] = Array.Empty<float>();
		if (!prefab)
		{
			return;
		}
		GameObject gameObject3 = UnityEngine.Object.Instantiate(prefab, gameObject.transform);
		gameObject3.name = "DreadRifts native entrance mist";
		gameObject3.transform.localPosition = new Vector3(0f, 1.8f, 0.6f);
		gameObject3.transform.localRotation = Quaternion.identity;
		gameObject3.transform.localScale = new Vector3(1.2f, 1.4f, 1.2f);
		foreach (MonoBehaviour item in gameObject3.GetComponentsInChildren<MonoBehaviour>(includeInactive: true).Reverse())
		{
			UnityEngine.Object.DestroyImmediate(item);
		}
		Collider[] componentsInChildren = gameObject3.GetComponentsInChildren<Collider>(includeInactive: true);
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			UnityEngine.Object.DestroyImmediate(componentsInChildren[i]);
		}
		AudioSource[] componentsInChildren2 = gameObject3.GetComponentsInChildren<AudioSource>(includeInactive: true);
		for (int i = 0; i < componentsInChildren2.Length; i++)
		{
			UnityEngine.Object.DestroyImmediate(componentsInChildren2[i]);
		}
		Light[] componentsInChildren3 = gameObject3.GetComponentsInChildren<Light>(includeInactive: true);
		for (int i = 0; i < componentsInChildren3.Length; i++)
		{
			UnityEngine.Object.DestroyImmediate(componentsInChildren3[i]);
		}
		particles[index] = gameObject3.GetComponentsInChildren<ParticleSystem>(includeInactive: true);
		emissionRates[index] = new float[particles[index].Length];
		for (int j = 0; j < particles[index].Length; j++)
		{
			ParticleSystem obj = particles[index][j];
			obj.gameObject.SetActive(value: true);
			ParticleSystem.MainModule main = obj.main;
			main.startColor = violet;
			main.loop = true;
			main.playOnAwake = false;
			main.stopAction = ParticleSystemStopAction.None;
			main.maxParticles = Math.Min(main.maxParticles, 100);
			ParticleSystem.ColorOverLifetimeModule colorOverLifetime = obj.colorOverLifetime;
			colorOverLifetime.enabled = false;
			ParticleSystem.EmissionModule emission = obj.emission;
			emissionRates[index][j] = emission.rateOverTimeMultiplier;
		}
		gameObject3.SetActive(value: true);
	}

	private void Update()
	{
		if (!Plugin.Instance || GUIManager.IsHeadless() || Time.unscaledTime < nextUpdate)
		{
			return;
		}
		nextUpdate = Time.unscaledTime + 0.05f;
		RunState runState = Plugin.Instance.Server.FindRun(RunId) ?? ((Plugin.Instance.Client.Run?.Id == RunId) ? Plugin.Instance.Client.Run : null);
		if (runState != null && runState.ArenaId != ArenaId)
		{
			runState = null;
		}
		float value = Plugin.Instance.EffectsIntensity.Value;
		long num;
		if (runState == null)
		{
			num = 0L;
		}
		else
		{
			num = (((bool)ZNet.instance && ZNet.instance.IsServer()) ? runState.PortalClockMs : PortalWaves.PredictClock(runState, Plugin.Instance.Client.ServerNow));
		}
		EnemyRecord enemyRecord = ((runState == null || value <= 0f) ? null : PortalWaves.ActiveGroup(runState, num));
		int num2 = enemyRecord?.PortalIndex ?? (-1);
		if (num2 != ActivePortal)
		{
			if (ActivePortal >= 0)
			{
				ParticleSystem[] array = particles[ActivePortal];
				for (int i = 0; i < array.Length; i++)
				{
					array[i].Stop(withChildren: false, ParticleSystemStopBehavior.StopEmittingAndClear);
				}
				effects[ActivePortal].SetActive(value: false);
				surfaces[ActivePortal].SetPropertyBlock(null);
			}
			ActivePortal = num2;
			if (num2 >= 0)
			{
				effects[num2].SetActive(value: true);
				ParticleSystem[] array = particles[num2];
				for (int i = 0; i < array.Length; i++)
				{
					array[i].Play(withChildren: false);
				}
			}
		}
		if (num2 >= 0)
		{
			float num3 = (float)(num - enemyRecord.PortalOpensAtMs) / 1000f;
			float num4 = Mathf.Lerp(0.2f, 1f, Mathf.Clamp01(num3 / 2f));
			float num5 = Mathf.Clamp01(((float)PortalWaves.Duration(enemyRecord) / 1000f - num3) / 0.65f);
			float num6 = 0.9f + 0.1f * Mathf.Sin(num3 * 8f);
			float num7 = num4 * num5 * num6 * value;
			lights[num2].intensity = 3.2f * num7;
			surfaceColour.SetColor("_Color", Color.Lerp(Color.black, new Color(0.13f, 0.012f, 0.22f, 1f), Mathf.Clamp01(num7)));
			surfaces[num2].SetPropertyBlock(surfaceColour);
			for (int j = 0; j < particles[num2].Length; j++)
			{
				ParticleSystem.EmissionModule emission = particles[num2][j].emission;
				emission.rateOverTimeMultiplier = emissionRates[num2][j] * num4 * num5 * value;
			}
		}
	}
}
