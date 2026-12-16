using UnityEngine;

namespace HypnoCode.Dungeons;

internal sealed class TrailFollower : MonoBehaviour
{
	internal Transform Target;

	internal float Linger = 1f;

	private bool released;

	private void LateUpdate()
	{
		if (!released)
		{
			if (Target != null)
			{
				transform.position = Target.position;
				return;
			}
			released = true;
			Object.Destroy(gameObject, Linger + 0.3f);
		}
	}
}
