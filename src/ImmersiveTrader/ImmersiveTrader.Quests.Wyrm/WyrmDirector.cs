using UnityEngine;

namespace ImmersiveTrader.Quests.Wyrm;

internal sealed class WyrmDirector : MonoBehaviour
{
	internal static WyrmDirector Instance;

	internal static WyrmDirector Get()
	{
		if (!Instance)
		{
			GameObject gameObject = new GameObject("IT Wyrm director");
			Object.DontDestroyOnLoad(gameObject);
			Instance = gameObject.AddComponent<WyrmDirector>();
		}
		return Instance;
	}
}
