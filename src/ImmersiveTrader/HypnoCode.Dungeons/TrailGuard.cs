using UnityEngine;

namespace HypnoCode.Dungeons;

internal sealed class TrailGuard : MonoBehaviour
{
	internal TrailRenderer Trail;

	private Vector3 last;

	private bool has;

	private void LateUpdate()
	{
		Vector3 position = transform.position;
		if (has && Trail != null && (position - last).sqrMagnitude > 9f)
		{
			Trail.Clear();
		}
		last = position;
		has = true;
	}
}
