using System;
using UnityEngine;

namespace HypnoCode.Dungeons;

public sealed class LeverSparks : MonoBehaviour
{
	internal RoomState State;

	internal string Flag = "";

	internal float Every = 2f;

	internal Func<bool> Active;

	private float next;

	private void Update()
	{
		if (State != null && State.Valid && State.GetInt(Flag) != 1 && !(Time.time < next) && (Active == null || Active()))
		{
			next = Time.time + Every;
			Player localPlayer = Player.m_localPlayer;
			if (!(localPlayer != null) || !((localPlayer.transform.position - transform.position).sqrMagnitude > 2025f))
			{
				Fx.Play("vfx_HitSparks", transform.position + Vector3.up * 0.9f, Quaternion.identity, 3f, 1.8f);
			}
		}
	}
}
