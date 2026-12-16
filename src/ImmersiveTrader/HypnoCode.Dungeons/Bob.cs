using UnityEngine;

namespace HypnoCode.Dungeons;

internal sealed class Bob : MonoBehaviour
{
	internal Vector3 Base;

	internal float Amp = 0.1f;

	internal float Freq = 2f;

	internal float Phase;

	private void Update()
	{
		transform.localPosition = Base + new Vector3(0f, Amp * Mathf.Sin(Time.time * Freq + Phase), 0f);
	}
}
