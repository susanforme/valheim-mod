using System.Reflection;
using HarmonyLib;
using HypnoCode.Sea;
using UnityEngine;

namespace HypnoCode.ItIsle;

public sealed class LevPost : MonoBehaviour
{
	private const float Near = 6f;

	private const float Floor = 1.8f;

	private const float Linger = 3f;

	internal Vector3 At;

	private ZNetView view;

	private Character man;

	private Rigidbody body;

	private MonsterAI mind;

	private SeaCorsair corsair;

	private float speed;

	private float walk;

	private float run;

	private float jump;

	private float lastReached;

	private bool kept;

	private bool free;

	internal readonly LevWay Back = new LevWay();

	private static readonly FieldInfo Target = AccessTools.Field(typeof(MonsterAI), "m_targetCreature");

	internal bool Pinned { get; private set; }

	internal bool Returning { get; private set; }

	internal bool Mine
	{
		get
		{
			if (view != null && view.IsValid())
			{
				return view.IsOwner();
			}
			return false;
		}
	}

	private void Awake()
	{
		view = GetComponent<ZNetView>();
		man = GetComponent<Character>();
		body = GetComponent<Rigidbody>();
		mind = GetComponent<MonsterAI>();
		corsair = GetComponent<SeaCorsair>();
		Pinned = true;
	}

	private bool Reached()
	{
		foreach (Player allPlayer in Player.GetAllPlayers())
		{
			if (!(allPlayer == null) && !allPlayer.IsDead() && !allPlayer.InGhostMode())
			{
				Vector3 vector = allPlayer.transform.position - At;
				if (Mathf.Abs(vector.y) < 1.8f && vector.x * vector.x + vector.z * vector.z < 36f)
				{
					return true;
				}
			}
		}
		return false;
	}

	private void Speeds(bool on)
	{
		man.m_speed = (on ? speed : 0f);
		man.m_walkSpeed = (on ? walk : 0f);
		man.m_runSpeed = (on ? run : 0f);
		man.m_jumpForce = (on ? jump : 0f);
	}

	private void FixedUpdate()
	{
		if (Mine && !(man == null) && !(body == null) && !(At == Vector3.zero))
		{
			if (!kept)
			{
				kept = true;
				speed = man.m_speed;
				walk = man.m_walkSpeed;
				run = man.m_runSpeed;
				jump = man.m_jumpForce;
			}
			Hold();
			if (corsair != null && corsair.Brain != null)
			{
				corsair.Brain.OwnWalk = true;
				corsair.Brain.Posted = true;
				corsair.Brain.Held = Pinned;
				corsair.Brain.Away = Returning;
			}
		}
	}

	private void Hold()
	{
		float time = Time.time;
		if (Reached())
		{
			lastReached = time;
			if (!free)
			{
				free = true;
				Pinned = false;
				Returning = false;
				Speeds(on: true);
			}
			return;
		}
		if (free)
		{
			if (time - lastReached < 3f)
			{
				return;
			}
			free = false;
			Pinned = false;
			Returning = true;
			if (mind != null)
			{
				Target.SetValue(mind, null);
			}
			if (corsair != null)
			{
				corsair.CancelAim();
			}
		}
		Vector3 vector = body.position - At;
		float num = vector.x * vector.x + vector.z * vector.z;
		if (Returning)
		{
			Speeds(on: true);
			if (num < 0.3f && Mathf.Abs(vector.y) < 1.2f)
			{
				Returning = false;
				Pinned = true;
			}
			return;
		}
		if (num > 2.25f || Mathf.Abs(vector.y) > 1.2f)
		{
			Pinned = false;
			Returning = true;
			Speeds(on: true);
			return;
		}
		Pinned = true;
		Speeds(on: false);
		if (!(num < 0.3f))
		{
			body.position = At;
			transform.position = At;
			body.linearVelocity = Vector3.zero;
		}
	}
}
