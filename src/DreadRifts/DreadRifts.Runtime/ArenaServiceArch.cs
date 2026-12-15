using System;
using System.Collections.Generic;
using DreadRifts.Core;
using Jotunn.Managers;
using UnityEngine;
using UnityEngine.Rendering;

namespace DreadRifts.Runtime;

internal sealed class ArenaServiceArch : MonoBehaviour, Hoverable, Interactable
{
	public string Action;
	private ArenaRuntime arena;
	private GameObject glowRoot;
	private GameObject iconRoot;
	private LineRenderer[] iconLines;
	private float nextVisualUpdate;
	private ArenaServiceCaption caption;
	private Light lamp;
	private Material strokes;
	private Material veilMaterial;
	private Texture2D veilTexture;
	private Mesh veilMesh;
	private Color tint;
	private string label;
	private string prompt;
	private bool available;
	private float nextUpdate;
	private const float VeilTop = 5.8f;
	private const float CaptionHeight = 2.7f;
	private const float IconHeight = 3.7f;
	private static readonly int[] openings = new int[5] { 0, 1, 3, 2, 4 };
	internal static ArenaServiceArch[] Create(ArenaRuntime arena)
	{
		ArenaServiceArch[] array = new ArenaServiceArch[5];
		string[] array2 = new string[5] { "upgrades", "repair", "heal", "bank", "shop" };
		Color[] array3 = new Color[5]
		{
			new Color(0.2f, 1f, 0.43f),
			new Color(1f, 0.65f, 0.12f),
			new Color(1f, 0.12f, 0.16f),
			new Color(0.62f, 0.4f, 1f),
			new Color(0.15f, 0.78f, 1f)
		};
		for (int i = 0; i < array.Length; i++)
		{
			float f = (33.75f - (float)openings[i] * 22.5f) * ((float)Math.PI / 180f);
			Vector3 vector = new Vector3(Mathf.Sin(f), 0f, 0f - Mathf.Cos(f));
			GameObject gameObject = new GameObject("DreadRifts service arch " + array2[i]);
			gameObject.transform.SetParent(arena.Geometry.Root.transform, worldPositionStays: false);
			gameObject.transform.position = arena.Geometry.GroundOrigin + vector * 29.9f;
			gameObject.transform.rotation = Quaternion.LookRotation(-vector, Vector3.up);
			gameObject.layer = LayerMask.NameToLayer("piece");
			BoxCollider boxCollider = gameObject.AddComponent<BoxCollider>();
			boxCollider.center = new Vector3(0f, 1.5f, 0.35f);
			boxCollider.size = new Vector3(4.6f, 3f, 0.16f);
			Rigidbody rigidbody = gameObject.AddComponent<Rigidbody>();
			rigidbody.isKinematic = true;
			rigidbody.useGravity = false;
			ArenaServiceArch arenaServiceArch = gameObject.AddComponent<ArenaServiceArch>();
			arenaServiceArch.arena = arena;
			arenaServiceArch.Action = array2[i];
			arenaServiceArch.tint = array3[i];
			arenaServiceArch.label = i switch
			{
				3 => "⟦dr_arch_warehouse⟧",
				2 => "⟦dr_arch_health⟧",
				1 => "⟦dr_arch_repair⟧",
				0 => "⟦dr_arch_upgrades⟧",
				_ => "⟦dr_shop⟧",
			};
			arenaServiceArch.prompt = i switch
			{
				2 => "⟦dr_arch_heal⟧",
				1 => "⟦dr_arch_fix⟧",
				0 => "⟦dr_arch_open⟧",
				_ => "⟦dr_arch_open⟧",
			};
			if (!GUIManager.IsHeadless())
			{
				arenaServiceArch.MakeVisual(i);
			}
			array[i] = arenaServiceArch;
		}
		return array;
	}

