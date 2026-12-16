using System;
using System.Linq;
using System.Reflection;
using Jotunn.Managers;
using UnityEngine;

namespace ImmersiveTrader;

public static class HaldorShieldBuilder
{
	private static bool _loggedDetails;

	public static float LastRadius { get; private set; }

	public static bool Build(Transform parent)
	{
		LastRadius = 0f;
		ZoneSystem.ZoneLocation zoneLocation = ZoneManager.Instance.GetZoneLocation("Vendor_BlackForest");
		if (zoneLocation == null)
		{
			return false;
		}
		zoneLocation.m_prefab.Load();
		GameObject asset = zoneLocation.m_prefab.Asset;
		if (asset == null)
		{
			return false;
		}
		Renderer visual = asset.GetComponentsInChildren<Renderer>(includeInactive: true).FirstOrDefault((Renderer renderer2) => renderer2.sharedMaterials.Any((Material material) => material != null && material.name.IndexOf("ForceField", StringComparison.OrdinalIgnoreCase) >= 0));
		EffectArea[] componentsInChildren = asset.GetComponentsInChildren<EffectArea>(includeInactive: true);
		EffectArea effectArea = componentsInChildren.FirstOrDefault(IsNoMonstersArea);
		if (effectArea == null && visual != null)
		{
			effectArea = componentsInChildren.OrderBy((EffectArea a) => (a.transform.position - visual.transform.position).sqrMagnitude).FirstOrDefault();
		}
		if (visual == null || effectArea == null)
		{
			if (!_loggedDetails)
			{
				Plugin.Log.LogWarning($"Haldor shield components: ForceField={visual != null}, EffectAreas={componentsInChildren.Length}.");
			}
			_loggedDetails = true;
			return false;
		}
		if (effectArea.GetComponent<Trader>() != null || effectArea.GetComponent<Character>() != null)
		{
			Plugin.Log.LogWarning("Haldor's EffectArea shares the merchant object; refusing to clone the NPC.");
			return false;
		}
		GameObject gameObject = UnityEngine.Object.Instantiate(effectArea.gameObject, parent);
		gameObject.name = "ImmersiveTrader_HaldorProtection";
		for (int num = gameObject.transform.childCount - 1; num >= 0; num--)
		{
			UnityEngine.Object.DestroyImmediate(gameObject.transform.GetChild(num).gameObject);
		}
		Component[] components = gameObject.GetComponents<Component>();
		foreach (Component component in components)
		{
			if (component != null && (component.GetType().Name == "Location" || component.GetType().Name == "LocationProxy"))
			{
				UnityEngine.Object.DestroyImmediate(component);
			}
		}
		if (gameObject.GetComponent<EffectArea>() == null || gameObject.GetComponent<Collider>() == null)
		{
			UnityEngine.Object.DestroyImmediate(gameObject);
			Plugin.Log.LogWarning("Haldor's monster protection has no local collider; using the previous protection.");
			return false;
		}
		gameObject.transform.localPosition = Vector3.zero;
		gameObject.transform.localRotation = Quaternion.identity;
		gameObject.transform.localScale = effectArea.transform.lossyScale;
		Transform transform = visual.transform;
		while (transform.parent != null && transform.parent != asset.transform && transform.parent.GetComponentsInChildren<Trader>(includeInactive: true).Length == 0 && transform.parent.GetComponentsInChildren<Character>(includeInactive: true).Length == 0)
		{
			transform = transform.parent;
		}
		if (transform.GetComponentsInChildren<Trader>(includeInactive: true).Length != 0 || transform.GetComponentsInChildren<Character>(includeInactive: true).Length != 0)
		{
			UnityEngine.Object.DestroyImmediate(gameObject);
			Plugin.Log.LogWarning("ForceField is part of the Haldor character; refusing to duplicate him.");
			return false;
		}
		GameObject gameObject2 = UnityEngine.Object.Instantiate(transform.gameObject, parent);
		gameObject2.name = "ImmersiveTrader_HaldorForceField";
		gameObject2.transform.localPosition = transform.position - effectArea.transform.position;
		gameObject2.transform.localRotation = transform.rotation;
		gameObject2.transform.localScale = transform.lossyScale;
		EffectArea[] componentsInChildren2 = gameObject2.GetComponentsInChildren<EffectArea>(includeInactive: true);
		for (int num2 = 0; num2 < componentsInChildren2.Length; num2++)
		{
			UnityEngine.Object.DestroyImmediate(componentsInChildren2[num2]);
		}
		Renderer[] componentsInChildren3 = gameObject2.GetComponentsInChildren<Renderer>(includeInactive: true);
		foreach (Renderer renderer in componentsInChildren3)
		{
			if (renderer.sharedMaterials.Any((Material material) => material != null && material.name.IndexOf("ForceField", StringComparison.OrdinalIgnoreCase) >= 0))
			{
				renderer.enabled = true;
			}
		}
		SphereCollider component2 = effectArea.GetComponent<SphereCollider>();
		SphereCollider component3 = gameObject.GetComponent<SphereCollider>();
		float num3 = ((component2 == null) ? 0f : (component2.radius * Mathf.Max(effectArea.transform.lossyScale.x, effectArea.transform.lossyScale.z)));
		float num4 = ((component3 == null) ? 0f : (component3.radius * Mathf.Max(gameObject.transform.lossyScale.x, gameObject.transform.lossyScale.z)));
		if (num4 < 10f)
		{
			UnityEngine.Object.DestroyImmediate(gameObject2);
			UnityEngine.Object.DestroyImmediate(gameObject);
			Plugin.Log.LogWarning($"Haldor protection radius too small: {num4:0.0}m; source={num3:0.0}m.");
			return false;
		}
		LastRadius = num4;
		if (!_loggedDetails)
		{
			Plugin.Log.LogDebug($"Haldor shield copied: area={effectArea.name}, visual={transform.name}, source radius={num3:0.0}m, copy radius={num4:0.0}m.");
		}
		_loggedDetails = true;
		return true;
	}

	private static bool IsNoMonstersArea(EffectArea area)
	{
		string text = typeof(EffectArea).GetField("m_type", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(area)?.ToString();
		if (text != null)
		{
			return text.IndexOf("NoMonsters", StringComparison.OrdinalIgnoreCase) >= 0;
		}
		return false;
	}
}
