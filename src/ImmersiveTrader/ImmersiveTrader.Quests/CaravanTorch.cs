using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ImmersiveTrader.Quests;

internal sealed class CaravanTorch : MonoBehaviour
{
	internal static readonly List<CaravanTorch> All = new List<CaravanTorch>();

	internal bool Flickering;

	private Light[] lights;

	private float[] baseIntensity;

	private ParticleSystemForceField[] fields;

	private ParticleSystem[] flames;

	private float next;

	private bool shaken;

	private bool lit = true;

	internal static void Flicker(bool on)
	{
		foreach (CaravanTorch item in All)
		{
			if ((bool)item)
			{
				item.Flickering = on;
			}
		}
	}

	private void Awake()
	{
		All.Add(this);
	}

	private void OnDestroy()
	{
		All.Remove(this);
	}

	private IEnumerator Start()
	{
		lights = GetComponentsInChildren<Light>(includeInactive: true);
		baseIntensity = lights.Select((Light l) => l.intensity).ToArray();
		fields = GetComponentsInChildren<ParticleSystemForceField>(includeInactive: true);
		flames = GetComponentsInChildren<ParticleSystem>(includeInactive: true);
		yield return new WaitForSeconds(0.6f);
		Renderer[] array = (from r in GetComponentsInChildren<Renderer>()
			where !(r is ParticleSystemRenderer) && !(r is TrailRenderer) && !(r is LineRenderer)
			select r).ToArray();
		if (array.Length != 0 && !(ZoneSystem.instance == null))
		{
			Bounds bounds = array[0].bounds;
			Renderer[] array2 = array;
			foreach (Renderer renderer in array2)
			{
				bounds.Encapsulate(renderer.bounds);
			}
			float num2 = ZoneSystem.instance.GetGroundHeight(new Vector3(transform.position.x, 0f, transform.position.z)) - bounds.min.y;
			if (Mathf.Abs(num2) > 0.03f && Mathf.Abs(num2) < 3f)
			{
				transform.position += Vector3.up * num2;
			}
		}
	}

	private void Set(bool on)
	{
		lit = on;
		for (int i = 0; i < lights.Length; i++)
		{
			if ((bool)lights[i])
			{
				LightFlicker component = lights[i].GetComponent<LightFlicker>();
				if ((bool)component)
				{
					component.enabled = on;
				}
				lights[i].intensity = (on ? baseIntensity[i] : 0f);
			}
		}
		ParticleSystemForceField[] array = fields;
		foreach (ParticleSystemForceField particleSystemForceField in array)
		{
			if ((bool)particleSystemForceField)
			{
				particleSystemForceField.enabled = on;
			}
		}
		ParticleSystem[] array2 = flames;
		foreach (ParticleSystem particleSystem in array2)
		{
			if ((bool)particleSystem)
			{
				ParticleSystem.EmissionModule emission = particleSystem.emission;
				emission.enabled = on;
			}
		}
	}

	private void Update()
	{
		if (lights == null)
		{
			return;
		}
		if (Flickering)
		{
			if (!(Time.time < next))
			{
				next = Time.time + Random.Range(0.35f, 0.9f);
				shaken = true;
				Set(!lit);
			}
		}
		else if (shaken)
		{
			shaken = false;
			Set(on: true);
		}
	}
}
