using System;
using EpicLoot.Config;
using JetBrains.Annotations;
using UnityEngine;

namespace EpicLoot.Patching;

internal class PatchReloadDebouncer : MonoBehaviour
{
	private const float QuietPeriodSeconds = 0.5f;

	private static PatchReloadDebouncer _instance;

	internal static void Schedule()
	{
		if (_instance == null)
		{
			GameObject gameObject = new GameObject("EL_PatchReloadDebouncer");
			UnityEngine.Object.DontDestroyOnLoad(gameObject);
			_instance = gameObject.AddComponent<PatchReloadDebouncer>();
		}
		_instance.CancelInvoke("Run");
		_instance.Invoke("Run", 0.5f);
	}

	[UsedImplicitly]
	private void Run()
	{
		try
		{
			ELConfig.RunPatchHotReload();
		}
		catch (Exception arg)
		{
			EpicLoot.LogErrorForce($"Rebuilding configs from the patch files failed.\n{arg}");
		}
	}
}
