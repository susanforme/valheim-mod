using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace HypnoCode.Dungeons;

internal static class FxKit
{
	internal static void Try(string who, string what, Action build)
	{
		try
		{
			build();
		}
		catch (Exception ex)
		{
			Host.Log.LogWarning("ScrollFx " + who + " / " + what + ": " + ex);
		}
	}

	internal static Gradient Soft(Color c, float alpha)
	{
		Gradient gradient = new Gradient();
		gradient.SetKeys(new GradientColorKey[2]
		{
			new GradientColorKey(c, 0f),
			new GradientColorKey(c, 1f)
		}, new GradientAlphaKey[3]
		{
			new GradientAlphaKey(alpha, 0f),
			new GradientAlphaKey(alpha * 0.6f, 0.45f),
			new GradientAlphaKey(0f, 1f)
		});
		return gradient;
	}

	internal static Material Ribbons()
	{
		return WeaponKit.Trail() ?? WeaponKit.Disc();
	}

	internal static Material SoftRibbons()
	{
		return WeaponKit.Disc() ?? WeaponKit.Trail();
	}

	internal static TrailRenderer Trail(Transform at, Material material, Gradient colour, float seconds, float width, bool guard = true)
	{
		if (material == null)
		{
			throw new InvalidOperationException("the game's ribbon material was not found");
		}
		TrailRenderer trailRenderer = at.gameObject.AddComponent<TrailRenderer>();
		trailRenderer.sharedMaterial = material;
		trailRenderer.time = seconds;
		trailRenderer.minVertexDistance = 0.02f;
		trailRenderer.startWidth = width;
		trailRenderer.endWidth = 0f;
		trailRenderer.colorGradient = colour;
		trailRenderer.numCapVertices = 2;
		trailRenderer.numCornerVertices = 2;
		trailRenderer.alignment = LineAlignment.View;
		trailRenderer.textureMode = LineTextureMode.Stretch;
		trailRenderer.shadowCastingMode = ShadowCastingMode.Off;
		trailRenderer.receiveShadows = false;
		trailRenderer.emitting = true;
		trailRenderer.autodestruct = false;
		if (guard)
		{
			at.gameObject.AddComponent<TrailGuard>().Trail = trailRenderer;
		}
		return trailRenderer;
	}

	internal static Transform Pivot(Transform parent, Vector3 at, float tiltDegrees, float radPerSecond)
	{
		GameObject gameObject = new GameObject("TD tilt");
		gameObject.transform.SetParent(parent, worldPositionStays: false);
		gameObject.transform.localPosition = at;
		gameObject.transform.localRotation = Quaternion.Euler(tiltDegrees, 0f, 0f);
		GameObject gameObject2 = new GameObject("TD pivot");
		gameObject2.transform.SetParent(gameObject.transform, worldPositionStays: false);
		gameObject2.AddComponent<Spinner>().DegPerSecond = radPerSecond * 57.29578f;
		return gameObject2.transform;
	}

	internal static Transform Lag(Transform parent, float tau)
	{
		GameObject gameObject = new GameObject("TD lag");
		gameObject.transform.SetParent(parent, worldPositionStays: false);
		SoftFollow softFollow = gameObject.AddComponent<SoftFollow>();
		softFollow.Target = parent;
		softFollow.Tau = tau;
		return gameObject.transform;
	}

	internal static void Wirek(Transform parent, Material material, Gradient colour, int count, float radius, float height, float radPerSecond, float seconds, float width, float tiltDegrees, float bob)
	{
		Gradient[] array = new Gradient[Mathf.Max(1, count)];
		for (int i = 0; i < array.Length; i++)
		{
			array[i] = colour;
		}
		Wirek(parent, material, array, radius, height, radPerSecond, seconds, width, tiltDegrees, bob);
	}

	internal static void Wirek(Transform parent, Material material, Gradient[] colours, float radius, float height, float radPerSecond, float seconds, float width, float tiltDegrees, float bob)
	{
		Transform parent2 = Pivot(parent, new Vector3(0f, height, 0f), tiltDegrees, radPerSecond);
		int num = colours.Length;
		for (int i = 0; i < num; i++)
		{
			GameObject gameObject = new GameObject("TD ribbon " + i);
			gameObject.transform.SetParent(parent2, worldPositionStays: false);
			gameObject.transform.localPosition = Quaternion.Euler(0f, 360f * (float)i / (float)Mathf.Max(1, num), 0f) * new Vector3(radius, 0f, 0f);
			Trail(gameObject.transform, material, colours[i], seconds, width);
			if (bob > 0f)
			{
				Bob bob2 = gameObject.AddComponent<Bob>();
				bob2.Base = gameObject.transform.localPosition;
				bob2.Amp = bob;
				bob2.Freq = 2.3f + 0.45f * (float)i;
				bob2.Phase = (float)i * 2.1f;
			}
		}
	}
}
