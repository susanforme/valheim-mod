using System;
using UnityEngine;

namespace DreadRifts.Runtime;

internal sealed class RiftLootFlight : MonoBehaviour
{
	private static int active;
	private bool counted;
	private Vector3 from;
	private Vector3 to;
	private float born;
	private LineRenderer trail;
	private Material material;
	internal static void Show(Vector3 from, Vector3 to)
	{
		if (active < 12)
		{
			RiftLootFlight riftLootFlight = new GameObject("DreadRifts collected loot").AddComponent<RiftLootFlight>();
			riftLootFlight.counted = true;
			active++;
			riftLootFlight.from = from;
			riftLootFlight.to = to + Vector3.up;
			riftLootFlight.born = Time.time;
			Shader shader = Shader.Find("Sprites/Default");
			if (!shader)
			{
				UnityEngine.Object.Destroy(riftLootFlight.gameObject);
				return;
			}
			riftLootFlight.material = new Material(shader);
			riftLootFlight.trail = riftLootFlight.gameObject.AddComponent<LineRenderer>();
			riftLootFlight.trail.sharedMaterial = riftLootFlight.material;
			riftLootFlight.trail.useWorldSpace = true;
			riftLootFlight.trail.positionCount = 10;
			riftLootFlight.trail.startWidth = 0.11f;
			riftLootFlight.trail.endWidth = 0.025f;
			riftLootFlight.trail.startColor = new Color(1f, 0.77f, 0.3f);
			riftLootFlight.trail.endColor = new Color(0.65f, 0.3f, 1f, 0f);
		}
	}

	private Vector3 At(float t)
	{
		return Vector3.Lerp(from, to, t) + Vector3.up * (Mathf.Sin(t * (float)Math.PI) * 2.5f);
	}

	private void Update()
	{
		float num = (Time.time - born) / 1.15f;
		if (num >= 1f)
		{
			UnityEngine.Object.Destroy(gameObject);
		}
		else if ((bool)trail)
		{
			for (int i = 0; i < trail.positionCount; i++)
			{
				trail.SetPosition(i, At(Mathf.Clamp01(num - (float)i * 0.016f)));
			}
		}
	}

	private void OnDestroy()
	{
		if (counted)
		{
			active--;
		}
		if ((bool)material)
		{
			UnityEngine.Object.Destroy(material);
		}
	}
}
