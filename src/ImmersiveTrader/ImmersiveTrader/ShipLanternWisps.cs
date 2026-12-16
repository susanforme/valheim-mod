using System.Collections.Generic;
using Jotunn.Managers;
using UnityEngine;

namespace ImmersiveTrader;

internal sealed class ShipLanternWisps : MonoBehaviour
{
	private sealed class Wisp
	{
		internal Transform Body;

		internal Vector3 Velocity;

		internal float Time;
	}

	private readonly List<Wisp> _wisps = new List<Wisp>();

	private Vector3 _centre;

	private const float Acceleration = 1.5f;

	private const float NoiseDistance = 0.4f;

	private const float NoiseYScale = 0.2f;

	private const float NoiseSpeed = 0.5f;

	private const float Friction = 0.03f;

	private const float MaxSpeed = 40f;

	internal static void Attach(Transform parent, int count, float mistRadius)
	{
		GameObject gameObject = ((PrefabManager.Instance != null) ? PrefabManager.Instance.GetPrefab("LuredWisp") : null);
		Transform transform = ((gameObject != null) ? gameObject.transform.Find("demister_ball") : null);
		Transform transform2 = ((gameObject != null) ? gameObject.transform.Find("effects") : null);
		if (transform == null && transform2 == null)
		{
			Plugin.Log.LogWarning("Lantern wisps: the game's wisp (LuredWisp) was not found.");
			return;
		}
		ShipLanternWisps shipLanternWisps = parent.gameObject.AddComponent<ShipLanternWisps>();
		shipLanternWisps._centre = new Vector3(0f, 0.2f, 0.12f);
		GameObject gameObject2 = ((PrefabManager.Instance != null) ? PrefabManager.Instance.GetPrefab("piece_wisplure") : null);
		Transform transform3 = ((gameObject2 != null) ? gameObject2.transform.Find("WispsNearby/Particle System Force Field") : null);
		if (transform3 != null)
		{
			GameObject gameObject3 = Object.Instantiate(transform3.gameObject, parent, worldPositionStays: false);
			gameObject3.name = "IT_Demister";
			gameObject3.transform.localPosition = shipLanternWisps._centre;
			gameObject3.transform.localRotation = Quaternion.identity;
			ParticleSystemForceField component = gameObject3.GetComponent<ParticleSystemForceField>();
			if (component != null)
			{
				component.endRange = mistRadius;
				component.startRange = Mathf.Min(component.startRange, mistRadius * 0.25f);
			}
		}
		else
		{
			Plugin.Log.LogWarning("Lantern wisps: the Demister of the wisp lure was not found: the mist stays.");
		}
		for (int i = 0; i < count; i++)
		{
			Transform transform4 = new GameObject("IT_Wisp").transform;
			transform4.SetParent(parent, worldPositionStays: false);
			if (transform != null)
			{
				Object.Instantiate(transform.gameObject, transform4, worldPositionStays: false);
			}
			if (transform2 != null)
			{
				Object.Instantiate(transform2.gameObject, transform4, worldPositionStays: false);
			}
			Collider[] componentsInChildren = transform4.GetComponentsInChildren<Collider>(includeInactive: true);
			for (int j = 0; j < componentsInChildren.Length; j++)
			{
				Object.Destroy(componentsInChildren[j]);
			}
			MonoBehaviour[] componentsInChildren2 = transform4.GetComponentsInChildren<MonoBehaviour>(includeInactive: true);
			for (int j = 0; j < componentsInChildren2.Length; j++)
			{
				Object.Destroy(componentsInChildren2[j]);
			}
			ParticleSystem[] componentsInChildren3 = transform4.GetComponentsInChildren<ParticleSystem>(includeInactive: true);
			for (int j = 0; j < componentsInChildren3.Length; j++)
			{
				ParticleSystem.MainModule main = componentsInChildren3[j].main;
				main.simulationSpace = ParticleSystemSimulationSpace.Local;
			}
			Light[] componentsInChildren4 = transform4.GetComponentsInChildren<Light>(includeInactive: true);
			foreach (Light obj in componentsInChildren4)
			{
				obj.range = Mathf.Min(obj.range, 2.5f);
				obj.shadows = LightShadows.None;
			}
			Wisp item = new Wisp
			{
				Body = transform4,
				Time = Random.Range(0f, 1000f),
				Velocity = Vector3.zero
			};
			transform4.localPosition = shipLanternWisps._centre + Random.insideUnitSphere * 0.3f;
			shipLanternWisps._wisps.Add(item);
		}
	}

	private void Update()
	{
		float num = Mathf.Min(Time.deltaTime, 0.1f);
		float num2 = 1f - Mathf.Pow(0.97f, num / 0.02f);
		foreach (Wisp wisp in _wisps)
		{
			wisp.Time += num;
			float num3 = wisp.Time * 0.5f;
			Vector3 normalized = (_centre + new Vector3(Mathf.Sin(num3 * 4f), Mathf.Sin(num3 * 2f) * 0.2f, Mathf.Cos(num3 * 5f)) * 0.4f - wisp.Body.localPosition).normalized;
			wisp.Velocity += normalized * 1.5f * num;
			if (wisp.Velocity.magnitude > 40f)
			{
				wisp.Velocity = wisp.Velocity.normalized * 40f;
			}
			wisp.Velocity -= wisp.Velocity * num2;
			wisp.Body.localPosition += wisp.Velocity * num;
		}
	}
}