	private void MakeVisual(int service)
	{
		Shader shader = Shader.Find("Sprites/Default");
		if (!shader)
		{
			throw new InvalidOperationException("Missing transparent arch shader");
		}
		strokes = new Material(shader)
		{
			name = "DreadRifts service icon"
		};
		glowRoot = new GameObject("DreadRifts active arch magic");
		glowRoot.transform.SetParent(transform, worldPositionStays: false);
		MakeVeil(shader);
		MakeParticles();
		iconRoot = new GameObject("DreadRifts service symbol");
		iconRoot.transform.SetParent(transform, worldPositionStays: false);
		MakeIcon(service);
		iconLines = iconRoot.GetComponentsInChildren<LineRenderer>();
		caption = base.gameObject.AddComponent<ArenaServiceCaption>();
		caption.Anchor = new Vector3(0f, 2.7f, 0.45f);
		GameObject gameObject = new GameObject("DreadRifts arch glow");
		gameObject.transform.SetParent(glowRoot.transform, worldPositionStays: false);
		gameObject.transform.localPosition = new Vector3(0f, 2.7f, 1f);
		lamp = gameObject.AddComponent<Light>();
		lamp.color = tint;
		lamp.range = 6f;
		lamp.shadows = LightShadows.None;
		glowRoot.SetActive(value: false);
	}

	private void MakeVeil(Shader shader)
	{
		veilTexture = new Texture2D(64, 128, TextureFormat.RGBA32, mipChain: false)
		{
			wrapMode = TextureWrapMode.Repeat,
			filterMode = FilterMode.Bilinear
		};
		Color[] array = new Color[8192];
		for (int i = 0; i < 128; i++)
		{
			for (int j = 0; j < 64; j++)
			{
				float num = Mathf.PerlinNoise((float)j * 0.12f + Mathf.Sin((float)i * 0.09f), (float)i * 0.065f);
				float num2 = Mathf.Pow(Mathf.Clamp01(1f - Mathf.Abs(num - 0.5f) * 9f), 4f);
				array[i * 64 + j] = new Color(tint.r, tint.g, tint.b, 0.13f + num2 * 0.25f);
			}
		}
		veilTexture.SetPixels(array);
		veilTexture.Apply(updateMipmaps: false, makeNoLongerReadable: true);
		veilMaterial = new Material(shader)
		{
			mainTexture = veilTexture,
			color = Color.white
		};
		GameObject gameObject = new GameObject("DreadRifts arch-shaped veil");
		gameObject.transform.SetParent(glowRoot.transform, worldPositionStays: false);
		veilMesh = new Mesh
		{
			name = "DreadRifts full opening veil",
			vertices = new Vector3[4]
			{
				new Vector3(-3.6f, -2f, -0.09f),
				new Vector3(3.6f, -2f, -0.09f),
				new Vector3(-3.6f, 5.8f, -0.09f),
				new Vector3(3.6f, 5.8f, -0.09f)
			},
			uv = new Vector2[4]
			{
				Vector2.zero,
				Vector2.right,
				Vector2.up,
				Vector2.one
			},
			triangles = new int[6] { 0, 1, 2, 1, 3, 2 }
		};
		veilMesh.RecalculateBounds();
		gameObject.AddComponent<MeshFilter>().sharedMesh = veilMesh;
		MeshRenderer meshRenderer = gameObject.AddComponent<MeshRenderer>();
		meshRenderer.sharedMaterial = veilMaterial;
		meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
	}

