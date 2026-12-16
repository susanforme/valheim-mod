using System;
using UnityEngine;

namespace ImmersiveTrader.Weapons;

internal sealed class BjornWispEnd : MonoBehaviour
{
	internal Humanoid Owner;

	internal ItemDrop.ItemData Weapon;

	internal int Generation;

	internal Vector3 Direction;

	private static bool quitting;

	private static readonly int SurfaceMask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "piece_nonsolid", "terrain", "vehicle");

	private Vector3 last;

	private Vector3 start;

	private float born;

	private string struck = "nothing (its time ran out)";

	private bool struckCharacter;

	private void Awake()
	{
		born = Time.time;
		start = transform.position;
		Projectile component = GetComponent<Projectile>();
		if (!(component != null))
		{
			return;
		}
		component.m_onHit = (Collider collider, Vector3 point, bool water) =>
		{
			struck = ((collider != null) ? (collider.name + " (layer " + LayerMask.LayerToName(collider.gameObject.layer) + ")") : "water or nothing");
			if (collider != null && collider.GetComponentInParent<Character>() != null)
			{
				struckCharacter = true;
			}
		};
	}

	private void OnApplicationQuit()
	{
		quitting = true;
	}

	private void LateUpdate()
	{
		Vector3 position = transform.position;
		if (last != Vector3.zero && (position - last).sqrMagnitude > 1E-06f)
		{
			Direction = (position - last).normalized;
		}
		last = position;
	}

	private void OnDestroy()
	{
		if (quitting || !gameObject.scene.isLoaded || Owner == null || Weapon == null)
		{
			return;
		}
		Vector3 vector = ((last == Vector3.zero) ? transform.position : last);
		try
		{
			Vector3 vector2 = ((Direction.sqrMagnitude > 0.01f) ? Direction.normalized : Owner.transform.forward);
			Vector3 normal = Vector3.up;
			RaycastHit hitInfo = default;
			if (!struckCharacter && Physics.Raycast(vector - vector2 * 0.7f, vector2, out hitInfo, 1.8f, SurfaceMask, QueryTriggerInteraction.Ignore))
			{
				normal = hitInfo.normal;
			}
			BjornAttacks.Bang(Owner, Weapon, vector, Generation, vector2, normal, struckCharacter);
			Plugin.Log.LogInfo("Wispcaller: the " + ((Generation > 0) ? "piece" : "ball") + " lived " + (Time.time - born).ToString("0.00") + " s and flew " + Vector3.Distance(start, vector).ToString("0.0") + " m; it ended at " + struck + ".");
		}
		catch (Exception ex)
		{
			Plugin.Log.LogWarning("Wispcaller explosion: " + ex.Message);
		}
	}
}
