using UnityEngine;

namespace Warrior_Glory;

public sealed class AttackCancelReceiver : MonoBehaviour
{
	public void Free()
	{
		AttackCancelSystem.OnFree(this);
	}
}
