using System;
using UnityEngine;

namespace HypnoCode.Dungeons;

public sealed class FloodPlate : MonoBehaviour
{
	private static readonly Collider[] buffer = new Collider[16];

	private static int characterMask;

	private FloodVolume flood;

	private Transform visual;

	private float tileTop;

	private float onLevel = 1f;

	private float offLevel;

	private float speed;

	private bool latch;

	private bool pressed;

	private float depth;

	internal bool PlayersOnly;

	internal Action OnFlood;

	internal Func<bool> Armed;

	internal static FloodPlate Make(Transform parent, Vector3 localPosition, FloodVolume flood, float onLevel, float offLevel, bool latch = false, float metresPerSecond = 0f)
	{
		GameObject gameObject = new GameObject("FloodPlate");
		gameObject.transform.SetParent(parent, worldPositionStays: false);
		gameObject.transform.localPosition = localPosition;
		Transform transform = SpikePlate.MakeTile(gameObject.transform, Vector3.zero, out var top);
		FloodPlate floodPlate = gameObject.AddComponent<FloodPlate>();
		floodPlate.flood = flood;
		floodPlate.visual = transform;
		floodPlate.tileTop = top;
		floodPlate.onLevel = onLevel;
		floodPlate.offLevel = offLevel;
		floodPlate.latch = latch;
		floodPlate.speed = metresPerSecond;
		return floodPlate;
	}

	private void FixedUpdate()
	{
		if (characterMask == 0)
		{
			characterMask = LayerMask.GetMask("character", "character_net", "character_ghost");
		}
		if (Armed != null && !Armed())
		{
			return;
		}
		int num = Physics.OverlapBoxNonAlloc(transform.TransformPoint(new Vector3(0f, 0.55f, 0f)), new Vector3(0.9f, 0.4f, 0.9f), buffer, transform.rotation, characterMask, QueryTriggerInteraction.Ignore);
		bool flag = false;
		for (int i = 0; i < num; i++)
		{
			if (flag)
			{
				break;
			}
			Character character = ((buffer[i] != null) ? buffer[i].GetComponentInParent<Character>() : null);
			if (character != null && !character.IsDead() && (!PlayersOnly || character is Player))
			{
				flag = true;
			}
		}
		if (flag == pressed)
		{
			return;
		}
		pressed = flag;
		if (pressed)
		{
			Fx.Play("sfx_build_hammer_metal", transform.position, Quaternion.identity, 3f);
		}
		if (flood == null || !flood.IsOwner)
		{
			return;
		}
		if (pressed)
		{
			if (!latch || flood.Target < onLevel)
			{
				flood.Request(onLevel, speed);
				if (OnFlood != null)
				{
					OnFlood();
				}
			}
		}
		else if (!latch)
		{
			flood.Request(offLevel, speed);
		}
	}

	private void Update()
	{
		depth = Mathf.MoveTowards(depth, pressed ? 0.1f : 0f, 0.5f * Time.deltaTime);
		if (visual != null)
		{
			visual.localPosition = new Vector3(0f, 0.12f - tileTop - depth, 0f);
		}
	}
}
