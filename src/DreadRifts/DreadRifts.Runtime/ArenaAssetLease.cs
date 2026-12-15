using System;
using UnityEngine;

namespace DreadRifts.Runtime;

internal sealed class ArenaAssetLease : MonoBehaviour
{
	public Action Release;
	private void OnDestroy()
	{
		Release?.Invoke();
		Release = null;
	}
}
