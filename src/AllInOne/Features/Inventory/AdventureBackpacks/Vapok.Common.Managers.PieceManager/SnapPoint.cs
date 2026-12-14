using UnityEngine;

namespace Vapok.Common.Managers.PieceManager;

internal class SnapPoint
{
	public GameObject GameObject { get; private set; }

	public bool IsInUse { get; set; }

	public SnapPoint(GameObject gameObject)
	{
		GameObject = gameObject;
	}
}
