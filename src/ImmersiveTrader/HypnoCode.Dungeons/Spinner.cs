using UnityEngine;

namespace HypnoCode.Dungeons;

internal sealed class Spinner : MonoBehaviour
{
	internal float DegPerSecond = 300f;

	private void Update()
	{
		transform.Rotate(0f, DegPerSecond * Time.deltaTime, 0f, Space.Self);
	}
}
