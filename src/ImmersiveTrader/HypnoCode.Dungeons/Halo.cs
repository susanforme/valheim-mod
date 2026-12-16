using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace HypnoCode.Dungeons;

internal sealed class Halo : MonoBehaviour
{
	private static Texture2D texture;

	private Light lamp;

	private float phase;

	internal static void Make(Transform root, Vector3 position, Dictionary<string, string> info)
	{
		GameObject gameObject = new GameObject("Halo");
		gameObject.transform.SetParent(root, worldPositionStays: false);
		gameObject.transform.localPosition = position;
		Halo halo = gameObject.AddComponent<Halo>();
		halo.phase = Random.value * 6f;
		Color color = new Color(0.96f, 0.86f, 0.6f);
		string[] array = Info.Str(info, "col").Split('|');
		CultureInfo invariantCulture = CultureInfo.InvariantCulture;
		if (array.Length == 3 && float.TryParse(array[0], NumberStyles.Float, invariantCulture, out var result) && float.TryParse(array[1], NumberStyles.Float, invariantCulture, out var result2) && float.TryParse(array[2], NumberStyles.Float, invariantCulture, out var result3))
		{
			color = new Color(result, result2, result3);
		}
		float num = Info.Num(info, "size", 6f);
		if (texture == null)
		{
			texture = new Texture2D(64, 64, TextureFormat.RGBA32, mipChain: false)
			{
				wrapMode = TextureWrapMode.Clamp
			};
			for (int i = 0; i < 64; i++)
			{
				for (int j = 0; j < 64; j++)
				{
					float num2 = Mathf.Clamp01(new Vector2(((float)j - 31.5f) / 32f, ((float)i - 31.5f) / 32f).magnitude);
					float a = Mathf.Pow(1f - num2, 2.2f);
					texture.SetPixel(j, i, new Color(1f, 1f, 1f, a));
				}
			}
			texture.Apply();
		}
		ParticleSystem particleSystem = gameObject.AddComponent<ParticleSystem>();
		particleSystem.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);
		ParticleSystem.MainModule main = particleSystem.main;
		main.loop = false;
		main.playOnAwake = false;
		main.duration = 1f;
		main.startLifetime = 100000f;
		main.startSpeed = 0f;
		main.startSize = num;
		main.startColor = new Color(color.r, color.g, color.b, 0.7f);
		main.simulationSpace = ParticleSystemSimulationSpace.Local;
		main.maxParticles = 1;
		ParticleSystem.EmissionModule emission = particleSystem.emission;
		emission.rateOverTime = 0f;
		emission.SetBursts(new ParticleSystem.Burst[1]
		{
			new ParticleSystem.Burst(0f, 1)
		});
		ParticleSystem.ShapeModule shape = particleSystem.shape;
		shape.enabled = false;
		ParticleSystemRenderer component = gameObject.GetComponent<ParticleSystemRenderer>();
		component.renderMode = ParticleSystemRenderMode.Billboard;
		Shader shader = Shader.Find("Legacy Shaders/Particles/Additive") ?? Shader.Find("Sprites/Default");
		if (shader != null)
		{
			component.material = new Material(shader)
			{
				mainTexture = texture
			};
		}
		particleSystem.Play();
		Light light = new GameObject("HaloLight").AddComponent<Light>();
		light.transform.SetParent(gameObject.transform, worldPositionStays: false);
		light.transform.localPosition = new Vector3(0f, 0f, -1.5f);
		light.type = LightType.Point;
		light.range = num * 3f;
		light.intensity = 2.2f;
		light.color = color;
		light.shadows = LightShadows.None;
		halo.lamp = light;
	}

	private void Update()
	{
		if (lamp != null)
		{
			lamp.intensity = 1.8f + 0.7f * (0.5f + 0.5f * Mathf.Sin(Time.time * 1.2f + phase));
		}
	}
}
