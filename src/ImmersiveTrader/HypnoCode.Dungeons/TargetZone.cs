using System.Collections.Generic;
using UnityEngine;

namespace HypnoCode.Dungeons;

public sealed class TargetZone : MonoBehaviour
{
	internal RoomState State;

	internal string Id = "target";

	internal string MoverId = "";

	internal Dictionary<string, Mover> Movers;

	private bool played;

	private bool started;

	internal bool Hit
	{
		get
		{
			if (State != null)
			{
				return State.GetInt(State.K(Id, "hit")) == 1;
			}
			return false;
		}
	}

	internal void OnHit()
	{
		if (State != null && State.Valid && !Hit)
		{
			State.Set(State.K(Id, "hit"), 1);
			Mover.OpenSpec(MoverId, Movers);
		}
	}

	private void Update()
	{
		bool hit = Hit;
		if (hit && !played && started)
		{
			Fx.Play("vfx_archerytarget_bullseye_double", transform.position, transform.rotation);
			Fx.Play("sfx_archery_target_hit", transform.position, Quaternion.identity, 4f);
		}
		played = hit;
		started = true;
	}
}
