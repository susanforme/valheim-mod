using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace HypnoCode.Sea;

internal static class SeaPush
{
	private sealed class Push
	{
		internal Vector3 Dir;

		internal float Speed;

		internal float Until;

		internal Ship Deck;
	}

	internal const float Far = 0.5f;

	internal const float Seconds = 0.2f;

	private static readonly Dictionary<Character, Push> Active = new Dictionary<Character, Push>();

	private static readonly AccessTools.FieldRef<Character, Rigidbody> Body = AccessTools.FieldRefAccess<Character, Rigidbody>("m_body");

	private static readonly AccessTools.FieldRef<Character, Vector3> OwnVelocity = AccessTools.FieldRefAccess<Character, Vector3>("m_currentVel");

	internal static Character Attacker;

	internal static bool FromPirate(Character struck)
	{
		if (struck is Player && Attacker != null)
		{
			return Attacker.GetComponent<SeaCorsair>() != null;
		}
		return false;
	}

	internal static void Start(Character struck, Vector3 dir, float pushForce)
	{
		dir.y = 0f;
		Rigidbody rigidbody = Body(struck);
		if (!(dir.sqrMagnitude < 0.0001f) && !(rigidbody == null))
		{
			float b = pushForce / rigidbody.mass * 2.5f * 0.2f;
			float num = Mathf.Min(0.5f, b);
			Active[struck] = new Push
			{
				Dir = dir.normalized,
				Speed = num / 0.2f,
				Until = Time.time + 0.2f,
				Deck = struck.GetStandingOnShip()
			};
			SeaLog.Limited("sea.push", "pirates: a blow pushes " + struck.name + " " + num.ToString("0.00") + " m (the game's own push: " + b.ToString("0.0") + " m).");
		}
	}

	internal static void Move(Character c, ref Vector3 velocity)
	{
		if (Active.Count == 0 || !Active.TryGetValue(c, out var value))
		{
			return;
		}
		if (Time.time < value.Until)
		{
			velocity += value.Dir * value.Speed;
			return;
		}
		Active.Remove(c);
		if (!c.IsOnGround())
		{
			Rigidbody rigidbody = Body(c);
			Rigidbody rigidbody2 = ((value.Deck != null) ? value.Deck.GetComponent<Rigidbody>() : null);
			Vector3 vector = ((rigidbody2 != null) ? rigidbody2.GetPointVelocity(c.transform.position) : Vector3.zero);
			vector.y = 0f;
			Vector3 linearVelocity = rigidbody.linearVelocity;
			float num = Vector3.Dot(linearVelocity - vector, value.Dir) - Mathf.Max(0f, Vector3.Dot(OwnVelocity(c), value.Dir));
			if (num > 0f)
			{
				rigidbody.linearVelocity = linearVelocity - value.Dir * num;
			}
		}
	}
}
