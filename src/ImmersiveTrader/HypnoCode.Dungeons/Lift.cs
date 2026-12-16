using System.Collections.Generic;
using UnityEngine;

namespace HypnoCode.Dungeons;

public sealed class Lift : MonoBehaviour
{
	internal RoomState State;

	internal string Id = "lift";

	internal string Part = Items.CryptCog;

	internal string GateId = "";

	internal Dictionary<string, Mover> Movers;

	internal float Rise = 3f;

	internal float Travel = 4f;

	internal float Wait = 5f;

	internal float Width = 3.6f;

	internal float Depth = 3.6f;

	internal float ChainLength = 10f;

	internal Vector3 Bottom;

	internal Vector3 Winch = new Vector3(1.2f, 0f, 1.2f);

	private Rigidbody body;

	private Transform slab;

	private bool Geared
	{
		get
		{
			if (State != null)
			{
				return State.GetLong(State.K(Id, "g"), 0L) != 0;
			}
			return false;
		}
	}

	private void Start()
	{
		GameObject gameObject = new GameObject("LiftFloor");
		gameObject.transform.SetParent(transform, worldPositionStays: false);
		gameObject.transform.localPosition = Bottom;
		int num = LayerMask.NameToLayer("piece");
		if (num >= 0)
		{
			gameObject.layer = num;
		}
		BoxCollider boxCollider = gameObject.AddComponent<BoxCollider>();
		boxCollider.size = new Vector3(Width, 0.4f, Depth);
		boxCollider.center = new Vector3(0f, -0.2f, 0f);
		body = gameObject.AddComponent<Rigidbody>();
		body.isKinematic = true;
		body.useGravity = false;
		body.interpolation = RigidbodyInterpolation.Interpolate;
		slab = gameObject.transform;
		float[] array = new float[2]
		{
			(0f - Width) / 4f,
			Width / 4f
		};
		foreach (float x in array)
		{
			float[] array2 = new float[2]
			{
				(0f - Depth) / 4f,
				Depth / 4f
			};
			foreach (float z in array2)
			{
				Scenery.Decor("StoneKit_int_floor_2x2", slab, new Vector3(x, -0.2f, z), Quaternion.Euler(0f, -90f, 0f), new Vector3(Depth / 4f, 0.4f, Width / 4f));
			}
		}
		int num2 = Mathf.CeilToInt(ChainLength / 1.05f);
		for (int k = 0; k < num2; k++)
		{
			Scenery.Decor("Morkhalla_ChainLink", slab, new Vector3(0f, ((float)k + 0.5f) * 1.05f, 0f), Quaternion.Euler(0f, 0f, 90f), Vector3.one * 0.35f);
		}
		Transform winch = new GameObject("Mechanism").transform;
		winch.SetParent(slab, worldPositionStays: false);
		winch.localPosition = Winch;
		GameObject gameObject2 = Scenery.Decor("COAH_Mechanism", winch, Vector3.zero, Quaternion.identity, Vector3.one);
		if (gameObject2 != null)
		{
			FitTo(gameObject2, 1.2f);
		}
		else
		{
			Scenery.Box("MechanismBox", winch, new Vector3(0f, 0.45f, 0f), new Vector3(0.8f, 0.9f, 0.8f), "piece_nonsolid", keepCollider: false);
		}
		Use.Make(winch, Host.T("Lift mechanism"), new Vector3(0f, 0.6f, 0f), new Vector3(1f, 1.2f, 1f), () => (!Geared) ? ((Use.Carried(Player.m_localPlayer, Part) == null) ? Host.T("The mechanism is missing its cogwheel") : Host.T("Put the crypt cogwheel into the mechanism")) : "", (Humanoid user) =>
		{
			if (Geared)
			{
				return false;
			}
			ItemDrop.ItemData itemData = Use.Carried(user, Part);
			if (itemData == null)
			{
				user.Message(MessageHud.MessageType.Center, Host.T("The crypt cogwheel is missing from the mechanism. The lift will not move without it."));
				return true;
			}
			user.GetInventory().RemoveOneItem(itemData);
			State.Set(State.K(Id, "g"), RoomState.Now());
			if (GateId.Length > 0 && Movers != null && Movers.TryGetValue(GateId, out var value))
			{
				value.SetOpen(open: true);
			}
			Fx.Play("sfx_build_hammer_metal", winch.position, Quaternion.identity, 3f);
			user.Message(MessageHud.MessageType.Center, Host.T("The mechanism creaks into motion."));
			return true;
		});
	}

	internal static void FitTo(GameObject model, float maxSize)
	{
		Renderer[] componentsInChildren = model.GetComponentsInChildren<Renderer>(includeInactive: true);
		if (componentsInChildren.Length == 0)
		{
			return;
		}
		Bounds bounds = componentsInChildren[0].bounds;
		Renderer[] array = componentsInChildren;
		foreach (Renderer renderer in array)
		{
			bounds.Encapsulate(renderer.bounds);
		}
		float num = Mathf.Max(bounds.size.x, Mathf.Max(bounds.size.y, bounds.size.z));
		if (!(num < 0.01f))
		{
			model.transform.localScale *= maxSize / num;
			bounds = componentsInChildren[0].bounds;
			array = componentsInChildren;
			foreach (Renderer renderer2 in array)
			{
				bounds.Encapsulate(renderer2.bounds);
			}
			Vector3 vector = new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
			model.transform.position += model.transform.parent.position - vector;
		}
	}

	private float Height()
	{
		if (!Geared)
		{
			return 0f;
		}
		double num = RoomState.Since(State.GetLong(State.K(Id, "g"), 0L));
		double num2 = 2.0 * (double)(Wait + Travel);
		double num3 = num % num2;
		if (num3 < (double)Wait)
		{
			return 0f;
		}
		num3 -= (double)Wait;
		if (num3 < (double)Travel)
		{
			return Mathf.SmoothStep(0f, 1f, (float)(num3 / (double)Travel));
		}
		num3 -= (double)Travel;
		if (num3 < (double)Wait)
		{
			return 1f;
		}
		num3 -= (double)Wait;
		return 1f - Mathf.SmoothStep(0f, 1f, (float)(num3 / (double)Travel));
	}

	private void FixedUpdate()
	{
		if (!(body == null))
		{
			Vector3 position = transform.TransformPoint(Bottom + Vector3.up * (Rise * Height()));
			body.MovePosition(position);
		}
	}
}
