using UnityEngine;

namespace ImmersiveTrader.Quests.Wyrm;

internal sealed class Boil : MonoBehaviour
{
	private ParticleSystem[] systems;

	private static Material material;

	internal static Boil Create(Vector3 center, float level)
	{
		GameObject gameObject = new GameObject("IT Boil");
		center.y = level;
		gameObject.transform.position = center;
		Boil boil = gameObject.AddComponent<Boil>();
		boil.Build();
		return boil;
	}

	private static Material Sprite()
	{
		if ((bool)material)
		{
			return material;
		}
		Texture2D texture2D = new Texture2D(32, 32, TextureFormat.RGBA32, mipChain: false)
		{
			wrapMode = TextureWrapMode.Clamp
		};
		for (int i = 0; i < 32; i++)
		{
			for (int j = 0; j < 32; j++)
			{
				float num = Vector2.Distance(new Vector2(j, i), new Vector2(15.5f, 15.5f)) / 15.5f;
				float num2 = Mathf.Clamp01(1f - num);
				num2 = num2 * num2 * (3f - 2f * num2);
				texture2D.SetPixel(j, i, new Color(1f, 1f, 1f, num2));
			}
		}
		texture2D.Apply();
		material = new Material(Shader.Find("Sprites/Default") ?? Shader.Find("Particles/Standard Unlit"))
		{
			name = "IT boil",
			mainTexture = texture2D,
			renderQueue = 3200
		};
		return material;
	}

	private ParticleSystem Make(string name, float rate, float lifetime, float size, float speed, float gravity, float alpha, float radius, float lift)
	{
		GameObject gameObject = new GameObject(name);
		gameObject.transform.SetParent(transform, worldPositionStays: false);
		gameObject.transform.localPosition = new Vector3(0f, lift, 0f);
		gameObject.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
		ParticleSystem particleSystem = gameObject.AddComponent<ParticleSystem>();
		ParticleSystem.MainModule main = particleSystem.main;
		main.loop = true;
		main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime * 0.7f, lifetime * 1.2f);
		main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.6f, speed * 1.4f);
		main.startSize = new ParticleSystem.MinMaxCurve(size * 0.5f, size * 1.4f);
		main.startColor = new Color(0.92f, 0.97f, 1f, alpha);
		main.gravityModifier = gravity;
		main.simulationSpace = ParticleSystemSimulationSpace.World;
		main.maxParticles = 4000;
		ParticleSystem.EmissionModule emission = particleSystem.emission;
		emission.rateOverTime = rate;
		ParticleSystem.ShapeModule shape = particleSystem.shape;
		shape.enabled = true;
		shape.shapeType = ParticleSystemShapeType.Circle;
		shape.radius = radius;
		shape.radiusThickness = 1f;
		ParticleSystem.ColorOverLifetimeModule colorOverLifetime = particleSystem.colorOverLifetime;
		colorOverLifetime.enabled = true;
		Gradient gradient = new Gradient();
		gradient.SetKeys(new GradientColorKey[2]
		{
			new GradientColorKey(Color.white, 0f),
			new GradientColorKey(Color.white, 1f)
		}, new GradientAlphaKey[3]
		{
			new GradientAlphaKey(0f, 0f),
			new GradientAlphaKey(1f, 0.15f),
			new GradientAlphaKey(0f, 1f)
		});
		colorOverLifetime.color = gradient;
		ParticleSystemRenderer component = gameObject.GetComponent<ParticleSystemRenderer>();
		component.material = Sprite();
		component.renderMode = ParticleSystemRenderMode.Billboard;
		component.sortingOrder = 5;
		return particleSystem;
	}

	private void Build()
	{
		systems = new ParticleSystem[6]
		{
			Make("bubbles", 600f, 1.2f, 0.7f, 1.8f, -0.25f, 0.9f, 5.2f, 0.05f),
			Make("foam", 260f, 1.4f, 1.1f, 2.4f, 0.2f, 0.8f, 4.6f, 0.15f),
			Make("spray", 520f, 1.9f, 0.22f, 11.5f, 1.5f, 0.95f, 4.6f, 0.1f),
			Make("jets", 45f, 2.3f, 2.2f, 13f, 1.2f, 0.75f, 1.6f, 0.1f),
			Make("column", 50f, 3.8f, 3.4f, 4.6f, -0.02f, 0.34f, 2.6f, 0.4f),
			Make("mist", 70f, 4.6f, 5.5f, 1.6f, 0f, 0.3f, 5f, 0.5f)
		};
	}

	internal void Stop()
	{
		ParticleSystem[] array = systems;
		foreach (ParticleSystem particleSystem in array)
		{
			if ((bool)particleSystem)
			{
				ParticleSystem.EmissionModule emission = particleSystem.emission;
				emission.enabled = false;
			}
		}
		Object.Destroy(gameObject, 3.5f);
	}
}
