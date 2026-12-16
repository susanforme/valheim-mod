using System;
using UnityEngine;

namespace ImmersiveTrader.Weapons;

internal sealed class BjornGroundFx : MonoBehaviour
{
	public string Preset = "";

	public float Scale = 1f;

	private void Start()
	{
		try
		{
			BjornFx.Ground(Preset, transform, Scale);
		}
		catch (Exception ex)
		{
			Plugin.Log.LogWarning("Bjorn staff look '" + Preset + "': " + ex.Message);
		}
	}
}
