using UnityEngine;

namespace EpicLoot.MagicItemEffects;

public class LightPulse : MonoBehaviour
{
	public float Seconds = 0.3f;

	private Light _light;

	private float _intensity;

	private float _started;

	private void Awake()
	{
		_light = GetComponent<Light>();
		_intensity = ((_light != null) ? _light.intensity : 0f);
		_started = Time.time;
	}

	private void Update()
	{
		if (!(_light == null))
		{
			float num = Mathf.Clamp01(1f - (Time.time - _started) / Mathf.Max(0.01f, Seconds));
			_light.intensity = _intensity * num;
			_light.enabled = num > 0f;
		}
	}
}
