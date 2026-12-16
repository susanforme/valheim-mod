using System.Collections.Generic;
using UnityEngine;

internal sealed class QuestRim : MonoBehaviour
{
	private struct Copy
	{
		internal Transform T;

		internal Transform Source;

		internal Vector2 Off;
	}

	private readonly List<Copy> copies = new List<Copy>();

	internal void Add(Transform t, Transform source, Vector2 off)
	{
		copies.Add(new Copy
		{
			T = t,
			Source = source,
			Off = off
		});
	}

	private void LateUpdate()
	{
		Camera mainCamera = Utils.GetMainCamera();
		if (!mainCamera)
		{
			return;
		}
		Transform transform = mainCamera.transform;
		Vector3 right = transform.right;
		Vector3 up = transform.up;
		Vector3 forward = transform.forward;
		foreach (Copy copy in copies)
		{
			if ((bool)copy.T && (bool)copy.Source)
			{
				copy.T.position = copy.Source.position + right * copy.Off.x + up * copy.Off.y + forward * 0.004f;
			}
		}
	}
}
