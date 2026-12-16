using UnityEngine;

namespace HypnoCode.Sea;

internal sealed class SeaHeld : MonoBehaviour
{
	private Transform to;

	private Vector3 at;

	private Quaternion turn;

	internal static void Hold(GameObject what, Transform to)
	{
		SeaHeld seaHeld = what.GetComponent<SeaHeld>();
		if (seaHeld == null)
		{
			seaHeld = what.AddComponent<SeaHeld>();
		}
		seaHeld.to = to;
		seaHeld.at = to.InverseTransformPoint(what.transform.position);
		seaHeld.turn = Quaternion.Inverse(to.rotation) * what.transform.rotation;
	}

	private void LateUpdate()
	{
		if (to != null)
		{
			transform.SetPositionAndRotation(to.TransformPoint(at), to.rotation * turn);
			return;
		}
		enabled = false;
		ZNetView component = GetComponent<ZNetView>();
		if (component != null && component.IsValid() && !component.IsOwner())
		{
			component.ClaimOwnership();
		}
		if (ZNetScene.instance != null)
		{
			ZNetScene.instance.Destroy(gameObject);
		}
	}
}
