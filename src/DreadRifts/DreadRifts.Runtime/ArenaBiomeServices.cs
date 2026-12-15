using System;
using System.Linq;
using Jotunn.Managers;
using UnityEngine;

namespace DreadRifts.Runtime;

internal sealed class ArenaBiomeServices : MonoBehaviour
{
	private Vector3[] anchors;
	private Transform[] wispModels;
	public GameObject Campfire { get; private set; }
	public Demister[] Wisps { get; private set; } = new Demister[0];
	public static ArenaBiomeServices Create(ArenaGeometry geometry, int stage, Vector3 firePosition)
	{
		GameObject gameObject = new GameObject("DreadRifts biome services");
		gameObject.transform.SetParent(geometry.Root.transform, worldPositionStays: false);
		ArenaBiomeServices arenaBiomeServices = gameObject.AddComponent<ArenaBiomeServices>();
		if (stage == 3 || stage == 7)
		{
			arenaBiomeServices.CreateCampfire(firePosition);
		}
		if (stage == 5)
		{
			arenaBiomeServices.CreateWisps(geometry.GroundOrigin);
		}
		return arenaBiomeServices;
	}

	private static GameObject CopyInactive(string native, Vector3 position, Transform parent)
	{
		GameObject prefab = PrefabManager.Instance.GetPrefab(native);
		if (!prefab)
		{
			throw new InvalidOperationException("⟦dr_error_089⟧" + native);
		}
		GameObject gameObject = new GameObject("DreadRifts " + native);
		gameObject.SetActive(value: false);
		gameObject.transform.SetParent(parent, worldPositionStays: false);
		return UnityEngine.Object.Instantiate(prefab, position, Quaternion.identity, gameObject.transform);
	}

	private void CreateCampfire(Vector3 position)
	{
		GameObject gameObject = CopyInactive("fire_pit", position, transform);
		Fireplace component = gameObject.GetComponent<Fireplace>();
		if (!component)
		{
			throw new InvalidOperationException("⟦dr_error_090⟧");
		}
		SetActive(component.m_enabledObject, active: true);
		SetActive(component.m_enabledObjectHigh, active: true);
		SetActive(component.m_enabledObjectLow, active: false);
		SetActive(component.m_fullObject, active: true);
		SetActive(component.m_halfObject, active: false);
		SetActive(component.m_emptyObject, active: false);
		SetActive(component.m_playerBaseObject, active: false);
		int num = 0;
		EffectArea[] componentsInChildren = gameObject.GetComponentsInChildren<EffectArea>(includeInactive: true);
		foreach (EffectArea effectArea in componentsInChildren)
		{
			if ((effectArea.m_type & EffectArea.Type.Heat) != 0)
			{
				effectArea.m_type = EffectArea.Type.Heat | EffectArea.Type.Fire | EffectArea.Type.WarmCozyArea;
				effectArea.m_statusEffect = "";
				effectArea.m_playerOnly = true;
				effectArea.gameObject.SetActive(value: true);
				num++;
			}
			else
			{
				Collider component2 = effectArea.GetComponent<Collider>();
				if ((bool)component2)
				{
					component2.enabled = false;
				}
				UnityEngine.Object.DestroyImmediate(effectArea);
			}
		}
		if (num == 0)
		{
			throw new InvalidOperationException("⟦dr_error_091⟧");
		}
		foreach (MonoBehaviour item in gameObject.GetComponentsInChildren<MonoBehaviour>(includeInactive: true).Reverse())
		{
			if (!(item is EffectArea) && !Appearance(item))
			{
				UnityEngine.Object.DestroyImmediate(item);
			}
		}
		Rigidbody[] componentsInChildren2 = gameObject.GetComponentsInChildren<Rigidbody>(includeInactive: true);
		foreach (Rigidbody obj in componentsInChildren2)
		{
			obj.isKinematic = true;
			obj.useGravity = false;
		}
		Campfire = gameObject;
		gameObject.SetActive(value: true);
		gameObject.transform.parent.gameObject.SetActive(value: true);
	}

	private void CreateWisps(Vector3 origin)
	{
		anchors = new Vector3[5]
		{
			origin,
			origin + Vector3.right * 17f,
			origin + Vector3.left * 17f,
			origin + Vector3.forward * 17f,
			origin + Vector3.back * 17f
		};
		Wisps = new Demister[anchors.Length];
		wispModels = new Transform[anchors.Length];
		for (int i = 0; i < anchors.Length; i++)
		{
			GameObject gameObject = CopyInactive("demister_ball", anchors[i] + Vector3.up * 3.2f, transform);
			Demister componentInChildren = gameObject.GetComponentInChildren<Demister>(includeInactive: true);
			if (!componentInChildren)
			{
				throw new InvalidOperationException("⟦dr_error_092⟧");
			}
			ParticleSystemForceField component = componentInChildren.GetComponent<ParticleSystemForceField>();
			if (!component)
			{
				throw new InvalidOperationException("⟦dr_error_093⟧");
			}
			componentInChildren.m_disableForcefieldDelay = 0f;
			component.endRange = 20f;
			component.enabled = true;
			foreach (MonoBehaviour item in gameObject.GetComponentsInChildren<MonoBehaviour>(includeInactive: true).Reverse())
			{
				if (!(item is Demister) && !Appearance(item))
				{
					UnityEngine.Object.DestroyImmediate(item);
				}
			}
			Collider[] componentsInChildren = gameObject.GetComponentsInChildren<Collider>(includeInactive: true);
			for (int j = 0; j < componentsInChildren.Length; j++)
			{
				componentsInChildren[j].enabled = false;
			}
			Rigidbody[] componentsInChildren2 = gameObject.GetComponentsInChildren<Rigidbody>(includeInactive: true);
			foreach (Rigidbody obj in componentsInChildren2)
			{
				obj.isKinematic = true;
				obj.useGravity = false;
			}
			Wisps[i] = componentInChildren;
			wispModels[i] = gameObject.transform;
			gameObject.SetActive(value: true);
			gameObject.transform.parent.gameObject.SetActive(value: true);
		}
	}

	private void Update()
	{
		if (Wisps.Length == 0)
		{
			return;
		}
		double num = (ZNet.instance ? ZNet.instance.GetTime().TimeOfDay.TotalSeconds : ((double)Time.time));
		for (int i = 0; i < Wisps.Length; i++)
		{
			if ((bool)Wisps[i])
			{
				float num2 = (float)((num * 0.35 + (double)i * 1.7) % (Math.PI * 2.0));
				wispModels[i].position = anchors[i] + new Vector3(Mathf.Cos(num2) * 0.8f, 3.2f + Mathf.Sin(num2 * 2f) * 0.45f, Mathf.Sin(num2) * 0.8f);
			}
		}
	}

	private static bool Appearance(MonoBehaviour script)
	{
		if ((bool)script)
		{
			if (!(script.GetType().Name == "LightFlicker") && !(script.GetType().Name == "LightLod"))
			{
				return script.GetType().Name == "ZSFX";
			}
			return true;
		}
		return false;
	}

	private static void SetActive(GameObject item, bool active)
	{
		if ((bool)item)
		{
			item.SetActive(active);
		}
	}
}