	private void MakeParticles()
	{
		GameObject gameObject = new GameObject("DreadRifts arch sparks");
		gameObject.transform.SetParent(glowRoot.transform, worldPositionStays: false);
		gameObject.transform.localPosition = new Vector3(0f, 1.9f, 0.04f);
		ParticleSystem particleSystem = gameObject.AddComponent<ParticleSystem>();
		particleSystem.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);
		ParticleSystem.MainModule main = particleSystem.main;
		main.startColor = tint;
		main.startSize = 0.045f;
		main.startSpeed = 0.15f;
		main.startLifetime = 3f;
		main.maxParticles = 40;
		main.simulationSpace = ParticleSystemSimulationSpace.Local;
		ParticleSystem.ShapeModule shape = particleSystem.shape;
		shape.shapeType = ParticleSystemShapeType.Box;
		shape.scale = new Vector3(2.4f, 2.8f, 0.06f);
		ParticleSystem.VelocityOverLifetimeModule velocityOverLifetime = particleSystem.velocityOverLifetime;
		velocityOverLifetime.x = new ParticleSystem.MinMaxCurve(0f);
		velocityOverLifetime.y = new ParticleSystem.MinMaxCurve(0.3f);
		velocityOverLifetime.z = new ParticleSystem.MinMaxCurve(0f);
		velocityOverLifetime.enabled = true;
		ParticleSystem.EmissionModule emission = particleSystem.emission;
		emission.rateOverTime = 8f;
		ParticleSystemRenderer component = particleSystem.GetComponent<ParticleSystemRenderer>();
		component.sharedMaterial = strokes;
		component.shadowCastingMode = ShadowCastingMode.Off;
		particleSystem.Play();
	}

	private void MakeIcon(int service)
	{
		List<Vector3> list = new List<Vector3>();
		Vector3 vector = new Vector3(0f, 3.7f, 0.12f);
		switch (service)
		{
		case 4:
		{
			for (int j = 0; j < 32; j++)
			{
				list.Add(vector + new Vector3(Mathf.Cos((float)j * (float)Math.PI / 16f), Mathf.Sin((float)j * (float)Math.PI / 16f), 0f) * 0.4f);
			}
			Stroke(list.ToArray(), 0.06f, tint, loop: true);
			Stroke(new Vector3[2]
			{
				vector + new Vector3(0f, -0.2f, 0f),
				vector + new Vector3(0f, 0.2f, 0f)
			}, 0.075f, tint, loop: false);
			break;
		}
		case 2:
		{
			for (int i = 0; i < 48; i++)
			{
				float num = (float)i * (float)Math.PI * 2f / 48f;
				list.Add(vector + new Vector3(16f * Mathf.Pow(Mathf.Sin(num), 3f), 13f * Mathf.Cos(num) - 5f * Mathf.Cos(2f * num) - 2f * Mathf.Cos(3f * num) - Mathf.Cos(4f * num), 0f) * 0.027f);
			}
			Stroke(list.ToArray(), 0.06f, tint, loop: true);
			break;
		}
		case 3:
			Stroke(new Vector3[4]
			{
				vector + new Vector3(-0.42f, -0.3f, 0f),
				vector + new Vector3(-0.42f, 0.25f, 0f),
				vector + new Vector3(0.42f, 0.25f, 0f),
				vector + new Vector3(0.42f, -0.3f, 0f)
			}, 0.065f, tint, loop: true);
			Stroke(new Vector3[2]
			{
				vector + new Vector3(-0.42f, 0.04f, 0f),
				vector + new Vector3(0.42f, 0.04f, 0f)
			}, 0.045f, tint, loop: false);
			Stroke(new Vector3[2]
			{
				vector + new Vector3(0f, 0.14f, 0f),
				vector + new Vector3(0f, -0.1f, 0f)
			}, 0.09f, tint, loop: false);
			break;
		case 1:
			Stroke(new Vector3[2]
			{
				vector + new Vector3(-0.3f, -0.35f, 0f),
				vector + new Vector3(0.3f, 0.3f, 0f)
			}, 0.09f, tint, loop: false);
			Stroke(new Vector3[2]
			{
				vector + new Vector3(0.05f, 0.5f, 0f),
				vector + new Vector3(0.45f, 0.1f, 0f)
			}, 0.2f, tint, loop: false);
			break;
		default:
			Stroke(new Vector3[4]
			{
				vector + new Vector3(-0.48f, 0.1f, 0f),
				vector + new Vector3(0f, 0.32f, 0f),
				vector + new Vector3(0.48f, 0.1f, 0f),
				vector + new Vector3(-0.48f, 0.1f, 0f)
			}, 0.055f, tint, loop: false);
			Stroke(new Vector3[2]
			{
				vector + new Vector3(0f, -0.42f, 0f),
				vector + new Vector3(0f, 0.48f, 0f)
			}, 0.075f, tint, loop: false);
			break;
		}
	}

	private void Stroke(Vector3[] points, float width, Color colour, bool loop)
	{
		GameObject gameObject = new GameObject("DreadRifts icon stroke");
		gameObject.transform.SetParent(iconRoot.transform, worldPositionStays: false);
		LineRenderer lineRenderer = gameObject.AddComponent<LineRenderer>();
		lineRenderer.useWorldSpace = false;
		lineRenderer.positionCount = points.Length;
		lineRenderer.SetPositions(points);
		lineRenderer.loop = loop;
		float startWidth = (lineRenderer.endWidth = width);
		lineRenderer.startWidth = startWidth;
		Color startColor = (lineRenderer.endColor = colour);
		lineRenderer.startColor = startColor;
		lineRenderer.sharedMaterial = strokes;
		lineRenderer.alignment = LineAlignment.TransformZ;
		lineRenderer.shadowCastingMode = ShadowCastingMode.Off;
	}

	private void Update()
	{
		bool flag = (bool)Player.m_localPlayer && (Player.m_localPlayer.transform.position - transform.position).sqrMagnitude < 4225f;
		if (flag && (bool)veilMaterial && available && Time.unscaledTime >= nextVisualUpdate)
		{
			nextVisualUpdate = Time.unscaledTime + 0.05f;
			veilMaterial.mainTextureOffset = new Vector2(Mathf.Sin(Time.time * 0.15f) * 0.06f, (0f - Time.time) * 0.045f);
		}
		if (Time.unscaledTime < nextUpdate || !Plugin.Instance)
		{
			return;
		}
		nextUpdate = Time.unscaledTime + 0.2f;
		RiftClient client = Plugin.Instance.Client;
		RunState run = client.Run;
		available = client.InTrial && run.Id == arena.RunId && run.ArenaId == arena.Id && ArenaUpgrades.ServicesOpen(run);
		if ((bool)glowRoot && glowRoot.activeSelf != (available & flag))
		{
			glowRoot.SetActive(available & flag);
		}
		if ((bool)iconRoot)
		{
			iconRoot.SetActive(flag);
			Color color = (available ? Color.Lerp(tint, Color.white, 0.55f) : new Color(0.25f, 0.27f, 0.3f));
			LineRenderer[] array = iconLines;
			foreach (LineRenderer obj in array)
			{
				Color startColor = (obj.endColor = color);
				obj.startColor = startColor;
			}
		}
		if ((bool)lamp)
		{
			lamp.intensity = (1.1f + Mathf.Sin(Time.time * 2f) * 0.15f) * Plugin.Instance.EffectsIntensity.Value;
		}
		if ((bool)caption)
		{
			caption.Visible = client.InTrial && run.Id == arena.RunId && run.ArenaId == arena.Id;
			caption.Colour = (available ? Color.Lerp(tint, Color.white, 0.55f) : new Color(0.38f, 0.4f, 0.43f));
			caption.Value = RiftLocalization.Text(label + "\n<size=17>" + (available ? prompt : "⟦dr_services_closed⟧") + "</size>");
		}
	}

	public string GetHoverName()
	{
		return RiftLocalization.Text(label);
	}

	public float GetHoverOffset()
	{
		return 1f;
	}

	public string GetHoverText()
	{
		return RiftLocalization.Text(label + "\n" + (available ? prompt : "⟦dr_services_closed⟧"));
	}

	public bool UseItem(Humanoid user, ItemDrop.ItemData item)
	{
		return false;
	}

	public bool Interact(Humanoid user, bool hold, bool alt)
	{
		if (hold || user != Player.m_localPlayer || !Plugin.Instance.Client.AtService(Action))
		{
			return false;
		}
		Plugin.Instance.Client.Station(Action);
		return true;
	}

	private void OnDestroy()
	{
		if ((bool)strokes)
		{
			UnityEngine.Object.Destroy(strokes);
		}
		if ((bool)veilMaterial)
		{
			UnityEngine.Object.Destroy(veilMaterial);
		}
		if ((bool)veilTexture)
		{
			UnityEngine.Object.Destroy(veilTexture);
		}
		if ((bool)veilMesh)
		{
			UnityEngine.Object.Destroy(veilMesh);
		}
	}
}
