using System;
using System.Collections.Generic;
using UnityEngine;

namespace HypnoCode.Dungeons;

public sealed class RuneKeyEffects : MonoBehaviour
{
	internal const string Flag = "td_runekey";

	private static readonly Color[][] Flames = new Color[3][]
	{
		new Color[3]
		{
			new Color(1f, 0.85f, 0.6f),
			new Color(1f, 0.18f, 0.08f),
			new Color(0.55f, 0.02f, 0.02f)
		},
		new Color[3]
		{
			new Color(0.95f, 0.8f, 1f),
			new Color(0.7f, 0.2f, 1f),
			new Color(0.3f, 0.02f, 0.65f)
		},
		new Color[3]
		{
			new Color(0.85f, 0.95f, 1f),
			new Color(0.2f, 0.45f, 1f),
			new Color(0f, 0.15f, 0.85f)
		}
	};

	private readonly List<Transform> anchors = new List<Transform>();

	private Light lamp;

	private Vector3 centre;

	private float radius = 0.2f;

	private void Start()
	{
		ZNetView component = GetComponent<ZNetView>();
		if (component == null || !component.IsValid() || component.GetZDO().GetInt("td_runekey") != 1)
		{
			UnityEngine.Object.Destroy(this);
			return;
		}
		ItemDrop component2 = GetComponent<ItemDrop>();
		if (component2 != null)
		{
			component2.m_autoPickup = true;
		}
		MeshRenderer[] componentsInChildren = GetComponentsInChildren<MeshRenderer>(includeInactive: true);
		if (componentsInChildren.Length != 0)
		{
			Bounds bounds = componentsInChildren[0].bounds;
			MeshRenderer[] array = componentsInChildren;
			foreach (MeshRenderer meshRenderer in array)
			{
				bounds.Encapsulate(meshRenderer.bounds);
			}
			centre = base.transform.InverseTransformPoint(bounds.center);
			radius = Mathf.Max(0.12f, Mathf.Max(bounds.extents.x, bounds.extents.y, bounds.extents.z) + 0.04f);
		}
		Color[][] flames = Flames;
		foreach (Color[] array2 in flames)
		{
			Transform transform = new GameObject("TD key flame").transform;
			ParticleSystem particleSystem = HandFlames.Layer("fx_fenring_frost_hand", "flameball_flipbook_gradient", transform);
			if (particleSystem != null)
			{
				HandFlames.Setup(particleSystem, 0.2f, 0.4f, 0.65f, 24f, 0.03f, 0.35f, local: true, HandFlames.Ramp(0f, array2[0], 0.9f, 0.18f, array2[1], 0.8f, 1f, array2[2], 0f), 0f, 0.1f, 0.3f, new AnimationCurve(new Keyframe(0f, 0.55f), new Keyframe(0.25f, 1f), new Keyframe(1f, 0.15f)));
			}
			anchors.Add(transform);
		}
		lamp = new GameObject("TD key light").AddComponent<Light>();
		lamp.transform.SetParent(base.transform, worldPositionStays: false);
		lamp.transform.localPosition = centre;
		lamp.type = LightType.Point;
		lamp.range = 7f;
		lamp.intensity = 1.5f;
		lamp.shadows = LightShadows.None;
		Place();
	}

	private void Place()
	{
		float time = Time.time;
		Vector3 vector = transform.TransformPoint(centre);
		for (int i = 0; i < anchors.Count; i++)
		{
			float num = time * 2.2f + (float)i * MathF.PI * 2f / (float)anchors.Count;
			anchors[i].position = vector + new Vector3(Mathf.Cos(num) * radius, Mathf.Sin(num * 1.3f + (float)i) * radius * 0.35f, Mathf.Sin(num) * radius);
		}
	}

	private void LateUpdate()
	{
		if (anchors.Count != 0)
		{
			Place();
			float num = Time.time * 0.5f;
			int num2 = Mathf.FloorToInt(num) % Flames.Length;
			lamp.color = Color.Lerp(Flames[num2][1], Flames[(num2 + 1) % Flames.Length][1], Mathf.SmoothStep(0f, 1f, num - Mathf.Floor(num)));
			lamp.intensity = 1.5f + 0.15f * Mathf.Sin(Time.time * 5f);
		}
	}

	private void OnDestroy()
	{
		foreach (Transform anchor in anchors)
		{
			if (anchor != null)
			{
				UnityEngine.Object.Destroy(anchor.gameObject);
			}
		}
	}
}
