using System.Collections.Generic;
using UnityEngine;

namespace HypnoCode.Pack;

internal sealed class PackSolid : MonoBehaviour
{
	private readonly List<Collider> packs = new List<Collider>();

	private PackBeast beast;

	private float next;

	private bool riderThrough;

	internal void Init(List<Collider> made)
	{
		packs.AddRange(made);
		beast = GetComponent<PackBeast>();
		if (beast != null)
		{
			beast.Refresh();
		}
		Apart();
	}

	private void Apart()
	{
		Collider[] componentsInChildren = GetComponentsInChildren<Collider>();
		foreach (Collider collider in componentsInChildren)
		{
			if (collider == null || !collider.enabled || packs.Contains(collider))
			{
				continue;
			}
			foreach (Collider pack in packs)
			{
				if (pack != null && pack.enabled && pack.gameObject.activeInHierarchy)
				{
					Physics.IgnoreCollision(pack, collider, ignore: true);
				}
			}
		}
	}

	private void FixedUpdate()
	{
		if (Time.time < next)
		{
			return;
		}
		next = Time.time + 0.2f;
		Apart();
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null || beast == null)
		{
			return;
		}
		Sadle sadle = (localPlayer.IsRiding() ? (localPlayer.GetDoodadController() as Sadle) : null);
		bool flag = sadle != null && sadle.GetCharacter() == beast.Body;
		if (!flag && !riderThrough)
		{
			return;
		}
		CapsuleCollider componentInChildren = localPlayer.GetComponentInChildren<CapsuleCollider>();
		if (!flag && componentInChildren != null && !Clear(componentInChildren))
		{
			return;
		}
		Collider[] componentsInChildren = localPlayer.GetComponentsInChildren<Collider>();
		foreach (Collider collider in componentsInChildren)
		{
			foreach (Collider pack in packs)
			{
				if (collider != null && collider.enabled && pack != null && pack.enabled)
				{
					Physics.IgnoreCollision(pack, collider, flag);
				}
			}
		}
		riderThrough = flag;
	}

	private bool Clear(Collider body)
	{
		foreach (Collider pack in packs)
		{
			if (!(pack == null) && pack.enabled && Physics.ComputePenetration(body, body.transform.position, body.transform.rotation, pack, pack.transform.position, pack.transform.rotation, out var _, out var _))
			{
				return false;
			}
		}
		return true;
	}
}
