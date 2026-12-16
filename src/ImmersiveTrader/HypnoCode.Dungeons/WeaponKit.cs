using System.Collections.Generic;
using UnityEngine;

namespace HypnoCode.Dungeons;

internal static class WeaponKit
{
	private static readonly Dictionary<string, Material> borrowed = new Dictionary<string, Material>();

	private static Material glowTemplate;

	private static MaterialPropertyBlock pushBlock;

	internal static Material First(string material, params string[] prefabs)
	{
		if (borrowed.TryGetValue(material, out var value) && value != null)
		{
			return value;
		}
		for (int i = 0; i < prefabs.Length; i++)
		{
			value = Fx.Borrow(prefabs[i], material);
			if (value != null)
			{
				borrowed[material] = value;
				return value;
			}
		}
		Host.Log.LogWarning("WeaponVfx: no material '" + material + "' in " + string.Join(", ", prefabs) + ".");
		return null;
	}

	internal static Material Trail()
	{
		return First("fireworks_trail", "fx_JotunWitch_LightningBolt_Charge", "SwordNiedhoggLightning", "StaffLightning");
	}

	internal static Material Disc()
	{
		return First("waystone_Trail", "vfx_Potion_health_medium", "fx_GP_Player", "fx_Potion_fireresist");
	}

	internal static Material Poof()
	{
		return First("fireworks_poof", "vfx_Firework_Rocket", "vfx_FireWork_SurtlingCore", "fx_Cinder_hit");
	}

	internal static Material Pixel()
	{
		return First("pixel_additive", "fx_Adrenaline1", "fx_Fader_Bite", "fx_JotunWitch_Death", "fx_HildirChest_Unlock");
	}

	internal static Material Cold()
	{
		return First("cold_sparcs", "fx_DvergerMage_Ice_hit", "fx_iceshard_launch", "vfx_ColdBall_Hit") ?? Pixel();
	}

	internal static Material GlowTemplate()
	{
		if (glowTemplate != null)
		{
			return glowTemplate;
		}
		string[] array = new string[3] { "SwordNiedhoggLightning", "SwordNiedhoggNature", "SwordNiedhoggBlood" };
		Material[] sharedMaterials;
		foreach (string name in array)
		{
			GameObject gameObject = null;
			if (ZNetScene.instance != null)
			{
				gameObject = ZNetScene.instance.GetPrefab(name);
			}
			if (gameObject == null && ObjectDB.instance != null)
			{
				gameObject = ObjectDB.instance.GetItemPrefab(name);
			}
			if (gameObject == null)
			{
				continue;
			}
			MeshRenderer[] componentsInChildren = gameObject.GetComponentsInChildren<MeshRenderer>(includeInactive: true);
			for (int j = 0; j < componentsInChildren.Length; j++)
			{
				sharedMaterials = componentsInChildren[j].sharedMaterials;
				foreach (Material material in sharedMaterials)
				{
					if (material != null && material.shader != null && material.shader.name == "Unlit/WeaponGlow")
					{
						glowTemplate = material;
						return material;
					}
				}
			}
		}
		sharedMaterials = Resources.FindObjectsOfTypeAll<Material>();
		foreach (Material material2 in sharedMaterials)
		{
			if (material2 != null && material2.shader != null && material2.shader.name == "Unlit/WeaponGlow")
			{
				glowTemplate = material2;
				return material2;
			}
		}
		return null;
	}

	internal static float ScaleOf(Transform t)
	{
		if (t == null)
		{
			return 1f;
		}
		Vector3 lossyScale = t.lossyScale;
		float num = (Mathf.Abs(lossyScale.x) + Mathf.Abs(lossyScale.y) + Mathf.Abs(lossyScale.z)) / 3f;
		if (!(num < 0.0001f))
		{
			return num;
		}
		return 1f;
	}

	internal static void Push(Renderer renderer, float metres)
	{
		if (!(renderer == null))
		{
			if (pushBlock == null)
			{
				pushBlock = new MaterialPropertyBlock();
			}
			renderer.GetPropertyBlock(pushBlock);
			pushBlock.SetFloat("_VertPush", metres / ScaleOf(renderer.transform));
			renderer.SetPropertyBlock(pushBlock);
		}
	}

	internal static Gradient Ramp(Color from, Color to)
	{
		Gradient gradient = new Gradient();
		gradient.SetKeys(new GradientColorKey[2]
		{
			new GradientColorKey(from, 0f),
			new GradientColorKey(to, 1f)
		}, new GradientAlphaKey[2]
		{
			new GradientAlphaKey(1f, 0f),
			new GradientAlphaKey(1f, 1f)
		});
		return gradient;
	}
}
