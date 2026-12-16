using System;
using System.Collections.Generic;
using HarmonyLib;
using HypnoCode.Dungeons;
using UnityEngine;

namespace HypnoCode.Pack;

internal static class PackPrefabs
{
	internal static void Register(ZNetScene scene, GameObject storage)
	{
		Dictionary<int, GameObject> named = (Dictionary<int, GameObject>)AccessTools.Field(typeof(ZNetScene), "m_namedPrefabs").GetValue(scene);
		GameObject prefab = scene.GetPrefab("Cart");
		Container container = ((prefab != null) ? prefab.GetComponentInChildren<Container>(includeInactive: true) : null);
		int num = 0;
		PackKind[] all = PackKind.All;
		foreach (PackKind packKind in all)
		{
			try
			{
				Add(scene, named, Animal(scene, storage, packKind, (container != null) ? container.m_bkg : null));
				num++;
			}
			catch (Exception ex)
			{
				Host.Log.LogError("[juki] " + packKind.Prefab + " was not made: " + ex);
			}
		}
		try
		{
			Add(scene, named, Cart(storage, prefab));
			num++;
		}
		catch (Exception ex2)
		{
			Host.Log.LogError("[juki] the cart was not made: " + ex2);
		}
		Host.Log.LogInfo("[juki] registered " + num + " prefabs.");
		PackNet.Register();
	}

	internal static void Release()
	{
		PackLook.Release();
		PackCart.Release();
	}

	private static void Add(ZNetScene scene, Dictionary<int, GameObject> named, GameObject prefab)
	{
		named[prefab.name.GetStableHashCode()] = prefab;
		scene.m_prefabs.Add(prefab);
	}

	private static GameObject Animal(ZNetScene scene, GameObject storage, PackKind kind, Sprite background)
	{
		GameObject prefab = scene.GetPrefab(kind.Donor);
		if (prefab == null)
		{
			throw new InvalidOperationException("the game has no " + kind.Donor);
		}
		GameObject gameObject = UnityEngine.Object.Instantiate(prefab, storage.transform, worldPositionStays: false);
		gameObject.name = kind.Prefab;
		Character component = gameObject.GetComponent<Character>();
		component.m_health = kind.Health;
		Procreation component2 = gameObject.GetComponent<Procreation>();
		if (component2 != null)
		{
			UnityEngine.Object.DestroyImmediate(component2);
		}
		Tameable component3 = gameObject.GetComponent<Tameable>();
		component3.m_startsTamed = true;
		component3.m_commandable = true;
		component3.m_saddleItem = null;
		component3.m_dropSaddleOnDeath = false;
		if (!kind.Saddle)
		{
			component3.m_saddle = null;
		}
		else if (component3.m_saddle == null)
		{
			throw new InvalidOperationException(kind.Donor + " has no saddle");
		}
		GameObject gameObject2 = new GameObject("td_juki_bags");
		gameObject2.transform.SetParent(gameObject.transform, worldPositionStays: false);
		Container container = gameObject2.AddComponent<Container>();
		container.m_name = component.m_name;
		container.m_bkg = background;
		container.m_width = kind.Width;
		container.m_height = kind.Height;
		container.m_privacy = Container.PrivacySetting.Public;
		container.m_checkGuardStone = false;
		container.m_rootObjectOverride = gameObject.GetComponent<ZNetView>();
		PackBeast packBeast = gameObject.AddComponent<PackBeast>();
		packBeast.Variant = kind.Key;
		packBeast.Eq = container;
		gameObject.AddComponent<PackLook>().Variant = kind.Key;
		return gameObject;
	}

	private static GameObject Cart(GameObject storage, GameObject source)
	{
		if (source == null)
		{
			throw new InvalidOperationException("the game has no Cart");
		}
		PackData.CartFit cart = PackData.Load("wolf").Cart;
		GameObject gameObject = UnityEngine.Object.Instantiate(source, storage.transform, worldPositionStays: false);
		gameObject.name = "TD_Juki_Cart";
		Vagon component = gameObject.GetComponent<Vagon>();
		PackCart packCart = gameObject.AddComponent<PackCart>();
		packCart.Anchor = cart.Anchor;
		packCart.Connected = cart.Connected;
		packCart.Extend = cart.Extend;
		packCart.Threshold = cart.Threshold;
		packCart.BaseMass = component.m_baseMass;
		packCart.WeightFactor = component.m_itemWeightMassFactor;
		packCart.Spring = component.m_spring;
		packCart.Damping = component.m_springDamping;
		packCart.LoadShown = new GameObject[component.m_loadVis.Count];
		packCart.LoadFrom = new float[component.m_loadVis.Count];
		for (int i = 0; i < component.m_loadVis.Count; i++)
		{
			packCart.LoadShown[i] = component.m_loadVis[i].m_gameobject;
			packCart.LoadFrom[i] = component.m_loadVis[i].m_minPercentage;
			if (packCart.LoadShown[i] != null)
			{
				packCart.LoadShown[i].SetActive(value: false);
			}
		}
		packCart.WheelSounds = component.m_wheelLoops;
		packCart.Wheels = component.m_wheels;
		packCart.MinPitch = component.m_minPitch;
		packCart.MaxPitch = component.m_maxPitch;
		packCart.MaxPitchSpeed = component.m_maxPitchVel;
		packCart.MaxVolume = component.m_maxVol;
		packCart.MaxVolumeSpeed = component.m_maxVolVel;
		packCart.AudioSpeed = component.m_audioChangeSpeed;
		Container[] componentsInChildren = gameObject.GetComponentsInChildren<Container>(includeInactive: true);
		for (int j = 0; j < componentsInChildren.Length; j++)
		{
			UnityEngine.Object.DestroyImmediate(componentsInChildren[j]);
		}
		UnityEngine.Object.DestroyImmediate(component);
		WearNTear component2 = gameObject.GetComponent<WearNTear>();
		if (component2 != null)
		{
			UnityEngine.Object.DestroyImmediate(component2);
		}
		Piece component3 = gameObject.GetComponent<Piece>();
		if (component3 != null)
		{
			UnityEngine.Object.DestroyImmediate(component3);
		}
		LineRenderer component4 = gameObject.GetComponent<LineRenderer>();
		if (component4 != null)
		{
			UnityEngine.Object.DestroyImmediate(component4);
		}
		Transform[] componentsInChildren2 = gameObject.GetComponentsInChildren<Transform>(includeInactive: true);
		foreach (Transform transform in componentsInChildren2)
		{
			if (!(transform.name != "handle") || !(transform.name != "handle (1)"))
			{
				Vector3 localPosition = transform.localPosition;
				localPosition.z += cart.Extend * 0.5f;
				transform.localPosition = localPosition;
				Vector3 localScale = transform.localScale;
				localScale.z += cart.Extend;
				transform.localScale = localScale;
			}
		}
		gameObject.transform.localScale = Vector3.one * cart.Scale;
		return gameObject;
	}
}
