using UnityEngine;

namespace ImmersiveTrader.Quests.StoneBeasts;

public sealed class RnrSidestep : MonoBehaviour
{
	internal float next;

	private Character character;

	private float leapAt = -1f;

	private Vector3 leap;

	private void Awake()
	{
		character = GetComponent<Character>();
	}

	internal void Trigger(Vector3 from)
	{
		if (!(Time.time < next))
		{
			next = Time.time + 6f;
			Vector3 vector = transform.position - from;
			vector.y = 0f;
			Vector3 vector2 = Vector3.Cross(Vector3.up, vector.normalized) * ((Random.value < 0.5f) ? (-1f) : 1f);
			leap = (vector2 * 0.85f + vector.normalized * 0.5f).normalized * 8f + Vector3.up * 3.5f;
			leapAt = Time.time + 0.15f;
		}
	}

	private void Update()
	{
		if (!(leapAt < 0f) && !(Time.time < leapAt) && !(character == null))
		{
			leapAt = -1f;
			if (!character.IsDead() && !character.IsStaggering() && character.IsOnGround())
			{
				character.ForceJump(leap, effects: false);
			}
		}
	}
}
