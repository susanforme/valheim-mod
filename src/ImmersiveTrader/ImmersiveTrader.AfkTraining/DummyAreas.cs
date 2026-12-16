using UnityEngine;

namespace ImmersiveTrader.AfkTraining;

internal static class DummyAreas
{
	internal static bool InDummyAi;

	internal static bool NearDummy(Vector3 point)
	{
		foreach (DummyUse item in DummyUse.All)
		{
			if ((item.transform.position - point).sqrMagnitude < 36f)
			{
				return true;
			}
		}
		return false;
	}

	internal static bool IsDummy(Component ai)
	{
		if (ai != null)
		{
			return ai.GetComponent<DummyUse>() != null;
		}
		return false;
	}
}
