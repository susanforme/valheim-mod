using System;
using System.Collections.Generic;
using System.Linq;
using MagicaCloth2;
using UnityEngine;

namespace ImmersiveTrader.Armor;

public sealed class NomadCapeCollisionProfile : MonoBehaviour
{
	private readonly List<ColliderComponent> copies = new List<ColliderComponent>();

	private readonly HashSet<MagicaCloth> attached = new HashSet<MagicaCloth>();

	private ColliderComponent[] sources;

	internal static void PuttingOn(VisEquipment wearer, GameObject item)
	{
		if (wearer == null || item == null)
		{
			return;
		}
		NomadCapeCollisionProfile component = item.GetComponent<NomadCapeCollisionProfile>();
		if (component != null)
		{
			if (component.Fits(wearer))
			{
				MagicaCloth[] componentsInChildren = wearer.GetComponentsInChildren<MagicaCloth>(includeInactive: true);
				foreach (MagicaCloth magicaCloth in componentsInChildren)
				{
					component.Pad(magicaCloth, !magicaCloth.transform.IsChildOf(item.transform));
				}
			}
			return;
		}
		component = wearer.GetComponentInChildren<NomadCapeCollisionProfile>(includeInactive: true);
		if (component != null && component.Fits(wearer))
		{
			MagicaCloth[] componentsInChildren = item.GetComponentsInChildren<MagicaCloth>(includeInactive: true);
			foreach (MagicaCloth cape in componentsInChildren)
			{
				component.Pad(cape, running: false);
			}
		}
	}

	private bool Fits(VisEquipment wearer)
	{
		SkinnedMeshRenderer componentInChildren = GetComponentInChildren<SkinnedMeshRenderer>(includeInactive: true);
		if (componentInChildren == null || componentInChildren.bones.Length != 53 || componentInChildren.rootBone == null)
		{
			return false;
		}
		if (sources == null)
		{
			sources = wearer.m_clothColliders.Where((ColliderComponent c) => c != null).ToArray();
		}
		return true;
	}

	private void Pad(MagicaCloth cape, bool running)
	{
		if (cape == null || attached.Contains(cape))
		{
			return;
		}
		if (copies.Count == 0)
		{
			MakeCopies();
		}
		List<ColliderComponent> list = new List<ColliderComponent>(cape.SerializeData.colliderCollisionConstraint.colliderList);
		foreach (ColliderComponent copy in copies)
		{
			if (!list.Contains(copy))
			{
				list.Add(copy);
			}
		}
		cape.SerializeData.colliderCollisionConstraint.colliderList = list;
		if (running)
		{
			cape.SetParameterChange();
		}
		attached.Add(cape);
	}

	private void MakeCopies()
	{
		ColliderComponent[] array = sources;
		foreach (ColliderComponent colliderComponent in array)
		{
			if (colliderComponent == null)
			{
				continue;
			}
			GameObject gameObject = UnityEngine.Object.Instantiate(colliderComponent.gameObject, colliderComponent.transform.parent, worldPositionStays: false);
			gameObject.name = "Nomad cape clearance";
			ColliderComponent component = gameObject.GetComponent<ColliderComponent>();
			float num = Mathf.Abs(component.GetScale());
			if (num < 1E-05f)
			{
				UnityEngine.Object.Destroy(gameObject);
				continue;
			}
			float num2 = ((colliderComponent.transform.parent != null && colliderComponent.transform.parent.name.StartsWith("Spine", StringComparison.Ordinal)) ? 0.07f : 0.16f) / num;
			Vector3 size = component.GetSize();
			if (component is MagicaCapsuleCollider)
			{
				((MagicaCapsuleCollider)component).SetSize(size.x + num2, size.y + num2, size.z);
			}
			else
			{
				if (!(component is MagicaSphereCollider))
				{
					UnityEngine.Object.Destroy(gameObject);
					continue;
				}
				component.SetSizeX(size.x + num2);
			}
			component.UpdateParameters();
			copies.Add(component);
		}
	}

	private void OnDestroy()
	{
		Cleanup();
	}

	private void Cleanup()
	{
		foreach (MagicaCloth item in attached)
		{
			if (!(item == null) && item.IsValid())
			{
				item.SerializeData.colliderCollisionConstraint.colliderList = new List<ColliderComponent>(item.SerializeData.colliderCollisionConstraint.colliderList.Where((ColliderComponent c) => c != null && !copies.Contains(c)));
				item.SetParameterChange();
			}
		}
		foreach (ColliderComponent copy in copies)
		{
			if (copy != null)
			{
				UnityEngine.Object.Destroy(copy.gameObject);
			}
		}
		copies.Clear();
		attached.Clear();
	}
}
