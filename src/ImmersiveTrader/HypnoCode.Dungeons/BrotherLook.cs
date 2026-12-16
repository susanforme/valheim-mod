using System;
using Jotunn.Entities;
using Jotunn.Managers;
using UnityEngine;
using UnityEngine.Rendering;

namespace HypnoCode.Dungeons;

internal static class BrotherLook
{
	private static Material line;

	private static Shader shader;

	internal static readonly int MiredHash = Host.Id("TD_Mired").GetStableHashCode();

	private static Material template;

	private static bool templateLooked;

	private static Shader Pick()
	{
		if (shader != null)
		{
			return shader;
		}
		string[] array = new string[3] { "Sprites/Default", "UI/Default", "Unlit/Transparent" };
		for (int i = 0; i < array.Length; i++)
		{
			shader = Shader.Find(array[i]);
			if (shader != null)
			{
				return shader;
			}
		}
		return shader;
	}

	internal static Material NewLineMaterial()
	{
		return new Material(Pick())
		{
			name = "IT dung brothers line"
		};
	}

	internal static Material LineMaterial()
	{
		if (line == null)
		{
			line = NewLineMaterial();
		}
		return line;
	}

	internal static LineRenderer Line(string name, float width)
	{
		LineRenderer lineRenderer = new GameObject(name).AddComponent<LineRenderer>();
		lineRenderer.useWorldSpace = true;
		lineRenderer.positionCount = 2;
		lineRenderer.startWidth = width;
		lineRenderer.endWidth = width;
		lineRenderer.numCapVertices = 4;
		lineRenderer.material = LineMaterial();
		lineRenderer.shadowCastingMode = ShadowCastingMode.Off;
		return lineRenderer;
	}

	internal static Material NewMaterial(string model)
	{
		Texture2D texture2D = Models.SmoothTexture(model);
		if (!templateLooked)
		{
			templateLooked = true;
			ZNetScene instance = ZNetScene.instance;
			GameObject gameObject = ((instance != null) ? instance.GetPrefab("Draugr") : null);
			if (gameObject != null)
			{
				Renderer[] componentsInChildren = gameObject.GetComponentsInChildren<Renderer>(includeInactive: true);
				foreach (Renderer renderer in componentsInChildren)
				{
					if (renderer is ParticleSystemRenderer || renderer is LineRenderer)
					{
						continue;
					}
					Material[] sharedMaterials = renderer.sharedMaterials;
					foreach (Material material in sharedMaterials)
					{
						if (material != null && material.shader != null && material.HasProperty("_MainTex") && template == null)
						{
							template = material;
						}
					}
				}
			}
			Host.Log.LogInfo("IT dung brothers: the material of the brothers is a copy of " + ((template != null) ? (template.name + " (" + template.shader.name + ")") : "nothing (the stone material)") + ".");
		}
		Material material2;
		if (template != null)
		{
			material2 = new Material(template)
			{
				name = "IT dung brother " + model
			};
			string[] array = new string[10] { "_BumpMap", "_MetallicGlossMap", "_EmissionMap", "_SkinBumpMap", "_ChestTex", "_LegsTex", "_ChestBumpMap", "_LegsBumpMap", "_ChestMetal", "_LegsMetal" };
			foreach (string name in array)
			{
				if (material2.HasProperty(name))
				{
					material2.SetTexture(name, null);
				}
			}
			array = new string[3] { "_NORMALMAP", "_METALLICGLOSSMAP", "_EMISSION" };
			foreach (string keyword in array)
			{
				material2.DisableKeyword(keyword);
			}
			if (material2.HasProperty("_Color"))
			{
				material2.SetColor("_Color", Color.white);
			}
			if (texture2D != null)
			{
				material2.mainTexture = texture2D;
			}
		}
		else
		{
			material2 = new Material(Models.Material(model));
		}
		return material2;
	}

	internal static void Green(Vector3 at, float scale)
	{
		GameObject gameObject = Fx.Play("vfx_Potion_health_medium", at, Quaternion.identity, 4f, scale);
		if (gameObject == null)
		{
			return;
		}
		Color color = new Color(0.3f, 1f, 0.4f, 1f);
		ParticleSystem[] componentsInChildren = gameObject.GetComponentsInChildren<ParticleSystem>(includeInactive: true);
		foreach (ParticleSystem obj in componentsInChildren)
		{
			ParticleSystem.MainModule main = obj.main;
			main.startColor = new ParticleSystem.MinMaxGradient(color);
			ParticleSystem.ColorOverLifetimeModule colorOverLifetime = obj.colorOverLifetime;
			if (colorOverLifetime.enabled)
			{
				Gradient gradient = new Gradient();
				gradient.SetKeys(new GradientColorKey[2]
				{
					new GradientColorKey(color, 0f),
					new GradientColorKey(color, 1f)
				}, new GradientAlphaKey[2]
				{
					new GradientAlphaKey(1f, 0f),
					new GradientAlphaKey(0f, 1f)
				});
				colorOverLifetime.color = new ParticleSystem.MinMaxGradient(gradient);
			}
		}
	}

	internal static void RegisterEffects()
	{
		try
		{
			SE_Mired sE_Mired = ScriptableObject.CreateInstance<SE_Mired>();
			sE_Mired.name = Host.Id("TD_Mired");
			sE_Mired.m_name = Host.T("Mired");
			sE_Mired.m_tooltip = Host.T("Stuck in the mire: 40% slower.");
			sE_Mired.m_ttl = 1.6f;
			ItemManager.Instance.AddStatusEffect(new CustomStatusEffect(sE_Mired, fixReference: false));
			Host.Log.LogInfo("IT dung: the status effect TD_Mired is registered.");
		}
		catch (Exception ex)
		{
			Host.Log.LogError("IT dung TD_Mired failed: " + ex);
		}
	}
}
