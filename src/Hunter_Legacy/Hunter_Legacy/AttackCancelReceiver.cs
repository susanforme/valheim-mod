using UnityEngine;

namespace Hunter_Legacy;

public sealed class AttackCancelReceiver : MonoBehaviour
{
	public void Free()
	{
		AttackCancelSystem.OnFree(this);
	}
}
