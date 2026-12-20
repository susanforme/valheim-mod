using System.Collections;
using UnityEngine;

namespace EpicLoot.Adventure;

internal class AdventureCacheDriver : MonoBehaviour
{
	private static AdventureCacheDriver _instance;

	public static void Run(IEnumerator routine)
	{
		if (_instance == null)
		{
			GameObject gameObject = new GameObject("EpicLoot_AdventureCacheDriver");
			Object.DontDestroyOnLoad(gameObject);
			_instance = gameObject.AddComponent<AdventureCacheDriver>();
		}
		_instance.StartCoroutine(routine);
	}

	public static void StopAll()
	{
		if (_instance != null)
		{
			_instance.StopAllCoroutines();
		}
	}
}
