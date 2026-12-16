using UnityEngine;

namespace HypnoCode.Dungeons;

[DefaultExecutionOrder(100)]
internal sealed class SoftFollow : MonoBehaviour
{
	internal Transform Target;

	internal float Tau = 0.07f;

	private Vector3 smoothed;

	private bool has;

	private void LateUpdate()
	{
		if (!(Target == null))
		{
			Vector3 position = Target.position;
			if (!has || (smoothed - position).sqrMagnitude > 9f)
			{
				smoothed = position;
				has = true;
			}
			else
			{
				smoothed = Vector3.Lerp(smoothed, position, 1f - Mathf.Exp((0f - Time.deltaTime) / Mathf.Max(0.0001f, Tau)));
			}
			transform.position = smoothed;
		}
	}
}
