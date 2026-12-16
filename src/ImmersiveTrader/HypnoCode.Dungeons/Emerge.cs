using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace HypnoCode.Dungeons;

internal sealed class Emerge : MonoBehaviour
{
	private Vector3 top;

	private float depth;

	private float seconds = 3.5f;

	private float passed;

	private Collider[] colliders;

	private bool[] wasOn;

	private Behaviour[] switched;

	private bool[] switchedWas;

	private Rigidbody body;

	private bool bodyWasKinematic;

	internal bool Bones;

	private float nextRattle;

	internal void Begin(Vector3 spot, float below, float climbSeconds)
	{
		top = spot;
		depth = below;
		seconds = Mathf.Max(0.3f, climbSeconds);
		if (Bones)
		{
			Fx.Play("sfx_skeleton_alerted", spot, Quaternion.identity, 4f);
			Fx.Play("sfx_bonepile_destroyed", spot, Quaternion.identity, 3f);
		}
		body = GetComponent<Rigidbody>();
		if (body != null)
		{
			bodyWasKinematic = body.isKinematic;
			body.isKinematic = true;
		}
		colliders = GetComponentsInChildren<Collider>(includeInactive: true);
		wasOn = new bool[colliders.Length];
		for (int i = 0; i < colliders.Length; i++)
		{
			wasOn[i] = colliders[i].enabled;
			colliders[i].enabled = false;
		}
		List<Behaviour> list = new List<Behaviour>();
		Character component = GetComponent<Character>();
		if (component != null)
		{
			list.Add(component);
		}
		BaseAI component2 = GetComponent<BaseAI>();
		if (component2 != null)
		{
			list.Add(component2);
		}
		switched = list.ToArray();
		switchedWas = new bool[switched.Length];
		for (int j = 0; j < switched.Length; j++)
		{
			switchedWas[j] = switched[j].enabled;
			switched[j].enabled = false;
		}
		transform.position = top + Vector3.down * depth;
	}

	private void Update()
	{
		passed += Time.deltaTime;
		if (Bones && passed >= nextRattle && passed < seconds)
		{
			nextRattle = passed + Random.Range(0.25f, 0.5f);
			Fx.Play("sfx_bones_pick", transform.position + Vector3.up * 0.4f, Quaternion.identity, 2f);
			if (Random.value < 0.5f)
			{
				Fx.Play("sfx_skeleton_attack", transform.position + Vector3.up * 0.4f, Quaternion.identity, 3f, 0.7f);
			}
		}
		float num = Mathf.Clamp01(passed / seconds);
		float num2 = num * num * (3f - 2f * num);
		transform.position = top + Vector3.down * depth * (1f - num2);
		if (num < 1f)
		{
			return;
		}
		for (int i = 0; i < colliders.Length; i++)
		{
			if (colliders[i] != null)
			{
				colliders[i].enabled = wasOn[i];
			}
		}
		for (int j = 0; j < switched.Length; j++)
		{
			if (switched[j] != null)
			{
				switched[j].enabled = switchedWas[j];
			}
		}
		if (body != null)
		{
			body.isKinematic = bodyWasKinematic;
		}
		BaseAI component = GetComponent<BaseAI>();
		if (component != null)
		{
			MonsterAI monsterAI = component as MonsterAI;
			if (monsterAI != null && monsterAI.IsSleeping())
			{
				MethodInfo methodInfo = AccessTools.Method(typeof(MonsterAI), "Wakeup");
				if (methodInfo != null)
				{
					methodInfo.Invoke(monsterAI, null);
				}
			}
			component.Alert();
			component.SetHuntPlayer(hunt: true);
		}
		Object.Destroy(this);
	}
}
