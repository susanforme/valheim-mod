using System;
using System.Collections.Generic;
using UnityEngine;

namespace ImmersiveTrader;

public sealed class TraderSanctuary : MonoBehaviour
{
	private const float SafeRadius = 11f;

	private const float ExitRadius = 15f;

	private readonly Collider[] _nearby = new Collider[128];

	private readonly HashSet<Character> _seen = new HashSet<Character>();

	private float _nextCheck;

	private void Update()
	{
		if (ZNet.instance == null || !ZNet.instance.IsServer() || Time.time < _nextCheck)
		{
			return;
		}
		_nextCheck = Time.time + 0.5f;
		_seen.Clear();
		Vector3 position = transform.position;
		int num = Physics.OverlapSphereNonAlloc(position, 11f, _nearby);
		for (int i = 0; i < num; i++)
		{
			Character character = ((_nearby[i] == null) ? null : _nearby[i].GetComponentInParent<Character>());
			if (character == null || character.IsPlayer() || character.GetComponent<BaseAI>() == null || character.gameObject.name.StartsWith("ImmersiveTrader_", StringComparison.Ordinal) || !_seen.Add(character))
			{
				continue;
			}
			Vector3 vector = character.transform.position - position;
			vector.y = 0f;
			if (!(vector.sqrMagnitude >= 121f))
			{
				if (vector.sqrMagnitude < 0.01f)
				{
					vector = Vector3.forward;
				}
				Vector3 position2 = position + vector.normalized * 15f;
				position2.y = character.transform.position.y;
				character.transform.position = position2;
			}
		}
	}
}
