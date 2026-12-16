using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace HypnoCode.Sea;

internal sealed class SeaWreckWatch : MonoBehaviour
{
	[HarmonyPatch(typeof(Gibber), "Start")]
	internal static class Gibbed
	{
		private static void Postfix(Gibber __instance)
		{
			try
			{
				if (!(__instance == null) && __instance.name.StartsWith("vfx_Destroyed_", StringComparison.Ordinal) && OfPirates(__instance.transform.position))
				{
					SeaWreckWatch seaWreckWatch = new GameObject("SeaWreckWatch").AddComponent<SeaWreckWatch>();
					seaWreckWatch.debris = __instance.gameObject;
					seaWreckWatch.middle = __instance.transform.position;
					seaWreckWatch.born = Time.time;
					seaWreckWatch.Clear();
					SeaLog.Info("diag WRECK: the pieces of a pirate hull at " + seaWreckWatch.middle.ToString("0") + " pass through the ships; the player is watched for " + 30f.ToString("0") + " s.");
				}
			}
			catch (Exception ex)
			{
				SeaLog.Warn("wreck watch: " + ex.Message);
			}
		}
	}

	private const float Lasts = 30f;

	private const float Near = 12f;

	private static readonly List<Vector4> gone = new List<Vector4>();

	private GameObject debris;

	private Vector3 middle;

	private float born;

	private float nextClear;

	private float nextLine;

	internal static void HullGone(Vector3 at)
	{
		gone.RemoveAll((Vector4 g) => Time.time - g.w > 10f);
		gone.Add(new Vector4(at.x, at.y, at.z, Time.time));
	}

	private static bool OfPirates(Vector3 at)
	{
		foreach (PirateShip hull in PirateShip.Hulls)
		{
			if (hull != null && (hull.transform.position - at).sqrMagnitude < 144f)
			{
				return true;
			}
		}
		foreach (Vector4 item in gone)
		{
			if (Time.time - item.w < 10f && (new Vector3(item.x, item.y, item.z) - at).sqrMagnitude < 144f)
			{
				return true;
			}
		}
		return false;
	}

	private void Update()
	{
		float num = Time.time - born;
		if (num > 30f)
		{
			UnityEngine.Object.Destroy(gameObject);
			return;
		}
		if (debris != null && Time.time >= nextClear)
		{
			nextClear = Time.time + 0.5f;
			Clear();
		}
		if (!(Time.time >= nextLine))
		{
			return;
		}
		nextLine = Time.time + 1f;
		try
		{
			Line(num);
		}
		catch (Exception ex)
		{
			SeaLog.Limited("sea.wreck.watch", "wreck watch: " + ex.Message);
		}
	}

	private void Clear()
	{
		Collider[] componentsInChildren = debris.GetComponentsInChildren<Collider>(includeInactive: true);
		foreach (IMonoUpdater instance in Ship.Instances)
		{
			Ship ship = instance as Ship;
			if (ship == null || (ship.transform.position - middle).sqrMagnitude > 6400f)
			{
				continue;
			}
			Collider[] componentsInChildren2 = ship.GetComponentsInChildren<Collider>();
			foreach (Collider collider in componentsInChildren2)
			{
				Collider[] array = componentsInChildren;
				foreach (Collider collider2 in array)
				{
					if (collider2 != null && collider != null && !collider2.isTrigger && !collider.isTrigger)
					{
						Physics.IgnoreCollision(collider2, collider, ignore: true);
					}
				}
			}
		}
	}

	private void Line(float age)
	{
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null)
		{
			return;
		}
		Vector3 position = localPlayer.transform.position;
		Rigidbody component = localPlayer.GetComponent<Rigidbody>();
		Vector3 vector = position - middle;
		vector.y = 0f;
		Vector3 lhs = ((component != null) ? component.linearVelocity : Vector3.zero);
		List<string> list = new List<string>();
		Collider[] array = Physics.OverlapSphere(position + Vector3.up, 1.4f, -1, QueryTriggerInteraction.Ignore);
		foreach (Collider collider in array)
		{
			if (!(collider == null) && !(collider.GetComponentInParent<Player>() == localPlayer) && list.Count < 6)
			{
				string text = ((collider.attachedRigidbody != null) ? (collider.attachedRigidbody.name + " " + collider.attachedRigidbody.linearVelocity.magnitude.ToString("0.0") + " m/s") : "no body");
				list.Add(collider.name + " L" + LayerMask.LayerToName(collider.gameObject.layer) + " (" + text + ")");
			}
		}
		Ship standingOnShip = localPlayer.GetStandingOnShip();
		SeaLog.Info("diag WRECK " + age.ToString("0") + " s: player " + vector.magnitude.ToString("0.0") + " m from the middle, speed " + lhs.magnitude.ToString("0.0") + " m/s (" + ((vector.sqrMagnitude > 0.01f) ? Vector3.Dot(lhs, vector.normalized).ToString("0.0") : "0") + " away from it), swimming " + localPlayer.IsSwimming() + ", on ship " + ((standingOnShip != null) ? Utils.GetPrefabName(standingOnShip.gameObject) : "none") + ", near: " + ((list.Count > 0) ? string.Join("; ", list.ToArray()) : "nothing"));
	}
}
