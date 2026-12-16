using System;
using UnityEngine;

namespace ImmersiveTrader.Quests;

internal sealed class CampLeash : MonoBehaviour
{
	internal Vector3 Camp;

	internal string QuestId = "";

	private float next;

	private float bestDist = float.MaxValue;

	private float progressAt;

	private bool flying;

	private MonsterAI ai;

	private void Start()
	{
		progressAt = Time.time;
		ai = GetComponent<MonsterAI>();
		Character component = GetComponent<Character>();
		flying = component != null && component.m_flying;
	}

	private void Update()
	{
		if (Time.time < next)
		{
			return;
		}
		next = Time.time + 2f;
		ZNetView component = GetComponent<ZNetView>();
		if (component == null || !component.IsValid() || !component.IsOwner())
		{
			return;
		}
		Vector3 vector = transform.position - Camp;
		vector.y = 0f;
		float magnitude = vector.magnitude;
		if (magnitude < bestDist - 1.5f)
		{
			bestDist = magnitude;
			progressAt = Time.time;
		}
		Character character = null;
		try
		{
			character = ((ai != null) ? ai.GetTargetCreature() : null);
		}
		catch (Exception)
		{
		}
		if ((character != null && Vector3.Distance(character.transform.position, transform.position) < 14f) || magnitude <= 12f)
		{
			progressAt = Time.time;
			if (magnitude < bestDist)
			{
				bestDist = magnitude;
			}
			return;
		}
		bool flag = !flying && Time.time - progressAt > 8f;
		if ((!(magnitude <= 60f) || flag) && QuestSites.RescueSpot(QuestId, gameObject, Camp, out var spot))
		{
			Rigidbody component2 = GetComponent<Rigidbody>();
			transform.position = spot;
			if ((bool)component2)
			{
				component2.position = spot;
				component2.linearVelocity = Vector3.zero;
			}
			bestDist = float.MaxValue;
			progressAt = Time.time;
		}
	}
}
