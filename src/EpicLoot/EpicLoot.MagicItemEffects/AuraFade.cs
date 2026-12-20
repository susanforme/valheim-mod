using UnityEngine;

namespace EpicLoot.MagicItemEffects;

public class AuraFade : MonoBehaviour
{
	private const float LightFadeSeconds = 0.5f;

	private Light[] _lights;

	private float[] _intensities;

	private float _started;

	public void Begin(float duration)
	{
		_started = Time.time;
		_lights = GetComponentsInChildren<Light>();
		_intensities = new float[_lights.Length];
		for (int i = 0; i < _lights.Length; i++)
		{
			_intensities[i] = _lights[i].intensity;
		}
		ParticleSystem[] componentsInChildren = GetComponentsInChildren<ParticleSystem>();
		foreach (ParticleSystem particleSystem in componentsInChildren)
		{
			particleSystem.Stop(withChildren: false, (!(WeaponAuraKit.MaxLifetime(particleSystem) > duration)) ? ParticleSystemStopBehavior.StopEmitting : ParticleSystemStopBehavior.StopEmittingAndClear);
		}
		Object.Destroy(gameObject, duration);
	}

	private void Update()
	{
		if (_lights == null)
		{
			return;
		}
		float num = Mathf.Clamp01(1f - (Time.time - _started) / 0.5f);
		for (int i = 0; i < _lights.Length; i++)
		{
			if (_lights[i] != null)
			{
				_lights[i].intensity = _intensities[i] * num;
			}
		}
	}
}
