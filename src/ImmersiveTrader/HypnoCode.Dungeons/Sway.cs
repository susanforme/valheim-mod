using UnityEngine;

namespace HypnoCode.Dungeons;

public sealed class Sway : MonoBehaviour
{
	internal float Amplitude = 5f;

	internal float Period = 4f;

	private Quaternion rest;

	private float phase;

	private void Start()
	{
		rest = transform.localRotation;
		phase = Random.value * 6.28f;
		Period *= Random.Range(0.8f, 1.3f);
	}

	private void Update()
	{
		float num = Time.time * 6.28f / Period + phase;
		transform.localRotation = rest * Quaternion.Euler(Amplitude * Mathf.Sin(num), 0f, Amplitude * 0.7f * Mathf.Cos(num * 0.8f));
	}
}
