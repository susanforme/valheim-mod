using UnityEngine;

namespace ImmersiveTrader.Components;

public sealed class MietegGlow : MonoBehaviour
{
	private static readonly Color Blue = new Color(0.35f, 0.62f, 1f);

	private Light? _aura;

	private Light? _core;

	private float _phase;

	private void Start()
	{
		if (MultiplayerNetwork.IsDedicatedServer)
		{
			enabled = false;
			return;
		}
		_aura = CreateLight("ImmersiveTrader_MietegAura", new Vector3(0f, 1.6f, 0f), 30f, 5f);
		_core = CreateLight("ImmersiveTrader_MietegCore", new Vector3(0f, 1.3f, 0.2f), 7f, 9f);
		_phase = Random.Range(0f, 6.28f);
	}

	private Light CreateLight(string name, Vector3 local, float range, float intensity)
	{
		GameObject gameObject = new GameObject(name);
		gameObject.transform.SetParent(transform, worldPositionStays: false);
		gameObject.transform.localPosition = local;
		Light light = gameObject.AddComponent<Light>();
		light.type = LightType.Point;
		light.color = Blue;
		light.range = range;
		light.intensity = intensity;
		light.shadows = LightShadows.None;
		light.renderMode = LightRenderMode.ForcePixel;
		return light;
	}

	private void Update()
	{
		float num = Time.time * 1.6f + _phase;
		if (_aura != null)
		{
			_aura.intensity = 4.5f + Mathf.Sin(num) * 1.5f;
		}
		if (_core != null)
		{
			_core.intensity = 8f + Mathf.Sin(num * 2.3f) * 2f;
		}
	}
}
