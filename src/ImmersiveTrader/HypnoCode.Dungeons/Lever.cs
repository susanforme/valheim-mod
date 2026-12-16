using System;
using UnityEngine;

namespace HypnoCode.Dungeons;

public sealed class Lever : MonoBehaviour
{
	internal RoomState State;

	internal string Id = "";

	internal Func<float> Drive;

	private Transform arm;

	private bool floor;

	private bool spring;

	private float shown = float.NaN;

	private float lastGoal = float.NaN;

	private const float WallUp = 40f;

	private const float WallDown = 140f;

	private const float FloorBack = -35f;

	private const float FloorForward = 35f;

	internal static Lever Make(Transform parent, string model, Vector3 localPosition, Vector3 outward, RoomState state, string id, string title, Func<string> text, Func<Humanoid, bool> action)
	{
		outward = new Vector3(outward.x, 0f, outward.z);
		outward = ((outward.sqrMagnitude < 0.0001f) ? Vector3.forward : outward.normalized);
		GameObject gameObject = new GameObject("Lever_" + id);
		gameObject.transform.SetParent(parent, worldPositionStays: false);
		gameObject.transform.localPosition = localPosition;
		gameObject.transform.localRotation = Quaternion.LookRotation(outward, Vector3.up);
		Lever lever = gameObject.AddComponent<Lever>();
		lever.State = state;
		lever.Id = id;
		lever.floor = model == "floor";
		Lever lever2 = lever;
		int num;
		switch (model)
		{
		default:
			num = ((model == "throttle") ? 1 : 0);
			break;
		case "pull":
		case "lever_a":
		case "lever_b":
			num = 1;
			break;
		}
		lever2.spring = (byte)num != 0;
		lever.Build();
		Use.Make(gameObject.transform, title, lever.floor ? new Vector3(0f, 0.65f, 0f) : new Vector3(0f, 0f, 0.35f), lever.floor ? new Vector3(0.9f, 1.3f, 0.9f) : new Vector3(0.8f, 1.1f, 0.7f), text, (Humanoid user) =>
		{
			if (!action(user))
			{
				return false;
			}
			lever.Moved();
			return true;
		});
		return lever;
	}

	internal static Lever MakeFlood(Transform parent, Vector3 localPosition, Quaternion localRotation, FloodVolume flood, string label)
	{
		Vector3 outward = localRotation * Vector3.forward;
		Lever lever = Make(parent, "wall", localPosition, outward, null, "flood", Host.T("Flood lever"), () => (!(flood == null)) ? ((!(flood.Target > 0.5f)) ? Host.F("Flood {0}", Host.T(label)) : Host.F("Drain {0}", Host.T(label))) : "", (Humanoid user) =>
		{
			if (flood != null)
			{
				flood.Request((flood.Target > 0.5f) ? 0f : 1f);
			}
			return true;
		});
		lever.Drive = () => (!(flood != null) || !(flood.Target > 0.5f)) ? 0f : 1f;
		return lever;
	}

	private void Build()
	{
		Transform transform = new GameObject("Axle").transform;
		transform.SetParent(base.transform, worldPositionStays: false);
		float num;
		if (floor)
		{
			Scenery.Decor("StoneKit_int_floor_2x2", base.transform, new Vector3(0f, 0.17f, 0f), Quaternion.identity, new Vector3(0.36f, 0.34f, 0.3f));
			Scenery.Decor("woodiron_beam", base.transform, new Vector3(0f, 0.42f, 0f), Quaternion.identity, new Vector3(0.36f, 0.6f, 0.6f));
			transform.localPosition = new Vector3(0f, 0.42f, 0f);
			num = 1.05f;
		}
		else
		{
			Scenery.Decor("iron_wall_1x1", base.transform, new Vector3(0f, -0.3f, 0.03f), Quaternion.identity, new Vector3(0.42f, 0.55f, 1f));
			Scenery.Decor("woodiron_beam", base.transform, new Vector3(0f, 0f, 0.12f), Quaternion.identity, new Vector3(0.22f, 0.6f, 0.6f));
			transform.localPosition = new Vector3(0f, 0f, 0.14f);
			num = 0.8f;
		}
		arm = transform;
		if (Scenery.Decor("woodiron_pole", transform, new Vector3(0f, num / 2f, 0f), Quaternion.identity, new Vector3(0.5f, num / 2.01f, 0.5f)) == null)
		{
			Scenery.Box("Handle", transform, new Vector3(0f, num / 2f, 0f), new Vector3(0.12f, num, 0.12f), "piece_nonsolid", keepCollider: false);
		}
		Scenery.Decor("woodiron_beam", transform, new Vector3(0f, num, 0f), Quaternion.identity, new Vector3(0.14f, 0.45f, 0.45f));
	}

	private void Moved()
	{
		if (State != null && State.Valid && Drive == null)
		{
			if (spring)
			{
				State.Set(State.K(Id, "lvt"), RoomState.Now());
			}
			else
			{
				State.Set(State.K(Id, "lvs"), 1 - State.GetInt(State.K(Id, "lvs")));
			}
		}
	}

	private float Goal()
	{
		if (Drive != null)
		{
			return Drive();
		}
		if (State == null || !State.Valid)
		{
			return 0f;
		}
		if (spring)
		{
			if (!(RoomState.Since(State.GetLong(State.K(Id, "lvt"), 0L)) < 0.45))
			{
				return 0f;
			}
			return 1f;
		}
		if (State.GetInt(State.K(Id, "lvs")) != 1)
		{
			return 0f;
		}
		return 1f;
	}

	private void Update()
	{
		if (!(arm == null))
		{
			float num = Goal();
			if (float.IsNaN(shown))
			{
				shown = num;
			}
			if (!float.IsNaN(lastGoal) && num != lastGoal && (!spring || num > lastGoal))
			{
				Fx.Play("sfx_build_hammer_metal", transform.position, Quaternion.identity, 3f);
			}
			lastGoal = num;
			shown = Mathf.MoveTowards(shown, num, (spring ? 6f : 3f) * Time.deltaTime);
			float t = Mathf.SmoothStep(0f, 1f, shown);
			float angle = (floor ? Mathf.Lerp(-35f, 35f, t) : Mathf.Lerp(40f, 140f, t));
			arm.localRotation = Quaternion.AngleAxis(angle, Vector3.right);
		}
	}
}
