using System.Collections.Generic;
using EpicLoot.MagicItemEffects;
using UnityEngine;
using UnityEngine.Rendering;

namespace EpicLoot.LegendarySystem;

internal static class SetDrawArrow
{
	private const string LogTag = "SetVisuals";

	private static readonly Dictionary<string, GameObject> Templates = new Dictionary<string, GameObject>();

	private static readonly HashSet<string> NoMeshLogged = new HashSet<string>();

	internal static GameObject GetTemplate(DrawArrowInfo info, Transform holder)
	{
		Color color = SetVisuals.ParseColor(info.Color, Color.white);
		Color color2 = SetVisuals.ParseColor(info.AccentColor, Color.clear);
		float num = Mathf.Clamp(info.Alpha, 0.02f, 1f);
		float num2 = Mathf.Clamp(info.Rate, 0f, 200f);
		float num3 = Mathf.Clamp(info.Size, 0.1f, 4f);
		float num4 = ((info.Length > 0f) ? Mathf.Clamp(info.Length, 0.2f, 3f) : 0f);
		float num5 = Mathf.Clamp(info.AccentScale, 0.05f, 5f);
		float num6 = Mathf.Clamp(info.LightIntensity, 0f, 4f);
		float num7 = Mathf.Clamp(info.LightRange, 0f, 10f);
		string key = string.Join("|", info.Model, ColorUtility.ToHtmlStringRGBA(color), ColorUtility.ToHtmlStringRGBA(color2), num, num2, num3, num4, info.Accent, num5, num6, num7);
		if (Templates.TryGetValue(key, out var value) && value != null)
		{
			return value;
		}
		if (ZNetScene.instance == null)
		{
			return null;
		}
		value = Build(info, holder, color, color2, num, num2, num3, num4, num5, num6, num7);
		if (value != null)
		{
			Templates[key] = value;
		}
		return value;
	}

	private static GameObject Build(DrawArrowInfo info, Transform holder, Color color, Color accentColor, float alpha, float rate, float size, float length, float accentScale, float lightIntensity, float lightRange)
	{
		Transform transform = WeaponAuraKit.FindSource(info.Model, "SetVisuals");
		MeshFilter meshFilter = ((transform != null) ? transform.GetComponent<MeshFilter>() : null);
		MeshRenderer meshRenderer = ((transform != null) ? transform.GetComponent<MeshRenderer>() : null);
		Mesh mesh = ((meshFilter != null) ? meshFilter.sharedMesh : null);
		if (transform != null && (mesh == null || meshRenderer == null) && NoMeshLogged.Add(info.Model))
		{
			EpicLoot.LogWarning("[SetVisuals] '" + info.Model + "' has no mesh to show as a drawn arrow; the set shows none.");
		}
		if (mesh == null || meshRenderer == null)
		{
			return null;
		}
		GameObject gameObject = new GameObject("EL_SetDrawArrow");
		gameObject.SetActive(value: false);
		gameObject.transform.SetParent(holder, worldPositionStays: false);
		GameObject gameObject2 = new GameObject("Model");
		gameObject2.layer = transform.gameObject.layer;
		gameObject2.transform.SetParent(gameObject.transform, worldPositionStays: false);
		gameObject2.AddComponent<MeshFilter>().sharedMesh = mesh;
		MeshRenderer meshRenderer2 = gameObject2.AddComponent<MeshRenderer>();
		meshRenderer2.sharedMaterials = meshRenderer.sharedMaterials;
		meshRenderer2.shadowCastingMode = ShadowCastingMode.Off;
		meshRenderer2.receiveShadows = false;
		gameObject2.transform.localRotation = transform.localRotation;
		gameObject2.transform.localScale = transform.localScale;
		Bounds bounds = PlacedBounds(mesh.bounds, gameObject2.transform);
		if (length > 0f && bounds.size.z > 0.001f)
		{
			gameObject2.transform.localScale = transform.localScale * (length / bounds.size.z);
			bounds = PlacedBounds(mesh.bounds, gameObject2.transform);
		}
		gameObject2.transform.localPosition = new Vector3(0f - bounds.center.x, 0f - bounds.center.y, 0f - bounds.min.z);
		WeaponAuraKit.Fit fit = new WeaponAuraKit.Fit
		{
			Parent = gameObject2.transform,
			Type = ParticleSystemShapeType.Box,
			Position = mesh.bounds.center,
			Scale = mesh.bounds.size,
			Center = mesh.bounds.center
		};
		ParticleSystem particleSystem = ((rate > 0f) ? WeaponAuraKit.FindGlowSource() : null);
		if (particleSystem != null)
		{
			fit.Apply(WeaponAuraKit.AddGlow(particleSystem, gameObject2.transform, color, alpha, 0.1f * size, 0.28f * size, rate, 0.02f));
		}
		if (!string.IsNullOrEmpty(info.Accent))
		{
			Transform transform2 = WeaponAuraKit.FindSource(info.Accent, "SetVisuals");
			bool includeRoot = transform2 != null && transform2.root.GetComponent<ItemDrop>() == null;
			foreach (ParticleSystem item in WeaponAuraKit.CopyBranch(transform2, gameObject2.transform, accentScale, includeRoot))
			{
				if (accentColor.a > 0f)
				{
					WeaponAuraKit.Tint(item, accentColor, Color.Lerp(accentColor, Color.white, 0.3f));
				}
				fit.Apply(item);
			}
		}
		if (lightIntensity > 0f && lightRange > 0f)
		{
			WeaponAuraKit.AddLight(gameObject2.transform, color, lightIntensity, lightRange).transform.localPosition = fit.Center;
		}
		return gameObject;
	}

	private static Bounds PlacedBounds(Bounds meshBounds, Transform model)
	{
		Matrix4x4 matrix4x = Matrix4x4.TRS(Vector3.zero, model.localRotation, model.localScale);
		Vector3 vector = Vector3.positiveInfinity;
		Vector3 vector2 = Vector3.negativeInfinity;
		for (int i = 0; i < 8; i++)
		{
			Vector3 point = meshBounds.center + Vector3.Scale(meshBounds.extents, new Vector3(((i & 1) == 0) ? (-1f) : 1f, ((i & 2) == 0) ? (-1f) : 1f, ((i & 4) == 0) ? (-1f) : 1f));
			Vector3 rhs = matrix4x.MultiplyPoint3x4(point);
			vector = Vector3.Min(vector, rhs);
			vector2 = Vector3.Max(vector2, rhs);
		}
		Bounds result = default;
		result.SetMinMax(vector, vector2);
		return result;
	}
}
