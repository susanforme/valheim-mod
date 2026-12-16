using System;
using System.Collections;
using UnityEngine;

namespace ImmersiveTrader.Quests;

internal sealed class CoRunner : MonoBehaviour
{
	internal Action Cleanup;

	internal void Go(IEnumerator routine)
	{
		StartCoroutine(routine);
	}

	private void OnDestroy()
	{
		try
		{
			Cleanup?.Invoke();
		}
		catch (Exception)
		{
		}
	}
}
